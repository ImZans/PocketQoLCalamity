using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;

namespace PocketQoLCalamity.Common.Systems
{
	/// <summary>
	/// Virtual input injector that lets on-screen HUD buttons and auto-triggers fire native CalamityMod
	/// keybinds (Rage, Adrenaline, Armor Set Bonus, Accessory1..7, HeldItem, Dash, Normality Relocator)
	/// as well as weapon Right-Click Alt-Function abilities and vanilla Rod/Dash fallbacks.
	/// </summary>
	public class CalamityInputBridge : ModSystem
	{
		private static readonly HashSet<string> pendingKeybinds = new(StringComparer.Ordinal);
		private static bool pendingDash;
		private static bool pendingWeaponAltUse;
		private static bool pendingRelocatorFallback;

		public override void Load()
		{
			if (!Main.dedServ)
				On_PlayerInput.UpdateInput += HookUpdateInput;
		}

		public override void Unload()
		{
			if (!Main.dedServ)
				On_PlayerInput.UpdateInput -= HookUpdateInput;
			ClearPending();
		}

		public override void OnWorldUnload() => ClearPending();

		private static void ClearPending()
		{
			pendingKeybinds.Clear();
			pendingDash = false;
			pendingWeaponAltUse = false;
			pendingRelocatorFallback = false;
		}

		public static void TriggerKeybind(string fullName)
		{
			if (!string.IsNullOrEmpty(fullName))
				pendingKeybinds.Add(fullName);
		}

		public static void TriggerRage()
		{
			TriggerKeybind(CalamityBridge.RageKeyName);
		}

		public static void TriggerAdrenaline()
		{
			TriggerKeybind(CalamityBridge.AdrenalineKeyName);
		}

		public static void TriggerArmorSetBonus()
		{
			TriggerKeybind(CalamityBridge.ArmorSetBonusKeyName);
		}

		public static void TriggerAccessoryAbilities()
		{
			List<int> rented = CalamityBridge.GetRentedAccessoryItemTypes();
			if (rented != null && rented.Count > 0) {
				int count = Math.Min(rented.Count, CalamityBridge.AccessoryKeyNames.Length);
				for (int i = 0; i < count; i++)
					TriggerKeybind(CalamityBridge.AccessoryKeyNames[i]);
			}
			else {
				// Fallback if Calamity version doesn't populate RentedKeybinds.
				for (int i = 0; i < CalamityBridge.AccessoryKeyNames.Length; i++)
					TriggerKeybind(CalamityBridge.AccessoryKeyNames[i]);
			}
		}

		public static void TriggerHeldItemAbility()
		{
			TriggerKeybind(CalamityBridge.HeldItemKeyName);
			pendingWeaponAltUse = true;
		}

		public static void TriggerDash()
		{
			TriggerKeybind(CalamityBridge.DashKeyName);
			TriggerKeybind(CalamityBridge.GodSlayerDashKeyName);
			pendingDash = true;
		}

		public static void TriggerRelocator()
		{
			Player p = Main.LocalPlayer;
			if (p == null || !p.active || p.dead || p.ghost)
				return;

			// If player has Normality Relocator in inventory, let Calamity's native keybind handle it.
			if (CalamityBridge.NormalityRelocatorItemType > 0 && p.HasItem(CalamityBridge.NormalityRelocatorItemType)) {
				TriggerKeybind(CalamityBridge.NormalityRelocatorKeyName);
				return;
			}

			// Otherwise fall back to Rod of Harmony or Rod of Discord from inventory.
			pendingRelocatorFallback = true;
		}

		private static void HookUpdateInput(On_PlayerInput.orig_UpdateInput orig)
		{
			orig();

			if (Main.dedServ || Main.gameMenu) {
				ClearPending();
				return;
			}

			if (pendingKeybinds.Count > 0) {
				foreach (string key in pendingKeybinds) {
					InjectKeybind(key);
				}
				pendingKeybinds.Clear();
			}

			if (pendingWeaponAltUse) {
				pendingWeaponAltUse = false;
				Player p = Main.LocalPlayer;
				if (p != null && p.active && !p.dead && !p.ghost && !Main.playerInventory) {
					Item held = p.HeldItem;
					if (held != null && !held.IsAir && HasAltFunction(held, p)) {
						PlayerInput.Triggers.Current.MouseRight = true;
						PlayerInput.Triggers.JustPressed.MouseRight = true;
						Main.mouseRight = true;
						Main.mouseRightRelease = true;
					}
				}
			}
		}

