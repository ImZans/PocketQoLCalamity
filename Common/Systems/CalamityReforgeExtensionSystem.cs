using System.Collections.Generic;
using Microsoft.Xna.Framework;
using PocketQoL.Common.Configs;
using PocketQoLCalamity.Common.Configs;
using PocketQoLCalamity.Common.UI;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;

namespace PocketQoLCalamity.Common.Systems
{
	/// <summary>
	/// Shows the Calamity Prefix selector panel at the Goblin Tinkerer whenever a Rogue weapon
	/// or accessory is placed in the Reforge slot.
	/// </summary>
	public class CalamityReforgeExtensionSystem : ModSystem
	{
		private UserInterface ui;
		private CalamityReforgeState state;
		private GameTime lastTime;

		public override void PostSetupContent()
		{
			if (!Main.dedServ) {
				state = new CalamityReforgeState();
				state.Activate();
				ui = new UserInterface();
				ui.SetState(state);
			}
		}

		public override void Unload()
		{
			ui = null;
			state = null;
		}

		private static bool ShouldShow()
		{
			if (!CalamityBridge.IsCalamityLoaded)
				return false;

			var cfg = CalamityQoLConfig.Instance;
			var coreCfg = PocketQoLConfig.Instance;
			Player p = Main.LocalPlayer;
			if (cfg == null || !cfg.CalamityReforgePrefixes || Main.gameMenu || p == null || !p.active)
				return false;
			if (coreCfg != null && !coreCfg.ChooseReforgeEnabled)
				return false;

			if (CalamityBridge.IsDrawingEditorScene)
				return Main.playerInventory && !Main.mapFullscreen;

			return Main.playerInventory
				&& Main.InReforgeMenu
				&& !Main.reforgeItem.IsAir
				&& !Main.mapFullscreen
				&& !Main.ingameOptionsWindow
				&& CalamityReforgePanel.ItemHasCalamityPrefixes(Main.reforgeItem);
		}

		public override void UpdateUI(GameTime gameTime)
		{
			lastTime = gameTime;
			if (ui != null && ShouldShow())
				ui.Update(gameTime);
		}

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int idx = layers.FindIndex(l => l.Name == "Vanilla: Mouse Text");
			if (idx < 0)
				idx = layers.Count;

			layers.Insert(idx, new LegacyGameInterfaceLayer("PocketQoLCalamity: Calamity Reforge", () => {
				if (ui != null && ShouldShow())
					ui.Draw(Main.spriteBatch, lastTime ?? new GameTime());
				return true;
			}, InterfaceScaleType.UI));
		}
	}
}
