using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;
using WanderersInParties.Data;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Core;

// The only place mod code reads settings from. MCM loaded -> MCM (read live). MCM not loaded -> ModConfiguration.xml (cached).
internal static class ModSettings
{
    private const string McmAssemblyName = "MCMv5";

    private static ModConfiguration _xml = new();
    private static XmlSerializer? _serializer;
    private static bool _useMcm;

    // True when the settings come from MCM (MCM-only tools such as the Refresh/Clear buttons exist).
    internal static bool UsesMcm => _useMcm;

    internal static bool OnlyClanLeadersCanHireWanderers => _useMcm ? McmOnlyClanLeadersCanHireWanderers() : _xml.AiWanderers.OnlyClanLeadersCanHireWanderers;

    internal static float RecruitmentProbability => _useMcm ? McmRecruitmentProbability() : _xml.AiWanderers.RecruitmentProbability;

    internal static float CostMultiplier => _useMcm ? McmCostMultiplier() : _xml.AiWanderers.CostMultiplier;

    internal static bool SameCulture => _useMcm ? McmSameCulture() : _xml.AiWanderers.SameCulture;

    internal static bool ShowRecruitmentMessages => _useMcm ? McmShowRecruitmentMessages() : _xml.AiWanderers.ShowRecruitmentMessages;

    internal static int MaxWanderersClan => _useMcm ? McmMaxWanderersClan() : _xml.AiWanderers.MaxWanderersClan;

    internal static int MaxWanderersClanTier => _useMcm ? McmMaxWanderersClanTier() : _xml.AiWanderers.MaxWanderersClanTier;

    internal static PartyMode WhichParty => _useMcm ? McmWhichParty() : _xml.AiWanderers.WhichParty;

    internal static bool FireNoParty => _useMcm ? McmFireNoParty() : _xml.AiWanderers.FireNoParty;

    internal static int StartingWanderersPerParty => _useMcm ? McmStartingWanderersPerParty() : _xml.AiWanderers.StartingWanderersPerParty;

    internal static bool StartingWanderersLeaderOnly => _useMcm ? McmStartingWanderersLeaderOnly() : _xml.AiWanderers.StartingWanderersLeaderOnly;

    internal static bool PartyPregnant => _useMcm ? McmPartyPregnant() : _xml.AiWanderersFilters.PartyPregnant;

    internal static GenderFilter PartyGenderWanderer => _useMcm ? McmPartyGenderWanderer() : _xml.AiWanderersFilters.PartyGenderWanderer;

    internal static float PromotionChance => _useMcm ? McmPromotionChance() : _xml.AiWanderersPromotion.PromotionChance;

    internal static bool PromoteSameCulture => _useMcm ? McmPromoteSameCulture() : _xml.AiWanderersPromotion.PromoteSameCulture;

    internal static bool ChangeName => _useMcm ? McmChangeName() : _xml.AiWanderersPromotion.ChangeName;

    internal static int NoblesPerClan => _useMcm ? McmNoblesPerClan() : _xml.AiWanderersPromotion.NoblesPerClan;

    internal static int NoblesPerClanTier => _useMcm ? McmNoblesPerClanTier() : _xml.AiWanderersPromotion.NoblesPerClanTier;

    internal static bool SaveClan => _useMcm ? McmSaveClan() : _xml.AiWanderersPromotion.SaveClan;

    internal static float FiringChance => _useMcm ? McmFiringChance() : _xml.AiWanderersPromotion.FiringChance;

    internal static bool ShowFiringMessages => _useMcm ? McmShowFiringMessages() : _xml.AiWanderersPromotion.ShowFiringMessages;

    internal static bool TroopKit => _useMcm ? McmTroopKit() : _xml.AiWanderersEquipment.TroopKit;

    internal static float BuyChancePerPiece => _useMcm ? McmBuyChancePerPiece() : _xml.AiWanderersEquipment.BuyChancePerPiece;

