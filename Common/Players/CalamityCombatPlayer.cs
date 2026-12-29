using PocketQoLCalamity.Common.Configs;
using PocketQoLCalamity.Common.Systems;
using Terraria;
using Terraria.ModLoader;

namespace PocketQoLCalamity.Common.Players
{
	/// <summary>
	/// Calamity combat QoL:
	/// 1) Auto-Activate Rage and/or Adrenaline at 100% during active boss fights.
	/// 2) Optional Auto-Trigger Armor Set Bonus during active boss fights.
	/// 3) Rogue Stealth Strike Helper: holds Rogue weapon fire until stealth meter reaches 100%.
	/// </summary>
	public class CalamityCombatPlayer : ModPlayer
	{
		private int rageAutoCooldown;
		private int adrenAutoCooldown;
		private int setBonusAutoCooldown;

		public override void OnEnterWorld()
		{
			rageAutoCooldown = 0;
			adrenAutoCooldown = 0;
			setBonusAutoCooldown = 0;
		}

		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer || Main.dedServ || !CalamityBridge.IsCalamityLoaded)
				return;

			if (rageAutoCooldown > 0)
				rageAutoCooldown--;
			if (adrenAutoCooldown > 0)
				adrenAutoCooldown--;
			if (setBonusAutoCooldown > 0)
				setBonusAutoCooldown--;

			var cfg = CalamityQoLConfig.Instance;
			if (cfg == null || Player.dead || Player.ghost || Player.CCed || Main.gameMenu)
				return;

			bool bossActive = Main.CurrentFrameFlags.AnyActiveBossNPC;
			if (!bossActive)
				return;

			if (cfg.AutoActivateRage && rageAutoCooldown <= 0
				&& CalamityBridge.TryGetRage(Player, out float rage, out float rageMax, out bool rageActive)
				&& !rageActive && rage >= rageMax - 0.01f) {
				CalamityInputBridge.TriggerRage();
				rageAutoCooldown = 120;
			}

			if (cfg.AutoActivateAdrenaline && adrenAutoCooldown <= 0
				&& CalamityBridge.TryGetAdrenaline(Player, out float adren, out float adrenMax, out bool adrenActive)
				&& !adrenActive && adren >= adrenMax - 0.01f) {
				CalamityInputBridge.TriggerAdrenaline();
				adrenAutoCooldown = 120;
			}

			if (cfg.AutoArmorSetBonus && setBonusAutoCooldown <= 0) {
				CalamityInputBridge.TriggerArmorSetBonus();
				setBonusAutoCooldown = 180;
			}
		}

		public override bool CanUseItem(Item item)
		{
			if (Player.whoAmI == Main.myPlayer && !Main.dedServ && CalamityBridge.IsCalamityLoaded) {
				var cfg = CalamityQoLConfig.Instance;
				if (cfg != null && cfg.RogueStealthStrikeHelper
					&& CalamityBridge.IsRogueWeapon(item)
					&& CalamityBridge.TryGetRogueStealth(Player, out float stealth, out float stealthMax)
					&& stealth < stealthMax - 0.005f) {
					return false;
				}
			}

			return base.CanUseItem(item);
		}
	}
}