		private static void InjectKeybind(string fullName)
		{
			var current = PlayerInput.Triggers.Current.KeyStatus;
			var justPressed = PlayerInput.Triggers.JustPressed.KeyStatus;
			var old = PlayerInput.Triggers.Old.KeyStatus;

			if (!current.ContainsKey(fullName))
				return;

			current[fullName] = true;
			justPressed[fullName] = true;
			if (old.ContainsKey(fullName))
				old[fullName] = false;
		}

		internal static bool HasAltFunction(Item item, Player player)
		{
			if (item == null || item.IsAir)
				return false;
			if (ItemID.Sets.ItemsThatAllowRepeatedRightClick[item.type])
				return true;
			// Common vanilla weapons with right-click alt-use
			if (item.type == ItemID.BookStaff || item.type == ItemID.MonkStaffT3 || item.type == ItemID.DD2SquireBetsySword
				|| item.type == ItemID.DD2SquireDemonSword || item.type == ItemID.BouncingShield || item.type == ItemID.PortalGun)
				return true;
			// Side-effect-free check: did this ModItem override AltFunctionUse?
			if (item.ModItem != null) {
				var m = item.ModItem.GetType().GetMethod("AltFunctionUse", new[] { typeof(Player) });
				if (m != null && m.DeclaringType != typeof(ModItem))
					return true;
			}
			return false;
		}

		internal static bool ConsumePendingDash()
		{
			if (!pendingDash)
				return false;
			pendingDash = false;
			return true;
		}

		internal static bool ConsumePendingRelocatorFallback()
		{
			if (!pendingRelocatorFallback)
				return false;
			pendingRelocatorFallback = false;
			return true;
		}
	}

	/// <summary>
	/// Executes fallback directional dash (for vanilla shields/ninja gear when Calamity dash didn't fire)
	/// and Rod of Harmony / Rod of Discord teleport when triggered from the Relocator button.
	/// </summary>
	public class CalamityInputFallbackPlayer : ModPlayer
	{
		public override void PreUpdateMovement()
		{
			if (Player.whoAmI != Main.myPlayer || Main.dedServ || Player.dead || Player.ghost || Player.CCed)
				return;

			if (CalamityInputBridge.ConsumePendingDash()) {
				int dir = Player.controlRight ? 1 : (Player.controlLeft ? -1 : Player.direction);
				if (dir == 0)
					dir = 1;

				// Ensure directional input matches facing direction for Calamity's DashDoubleTapOverride.
				if (!Player.controlLeft && !Player.controlRight) {
					if (dir > 0) Player.controlRight = true;
					else Player.controlLeft = true;
				}

				// Vanilla dash fallback (Shield of Cthulhu, Tabi, Master Ninja Gear, Solar Armor).
				if (Player.dashType > 0 && Player.dashDelay == 0) {
					Player.dashTime = dir > 0 ? 15 : -15;
					if (dir > 0) {
						Player.releaseRight = true;
						Player.controlRight = true;
					}
					else {
						Player.releaseLeft = true;
						Player.controlLeft = true;
					}
				}
			}

			if (CalamityInputBridge.ConsumePendingRelocatorFallback()) {
				TryRodTeleport();
			}
		}

		private void TryRodTeleport()
		{
			bool hasHarmony = Player.HasItem(ItemID.RodOfHarmony);
			bool hasDiscord = !hasHarmony && Player.HasItem(ItemID.RodofDiscord);
			if (!hasHarmony && !hasDiscord)
				return;

			// Teleport toward cursor (or forward along aim/facing direction if cursor is on the player).
			Vector2 target = Main.MouseWorld;
			if (Vector2.DistanceSquared(target, Player.Center) < 48f * 48f) {
				target = Player.Center + new Vector2(Player.direction * 320f, -32f);
			}

			Vector2 dest = new Vector2(target.X - Player.width * 0.5f, target.Y - Player.height);
			dest.X = Math.Clamp(dest.X, 40f * 16f, (Main.maxTilesX - 40f) * 16f);
			dest.Y = Math.Clamp(dest.Y, 40f * 16f, (Main.maxTilesY - 40f) * 16f);

			if (Collision.SolidCollision(dest, Player.width, Player.height))
				return;

			Player.Teleport(dest, TeleportationStyleID.RodOfDiscord);
			if (Main.netMode == NetmodeID.MultiplayerClient)
				NetMessage.SendData(MessageID.TeleportEntity, -1, -1, null, 0, Player.whoAmI, dest.X, dest.Y, TeleportationStyleID.RodOfDiscord);

			if (hasDiscord) {
				if (Player.chaosState) {
					int dmg = Player.statLifeMax2 / 7;
					Player.Hurt(Terraria.DataStructures.PlayerDeathReason.ByOther(13), dmg, 0);
				}
				Player.AddBuff(BuffID.ChaosState, 360);
			}

			SoundEngine.PlaySound(SoundID.Item6, Player.Center);
		}
	}
}
