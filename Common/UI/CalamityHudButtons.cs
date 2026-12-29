using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PocketQoLCalamity.Common.Configs;
using PocketQoLCalamity.Common.Systems;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI;

namespace PocketQoLCalamity.Common.UI
{
	/// <summary>
	/// Base movable/resizable HUD button for Pocket Calamity QoL.
	/// Anchors via HAlign/VAlign with pure 0px Left/Top and never overwrites layout in Update()
	/// unless the user explicitly changes the scale slider in Mod Config, keeping Edit UI -> Mod UI
	/// positions locked permanently.
	/// </summary>
	public class CalamityActionButtonElement : UIElement
	{
		private const int BaseSize = 44;

		private readonly Asset<Texture2D> texture;
		private readonly float defaultHAlign;
		private readonly float defaultVAlign;
		private readonly string tooltipText;
		private readonly Action onClick;
		private readonly Func<(bool Ready, bool Active, string Badge, Color GlowColor)> statusProvider;

		private static float syncedScale = float.NaN;
		private float appliedScale = float.NaN;

		public CalamityActionButtonElement(
			Asset<Texture2D> texture,
			float defaultHAlign,
			float defaultVAlign,
			string tooltipText,
			Action onClick,
			Func<(bool Ready, bool Active, string Badge, Color GlowColor)> statusProvider = null)
		{
			this.texture = texture;
			this.defaultHAlign = defaultHAlign;
			this.defaultVAlign = defaultVAlign;
			this.tooltipText = tooltipText;
			this.onClick = onClick;
			this.statusProvider = statusProvider;
		}

		public static void NotifyConfigChanged(CalamityQoLConfig cfg)
		{
			if (cfg != null)
				syncedScale = MathHelper.Clamp(cfg.HudButtonScale, 0.5f, 2f);
		}

		public static void ResetSyncState()
		{
			syncedScale = float.NaN;
		}

		public override void OnInitialize()
		{
			var cfg = CalamityQoLConfig.Instance;
			float scale = (cfg != null && cfg.HudButtonScale > 0.01f) ? MathHelper.Clamp(cfg.HudButtonScale, 0.5f, 2f) : 1.05f;
			appliedScale = scale;
			ApplyLayout(scale, setAnchors: true, recalculate: false);
		}

		public void ApplyInitialConfig()
		{
			var cfg = CalamityQoLConfig.Instance;
			float scale = (cfg != null && cfg.HudButtonScale > 0.01f) ? MathHelper.Clamp(cfg.HudButtonScale, 0.5f, 2f) : 1.05f;
			syncedScale = scale;
			appliedScale = scale;
			ApplyLayout(scale, setAnchors: true, recalculate: true);
		}

		private void ApplyLayout(float scale, bool setAnchors, bool recalculate)
		{
			float size = BaseSize * MathHelper.Clamp(scale, 0.5f, 2f);
			Width.Set(size, 0f);
			Height.Set(size, 0f);
			if (setAnchors) {
				HAlign = defaultHAlign;
				VAlign = defaultVAlign;
				Left.Set(0f, 0f);
				Top.Set(0f, 0f);
			}
			if (recalculate)
				Recalculate();
		}

		public override void Update(GameTime gameTime)
		{
			if (!float.IsNaN(syncedScale) && Math.Abs(syncedScale - appliedScale) > 0.001f && !CalamityBridge.IsDrawingEditorScene) {
				appliedScale = syncedScale;
				// Resize only — never reset HAlign/VAlign/Left/Top so Mod UI position stays intact.
				ApplyLayout(appliedScale, setAnchors: false, recalculate: true);
			}

			base.Update(gameTime);

			if (!CalamityBridge.IsDrawingEditorScene && IsMouseHovering)
				Main.LocalPlayer.mouseInterface = true;
		}

		public override void LeftClick(UIMouseEvent evt)
		{
			if (CalamityBridge.IsDrawingEditorScene)
				return;

			base.LeftClick(evt);
			onClick?.Invoke();
		}

		protected override void DrawSelf(SpriteBatch spriteBatch)
		{
			bool editing = CalamityBridge.IsDrawingEditorScene;
			CalculatedStyle d = GetDimensions();
			Rectangle rect = d.ToRectangle();

			bool ready = true;
			bool active = false;
			string badge = null;
			Color glowColor = Color.White;

			if (!editing && statusProvider != null) {
				var st = statusProvider();
				ready = st.Ready;
				active = st.Active;
				badge = st.Badge;
				glowColor = st.GlowColor;
			}

			// Pulsing glow border when meter is 100% charged or ability is active.
			if (!editing && (ready || active) && statusProvider != null) {
				float pulse = 0.55f + 0.45f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 7f);
				Rectangle glowRect = rect;
				glowRect.Inflate(3, 3);
				spriteBatch.Draw(TextureAssets.MagicPixel.Value, glowRect, glowColor * (active ? 0.55f : 0.4f * pulse));
			}

			float alpha = editing ? 1f : (active ? 1f : (ready ? (IsMouseHovering ? 1f : 0.9f) : 0.48f));
			spriteBatch.Draw(texture.Value, rect, Color.White * alpha);

