using System;
using Microsoft.Xna.Framework;
using PocketQoLCalamity.Common.Configs;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace PocketQoLCalamity.Common.Players
{
	/// <summary>
	/// Abyss low-breath warning (pulsing cyan vignette + alert sound) and No-Wait Post-Boss Respawn.
	/// Also prints a one-time notice if CalamityMod is not enabled.
	/// </summary>
	public class AbyssSurvivalPlayer : ModPlayer
	{
		public bool IsLowBreath { get; private set; }

		private int breathSoundTimer;
		private static readonly SoundStyle BreathAlertSound = SoundID.Item35 with { Volume = 0.55f, Pitch = -0.25f };

		public override void OnEnterWorld()
		{
			IsLowBreath = false;
			breathSoundTimer = 0;

			if (Player.whoAmI == Main.myPlayer && !Main.dedServ && !CalamityBridge.IsCalamityLoaded) {
				Main.NewText("[Pocket Calamity QoL] Calamity Mod is not active. Enable CalamityMod to unlock Calamity features.", new Color(255, 190, 95));
			}
		}

		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer || Main.dedServ || !CalamityBridge.IsCalamityLoaded) {
				IsLowBreath = false;
				return;
			}

			var cfg = CalamityQoLConfig.Instance;
			if (cfg == null || !cfg.AbyssBreathWarning || Player.dead || Player.ghost) {
				IsLowBreath = false;
				return;
			}

			bool inAbyss = CalamityBridge.IsInAbyss(Player);
			bool low = inAbyss && Player.breathMax > 0
				&& Player.breath <= Player.breathMax * cfg.AbyssBreathPercent / 100f;

			if (low && cfg.AbyssBreathSound) {
				if (!IsLowBreath || --breathSoundTimer <= 0) {
					SoundEngine.PlaySound(BreathAlertSound);
					breathSoundTimer = 180;
				}
			}

			IsLowBreath = low;
		}

		public override void UpdateDead()
		{
			IsLowBreath = false;
			if (Player.whoAmI != Main.myPlayer || Main.dedServ)
				return;

			var cfg = CalamityQoLConfig.Instance;
			if (cfg == null || !cfg.FastPostBossRespawn)
				return;

			// Only shorten respawn once no boss is active (fair in multiplayer and great for solo retries).
			if (!Main.CurrentFrameFlags.AnyActiveBossNPC) {
				int maxTicks = Math.Max(15, cfg.PostBossRespawnSeconds * 60);
				if (Player.respawnTimer > maxTicks)
					Player.respawnTimer = maxTicks;
			}
		}
	}
}