    internal static float UpgradeChancePerPiece => _useMcm ? McmUpgradeChancePerPiece() : _xml.AiWanderersEquipment.UpgradeChancePerPiece;

    internal static float MinValue => _useMcm ? McmMinValue() : _xml.AiWanderersEquipment.MinValue;

    internal static float MaxValue => _useMcm ? McmMaxValue() : _xml.AiWanderersEquipment.MaxValue;

    internal static float ItemCostMultiplier => _useMcm ? McmItemCostMultiplier() : _xml.AiWanderersEquipment.ItemCostMultiplier;

    internal static bool RespectCulture => _useMcm ? McmRespectCulture() : _xml.AiWanderersEquipment.RespectCulture;

    internal static bool NobleKitFullReplace => _useMcm ? McmNobleKitFullReplace() : _xml.AiWanderersEquipment.NobleKitFullReplace;
    internal static bool DressNewWanderers => _useMcm ? McmDressNewWanderers() : _xml.AiWanderersEquipment.DressNewWanderers;

    internal static bool EnableAiPartyRoles => _useMcm ? McmEnableAiPartyRoles() : _xml.AiPartyRoles.EnableAiPartyRoles;

    internal static bool AiRolesAssignOnJoin => _useMcm ? McmAiRolesAssignOnJoin() : _xml.AiPartyRoles.AiRolesAssignOnJoin;

    internal static int AiRolesReassignIntervalDays => _useMcm ? McmAiRolesReassignIntervalDays() : _xml.AiPartyRoles.AiRolesReassignIntervalDays;

    internal static int AiRolesMinSkill => _useMcm ? McmAiRolesMinSkill() : _xml.AiPartyRoles.AiRolesMinSkill;

    internal static bool AiRolesAllowNobles => _useMcm ? McmAiRolesAllowNobles() : _xml.AiPartyRoles.AiRolesAllowNobles;

    internal static bool PreferRoleWanderers => _useMcm ? McmPreferRoleWanderers() : _xml.AiPartyRoles.PreferRoleWanderers;

    internal static float RoleHireChanceMultiplier => _useMcm ? McmRoleHireChanceMultiplier() : _xml.AiPartyRoles.RoleHireChanceMultiplier;

    internal static bool NoblesParty => _useMcm ? McmNoblesParty() : _xml.AiNobles.NoblesParty;

    internal static bool NoblesPartyLimit => _useMcm ? McmNoblesPartyLimit() : _xml.AiNobles.NoblesPartyLimit;

    internal static float NoblesPartyChance => _useMcm ? McmNoblesPartyChance() : _xml.AiNobles.NoblesPartyChance;

    internal static int NoblesMaxPerParty => _useMcm ? McmNoblesMaxPerParty() : _xml.AiNobles.NoblesMaxPerParty;

    internal static PartyMode NoblesWhichParty => _useMcm ? McmNoblesWhichParty() : _xml.AiNobles.NoblesWhichParty;

    internal static float NoblesVisitJoinChance => _useMcm ? McmNoblesVisitJoinChance() : _xml.AiNobles.NoblesVisitJoinChance;

    internal static SwapMode NoblesPartySwap => _useMcm ? McmNoblesPartySwap() : _xml.AiNobles.NoblesPartySwap;

    internal static bool NoblesRoamTownCenter => _useMcm ? McmNoblesRoamTownCenter() : _xml.AiNobles.NoblesRoamTownCenter;

    internal static float NobleRoamChance => _useMcm ? McmNobleRoamChance() : _xml.AiNobles.NobleRoamChance;

    internal static int MaxRoamingNobles => _useMcm ? McmMaxRoamingNobles() : _xml.AiNobles.MaxRoamingNobles;

    internal static LeaveMode NoblesPartyLeave => _useMcm ? McmNoblesPartyLeave() : _xml.AiNoblesLeave.NoblesPartyLeave;

    internal static float NoblesPartyLeaveConsider => _useMcm ? McmNoblesPartyLeaveConsider() : _xml.AiNoblesLeave.NoblesPartyLeaveConsider;

