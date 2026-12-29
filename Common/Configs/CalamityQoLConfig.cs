using System.ComponentModel;
using PocketQoLCalamity.Common.UI;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace PocketQoLCalamity.Common.Configs
{
	/// <summary>
	/// Client-side configuration for all Pocket Calamity QoL features.
	/// Labels and tooltips live in Localization/en-US_Mods.PocketQoLCalamity.hjson.
	/// </summary>
	public class CalamityQoLConfig : ModConfig
	{
		public override ConfigScope Mode => ConfigScope.ClientSide;

		public static CalamityQoLConfig Instance => ModContent.GetInstance<CalamityQoLConfig>();

		public override void OnChanged()
		{
			CalamityActionButtonElement.NotifyConfigChanged(this);
		}

		// ---------------- Structure Detector ----------------
		[Header("Structures")]
		[DefaultValue(false)]
		public bool StructureDetectorEnabled;

		[DefaultValue(true)]
		public bool DetectArsenalLabs;

		[DefaultValue(true)]
		public bool DetectPlanetoids;

		[DefaultValue(true)]
		public bool DetectCalamityShrines;

		[DefaultValue(true)]
		public bool DetectAbyssChests;

		// ---------------- Ores & Crystals ----------------
		[Header("Ores")]
		[DefaultValue(false)]
		public bool CalamityOreDetector;

		[Range(30, 300)]
		[Increment(10)]
		[DefaultValue(150)]
		public int OreScanRangeTiles;

		[DefaultValue(true)]
		public bool SpecialCrystalVeinMiner;

		// ---------------- Rare Creatures & Mini-Bosses ----------------
		[Header("RareCreatures")]
		[DefaultValue(true)]
		public bool CalamityRareDetector;

		[DefaultValue(true)]
		public bool CalamityRareChatAlert;

		[DefaultValue(true)]
		public bool PreventCalamityRareDespawn;

		// ---------------- Mobile HUD Buttons ----------------
		[Header("HudButtons")]
		[DefaultValue(true)]
		public bool ShowRageButton;

		[DefaultValue(true)]
		public bool ShowAdrenalineButton;

		[DefaultValue(true)]
		public bool ShowDashButton;

		[DefaultValue(true)]
		public bool ShowRelocatorButton;

		[DefaultValue(true)]
		public bool ShowSetBonusButton;

		[DefaultValue(true)]
		public bool ShowAccessoryAbilityButton;

		[DefaultValue(true)]
		public bool ShowWeaponAbilityButton;

		[Range(0.5f, 2f)]
		[Increment(0.1f)]
		[DefaultValue(1.05f)]
		public float HudButtonScale;

		// ---------------- Combat & Rogue QoL ----------------
		[Header("Combat")]
		[DefaultValue(false)]
		public bool AutoActivateRage;

		[DefaultValue(false)]
		public bool AutoActivateAdrenaline;

		[DefaultValue(false)]
		public bool AutoArmorSetBonus;

		[DefaultValue(false)]
		public bool RogueStealthStrikeHelper;

		// ---------------- Reforge Extension ----------------
		[Header("Reforge")]
		[DefaultValue(true)]
		public bool CalamityReforgePrefixes;

		// ---------------- Abyss & Respawn Survival ----------------
		[Header("Survival")]
		[DefaultValue(true)]
		public bool AbyssBreathWarning;

		[Range(10, 75)]
		[DefaultValue(35)]
		public int AbyssBreathPercent;

		[DefaultValue(true)]
		public bool AbyssBreathSound;

		[DefaultValue(true)]
		public bool FastPostBossRespawn;

		[Range(0, 10)]
		[DefaultValue(2)]
		public int PostBossRespawnSeconds;
	}
}
