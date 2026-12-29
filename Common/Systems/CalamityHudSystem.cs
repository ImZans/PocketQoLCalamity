using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using PocketQoLCalamity.Common.Configs;
using PocketQoLCalamity.Common.UI;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace PocketQoLCalamity.Common.Systems
{
	/// <summary>
	/// Manages all 7 movable Calamity HUD action buttons (Rage, Adrenaline, Dash, Relocator,
	/// Armor Set Bonus, Accessory Ability, and Weapon / Held Item Ability).
	/// Each button uses its own UIState and interface layer so Pocket Launcher's Edit UI -> Mod UI
	/// can position and resize each one independently.
	/// </summary>
	public class CalamityHudSystem : ModSystem
	{
		private sealed class HudSlot
		{
			public string LayerName;
			public UserInterface Ui;
			public Func<CalamityQoLConfig, Player, bool> ShouldShow;
		}

		private readonly List<HudSlot> slots = new();
		private GameTime lastTime;

		public override void PostSetupContent()
		{
			if (Main.dedServ)
				return;

			slots.Clear();

			var rageState = new RageButtonState();
			rageState.Activate();
			rageState.RageButton?.ApplyInitialConfig();
			AddSlot("PocketQoLCalamity: Rage Button", rageState,
				(cfg, p) => cfg.ShowRageButton && CalamityBridge.IsCalamityLoaded);

			var adrenState = new AdrenalineButtonState();
			adrenState.Activate();
			adrenState.AdrenalineButton?.ApplyInitialConfig();
			AddSlot("PocketQoLCalamity: Adrenaline Button", adrenState,
				(cfg, p) => cfg.ShowAdrenalineButton && CalamityBridge.IsCalamityLoaded);

			var dashState = new DashButtonState();
			dashState.Activate();
			dashState.DashButton?.ApplyInitialConfig();
			AddSlot("PocketQoLCalamity: Dash Button", dashState,
				(cfg, p) => cfg.ShowDashButton);

			var relocState = new RelocatorButtonState();
			relocState.Activate();
			relocState.RelocatorButton?.ApplyInitialConfig();
			AddSlot("PocketQoLCalamity: Relocator Button", relocState,
				(cfg, p) => cfg.ShowRelocatorButton && (CalamityBridge.IsDrawingEditorScene || HasTeleportItem(p)));

			var setBonusState = new SetBonusButtonState();
			setBonusState.Activate();
			setBonusState.SetBonusButton?.ApplyInitialConfig();
			AddSlot("PocketQoLCalamity: Armor Set Bonus Button", setBonusState,
				(cfg, p) => cfg.ShowSetBonusButton && CalamityBridge.IsCalamityLoaded);

			var accState = new AccessoryAbilityButtonState();
			accState.Activate();
			accState.AccessoryAbilityButton?.ApplyInitialConfig();
			AddSlot("PocketQoLCalamity: Accessory Ability Button", accState,
				(cfg, p) => cfg.ShowAccessoryAbilityButton && CalamityBridge.IsCalamityLoaded);

			var weapState = new WeaponAbilityButtonState();
			weapState.Activate();
			weapState.WeaponAbilityButton?.ApplyInitialConfig();
			AddSlot("PocketQoLCalamity: Weapon Ability Button", weapState,
				(cfg, p) => cfg.ShowWeaponAbilityButton);
		}

		private void AddSlot(string layerName, UIState state, Func<CalamityQoLConfig, Player, bool> predicate)
		{
			var ui = new UserInterface();
			ui.SetState(state);
			slots.Add(new HudSlot {
				LayerName = layerName,
				Ui = ui,
				ShouldShow = predicate
			});
		}

		public override void Unload()
		{
			CalamityActionButtonElement.ResetSyncState();
			slots.Clear();
		}

		private static bool HasTeleportItem(Player p)
		{
			if (p == null)
				return false;
			if (CalamityBridge.NormalityRelocatorItemType > 0 && p.HasItem(CalamityBridge.NormalityRelocatorItemType))
				return true;
			return p.HasItem(ItemID.RodOfHarmony) || p.HasItem(ItemID.RodofDiscord);
		}

		private static bool CanDrawHudNow(Player p)
		{
			if (Main.gameMenu || p == null || !p.active)
				return false;
			if (CalamityBridge.IsDrawingEditorScene)
				return !Main.playerInventory && !Main.mapFullscreen;
			if (p.dead || p.ghost)
				return false;
			if (Main.playerInventory || Main.mapFullscreen || Main.ingameOptionsWindow || Main.drawingPlayerChat || Main.editSign || Main.editChest)
				return false;
			return true;
		}

		public override void UpdateUI(GameTime gameTime)
		{
			lastTime = gameTime;
			var cfg = CalamityQoLConfig.Instance;
			Player p = Main.LocalPlayer;
			if (cfg == null || !CanDrawHudNow(p))
				return;

			for (int i = 0; i < slots.Count; i++) {
				HudSlot slot = slots[i];
				if (slot.ShouldShow(cfg, p))
					slot.Ui.Update(gameTime);
			}
		}

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int idx = layers.FindIndex(l => l.Name == "Vanilla: Mouse Text");
			if (idx < 0)
				idx = layers.Count;

			for (int i = 0; i < slots.Count; i++) {
				HudSlot slot = slots[i];
				layers.Insert(idx++, new LegacyGameInterfaceLayer(slot.LayerName, () => {
					var cfg = CalamityQoLConfig.Instance;
					Player p = Main.LocalPlayer;
					if (cfg != null && CanDrawHudNow(p) && slot.ShouldShow(cfg, p))
						slot.Ui.Draw(Main.spriteBatch, lastTime ?? new GameTime());
					return true;
				}, InterfaceScaleType.UI));
			}
		}
	}
}