    internal static float NoblesPartyLeaveChance => _useMcm ? McmNoblesPartyLeaveChance() : _xml.AiNoblesLeave.NoblesPartyLeaveChance;

    internal static bool NoblesPartyPregnant => _useMcm ? McmNoblesPartyPregnant() : _xml.AiNoblesFilters.NoblesPartyPregnant;

    internal static GenderFilter PartyGenderNoble => _useMcm ? McmPartyGenderNoble() : _xml.AiNoblesFilters.PartyGenderNoble;

    internal static bool TavernSpawn => _useMcm ? McmTavernSpawn() : _xml.TavernSpawns.TavernSpawn;

    internal static int MinTavernWanderers => _useMcm ? McmMinTavernWanderers() : _xml.TavernSpawns.MinTavernWanderers;

    internal static int MaxTavernWanderers => _useMcm ? McmMaxTavernWanderers() : _xml.TavernSpawns.MaxTavernWanderers;

    internal static bool TavernCultureMatch => _useMcm ? McmTavernCultureMatch() : _xml.TavernSpawns.TavernCultureMatch;

    internal static bool TavernUniqueWanderers => _useMcm ? McmTavernUniqueWanderers() : _xml.TavernSpawns.TavernUniqueWanderers;

    internal static bool WanderersRoamTownCenter => _useMcm ? McmWanderersRoamTownCenter() : _xml.TavernSpawns.WanderersRoamTownCenter;

    internal static bool KeepMetWanderers => _useMcm ? McmKeepMetWanderers() : _xml.TavernSpawns.KeepMetWanderers;

    internal static bool WandererContinuity => _useMcm ? McmWandererContinuity() : _xml.TavernSpawns.WandererContinuity;

    internal static int YearlyNewWanderers => _useMcm ? McmYearlyNewWanderers() : _xml.TavernSpawns.YearlyNewWanderers;

    internal static bool EnableCompanions => _useMcm ? McmEnableCompanions() : _xml.Player.EnableCompanions;

    internal static int MaxCompanions => _useMcm ? McmMaxCompanions() : _xml.Player.MaxCompanions;

    internal static int MaxCompanionsTier => _useMcm ? McmMaxCompanionsTier() : _xml.Player.MaxCompanionsTier;

    internal static float PlayerCostMultiplier => _useMcm ? McmPlayerCostMultiplier() : _xml.Player.PlayerCostMultiplier;

    internal static bool CompanionTransfer => _useMcm ? McmCompanionTransfer() : _xml.Player.CompanionTransfer;

    internal static bool FollowersEnterLordsHall => _useMcm ? McmFollowersEnterLordsHall() : _xml.Player.FollowersEnterLordsHall;

    internal static bool EnableMakeFamilyDialogues => _useMcm ? McmEnableMakeFamilyDialogues() : _xml.PlayerDialogues.EnableMakeFamilyDialogues;

    internal static bool EnableMakeNobleDialogue => _useMcm ? McmEnableMakeNobleDialogue() : _xml.PlayerDialogues.EnableMakeNobleDialogue;

    internal static bool EnableHeroXpMultipliers => _useMcm ? McmEnableHeroXpMultipliers() : _xml.HeroExperience.EnableHeroXpMultipliers;

    internal static float XpPlayer => _useMcm ? McmXpPlayer() : _xml.HeroExperience.XpPlayer;

    internal static float XpPlayerClanCompanions => _useMcm ? McmXpPlayerClanCompanions() : _xml.HeroExperience.XpPlayerClanCompanions;

    internal static float XpPlayerClanNobles => _useMcm ? McmXpPlayerClanNobles() : _xml.HeroExperience.XpPlayerClanNobles;

    internal static float XpAiLords => _useMcm ? McmXpAiLords() : _xml.HeroExperience.XpAiLords;

    internal static float XpAiWanderers => _useMcm ? McmXpAiWanderers() : _xml.HeroExperience.XpAiWanderers;

