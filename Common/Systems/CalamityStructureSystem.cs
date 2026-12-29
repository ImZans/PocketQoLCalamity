using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using PocketQoLCalamity.Common.Configs;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace PocketQoLCalamity.Common.Systems
{
	public enum CalStructureKind
	{
		ArsenalLab,
		Planetoid,
		Shrine,
		AbyssChest,
		Count
	}

	/// <summary>
	/// Progressively scans the world once on load (200 columns/tick) for Calamity structures:
	/// Draedon's Arsenal Labs, Planetoids, Calamity Shrines (via unlooted Shrine chests), and Abyss Treasure Chests.
	/// </summary>
	public class CalamityStructureSystem : ModSystem
	{
		private const int ColumnsPerTick = 200;

		private static readonly List<Vector2>[] Locations = CreateLocationArrays();
		private static readonly Vector2[] Nearest = new Vector2[(int)CalStructureKind.Count];
		private static readonly bool[] HasNearest = new bool[(int)CalStructureKind.Count];

		private readonly List<ClusterAcc> labClusters = new();
		private readonly List<ClusterAcc> planetoidClusters = new();
		private readonly List<ClusterAcc> abyssChestClusters = new();

		private int scanCol;
		private bool scanComplete;
		private int shrineScanTimer;
		private int mpRescanTimer;
		private int nearestTimer;

		private sealed class ClusterAcc
		{
			public long SumX;
			public long SumY;
			public int Count;
			public float CenterTileX => SumX / (float)Count;
			public float CenterTileY => SumY / (float)Count;
		}

		private static List<Vector2>[] CreateLocationArrays()
		{
			var arr = new List<Vector2>[(int)CalStructureKind.Count];
			for (int i = 0; i < arr.Length; i++)
				arr[i] = new List<Vector2>();
			return arr;
		}

		public static bool TryGetNearest(CalStructureKind kind, out Vector2 worldPos)
		{
			int idx = (int)kind;
			if (idx >= 0 && idx < HasNearest.Length && HasNearest[idx]) {
				worldPos = Nearest[idx];
				return true;
			}
			worldPos = Vector2.Zero;
			return false;
		}

		public override void OnWorldLoad() => ResetAll();
		public override void OnWorldUnload() => ResetAll();

		private void ResetAll()
		{
			for (int i = 0; i < Locations.Length; i++) {
				Locations[i].Clear();
				HasNearest[i] = false;
				Nearest[i] = Vector2.Zero;
			}
			labClusters.Clear();
			planetoidClusters.Clear();
			abyssChestClusters.Clear();
			scanCol = 10;
			scanComplete = false;
			shrineScanTimer = 120;
			mpRescanTimer = 0;
			nearestTimer = 0;
		}

		public override void PostUpdateEverything()
		{
			if (Main.dedServ || Main.gameMenu || !CalamityBridge.IsCalamityLoaded)
				return;

			var cfg = CalamityQoLConfig.Instance;
			Player player = Main.LocalPlayer;
			if (cfg == null || !cfg.StructureDetectorEnabled || player == null || !player.active)
				return;

			// Refresh unlooted Calamity Shrines from Main.chest every 2 seconds (very fast: <= 1000 chests).
			if (cfg.DetectCalamityShrines && ++shrineScanTimer >= 120) {
				shrineScanTimer = 0;
				ScanShrineChests();
			}

			if (!scanComplete) {
				StepScan();
			}
			else if (Main.netMode == NetmodeID.MultiplayerClient && ++mpRescanTimer >= 900) {
				mpRescanTimer = 0;
				labClusters.Clear();
				planetoidClusters.Clear();
				abyssChestClusters.Clear();
				scanCol = 10;
				scanComplete = false;
			}

			if (++nearestTimer >= 15) {
				nearestTimer = 0;
				UpdateNearestForPlayer(player.Center);
			}
		}

		private static void ScanShrineChests()
		{
			var list = Locations[(int)CalStructureKind.Shrine];
			list.Clear();
			if (CalamityBridge.ShrineItemTypes.Count == 0 || Main.chest == null)
				return;

			for (int i = 0; i < Main.maxChests; i++) {
				Chest chest = Main.chest[i];
				if (chest == null || chest.item == null)
					continue;
				for (int s = 0; s < chest.item.Length; s++) {
					Item it = chest.item[s];
					if (it != null && !it.IsAir && CalamityBridge.ShrineItemTypes.Contains(it.type)) {
						list.Add(new Vector2((chest.x + 1f) * 16f, (chest.y + 1f) * 16f));
						break;
					}
				}
			}
		}

		private void StepScan()
		{
			int maxX = Main.maxTilesX - 10;
			int maxY = Main.maxTilesY - 35;
			if (maxX <= 20 || maxY <= 60) {
				scanComplete = true;
				return;
			}

			int endCol = Math.Min(maxX, scanCol + ColumnsPerTick);
			int surfaceY = Math.Clamp((int)Main.worldSurface, 80, maxY - 20);
			int planetoidMaxY = Math.Max(55, (int)(surfaceY * 0.44f));

			for (int x = scanCol; x < endCol; x += 2) {
				for (int y = 35; y < maxY; y += 2) {
					Tile t = Main.tile[x, y];
					if (!t.HasTile)
						continue;

					int type = t.TileType;

					// 1. Draedon's Arsenal Labs (chests weighted higher, plus plating/panels)
					if (CalamityBridge.LabChestTileTypes.Contains(type) || CalamityBridge.LabTileTypes.Contains(type)) {
						AddToCluster(labClusters, x, y, maxDistTiles: 85f);
					}
					// 2. Abyss Treasure Chests
					else if (CalamityBridge.AbyssChestTileTypes.Contains(type)) {
						AddToCluster(abyssChestClusters, x, y, maxDistTiles: 18f);
					}
					// 3. Sky Planetoids (high space band, distinct from Cloud/Sunplate Floating Islands)
					else if (y <= planetoidMaxY && IsPlanetoidTile(type)) {
						AddToCluster(planetoidClusters, x, y, maxDistTiles: 45f);
					}
				}
			}

			scanCol = endCol;
			if (scanCol >= maxX) {
				PublishClusters(CalStructureKind.ArsenalLab, labClusters, minSamples: 6, dedupeTiles: 70f);
				PublishClusters(CalStructureKind.Planetoid, planetoidClusters, minSamples: 14, dedupeTiles: 45f);
				PublishClusters(CalStructureKind.AbyssChest, abyssChestClusters, minSamples: 1, dedupeTiles: 14f);
				scanComplete = true;
				if (Main.LocalPlayer != null && Main.LocalPlayer.active)
					UpdateNearestForPlayer(Main.LocalPlayer.Center);
			}
		}

		private static bool IsPlanetoidTile(int type)
		{
			if (CalamityBridge.ExtraVeinMineTileTypes.Contains(type))
				return true; // Exodium clusters
			return type == TileID.Stone
				|| type == TileID.Dirt
				|| type == TileID.Mud
				|| type == TileID.Obsidian
				|| type == TileID.Glass
				|| type == TileID.MushroomGrass;
		}

		private static void AddToCluster(List<ClusterAcc> clusters, int x, int y, float maxDistTiles)
		{
			float maxDistSq = maxDistTiles * maxDistTiles;
			for (int i = 0; i < clusters.Count; i++) {
				ClusterAcc c = clusters[i];
				float dx = c.CenterTileX - x;
				float dy = c.CenterTileY - y;
				if (dx * dx + dy * dy <= maxDistSq) {
					c.SumX += x;
					c.SumY += y;
					c.Count++;
					return;
				}
			}
			clusters.Add(new ClusterAcc { SumX = x, SumY = y, Count = 1 });
		}

		private static void PublishClusters(CalStructureKind kind, List<ClusterAcc> clusters, int minSamples, float dedupeTiles)
		{
			var list = Locations[(int)kind];
			if (Main.netMode == NetmodeID.SinglePlayer)
				list.Clear();

			float dedupeSq = (dedupeTiles * 16f) * (dedupeTiles * 16f);
			for (int i = 0; i < clusters.Count; i++) {
				ClusterAcc c = clusters[i];
				if (c.Count < minSamples)
					continue;
				Vector2 worldPos = new Vector2(c.CenterTileX * 16f, c.CenterTileY * 16f);
				bool dup = false;
				for (int j = 0; j < list.Count; j++) {
					if (Vector2.DistanceSquared(list[j], worldPos) < dedupeSq) {
						dup = true;
						break;
					}
				}
				if (!dup)
					list.Add(worldPos);
			}
		}

		private static void UpdateNearestForPlayer(Vector2 playerCenter)
		{
			for (int k = 0; k < (int)CalStructureKind.Count; k++) {
				var list = Locations[k];
				if (list.Count == 0) {
					HasNearest[k] = false;
					continue;
				}

				Vector2 best = list[0];
				float bestSq = Vector2.DistanceSquared(playerCenter, best);
				for (int i = 1; i < list.Count; i++) {
					float dSq = Vector2.DistanceSquared(playerCenter, list[i]);
					if (dSq < bestSq) {
						bestSq = dSq;
						best = list[i];
					}
				}
				Nearest[k] = best;
				HasNearest[k] = true;
			}
		}
	}
}
