using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PocketQoL.Common.UI;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader;
using Terraria.UI;

namespace PocketQoLCalamity.Common.UI
{
	public class CalamityPrefixButton : UIPanel
	{
		public int PrefixId { get; }

		public CalamityPrefixButton(int prefixId, string displayText)
		{
			PrefixId = prefixId;
			Width.Set(118f, 0f);
			Height.Set(28f, 0f);
			SetPadding(4f);

			var label = new UIText(displayText, 0.74f) {
				HAlign = 0.5f,
				VAlign = 0.5f
			};
			Append(label);
		}

		public override void Update(GameTime gameTime)
		{
			base.Update(gameTime);
			if (!CalamityBridge.IsDrawingEditorScene && IsMouseHovering)
				Main.LocalPlayer.mouseInterface = true;
		}

		public override void LeftClick(UIMouseEvent evt)
		{
			if (CalamityBridge.IsDrawingEditorScene)
				return;
			base.LeftClick(evt);
			ReforgePickerPanel.TryApplyPrefix(PrefixId);
		}

		protected override void DrawSelf(SpriteBatch spriteBatch)
		{
			bool active = !Main.reforgeItem.IsAir && Main.reforgeItem.prefix == PrefixId;
			if (active) {
				BackgroundColor = new Color(55, 130, 80, 230);
				BorderColor = new Color(155, 255, 175);
			}
			else if (IsMouseHovering && !CalamityBridge.IsDrawingEditorScene) {
				BackgroundColor = new Color(135, 50, 72, 235);
				BorderColor = new Color(255, 210, 120);
			}
			else {
				BackgroundColor = new Color(78, 28, 45, 220);
				BorderColor = new Color(220, 115, 140);
			}

			base.DrawSelf(spriteBatch);
		}
	}

	/// <summary>
	/// Companion panel to Pocket QoL's Choose Reforge that adds Calamity's best Rogue Weapon
	/// (Flawless, Hefty, Mighty, Lethal, Serrated, etc.) and Calamity Accessory prefixes
	/// (Silent, Dauntless, Invigorating, Friendly). Movable &amp; resizable in Edit UI -> Mod UI.
	/// </summary>
	public class CalamityReforgePanel : UIPanel
	{
		private const float ButtonWidth = 118f;
		private const float ButtonHeight = 28f;
		private const float Gap = 6f;

		private readonly List<CalamityPrefixButton> buttons = new();
		private UIText titleText;
		private int builtItemType = -1;
		private bool builtPreview;

		public bool HasOptions => buttons.Count > 0;

		public override void OnInitialize()
		{
			BackgroundColor = new Color(46, 18, 30, 230);
			BorderColor = new Color(235, 110, 135);
			SetPadding(10f);

			float panelWidth = ButtonWidth * 2f + Gap + 20f;
			Width.Set(panelWidth, 0f);
			Height.Set(118f, 0f);
			HAlign = 0.56f;
			VAlign = 0.60f;
			Left.Set(0f, 0f);
			Top.Set(0f, 0f);

			titleText = new UIText("Calamity Prefixes", 0.80f) {
				HAlign = 0.5f,
				Top = { Pixels = 0f },
				TextColor = new Color(255, 175, 185)
			};
			Append(titleText);
		}

		public override void Update(GameTime gameTime)
		{
			bool preview = CalamityBridge.IsDrawingEditorScene && Main.reforgeItem.IsAir;
			int itemType = preview ? -2 : (Main.reforgeItem.IsAir ? -1 : Main.reforgeItem.type);

			if (itemType != builtItemType || preview != builtPreview)
				RebuildButtons(preview);

			base.Update(gameTime);

			if (!CalamityBridge.IsDrawingEditorScene && IsMouseHovering)
				Main.LocalPlayer.mouseInterface = true;
		}

		public static bool ItemHasCalamityPrefixes(Item item)
		{
			if (!CalamityBridge.IsCalamityLoaded || item == null || item.IsAir || !ItemLoader.CanReforge(item))
				return false;

			List<int> list = item.accessory ? CalamityBridge.CalamityAccessoryPrefixIds : CalamityBridge.RogueWeaponPrefixIds;
			for (int i = 0; i < list.Count; i++) {
				if (item.CanApplyPrefix(list[i]))
					return true;
			}
			return false;
		}

		private void RebuildButtons(bool preview)
		{
			foreach (var b in buttons)
				b.Remove();
			buttons.Clear();

			builtPreview = preview;
			builtItemType = preview ? -2 : (Main.reforgeItem.IsAir ? -1 : Main.reforgeItem.type);

			List<int> valid = new(8);
			if (preview) {
				foreach (int id in CalamityBridge.RogueWeaponPrefixIds) {
					if (valid.Count >= 4) break;
					valid.Add(id);
				}
				foreach (int id in CalamityBridge.CalamityAccessoryPrefixIds) {
					if (valid.Count >= 6) break;
					valid.Add(id);
				}
			}
			else if (!Main.reforgeItem.IsAir && ItemLoader.CanReforge(Main.reforgeItem)) {
				Item item = Main.reforgeItem;
				List<int> candidates = item.accessory
					? CalamityBridge.CalamityAccessoryPrefixIds
					: CalamityBridge.RogueWeaponPrefixIds;

				foreach (int id in candidates) {
					if (valid.Count >= 8)
						break;
					if (!valid.Contains(id) && item.CanApplyPrefix(id))
						valid.Add(id);
				}
			}

			int rows = Math.Max(1, (valid.Count + 1) / 2);
			for (int i = 0; i < valid.Count; i++) {
				int id = valid[i];
				int col = i % 2;
				int row = i / 2;

				var btn = new CalamityPrefixButton(id, FormatCalamityPrefixLabel(id));
				btn.Left.Set(col * (ButtonWidth + Gap), 0f);
				btn.Top.Set(26f + row * (ButtonHeight + Gap), 0f);
				Append(btn);
				buttons.Add(btn);
			}

			float newHeight = 36f + rows * (ButtonHeight + Gap) + 6f;
			Height.Set(newHeight, 0f);
			Recalculate();
		}

		private static string FormatCalamityPrefixLabel(int prefixId)
		{
			ModPrefix mp = PrefixLoader.GetPrefix(prefixId);
			string name = mp != null ? mp.DisplayName.Value : (prefixId > 0 && prefixId < Lang.prefix.Length ? Lang.prefix[prefixId].Value : $"#{prefixId}");
			string internalName = mp?.Name ?? string.Empty;
			return internalName switch {
				"Flawless" => name + " *",
				"Silent" => name + " (+Stl)",
				"Dauntless" => name + " (+HP)",
				"Invigorating" => "Invig. (+Reg)",
				"Friendly" => name + " (+Sum)",
				_ => name
			};
		}
	}

	public class CalamityReforgeState : UIState
	{
		public CalamityReforgePanel CalamityReforgePanel;

		public override void OnInitialize()
		{
			CalamityReforgePanel = new CalamityReforgePanel();
			Append(CalamityReforgePanel);
		}
	}
}