    internal static float XpMercenaries => _useMcm ? McmXpMercenaries() : _xml.HeroExperience.XpMercenaries;

    internal static bool EnableWandererDevelopment => _useMcm ? McmEnableWandererDevelopment() : _xml.WandererDevelopment.EnableWandererDevelopment;

    internal static int WandererMinAge => _useMcm ? McmWandererMinAge() : _xml.WandererDevelopment.WandererMinAge;

    internal static int WandererMaxAge => _useMcm ? McmWandererMaxAge() : _xml.WandererDevelopment.WandererMaxAge;

    internal static int WandererPrimarySkillBonus => _useMcm ? McmWandererPrimarySkillBonus() : _xml.WandererDevelopment.WandererPrimarySkillBonus;

    internal static int WandererSecondarySkillBonus => _useMcm ? McmWandererSecondarySkillBonus() : _xml.WandererDevelopment.WandererSecondarySkillBonus;

    internal static int WandererSkillCap => _useMcm ? McmWandererSkillCap() : _xml.WandererDevelopment.WandererSkillCap;

    internal static bool WandererAgeScaling => _useMcm ? McmWandererAgeScaling() : _xml.WandererDevelopment.WandererAgeScaling;

    internal static bool WandererAutoAttributes => _useMcm ? McmWandererAutoAttributes() : _xml.WandererDevelopment.WandererAutoAttributes;

    internal static bool RecruitBEVillageWanderers => _useMcm ? McmRecruitBEVillageWanderers() : _xml.Compatibility.RecruitBEVillageWanderers;

    internal static int MaxTotalWanderers => _useMcm ? McmMaxTotalWanderers() : _xml.CleanupTools.MaxTotalWanderers;

    internal static bool AllClans => _useMcm ? McmAllClans() : _xml.CleanupTools.AllClans;

    internal static bool WanderersJoinInPerson => WhichParty == PartyMode.HiringParty;

    internal static bool NoblesJoinInPerson => NoblesWhichParty == PartyMode.HiringParty;

    internal static bool LoggingEnabled => _useMcm ? McmLoggingEnabled() : _xml.TechnicalSettings.LoggingEnabled;

    private static XmlSerializer Serializer => _serializer ??= new XmlSerializer(typeof(ModConfiguration));

    // Called on every campaign start.
    internal static void Reload()
    {
        _useMcm = false;
        _xml = new ModConfiguration();

        if (IsMcmLoaded())
        {
            if (McmHasSettings())
            {
                _useMcm = true;
                return;
            }

            WipLog.Warn("MCM is loaded but returned no settings for this mod. Using " + ModInfo.ConfigurationFileName + " instead.");
        }

        _xml = LoadFromFile();
    }

    // MCM buttons (Refresh All Taverns Now, Clear Excess Wanderers). Without MCM there are no buttons.
    internal static void SetMcmButtons(Action refreshWanderers, Action clearWanderers)
    {
        if (_useMcm) McmSetButtons(refreshWanderers, clearWanderers);
    }

    private static bool IsMcmLoaded()
    {
        Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
        for (int i = 0; i < assemblies.Length; i++)
        {
            if (assemblies[i].GetName().Name == McmAssemblyName) return true;
        }

        return false;
    }

