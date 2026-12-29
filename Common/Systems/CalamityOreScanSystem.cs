using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using PocketQoL.Common.Configs;
using PocketQoLCalamity.Common.Configs;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace PocketQoLCalamity.Common.Systems
{
	public struct CalOreTarget
	{
		public bool Found;
		public Point TilePos;
		public ushort TileType;
		public float DistSq;
		public Vector2 WorldCenter;
		public string Label;
		public Color Color;
	}

	/// <summary>
	/// Scans nearby tiles incrementally for Calamity ores and special crystals
	/// (Aerialite, Cryonic, Charred, Perennial, Scoria, Astral, Exodium, Uelibloom, Auric, Sea Prism, Lumenyl).
	/// </summary>
	public class CalamityOreScanSystem : ModSystem
	{
		public static CalOreTarget NearestOre;
		private static CalOreTarget pending;

		private const int TileBudgetPerTick = 25000;
		private int minX, maxX, minY, maxY, nextRow = -1;
		private Vector2 scanOrigin;
		private int validateTimer;

		public override void OnWorldLoad() => ResetAll();
		public override void OnWorldUnload() => ResetAll();

		private void ResetAll()
		{
			NearestOre = default;
			pending = default;
			nextRow = -1;
		}

		public override void PostUpdateEverything()
		{
			if (Main.dedServ || Main.gameMenu || !CalamityBridge.IsCalamityLoaded)
				return;

			var cfg = CalamityQoLConfig.Instance;
			Player player = Main.LocalPlayer;
			if (cfg == null || !cfg.CalamityOreDetector || CalamityBridge.CalamityOreTileTypes.Count == 0 || player == null || !player.active) {
				ResetAll();
				return;
			}

			if (nextRow < 0)
				BeginScan(player, cfg);

			int width = maxX - minX + 1;
			int rows = Math.Max(4, TileBudgetPerTick / Math.Max(1, width));
			int end = Math.Min(maxY + 1, nextRow + rows);

			for (int y = nextRow; y < end; y++) {
				for (int x = minX; x <= maxX; x++) {
					Tile t = Main.tile[x, y];
					if (!t.HasTile)
						continue;
					if (!CalamityBridge.CalamityOreTileTypes.Contains(t.TileType))
						continue;

					float dx = x - scanOrigin.X;
					float dy = y - scanOrigin.Y;
					float d = dx * dx + dy * dy;
					if (!pending.Found || d < pending.DistSq) {
						pending.Found = true;
						pending.DistSq = d;
						pending.TilePos = new Point(x, y);
						pending.TileType = t.TileType;
					}
				}
			}
			nextRow = end;

			if (nextRow > maxY) {
				if (pending.Found) {
					pending.WorldCenter = new Vector2((pending.TilePos.X + 0.5f) * 16f, (pending.TilePos.Y + 0.5f) * 16f);
					pending.Label = CalamityBridge.OreDisplayNames.TryGetValue(pending.TileType, out string lbl) ? lbl : "Calamity Ore";
					pending.Color = CalamityBridge.OreColors.TryGetValue(pending.TileType, out Color col) ? col : new Color(120, 235, 255);
				}
				NearestOre = pending;
				pending = default;
				nextRow = -1;
			}

			if (++validateTimer >= 15 && NearestOre.Found) {
				validateTimer = 0;
				Point p = NearestOre.TilePos;
				if (!WorldGen.InWorld(p.X, p.Y) || !Main.tile[p.X, p.Y].HasTile || Main.tile[p.X, p.Y].TileType != NearestOre.TileType)
					NearestOre = default;
			}
		}

		private void BeginScan(Player player, CalamityQoLConfig cfg)
		{
			int r = Math.Clamp(cfg.OreScanRangeTiles, 30, 300);
			Point c = player.Center.ToTileCoordinates();
			minX = Utils.Clamp(c.X - r, 1, Main.maxTilesX - 2);
			maxX = Utils.Clamp(c.X + r, 1, Main.maxTilesX - 2);
			minY = Utils.Clamp(c.Y - r, 1, Main.maxTilesY - 2);
			maxY = Utils.Clamp(c.Y + r, 1, Main.maxTilesY - 2);
			scanOrigin = new Vector2(c.X, c.Y);
			nextRow = minY;
		}
	}

	/// <summary>
	/// Extends Pocket QoL's VeinMiner to special Calamity crystals (Sea Prism, Lumenyl, Exodium)
	/// that are not marked in vanilla TileID.Sets.Ore so they vein-mine smoothly without double-triggering standard ores.
	/// </summary>
	public class CalamityCrystalVeinMiner : GlobalTile
	{
		private static bool isVeinMining;

		private static readonly Point[] NeighborOffsets = {
			new Point(-1, 0), new Point(1, 0), new Point(0, -1), new Point(0, 1),
			new Point(-1, -1), new Point(1, -1), new Point(-1, 1), new Point(1, 1)
		};

		public override void KillTile(int i, int j, int type, ref bool fail, ref bool effectOnly, ref bool noItem)
		{
			if (isVeinMining || fail || effectOnly || noItem || Main.dedServ || Main.gameMenu || WorldGen.gen)
				return;
			if (!CalamityBridge.IsCalamityLoaded || !CalamityBridge.ExtraVeinMineTileTypes.Contains(type))
				return;

			// If TileID.Sets.Ore already includes this tile, PocketQoL's own VeinMiner handles it.
			if (type >= 0 && type < TileID.Sets.Ore.Length && TileID.Sets.Ore[type])
				return;

			var calCfg = CalamityQoLConfig.Instance;
			var coreCfg = PocketQoLConfig.Instance;
			if (calCfg == null || !calCfg.SpecialCrystalVeinMiner)
				return;

			Player player = Main.LocalPlayer;
			if (player == null || !player.active || player.dead || player.ghost)
				return;

			Item held = player.HeldItem;
			if (held == null || held.IsAir || held.pick <= 0)
				return;

			int reachX = Player.tileRangeX + player.blockRange + 6;
			int reachY = Player.tileRangeY + player.blockRange + 6;
			Point pTile = player.Center.ToTileCoordinates();
			if (Math.Abs(i - pTile.X) > reachX || Math.Abs(j - pTile.Y) > reachY)
				return;

			int limit = coreCfg != null ? Math.Clamp(coreCfg.VeinMinerMaxTiles, 5, 150) : 40;
			int maxExtra = limit - 1;

			var queue = new Queue<Point>();
			var visited = new HashSet<Point> { new Point(i, j) };
			var toBreak = new List<Point>(maxExtra);

			EnqueueNeighbors(i, j, type, player, queue, visited);
			while (queue.Count > 0 && toBreak.Count < maxExtra) {
				Point cur = queue.Dequeue();
				toBreak.Add(cur);
				EnqueueNeighbors(cur.X, cur.Y, type, player, queue, visited);
			}

			if (toBreak.Count == 0)
				return;

			isVeinMining = true;
			try {
				for (int k = 0; k < toBreak.Count; k++) {
					Point pt = toBreak[k];
					Tile t = Main.tile[pt.X, pt.Y];
					if (!t.HasTile || t.TileType != type)
						continue;
					if (!WorldGen.CanKillTile(pt.X, pt.Y) || !player.HasEnoughPickPowerToHurtTile(pt.X, pt.Y))
						continue;

					WorldGen.KillTile(pt.X, pt.Y, fail: false, effectOnly: false, noItem: false);
					if (Main.netMode == NetmodeID.MultiplayerClient && !Main.tile[pt.X, pt.Y].HasTile)
						NetMessage.SendData(MessageID.TileManipulation, -1, -1, null, 0, pt.X, pt.Y);
				}
			}
			finally {
				isVeinMining = false;
			}
		}

		private static void EnqueueNeighbors(int cx, int cy, int targetType, Player player, Queue<Point> queue, HashSet<Point> visited)
		{
			for (int n = 0; n < NeighborOffsets.Length; n++) {
				int nx = cx + NeighborOffsets[n].X;
				int ny = cy + NeighborOffsets[n].Y;
				if (!WorldGen.InWorld(nx, ny, 5))
					continue;
				Point pt = new Point(nx, ny);
				if (!visited.Add(pt))
					continue;
				Tile t = Main.tile[nx, ny];
				if (!t.HasTile || t.TileType != targetType)
					continue;
				if (!WorldGen.CanKillTile(nx, ny) || !player.HasEnoughPickPowerToHurtTile(nx, ny))
					continue;
				queue.Enqueue(pt);
			}
		}
	}
}
