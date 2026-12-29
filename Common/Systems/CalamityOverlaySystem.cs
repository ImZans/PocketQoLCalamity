using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PocketQoL.Common.Configs;
using PocketQoLCalamity.Common.Configs;
using PocketQoLCalamity.Common.Players;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI;

namespace PocketQoLCalamity.Common.Systems
{
	/// <summary>
	/// Draws directional arrows for Calamity Structures, Calamity Ores, and Calamity Rare / Mini-Bosses,
	/// plus the pulsing cyan Abyss low-breath warning vignette.
	/// </summary>
	public class CalamityOverlaySystem : ModSystem
	{
		private static Asset<Texture2D> arrowTex;

		private static readonly Color[] StructureColors = {
			new Color(95, 225, 255),  // Arsenal Lab
			new Color(185, 145, 255), // Planetoid
			new Color(255, 220, 95),  // Calamity Shrine
			new Color(70, 175, 255),  // Abyss Chest
		};

		private static readonly string[] StructureLabels = {
			"Arsenal Lab",
			"Planetoid",
			"Shrine",
			"Abyss Chest"
		};

		public override void Load()
		{
			if (!Main.dedServ)
				arrowTex = ModContent.Request<Texture2D>("PocketQoL/Assets/Arrow");
		}

		public override void Unload() => arrowTex = null;

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int idx = layers.FindIndex(l => l.Name == "Vanilla: Entity Health Bars");
			if (idx < 0)
				idx = 0;
			layers.Insert(idx, new LegacyGameInterfaceLayer("PocketQoLCalamity: Arrows", DrawArrows, InterfaceScaleType.Game));

			int top = layers.FindIndex(l => l.Name == "Vanilla: Resource Bars");
			if (top < 0)
				top = layers.Count;
			layers.Insert(top, new LegacyGameInterfaceLayer("PocketQoLCalamity: Abyss Breath Warning", DrawAbyssBreathWarning, InterfaceScaleType.UI));
		}

		private static bool DrawArrows()
		{
			if (!CalamityBridge.IsCalamityLoaded || arrowTex == null)
				return true;

			var cfg = CalamityQoLConfig.Instance;
			var coreCfg = PocketQoLConfig.Instance;
			Player player = Main.LocalPlayer;
			if (cfg == null || player == null || !player.active || player.dead || player.ghost)
				return true;

			float baseRadius = coreCfg != null ? coreCfg.ArrowRadiusPixels : 56f;
			bool showDist = coreCfg == null || coreCfg.ShowDistance;
			SpriteBatch sb = Main.spriteBatch;

			if (cfg.StructureDetectorEnabled) {
				DrawStructureIfEnabled(sb, player, CalStructureKind.ArsenalLab, cfg.DetectArsenalLabs, baseRadius, showDist, 0);
				DrawStructureIfEnabled(sb, player, CalStructureKind.Planetoid, cfg.DetectPlanetoids, baseRadius, showDist, 1);
				DrawStructureIfEnabled(sb, player, CalStructureKind.Shrine, cfg.DetectCalamityShrines, baseRadius, showDist, 2);
				DrawStructureIfEnabled(sb, player, CalStructureKind.AbyssChest, cfg.DetectAbyssChests, baseRadius, showDist, 3);
			}

			if (cfg.CalamityOreDetector && CalamityOreScanSystem.NearestOre.Found) {
				var ore = CalamityOreScanSystem.NearestOre;
				DrawArrow(sb, player, ore.WorldCenter, ore.Color, ore.Label, baseRadius + 6f, showDist);
			}

			if (cfg.CalamityRareDetector && CalamityRareSystem.ActiveRares.Count > 0) {
				for (int i = 0; i < CalamityRareSystem.ActiveRares.Count; i++) {
					var rare = CalamityRareSystem.ActiveRares[i];
					Color col = i % 2 == 0 ? new Color(255, 95, 115) : new Color(255, 185, 70);
					DrawArrow(sb, player, rare.WorldCenter, col, rare.Name, baseRadius + 16f + (i % 3) * 10f, showDist);
				}
			}

			return true;
		}

		private static void DrawStructureIfEnabled(SpriteBatch sb, Player player, CalStructureKind kind, bool enabled, float baseRadius, bool showDist, int slot)
		{
			if (!enabled)
				return;
			if (!CalamityStructureSystem.TryGetNearest(kind, out Vector2 worldPos))
				return;
			DrawArrow(sb, player, worldPos, StructureColors[(int)kind], StructureLabels[(int)kind], baseRadius + 22f + (slot % 2) * 10f, showDist);
		}

		private static void DrawArrow(SpriteBatch sb, Player player, Vector2 target, Color color, string label, float radius, bool showDist)
		{
			Vector2 delta = target - player.Center;
			float dist = delta.Length();
			if (dist < 16f * 3f)
				return;

			float fade = Utils.GetLerpValue(16f * 3f, 16f * 12f, dist, true);
			float pulse = 0.8f + 0.2f * (float)System.Math.Sin(Main.GlobalTimeWrappedHourly * 5f);
			Color c = color * (fade * pulse);

			Vector2 dir = delta / dist;
			Vector2 pos = player.Center + new Vector2(0f, player.gfxOffY) - Main.screenPosition + dir * radius;
			Texture2D tex = arrowTex.Value;
			sb.Draw(tex, pos, null, c, dir.ToRotation(), tex.Size() / 2f, 1f, SpriteEffects.None, 0f);

			if (showDist) {
				int feet = (int)(dist / 8f);
				Vector2 textPos = pos + dir * 18f;
				Utils.DrawBorderString(sb, $"{label} {feet}ft", textPos, c, 0.6f, 0.5f, 0.5f);
			}
		}

		private static bool DrawAbyssBreathWarning()
		{
			if (!CalamityBridge.IsCalamityLoaded)
				return true;

			Player player = Main.LocalPlayer;
			if (player == null || !player.active || player.dead || player.ghost)
				return true;

			var abyss = player.GetModPlayer<AbyssSurvivalPlayer>();
			if (!abyss.IsLowBreath)
				return true;

			float pulse = 0.35f + 0.35f * (float)System.Math.Sin(Main.GlobalTimeWrappedHourly * 7f);
			Color edgeColor = new Color(35, 175, 255) * (0.45f * pulse);
			Texture2D px = TextureAssets.MagicPixel.Value;
			SpriteBatch sb = Main.spriteBatch;
			int w = Main.screenWidth;
			int h = Main.screenHeight;
			int thick = 26;

			sb.Draw(px, new Rectangle(0, 0, w, thick), edgeColor);
			sb.Draw(px, new Rectangle(0, h - thick, w, thick), edgeColor);
			sb.Draw(px, new Rectangle(0, thick, thick, h - thick * 2), edgeColor);
			sb.Draw(px, new Rectangle(w - thick, thick, thick, h - thick * 2), edgeColor);
			return true;
		}
	}
}