    // Every method that touches MCMSettings must be NoInlining and may only be called when MCM is loaded.
    // Otherwise the game tries to load MCM's classes and crashes when MCM is not installed.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmHasSettings() => MCMSettings.Instance != null;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void McmSetButtons(Action refreshWanderers, Action clearWanderers)
    {
        MCMSettings? settings = MCMSettings.Instance;
        if (settings == null) return;
        settings.RefreshWanderers = refreshWanderers;
        settings.ClearWanderers = clearWanderers;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmOnlyClanLeadersCanHireWanderers() => MCMSettings.Instance?.OnlyClanLeadersCanHireWanderers ?? ModConfiguration.OnlyClanLeadersCanHireWanderersDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float McmRecruitmentProbability() => MCMSettings.Instance?.RecruitmentProbability ?? ModConfiguration.RecruitmentProbabilityDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float McmCostMultiplier() => MCMSettings.Instance?.CostMultiplier ?? ModConfiguration.CostMultiplierDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmSameCulture() => MCMSettings.Instance?.SameCulture ?? ModConfiguration.SameCultureDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmShowRecruitmentMessages() => MCMSettings.Instance?.ShowRecruitmentMessages ?? ModConfiguration.ShowRecruitmentMessagesDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int McmMaxWanderersClan() => MCMSettings.Instance?.MaxWanderersClan ?? ModConfiguration.MaxWanderersClanDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int McmMaxWanderersClanTier() => MCMSettings.Instance?.MaxWanderersClanTier ?? ModConfiguration.MaxWanderersClanTierDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static PartyMode McmWhichParty() => MCMSettings.Instance is { } settings ? (PartyMode)settings.WhichPartyMode.SelectedIndex : ModConfiguration.WhichPartyDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmFireNoParty() => MCMSettings.Instance?.FireNoParty ?? ModConfiguration.FireNoPartyDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int McmStartingWanderersPerParty() => MCMSettings.Instance?.StartingWanderersPerParty ?? ModConfiguration.StartingWanderersPerPartyDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmStartingWanderersLeaderOnly() => MCMSettings.Instance?.StartingWanderersLeaderOnly ?? ModConfiguration.StartingWanderersLeaderOnlyDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmPartyPregnant() => MCMSettings.Instance?.PartyPregnant ?? ModConfiguration.PartyPregnantDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static GenderFilter McmPartyGenderWanderer() => MCMSettings.Instance is { } settings ? (GenderFilter)settings.PartyGenderWandererMode.SelectedIndex : ModConfiguration.PartyGenderWandererDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float McmPromotionChance() => MCMSettings.Instance?.PromotionChance ?? ModConfiguration.PromotionChanceDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmPromoteSameCulture() => MCMSettings.Instance?.PromoteSameCulture ?? ModConfiguration.PromoteSameCultureDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmChangeName() => MCMSettings.Instance?.ChangeName ?? ModConfiguration.ChangeNameDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int McmNoblesPerClan() => MCMSettings.Instance?.NoblesPerClan ?? ModConfiguration.NoblesPerClanDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int McmNoblesPerClanTier() => MCMSettings.Instance?.NoblesPerClanTier ?? ModConfiguration.NoblesPerClanTierDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmSaveClan() => MCMSettings.Instance?.SaveClan ?? ModConfiguration.SaveClanDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float McmFiringChance() => MCMSettings.Instance?.FiringChance ?? ModConfiguration.FiringChanceDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmShowFiringMessages() => MCMSettings.Instance?.ShowFiringMessages ?? ModConfiguration.ShowFiringMessagesDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmTroopKit() => MCMSettings.Instance?.TroopKit ?? ModConfiguration.TroopKitDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float McmBuyChancePerPiece() => MCMSettings.Instance?.BuyChancePerPiece ?? ModConfiguration.BuyChancePerPieceDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float McmUpgradeChancePerPiece() => MCMSettings.Instance?.UpgradeChancePerPiece ?? ModConfiguration.UpgradeChancePerPieceDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float McmMinValue() => MCMSettings.Instance?.MinValue ?? ModConfiguration.MinValueDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float McmMaxValue() => MCMSettings.Instance?.MaxValue ?? ModConfiguration.MaxValueDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float McmItemCostMultiplier() => MCMSettings.Instance?.ItemCostMultiplier ?? ModConfiguration.ItemCostMultiplierDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmRespectCulture() => MCMSettings.Instance?.RespectCulture ?? ModConfiguration.RespectCultureDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmNobleKitFullReplace() => MCMSettings.Instance?.NobleKitFullReplace ?? ModConfiguration.NobleKitFullReplaceDefault;
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmDressNewWanderers() => MCMSettings.Instance?.DressNewWanderers ?? ModConfiguration.DressNewWanderersDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmEnableAiPartyRoles() => MCMSettings.Instance?.EnableAiPartyRoles ?? ModConfiguration.EnableAiPartyRolesDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmAiRolesAssignOnJoin() => MCMSettings.Instance?.AiRolesAssignOnJoin ?? ModConfiguration.AiRolesAssignOnJoinDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int McmAiRolesReassignIntervalDays() => MCMSettings.Instance?.AiRolesReassignIntervalDays ?? ModConfiguration.AiRolesReassignIntervalDaysDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int McmAiRolesMinSkill() => MCMSettings.Instance?.AiRolesMinSkill ?? ModConfiguration.AiRolesMinSkillDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmAiRolesAllowNobles() => MCMSettings.Instance?.AiRolesAllowNobles ?? ModConfiguration.AiRolesAllowNoblesDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmPreferRoleWanderers() => MCMSettings.Instance?.PreferRoleWanderers ?? ModConfiguration.PreferRoleWanderersDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float McmRoleHireChanceMultiplier() => MCMSettings.Instance?.RoleHireChanceMultiplier ?? ModConfiguration.RoleHireChanceMultiplierDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmNoblesParty() => MCMSettings.Instance?.NoblesParty ?? ModConfiguration.NoblesPartyDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmNoblesPartyLimit() => MCMSettings.Instance?.NoblesPartyLimit ?? ModConfiguration.NoblesPartyLimitDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float McmNoblesPartyChance() => MCMSettings.Instance?.NoblesPartyChance ?? ModConfiguration.NoblesPartyChanceDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int McmNoblesMaxPerParty() => MCMSettings.Instance?.NoblesMaxPerParty ?? ModConfiguration.NoblesMaxPerPartyDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static PartyMode McmNoblesWhichParty() => MCMSettings.Instance is { } settings ? (PartyMode)settings.NoblesWhichPartyMode.SelectedIndex : ModConfiguration.NoblesWhichPartyDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float McmNoblesVisitJoinChance() => MCMSettings.Instance?.NoblesVisitJoinChance ?? ModConfiguration.NoblesVisitJoinChanceDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static SwapMode McmNoblesPartySwap() => MCMSettings.Instance is { } settings ? (SwapMode)settings.NoblesPartySwapMode.SelectedIndex : ModConfiguration.NoblesPartySwapDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmNoblesRoamTownCenter() => MCMSettings.Instance?.NoblesRoamTownCenter ?? ModConfiguration.NoblesRoamTownCenterDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float McmNobleRoamChance() => MCMSettings.Instance?.NobleRoamChance ?? ModConfiguration.NobleRoamChanceDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int McmMaxRoamingNobles() => MCMSettings.Instance?.MaxRoamingNobles ?? ModConfiguration.MaxRoamingNoblesDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static LeaveMode McmNoblesPartyLeave() => MCMSettings.Instance is { } settings ? (LeaveMode)settings.NoblesPartyLeaveMode.SelectedIndex : ModConfiguration.NoblesPartyLeaveDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float McmNoblesPartyLeaveConsider() => MCMSettings.Instance?.NoblesPartyLeaveConsider ?? ModConfiguration.NoblesPartyLeaveConsiderDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float McmNoblesPartyLeaveChance() => MCMSettings.Instance?.NoblesPartyLeaveChance ?? ModConfiguration.NoblesPartyLeaveChanceDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmNoblesPartyPregnant() => MCMSettings.Instance?.NoblesPartyPregnant ?? ModConfiguration.NoblesPartyPregnantDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static GenderFilter McmPartyGenderNoble() => MCMSettings.Instance is { } settings ? (GenderFilter)settings.PartyGenderNobleMode.SelectedIndex : ModConfiguration.PartyGenderNobleDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmTavernSpawn() => MCMSettings.Instance?.TavernSpawn ?? ModConfiguration.TavernSpawnDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int McmMinTavernWanderers() => MCMSettings.Instance?.MinTavernWanderers ?? ModConfiguration.MinTavernWanderersDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int McmMaxTavernWanderers() => MCMSettings.Instance?.MaxTavernWanderers ?? ModConfiguration.MaxTavernWanderersDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmTavernCultureMatch() => MCMSettings.Instance?.TavernCultureMatch ?? ModConfiguration.TavernCultureMatchDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmTavernUniqueWanderers() => MCMSettings.Instance?.TavernUniqueWanderers ?? ModConfiguration.TavernUniqueWanderersDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmWanderersRoamTownCenter() => MCMSettings.Instance?.WanderersRoamTownCenter ?? ModConfiguration.WanderersRoamTownCenterDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmKeepMetWanderers() => MCMSettings.Instance?.KeepMetWanderers ?? ModConfiguration.KeepMetWanderersDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmWandererContinuity() => MCMSettings.Instance?.WandererContinuity ?? ModConfiguration.WandererContinuityDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int McmYearlyNewWanderers() => MCMSettings.Instance?.YearlyNewWanderers ?? ModConfiguration.YearlyNewWanderersDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmEnableCompanions() => MCMSettings.Instance?.EnableCompanions ?? ModConfiguration.EnableCompanionsDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int McmMaxCompanions() => MCMSettings.Instance?.MaxCompanions ?? ModConfiguration.MaxCompanionsDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int McmMaxCompanionsTier() => MCMSettings.Instance?.MaxCompanionsTier ?? ModConfiguration.MaxCompanionsTierDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float McmPlayerCostMultiplier() => MCMSettings.Instance?.PlayerCostMultiplier ?? ModConfiguration.PlayerCostMultiplierDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmCompanionTransfer() => MCMSettings.Instance?.CompanionTransfer ?? ModConfiguration.CompanionTransferDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmFollowersEnterLordsHall() => MCMSettings.Instance?.FollowersEnterLordsHall ?? ModConfiguration.FollowersEnterLordsHallDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmEnableMakeFamilyDialogues() => MCMSettings.Instance?.EnableMakeFamilyDialogues ?? ModConfiguration.EnableMakeFamilyDialoguesDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmEnableMakeNobleDialogue() => MCMSettings.Instance?.EnableMakeNobleDialogue ?? ModConfiguration.EnableMakeNobleDialogueDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmEnableHeroXpMultipliers() => MCMSettings.Instance?.EnableHeroXpMultipliers ?? ModConfiguration.EnableHeroXpMultipliersDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float McmXpPlayer() => MCMSettings.Instance?.XpPlayer ?? ModConfiguration.XpPlayerDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float McmXpPlayerClanCompanions() => MCMSettings.Instance?.XpPlayerClanCompanions ?? ModConfiguration.XpPlayerClanCompanionsDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float McmXpPlayerClanNobles() => MCMSettings.Instance?.XpPlayerClanNobles ?? ModConfiguration.XpPlayerClanNoblesDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float McmXpAiLords() => MCMSettings.Instance?.XpAiLords ?? ModConfiguration.XpAiLordsDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float McmXpAiWanderers() => MCMSettings.Instance?.XpAiWanderers ?? ModConfiguration.XpAiWanderersDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float McmXpMercenaries() => MCMSettings.Instance?.XpMercenaries ?? ModConfiguration.XpMercenariesDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmEnableWandererDevelopment() => MCMSettings.Instance?.EnableWandererDevelopment ?? ModConfiguration.EnableWandererDevelopmentDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int McmWandererMinAge() => MCMSettings.Instance?.WandererMinAge ?? ModConfiguration.WandererMinAgeDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int McmWandererMaxAge() => MCMSettings.Instance?.WandererMaxAge ?? ModConfiguration.WandererMaxAgeDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int McmWandererPrimarySkillBonus() => MCMSettings.Instance?.WandererPrimarySkillBonus ?? ModConfiguration.WandererPrimarySkillBonusDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int McmWandererSecondarySkillBonus() => MCMSettings.Instance?.WandererSecondarySkillBonus ?? ModConfiguration.WandererSecondarySkillBonusDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int McmWandererSkillCap() => MCMSettings.Instance?.WandererSkillCap ?? ModConfiguration.WandererSkillCapDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmWandererAgeScaling() => MCMSettings.Instance?.WandererAgeScaling ?? ModConfiguration.WandererAgeScalingDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmWandererAutoAttributes() => MCMSettings.Instance?.WandererAutoAttributes ?? ModConfiguration.WandererAutoAttributesDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmRecruitBEVillageWanderers() => MCMSettings.Instance?.RecruitBEVillageWanderers ?? ModConfiguration.RecruitBEVillageWanderersDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int McmMaxTotalWanderers() => MCMSettings.Instance?.MaxTotalWanderers ?? ModConfiguration.MaxTotalWanderersDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmAllClans() => MCMSettings.Instance?.AllClans ?? ModConfiguration.AllClansDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmLoggingEnabled() => MCMSettings.Instance?.LoggingEnabled ?? ModConfiguration.LoggingEnabledDefault;

    private static ModConfiguration LoadFromFile()
    {
        string path = Path.Combine(ModInfo.ModuleRoot, ModInfo.ConfigurationFileName);
        ModConfiguration configuration = new();

        if (!File.Exists(path))
        {
            WipLog.Warn(ModInfo.ConfigurationFileName + " was missing. Created it with the default settings.");
            TryWrite(path, configuration);
            return configuration;
        }

        try
        {
            configuration = Read(path);
            if (!HasEverySetting(path, configuration))
            {
                WipLog.Warn(ModInfo.ConfigurationFileName + " had missing settings. Added them with their default values.");
                TryWrite(path, configuration);
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or XmlException)
        {
            WipLog.Warn(ModInfo.ConfigurationFileName + " was broken and was replaced with the default settings. Reason: " + (ex.InnerException?.Message ?? ex.Message));
            configuration = new ModConfiguration();
            TryWrite(path, configuration);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            WipLog.Warn(ModInfo.ConfigurationFileName + " could not be opened. Using the default settings. Reason: " + ex.Message);
            configuration = new ModConfiguration();
        }

        // Out-of-range values are corrected in memory only; the file keeps what the player typed.
        configuration.Clamp();
        return configuration;
    }

    private static ModConfiguration Read(string path)
    {
        using FileStream stream = File.OpenRead(path);
        return Serializer.Deserialize(stream) as ModConfiguration ?? new ModConfiguration();
    }

    private static void TryWrite(string path, ModConfiguration configuration)
    {
        try
        {
            XmlWriterSettings writerSettings = new() { Indent = true, Encoding = Encoding.UTF8 };
            using XmlWriter writer = XmlWriter.Create(path, writerSettings);
            Serializer.Serialize(writer, configuration, NoNamespaces());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            WipLog.Warn(ModInfo.ConfigurationFileName + " could not be written. The settings are kept in memory for this session. Reason: " + ex.Message);
        }
    }

    private static bool HasEverySetting(string path, ModConfiguration configuration)
    {
        XDocument complete = new();
        using (XmlWriter writer = complete.CreateWriter())
        {
            Serializer.Serialize(writer, configuration, NoNamespaces());
        }

        XElement? fileRoot = XDocument.Load(path).Root;
        return fileRoot != null && complete.Root != null && ContainsEveryElement(fileRoot, complete.Root);
    }

    private static bool ContainsEveryElement(XElement actual, XElement expected)
    {
        foreach (XElement expectedChild in expected.Elements())
        {
            XElement? actualChild = actual.Element(expectedChild.Name);
            if (actualChild == null || !ContainsEveryElement(actualChild, expectedChild)) return false;
        }

        return true;
    }

    private static XmlSerializerNamespaces NoNamespaces()
    {
        XmlSerializerNamespaces namespaces = new();
        namespaces.Add(string.Empty, string.Empty);
        return namespaces;
    }
}
