using System;
using System.IO;
using System.Reflection;
using TaleWorlds.ModuleManager;
using WanderersInParties.Data;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Core;

// The way to the settings in Mod Configuration Menu (MCM), which is optional.
// No type of this DLL may be built on an MCM type (base class, field, property, signature): the game reads all types of it at launch and stops
// when MCM is not installed. MCMSettings is therefore in NoblesAndWanderersInAIParties.MCM.dll (folder Mcm), which is loaded only when MCM is active.
internal abstract class McmBridge
{
    private const string McmModuleId = "Bannerlord.MBOptionScreen";
    private const string SettingsDllName = ModInfo.ModuleId + ".MCM.dll";
    private const string ReaderTypeName = "WanderersInParties.Mcm.McmSettingsReader";

    // null = MCM is not there, ModConfiguration.xml is used.
    internal static McmBridge? Current { get; private set; }

    // False when MCM knows no settings of this mod.
    internal abstract bool HasSettings();

    // The MCM buttons (Refresh All Taverns Now, Clear Excess Wanderers).
    internal abstract void SetButtons(Action refreshWanderers, Action clearWanderers);

    internal abstract bool OnlyClanLeadersCanHireWanderers();

    internal abstract bool SameCulture();

    internal abstract GenderFilter PartyGenderWanderer();

    internal abstract float HiringPriceMultiplier();

    internal abstract float MaxHireGoldShare();

    internal abstract int FighterMinCombatSkill();

    internal abstract PartyMode WhichParty();

    internal abstract int StartingWanderersPerParty();

    internal abstract bool StartingWanderersLeaderOnly();

    internal abstract bool ShowHireDepartureMessages();

    internal abstract bool PromoteSameCulture();

    internal abstract bool ChangeName();

    internal abstract int ContractYears();

    internal abstract int UnpaidWageDays();

    internal abstract int PromotionYearsOfService();

    internal abstract int PromotionBattlesWon();

    internal abstract int PromotionEnemiesDefeated();

    internal abstract bool PromotionRoleHalvesRequirements();

    internal abstract int NobleCapOverride();

    internal abstract bool ShowPromotionMessages();

    internal abstract bool TroopKit();

    internal abstract float BuyChancePerPiece();

    internal abstract float UpgradeChancePerPiece();

    internal abstract float MinValue();

    internal abstract float MaxValue();

    internal abstract float ItemCostMultiplier();

    internal abstract bool RespectCulture();

    internal abstract bool NobleKitFullReplace();

    internal abstract bool DressNewWanderers();

    internal abstract bool EnableAiPartyRoles();

    internal abstract bool AiRolesAssignOnJoin();

    internal abstract int AiRolesReassignIntervalDays();

    internal abstract int AiRolesMinSkill();

    internal abstract bool AiRolesAllowNobles();

    internal abstract bool PreferRoleWanderers();

    internal abstract bool NoblesParty();

    internal abstract bool NoblesPartyLimit();

    internal abstract int NoblewomenMinCombatSkill();

    internal abstract int NoblesMaxPerParty();

    internal abstract PartyMode NoblesWhichParty();

    internal abstract SwapMode NoblesPartySwap();

    internal abstract bool NoblesRoamTownCenter();

    internal abstract float NobleRoamChance();

    internal abstract int MaxRoamingNobles();

    internal abstract bool AiGovernors();

    internal abstract bool GovernorCulture();

    internal abstract bool WandererGovernors();

    internal abstract bool WandererPartyLeaders();

    internal abstract LeaveMode NoblesPartyLeave();

    internal abstract float NoblesPartyLeaveConsider();

    internal abstract bool TavernSpawn();

    internal abstract int WanderersPerTown();

    internal abstract bool TavernCultureMatch();

    internal abstract bool TavernUniqueWanderers();

    internal abstract bool WanderersRoamTownCenter();

    internal abstract bool KeepMetWanderers();

    internal abstract bool WandererContinuity();

    internal abstract bool EnableCompanions();

    internal abstract int MaxCompanions();

    internal abstract int MaxCompanionsTier();

    internal abstract bool CompanionTransfer();

    internal abstract bool FollowersEnterLordsHall();

    internal abstract bool EnableMakeFamilyDialogues();

    internal abstract bool EnableMakeNobleDialogue();

    internal abstract bool EnableHeroXpMultipliers();

    internal abstract float XpPlayer();

    internal abstract float XpPlayerClanCompanions();

    internal abstract float XpPlayerClanNobles();

    internal abstract float XpAiLords();

    internal abstract float XpAiWanderers();

    internal abstract float XpMercenaries();

    internal abstract bool EnableWandererDevelopment();

    internal abstract int WandererMinAge();

    internal abstract int WandererMaxAge();

    internal abstract int WandererPrimarySkillBonus();

    internal abstract int WandererSecondarySkillBonus();

    internal abstract int WandererSkillCap();

    internal abstract bool WandererAgeScaling();

    internal abstract bool WandererAutoAttributes();

    internal abstract bool RecruitBEVillageWanderers();

    internal abstract int MaxTotalWanderers();

    internal abstract bool AllClans();

    internal abstract bool LoggingEnabled();

    // Called in SubModule.OnSubModuleLoad: MCM looks for settings classes only once, right before the main menu.
    internal static void Load()
    {
        if (Current != null || !ModuleHelper.IsModuleActive(McmModuleId)) return;

        try
        {
            string folder = Path.GetDirectoryName(typeof(McmBridge).Assembly.Location) ?? string.Empty;
            Type reader = Assembly.LoadFrom(Path.Combine(folder, SettingsDllName)).GetType(ReaderTypeName, throwOnError: true)!;
            Current = (McmBridge)Activator.CreateInstance(reader, nonPublic: true)!;
        }
        catch (Exception ex)
        {
            WipLog.Warn(SettingsDllName + " could not be loaded. Using " + ModInfo.ConfigurationFileName + " instead. Reason: " + ex.GetType().Name + ": " + ex.Message);
        }
    }
}