			if (!editing && !string.IsNullOrEmpty(badge)) {
				Vector2 textPos = new Vector2(rect.Center.X, rect.Bottom - 6f);
				Utils.DrawBorderString(spriteBatch, badge, textPos, ready || active ? Color.White : new Color(210, 210, 220), 0.58f, 0.5f, 0.5f);
			}

			if (!editing && IsMouseHovering && !string.IsNullOrEmpty(tooltipText))
				Main.instance.MouseText(tooltipText);
		}
	}

	// Individual named UIState classes so Pocket Launcher's Edit UI -> Mod UI exposes
	// each button with its own stable, readable element ID and independent drag/resize box.

	public class RageButtonState : UIState
	{
		public CalamityActionButtonElement RageButton;

		public override void OnInitialize()
		{
			RageButton = new CalamityActionButtonElement(
				ModContent.Request<Texture2D>("PocketQoLCalamity/Assets/RageButton"),
				0.80f, 0.34f,
				"Activate Rage",
				CalamityInputBridge.TriggerRage,
				() => {
					if (CalamityBridge.TryGetRage(Main.LocalPlayer, out float val, out float max, out bool active)) {
						int pct = (int)Math.Clamp(val / max * 100f, 0f, 100f);
						bool full = val >= max - 0.01f;
						return (full, active, active ? "ON" : $"{pct}%", new Color(255, 65, 65));
					}
					return (false, false, null, new Color(255, 65, 65));
				});
			Append(RageButton);
		}
	}

	public class AdrenalineButtonState : UIState
	{
		public CalamityActionButtonElement AdrenalineButton;

		public override void OnInitialize()
		{
			AdrenalineButton = new CalamityActionButtonElement(
				ModContent.Request<Texture2D>("PocketQoLCalamity/Assets/AdrenalineButton"),
				0.80f, 0.45f,
				"Activate Adrenaline",
				CalamityInputBridge.TriggerAdrenaline,
				() => {
					if (CalamityBridge.TryGetAdrenaline(Main.LocalPlayer, out float val, out float max, out bool active)) {
						int pct = (int)Math.Clamp(val / max * 100f, 0f, 100f);
						bool full = val >= max - 0.01f;
						return (full, active, active ? "ON" : $"{pct}%", new Color(80, 230, 255));
					}
					return (false, false, null, new Color(80, 230, 255));
				});
			Append(AdrenalineButton);
		}
	}

	public class DashButtonState : UIState
	{
		public CalamityActionButtonElement DashButton;

		public override void OnInitialize()
		{
			DashButton = new CalamityActionButtonElement(
				ModContent.Request<Texture2D>("PocketQoLCalamity/Assets/DashButton"),
				0.80f, 0.56f,
				"Dash",
				CalamityInputBridge.TriggerDash);
			Append(DashButton);
		}
	}

	public class RelocatorButtonState : UIState
	{
		public CalamityActionButtonElement RelocatorButton;

		public override void OnInitialize()
		{
			RelocatorButton = new CalamityActionButtonElement(
				ModContent.Request<Texture2D>("PocketQoLCalamity/Assets/RelocatorButton"),
				0.80f, 0.67f,
				"Normality Relocator / Rod Teleport",
				CalamityInputBridge.TriggerRelocator);
			Append(RelocatorButton);
		}
	}

	public class SetBonusButtonState : UIState
	{
		public CalamityActionButtonElement SetBonusButton;

		public override void OnInitialize()
		{
			SetBonusButton = new CalamityActionButtonElement(
				ModContent.Request<Texture2D>("PocketQoLCalamity/Assets/SetBonusButton"),
				0.92f, 0.34f,
				"Armor Set Bonus Ability",
				CalamityInputBridge.TriggerArmorSetBonus);
			Append(SetBonusButton);
		}
	}

	public class AccessoryAbilityButtonState : UIState
	{
		public CalamityActionButtonElement AccessoryAbilityButton;

		public override void OnInitialize()
		{
			AccessoryAbilityButton = new CalamityActionButtonElement(
				ModContent.Request<Texture2D>("PocketQoLCalamity/Assets/AccessoryAbilityButton"),
				0.92f, 0.67f,
				"Calamity Accessory Ability",
				CalamityInputBridge.TriggerAccessoryAbilities,
				() => {
					var rented = CalamityBridge.GetRentedAccessoryItemTypes();
					int count = rented?.Count ?? 0;
					return (count > 0, false, count > 0 ? $"x{count}" : null, new Color(255, 210, 85));
				});
			Append(AccessoryAbilityButton);
		}
	}

	public class WeaponAbilityButtonState : UIState
	{
		public CalamityActionButtonElement WeaponAbilityButton;

		public override void OnInitialize()
		{
			WeaponAbilityButton = new CalamityActionButtonElement(
				ModContent.Request<Texture2D>("PocketQoLCalamity/Assets/WeaponAbilityButton"),
				0.86f, 0.77f,
				"Weapon / Held Item Ability (Right-Click / Held Keybind)",
				CalamityInputBridge.TriggerHeldItemAbility);
			Append(WeaponAbilityButton);
		}
	}
}
