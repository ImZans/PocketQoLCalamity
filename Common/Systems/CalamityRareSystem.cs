using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using PocketQoLCalamity.Common.Configs;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace PocketQoLCalamity.Common.Systems
{
	public readonly struct CalRareEntry
	{
		public readonly int WhoAmI;
		public readonly Vector2 WorldCenter;
		public readonly string Name;
		public readonly float DistSq;

		public CalRareEntry(int whoAmI, Vector2 worldCenter, string name, float distSq)
		{
			WhoAmI = whoAmI;
			WorldCenter = worldCenter;
			Name = name;
			DistSq = distSq;
		}
	}

	/// <summary>
	/// Tracks Calamity rare creatures and mini-bosses (???/Anahita, Cnidrion, Giant Clam,
	/// Cloud/Earth Elemental, Reaper Shark, Colossal Squid, Eidolon Wyrm, Great Sand Shark,
	/// Plaguebringer, Mauler, Nuclear Terror) with chat alerts, arrows, and optional anti-despawn.
	/// </summary>
	public class CalamityRareSystem : ModSystem
	{
		public static readonly List<CalRareEntry> ActiveRares = new();

		private static readonly int[] announcedType = new int[Main.maxNPCs];
		private static readonly int[] lockedDespawnType = new int[Main.maxNPCs];
		private static readonly List<CalRareEntry> scratch = new();

		public override void OnWorldLoad() => ClearAll();
		public override void OnWorldUnload() => ClearAll();

		private static void ClearAll()
		{
			ActiveRares.Clear();
			scratch.Clear();
			Array.Fill(announcedType, -1);
			Array.Fill(lockedDespawnType, -1);
		}

		public static void ReleaseAllDespawnLocks()
		{
			Array.Fill(lockedDespawnType, -1);
		}

		public static bool IsTrackedCalamityRare(NPC npc)
		{
			return npc != null
				&& npc.active
				&& npc.life > 0
				&& CalamityBridge.CalamityRareNpcTypes.Contains(npc.type);
		}

		public static bool IsProtectedFromDespawn(NPC npc)
		{
			if (npc == null || npc.whoAmI < 0 || npc.whoAmI >= Main.maxNPCs)
				return false;
			return lockedDespawnType[npc.whoAmI] == npc.type && IsTrackedCalamityRare(npc);
		}

		public override void PostUpdateEverything()
		{
			if (Main.dedServ || Main.gameMenu || !CalamityBridge.IsCalamityLoaded)
				return;

			var cfg = CalamityQoLConfig.Instance;
			Player player = Main.LocalPlayer;
			if (cfg == null || player == null || !player.active) {
				ActiveRares.Clear();
				return;
			}

			if (player.dead || player.ghost)
				ReleaseAllDespawnLocks();

			bool trackArrows = cfg.CalamityRareDetector;
			bool announceChat = cfg.CalamityRareChatAlert;
			bool keepAlive = cfg.PreventCalamityRareDespawn && !player.dead && !player.ghost;

			if (!trackArrows && !announceChat && !keepAlive) {
				ActiveRares.Clear();
				ReleaseAllDespawnLocks();
				return;
			}

			scratch.Clear();
			for (int i = 0; i < Main.maxNPCs; i++) {
				NPC npc = Main.npc[i];
				if (!IsTrackedCalamityRare(npc)) {
					announcedType[i] = -1;
					lockedDespawnType[i] = -1;
					continue;
				}

				if (announcedType[i] != npc.type) {
					announcedType[i] = npc.type;
					if (announceChat)
						Main.NewText($"[PocketCalamity] Rare / Mini-Boss detected: {npc.FullName}!", new Color(255, 110, 120));
				}

				if (keepAlive) {
					lockedDespawnType[i] = npc.type;
					if (npc.timeLeft < 750)
						npc.timeLeft = 750;
				}
				else {
					lockedDespawnType[i] = -1;
				}

				if (trackArrows) {
					float dSq = Vector2.DistanceSquared(player.Center, npc.Center);
					scratch.Add(new CalRareEntry(i, npc.Center, npc.FullName, dSq));
				}
			}

			ActiveRares.Clear();
			if (trackArrows && scratch.Count > 0) {
				scratch.Sort((a, b) => a.DistSq.CompareTo(b.DistSq));
				int count = Math.Min(5, scratch.Count);
				for (int i = 0; i < count; i++)
					ActiveRares.Add(scratch[i]);
			}
		}
	}

	public class CalamityRareGlobalNPC : GlobalNPC
	{
		public override bool CheckActive(NPC npc)
		{
			if (Main.dedServ || !CalamityBridge.IsCalamityLoaded)
				return true;

			var cfg = CalamityQoLConfig.Instance;
			if (cfg != null && cfg.PreventCalamityRareDespawn && CalamityRareSystem.IsProtectedFromDespawn(npc)) {
				npc.timeLeft = Math.Max(npc.timeLeft, 750);
				return false;
			}
			return true;
		}
	}

	public class CalamityRarePlayer : ModPlayer
	{
		public override void Kill(double damage, int hitDirection, bool pvp, PlayerDeathReason damageSource)
		{
			if (Player.whoAmI == Main.myPlayer)
				CalamityRareSystem.ReleaseAllDespawnLocks();
		}
	}
}
