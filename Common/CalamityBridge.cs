using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace PocketQoLCalamity.Common
{
	/// <summary>
	/// Safe runtime bridge to CalamityMod (loaded via weakReferences) and Pocket Launcher's
	/// MobileJoystick editor scene state. Never crashes if CalamityMod is not enabled.
	/// </summary>
	public class CalamityBridge : ModSystem
	{
		private const BindingFlags AnyStatic = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
		private const BindingFlags AnyInstance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

		public static bool IsCalamityLoaded { get; private set; }
		public static Mod CalamityMod { get; private set; }

		// CalamityPlayer reflection handles
		private static Type calPlayerType;
		private static FieldInfo rageField;
		private static FieldInfo rageMaxField;
		private static FieldInfo rageModeActiveField;
		private static FieldInfo adrenalineField;
		private static FieldInfo adrenalineMaxField;
		private static FieldInfo adrenalineModeActiveField;
		private static FieldInfo rogueStealthField;
		private static FieldInfo rogueStealthMaxField;
		private static PropertyInfo zoneAbyssProp;

		// CalamityKeybinds reflection handles
		private static FieldInfo rentedKeybindsField;
		private static PropertyInfo rentedKeybindsProp;

		// Pocket Launcher editor bridge
		private static bool launcherChecked;
		private static PropertyInfo drawingEditorSceneProp;

		// Resolved Calamity content IDs
		public static DamageClass RogueDamageClass { get; private set; }
		public static int NormalityRelocatorItemType { get; private set; } = -1;

		public static readonly HashSet<int> LabTileTypes = new();
		public static readonly HashSet<int> LabChestTileTypes = new();
		public static readonly HashSet<int> AbyssChestTileTypes = new();
		public static readonly HashSet<int> ShrineItemTypes = new();
		public static readonly HashSet<int> CalamityOreTileTypes = new();
		public static readonly HashSet<int> ExtraVeinMineTileTypes = new();
		public static readonly Dictionary<int, string> OreDisplayNames = new();
		public static readonly Dictionary<int, Color> OreColors = new();
		public static readonly HashSet<int> CalamityRareNpcTypes = new();
		public static readonly List<int> RogueWeaponPrefixIds = new();
		public static readonly List<int> CalamityAccessoryPrefixIds = new();

		// Resolved Calamity keybind FullNames (with official fallback defaults)
		public static string RageKeyName { get; private set; } = "CalamityMod/RageMode";
		public static string AdrenalineKeyName { get; private set; } = "CalamityMod/AdrenalineMode";
		public static string ArmorSetBonusKeyName { get; private set; } = "CalamityMod/ArmorSetBonus";
		public static string DashKeyName { get; private set; } = "CalamityMod/DashDoubleTapOverride";
		public static string GodSlayerDashKeyName { get; private set; } = "CalamityMod/GodSlayerDash";
		public static string NormalityRelocatorKeyName { get; private set; } = "CalamityMod/NormalityRelocator";
		public static string HeldItemKeyName { get; private set; } = "CalamityMod/HeldItem";
		public static readonly string[] AccessoryKeyNames = {
			"CalamityMod/Accessory1",
			"CalamityMod/Accessory2",
			"CalamityMod/Accessory3",
			"CalamityMod/Accessory4",
			"CalamityMod/Accessory5",
			"CalamityMod/Accessory6",
			"CalamityMod/Accessory7"
		};

		public override void PostSetupContent()
		{
			ClearCached();

			if (!ModLoader.TryGetMod("CalamityMod", out Mod cal))
				return;

			IsCalamityLoaded = true;
			CalamityMod = cal;

			ResolveReflection(cal);
			ResolveContentIds(cal);
		}

		public override void Unload()
		{
			ClearCached();
			launcherChecked = false;
			drawingEditorSceneProp = null;
		}

		private static void ClearCached()
		{
			IsCalamityLoaded = false;
			CalamityMod = null;
			calPlayerType = null;
			rageField = rageMaxField = rageModeActiveField = null;
			adrenalineField = adrenalineMaxField = adrenalineModeActiveField = null;
			rogueStealthField = rogueStealthMaxField = null;
			zoneAbyssProp = null;
			rentedKeybindsField = null;
			rentedKeybindsProp = null;
			RogueDamageClass = null;
			NormalityRelocatorItemType = -1;

			LabTileTypes.Clear();
			LabChestTileTypes.Clear();
			AbyssChestTileTypes.Clear();
			ShrineItemTypes.Clear();
			CalamityOreTileTypes.Clear();
			ExtraVeinMineTileTypes.Clear();
			OreDisplayNames.Clear();
			OreColors.Clear();
			CalamityRareNpcTypes.Clear();
			RogueWeaponPrefixIds.Clear();
			CalamityAccessoryPrefixIds.Clear();
		}

		private static void ResolveReflection(Mod cal)
		{
			try {
				Assembly asm = cal.Code;
				if (asm == null)
					return;

				calPlayerType = asm.GetType("CalamityMod.CalPlayer.CalamityPlayer", throwOnError: false);
				if (calPlayerType != null) {
					rageField = calPlayerType.GetField("rage", AnyInstance);
					rageMaxField = calPlayerType.GetField("rageMax", AnyInstance);
					rageModeActiveField = calPlayerType.GetField("rageModeActive", AnyInstance);
					adrenalineField = calPlayerType.GetField("adrenaline", AnyInstance);
					adrenalineMaxField = calPlayerType.GetField("adrenalineMax", AnyInstance);
					adrenalineModeActiveField = calPlayerType.GetField("adrenalineModeActive", AnyInstance);
					rogueStealthField = calPlayerType.GetField("rogueStealth", AnyInstance);
					rogueStealthMaxField = calPlayerType.GetField("rogueStealthMax", AnyInstance);
					zoneAbyssProp = calPlayerType.GetProperty("ZoneAbyss", AnyInstance);
				}

				Type keybindsType = asm.GetType("CalamityMod.CalamityKeybinds", throwOnError: false);
				if (keybindsType != null) {
					RageKeyName = ReadKeybindName(keybindsType, "RageHotKey", RageKeyName);
					AdrenalineKeyName = ReadKeybindName(keybindsType, "AdrenalineHotKey", AdrenalineKeyName);
					ArmorSetBonusKeyName = ReadKeybindName(keybindsType, "ArmorSetBonusHotKey", ArmorSetBonusKeyName);
					DashKeyName = ReadKeybindName(keybindsType, "DashHotkey", DashKeyName);
					GodSlayerDashKeyName = ReadKeybindName(keybindsType, "GodSlayerDashHotKey", GodSlayerDashKeyName);
					NormalityRelocatorKeyName = ReadKeybindName(keybindsType, "NormalityRelocatorHotKey", NormalityRelocatorKeyName);
					HeldItemKeyName = ReadKeybindName(keybindsType, "HeldItem", HeldItemKeyName);

					for (int i = 0; i < AccessoryKeyNames.Length; i++)
						AccessoryKeyNames[i] = ReadKeybindName(keybindsType, $"Accessory{i + 1}", AccessoryKeyNames[i]);

					rentedKeybindsField = keybindsType.GetField("RentedKeybinds", AnyStatic);
					rentedKeybindsProp = keybindsType.GetProperty("RentedKeybinds", AnyStatic);
				}
			}
			catch {
			}
		}

		private static string ReadKeybindName(Type type, string memberName, string fallback)
		{
			try {
				object val = type.GetProperty(memberName, AnyStatic)?.GetValue(null)
					?? type.GetField(memberName, AnyStatic)?.GetValue(null);
				if (val is ModKeybind mk) {
					string full = typeof(ModKeybind).GetProperty("FullName", AnyInstance)?.GetValue(mk) as string;
					if (!string.IsNullOrEmpty(full))
						return full;
				}
			}
			catch {
			}
			return fallback;
		}

		private static void ResolveContentIds(Mod cal)
		{
			if (cal.TryFind<DamageClass>("RogueDamageClass", out var rogueClass))
				RogueDamageClass = rogueClass;

			if (cal.TryFind<ModItem>("NormalityRelocator", out var relocator))
				NormalityRelocatorItemType = relocator.Type;

			// Draedon's Arsenal Labs
			AddTile(cal, LabChestTileTypes, "SecurityChestTile");
			AddTile(cal, LabChestTileTypes, "AgedSecurityChestTile");
			AddTile(cal, LabTileTypes, "LaboratoryPlating");
			AddTile(cal, LabTileTypes, "LaboratoryPanels");
			AddTile(cal, LabTileTypes, "LabHologramProjector");
			AddTile(cal, LabTileTypes, "ChargingStation");

			// Abyss Chests
			AddTile(cal, AbyssChestTileTypes, "AbyssTreasureChest");
			AddTile(cal, AbyssChestTileTypes, "RustyChestTile");

			// Calamity Shrine signature items (checked inside Main.chest)
			string[] shrineItems = {
				"CorruptionEffigy", "CrimsonEffigy", "LuxorsGift", "UnstableGraniteCore",
				"FrozenCube", "TundraLeash", "GladiatorsLocket", "FungalSymbiote",
				"TrinketofChi", "Terminus"
			};
			foreach (string name in shrineItems) {
				if (cal.TryFind<ModItem>(name, out var it))
					ShrineItemTypes.Add(it.Type);
			}

			// Calamity Ores & Special Crystals
			RegisterOre(cal, "AerialiteOre", "Aerialite", new Color(115, 220, 255));
			RegisterOre(cal, "AerialiteOreDisenchanted", "Aerialite", new Color(115, 220, 255));
			RegisterOre(cal, "CryonicOre", "Cryonic", new Color(150, 235, 255));
			RegisterOre(cal, "InfernalSuevite", "Charred Ore", new Color(255, 110, 75));
			RegisterOre(cal, "PerennialOre", "Perennial", new Color(130, 255, 120));
			RegisterOre(cal, "ScoriaOre", "Scoria", new Color(255, 165, 70));
			RegisterOre(cal, "AstralOre", "Astral Ore", new Color(235, 125, 255));
			RegisterOre(cal, "ExodiumOre", "Exodium", new Color(100, 255, 215), extraVeinMine: true);
			RegisterOre(cal, "UelibloomOre", "Uelibloom", new Color(125, 240, 95));
			RegisterOre(cal, "AuricOre", "Auric Ore", new Color(255, 225, 85));
			RegisterOre(cal, "HallowedOre", "Hallowed Ore", new Color(255, 210, 230));
			RegisterOre(cal, "SeaPrism", "Sea Prism", new Color(90, 245, 235), extraVeinMine: true);
			RegisterOre(cal, "LumenylCrystals", "Lumenyl", new Color(135, 245, 255), extraVeinMine: true);

			// Rare creatures & mini-bosses
			string[] rareNpcs = {
				"LeviathanStart", "Anahita", "Cnidrion", "GiantClam", "CloudElemental",
				"EarthElemental", "ArmoredDiggerHead", "ReaperShark", "ColossalSquid",
				"EidolonWyrmHead", "GreatSandShark", "PlaguebringerMiniboss",
				"Mauler", "NuclearTerror"
			};
			foreach (string name in rareNpcs) {
				if (cal.TryFind<ModNPC>(name, out var npc))
					CalamityRareNpcTypes.Add(npc.Type);
			}

			// Calamity Rogue Weapon & Accessory prefixes (best-first order)
			string[] roguePrefixes = { "Flawless", "Hefty", "Mighty", "Lethal", "Serrated", "Vicious", "Glorious", "Sharp" };
			foreach (string name in roguePrefixes) {
				if (cal.TryFind<ModPrefix>(name, out var pfx))
					RogueWeaponPrefixIds.Add(pfx.Type);
			}

			string[] accPrefixes = { "Silent", "Dauntless", "Invigorating", "Friendly" };
			foreach (string name in accPrefixes) {
				if (cal.TryFind<ModPrefix>(name, out var pfx))
					CalamityAccessoryPrefixIds.Add(pfx.Type);
			}
		}

		private static void AddTile(Mod cal, HashSet<int> set, string name)
		{
			if (cal.TryFind<ModTile>(name, out var t))
				set.Add(t.Type);
		}

		private static void RegisterOre(Mod cal, string tileName, string label, Color color, bool extraVeinMine = false)
		{
			if (!cal.TryFind<ModTile>(tileName, out var t))
				return;
			CalamityOreTileTypes.Add(t.Type);
			OreDisplayNames[t.Type] = label;
			OreColors[t.Type] = color;
			if (extraVeinMine)
				ExtraVeinMineTileTypes.Add(t.Type);
		}

		public static bool IsDrawingEditorScene {
			get {
				if (!launcherChecked) {
					launcherChecked = true;
					try {
						foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies()) {
							Type menuType = asm.GetType("MobileJoystick.MobileMenuSystem", throwOnError: false);
							if (menuType != null) {
								drawingEditorSceneProp = menuType.GetProperty("DrawingEditorScene", AnyStatic);
								break;
							}
						}
					}
					catch {
					}
				}
				if (drawingEditorSceneProp == null)
					return false;
				try {
					return drawingEditorSceneProp.GetValue(null) is true;
				}
				catch {
					return false;
				}
			}
		}

		public static ModPlayer GetCalamityPlayer(Player player)
		{
			if (!IsCalamityLoaded || calPlayerType == null || player == null)
				return null;
			foreach (ModPlayer mp in player.ModPlayers) {
				if (mp != null && mp.GetType() == calPlayerType)
					return mp;
			}
			return null;
		}

		public static bool TryGetRage(Player player, out float rage, out float rageMax, out bool active)
		{
			rage = 0f;
			rageMax = 100f;
			active = false;
			ModPlayer cp = GetCalamityPlayer(player);
			if (cp == null || rageField == null || rageMaxField == null)
				return false;
			try {
				rage = (float)rageField.GetValue(cp);
				rageMax = Math.Max(1f, (float)rageMaxField.GetValue(cp));
				active = rageModeActiveField != null && rageModeActiveField.GetValue(cp) is true;
				return true;
			}
			catch {
				return false;
			}
		}

		public static bool TryGetAdrenaline(Player player, out float adren, out float adrenMax, out bool active)
		{
			adren = 0f;
			adrenMax = 100f;
			active = false;
			ModPlayer cp = GetCalamityPlayer(player);
			if (cp == null || adrenalineField == null || adrenalineMaxField == null)
				return false;
			try {
				adren = (float)adrenalineField.GetValue(cp);
				adrenMax = Math.Max(1f, (float)adrenalineMaxField.GetValue(cp));
				active = adrenalineModeActiveField != null && adrenalineModeActiveField.GetValue(cp) is true;
				return true;
			}
			catch {
				return false;
			}
		}

		public static bool TryGetRogueStealth(Player player, out float stealth, out float stealthMax)
		{
			stealth = 0f;
			stealthMax = 0f;
			ModPlayer cp = GetCalamityPlayer(player);
			if (cp == null || rogueStealthField == null || rogueStealthMaxField == null)
				return false;
			try {
				stealth = (float)rogueStealthField.GetValue(cp);
				stealthMax = (float)rogueStealthMaxField.GetValue(cp);
				return stealthMax > 0.001f;
			}
			catch {
				return false;
			}
		}

		public static bool IsInAbyss(Player player)
		{
			ModPlayer cp = GetCalamityPlayer(player);
			if (cp == null || zoneAbyssProp == null)
				return false;
			try {
				return zoneAbyssProp.GetValue(cp) is true;
			}
			catch {
				return false;
			}
		}

		public static bool IsRogueWeapon(Item item)
		{
			if (item == null || item.IsAir || RogueDamageClass == null || item.damage <= 0)
				return false;
			return item.CountsAsClass(RogueDamageClass);
		}

		public static List<int> GetRentedAccessoryItemTypes()
		{
			try {
				object val = rentedKeybindsField?.GetValue(null) ?? rentedKeybindsProp?.GetValue(null);
				if (val is List<int> list)
					return list;
			}
			catch {
			}
			return null;
		}
	}
}
