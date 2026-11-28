using System;
using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;
using MCM.Common;
using WanderersInParties.Core;

namespace WanderersInParties.Data;

// Used only when MCM is loaded. The only file that may use MCM types.
// Property names are saved by MCM: never rename them (a rename resets that setting for every player).
internal sealed class MCMSettings : AttributeGlobalSettings<MCMSettings>
{
    // Released Id, folder and format: changing them resets every player's saved settings.
    private const string SettingsId = ModInfo.ModuleId;
    private const string SaveFormat = "json";
    private const string PercentFormat = "#0%";
    private const string OneDecimalFormat = "0.0";
    private const string WholeNumberFormat = "0";
    private const string DaysFormat = "0 Days";
    private const string GroupSeparator = "/";

    private const string GroupAiWanderers = Texts.Ids.GroupAiWanderers;
    private const string GroupAiWanderersFilters = Texts.Ids.GroupAiWanderers + GroupSeparator + Texts.Ids.GroupAiWanderersFilters;
    private const string GroupAiWanderersPromotion = Texts.Ids.GroupAiWanderers + GroupSeparator + Texts.Ids.GroupAiWanderersPromotion;
    private const string GroupAiWanderersEquipment = Texts.Ids.GroupAiWanderers + GroupSeparator + Texts.Ids.GroupAiWanderersEquipment;
    private const string GroupAiPartyRoles = Texts.Ids.GroupAiPartyRoles;
    private const string GroupAiNobles = Texts.Ids.GroupAiNobles;
    private const string GroupAiNoblesLeave = Texts.Ids.GroupAiNobles + GroupSeparator + Texts.Ids.GroupAiNoblesLeave;
    private const string GroupAiNoblesFilters = Texts.Ids.GroupAiNobles + GroupSeparator + Texts.Ids.GroupAiNoblesFilters;
    private const string GroupTavernSpawns = Texts.Ids.GroupTavernSpawns;
    private const string GroupPlayer = Texts.Ids.GroupPlayer;
    private const string GroupPlayerDialogues = Texts.Ids.GroupPlayer + GroupSeparator + Texts.Ids.GroupPlayerDialogues;
    private const string GroupHeroExperience = Texts.Ids.GroupHeroExperience;
    private const string GroupWandererDevelopment = Texts.Ids.GroupWandererDevelopment;
    private const string GroupCompatibility = Texts.Ids.GroupCompatibility;
    private const string GroupCleanupTools = Texts.Ids.GroupCleanupTools;
    private const string GroupTechnical = Texts.Ids.GroupTechnical;

    public override string Id => SettingsId;

    public override string DisplayName => Texts.ModName.ToString();

    public override string FolderName => ModInfo.ModuleId;

    public override string FormatType => SaveFormat;

    private static Dropdown<string> PartyModeDropdown(PartyMode selected) => new([Texts.Ids.PartyModeRandom, Texts.Ids.PartyModeFewestTroops, Texts.Ids.PartyModeFewestHeroes, Texts.Ids.PartyModeClanLeaderParty, Texts.Ids.PartyModeBestRelation, Texts.Ids.PartyModeHiringParty], (int)selected);

    private static Dropdown<string> GenderFilterDropdown(GenderFilter selected) => new([Texts.Ids.GenderAny, Texts.Ids.GenderMaleOnly, Texts.Ids.GenderFemaleOnly], (int)selected);

    private static Dropdown<string> LeaveModeDropdown(LeaveMode selected) => new([Texts.Ids.LeaveNever, Texts.Ids.LeaveNoFreeNobles, Texts.Ids.LeaveNoFreeNoblesOrBetterCandidate, Texts.Ids.LeaveAlways], (int)selected);

    private static Dropdown<string> SwapModeDropdown(SwapMode selected) => new([Texts.Ids.SwapNever, Texts.Ids.SwapCommandThenAge, Texts.Ids.SwapAgeThenCommand], (int)selected);

    [SettingPropertyBool(Texts.Ids.OnlyClanLeadersCanHireWanderers, Order = 0, RequireRestart = false, HintText = Texts.Ids.OnlyClanLeadersCanHireWanderersHint)]
    [SettingPropertyGroup(GroupAiWanderers, GroupOrder = 0)]
    public bool OnlyClanLeadersCanHireWanderers { get; set; } = ModConfiguration.OnlyClanLeadersCanHireWanderersDefault;

    [SettingPropertyFloatingInteger(Texts.Ids.RecruitmentProbability, ModConfiguration.RecruitmentProbabilityMin, ModConfiguration.RecruitmentProbabilityMax, PercentFormat, Order = 1, RequireRestart = false, HintText = Texts.Ids.RecruitmentProbabilityHint)]
    [SettingPropertyGroup(GroupAiWanderers, GroupOrder = 0)]
    public float RecruitmentProbability { get; set; } = ModConfiguration.RecruitmentProbabilityDefault;

    [SettingPropertyFloatingInteger(Texts.Ids.CostMultiplier, ModConfiguration.CostMultiplierMin, ModConfiguration.CostMultiplierMax, OneDecimalFormat, Order = 2, RequireRestart = false, HintText = Texts.Ids.CostMultiplierHint)]
    [SettingPropertyGroup(GroupAiWanderers, GroupOrder = 0)]
    public float CostMultiplier { get; set; } = ModConfiguration.CostMultiplierDefault;

    [SettingPropertyBool(Texts.Ids.SameCulture, Order = 3, RequireRestart = false, HintText = Texts.Ids.SameCultureHint)]
    [SettingPropertyGroup(GroupAiWanderers, GroupOrder = 0)]
    public bool SameCulture { get; set; } = ModConfiguration.SameCultureDefault;

    [SettingPropertyBool(Texts.Ids.ShowRecruitmentMessages, Order = 4, RequireRestart = false, HintText = Texts.Ids.ShowRecruitmentMessagesHint)]
    [SettingPropertyGroup(GroupAiWanderers, GroupOrder = 0)]
    public bool ShowRecruitmentMessages { get; set; } = ModConfiguration.ShowRecruitmentMessagesDefault;

    [SettingPropertyInteger(Texts.Ids.MaxWanderersClan, ModConfiguration.MaxWanderersClanMin, ModConfiguration.MaxWanderersClanMax, WholeNumberFormat, Order = 5, RequireRestart = false, HintText = Texts.Ids.MaxWanderersClanHint)]
    [SettingPropertyGroup(GroupAiWanderers, GroupOrder = 0)]
    public int MaxWanderersClan { get; set; } = ModConfiguration.MaxWanderersClanDefault;

    [SettingPropertyInteger(Texts.Ids.MaxWanderersClanTier, ModConfiguration.MaxWanderersClanTierMin, ModConfiguration.MaxWanderersClanTierMax, WholeNumberFormat, Order = 6, RequireRestart = false, HintText = Texts.Ids.MaxWanderersClanTierHint)]
    [SettingPropertyGroup(GroupAiWanderers, GroupOrder = 0)]
    public int MaxWanderersClanTier { get; set; } = ModConfiguration.MaxWanderersClanTierDefault;

    [SettingPropertyDropdown(Texts.Ids.WhichPartyMode, Order = 7, RequireRestart = false, HintText = Texts.Ids.WhichPartyModeHint)]
    [SettingPropertyGroup(GroupAiWanderers, GroupOrder = 0)]
    public Dropdown<string> WhichPartyMode { get; set; } = PartyModeDropdown(ModConfiguration.WhichPartyDefault);

    [SettingPropertyBool(Texts.Ids.FireNoParty, Order = 8, RequireRestart = false, HintText = Texts.Ids.FireNoPartyHint)]
    [SettingPropertyGroup(GroupAiWanderers, GroupOrder = 0)]
    public bool FireNoParty { get; set; } = ModConfiguration.FireNoPartyDefault;

    [SettingPropertyInteger(Texts.Ids.StartingWanderersPerParty, ModConfiguration.StartingWanderersPerPartyMin, ModConfiguration.StartingWanderersPerPartyMax, WholeNumberFormat, Order = 9, RequireRestart = false, HintText = Texts.Ids.StartingWanderersPerPartyHint)]
    [SettingPropertyGroup(GroupAiWanderers, GroupOrder = 0)]
    public int StartingWanderersPerParty { get; set; } = ModConfiguration.StartingWanderersPerPartyDefault;

    [SettingPropertyBool(Texts.Ids.StartingWanderersLeaderOnly, Order = 10, RequireRestart = false, HintText = Texts.Ids.StartingWanderersLeaderOnlyHint)]
    [SettingPropertyGroup(GroupAiWanderers, GroupOrder = 0)]
    public bool StartingWanderersLeaderOnly { get; set; } = ModConfiguration.StartingWanderersLeaderOnlyDefault;

    [SettingPropertyBool(Texts.Ids.PartyPregnant, Order = 0, RequireRestart = false, HintText = Texts.Ids.PartyPregnantHint)]
    [SettingPropertyGroup(GroupAiWanderersFilters, GroupOrder = 1)]
    public bool PartyPregnant { get; set; } = ModConfiguration.PartyPregnantDefault;

    [SettingPropertyDropdown(Texts.Ids.PartyGenderWandererMode, Order = 1, RequireRestart = false, HintText = Texts.Ids.PartyGenderWandererModeHint)]
    [SettingPropertyGroup(GroupAiWanderersFilters, GroupOrder = 1)]
    public Dropdown<string> PartyGenderWandererMode { get; set; } = GenderFilterDropdown(ModConfiguration.PartyGenderWandererDefault);

    [SettingPropertyFloatingInteger(Texts.Ids.PromotionChance, ModConfiguration.PromotionChanceMin, ModConfiguration.PromotionChanceMax, PercentFormat, Order = 0, RequireRestart = false, HintText = Texts.Ids.PromotionChanceHint)]
    [SettingPropertyGroup(GroupAiWanderersPromotion, GroupOrder = 2)]
    public float PromotionChance { get; set; } = ModConfiguration.PromotionChanceDefault;

    [SettingPropertyBool(Texts.Ids.PromoteSameCulture, Order = 1, RequireRestart = false, HintText = Texts.Ids.PromoteSameCultureHint)]
    [SettingPropertyGroup(GroupAiWanderersPromotion, GroupOrder = 2)]
    public bool PromoteSameCulture { get; set; } = ModConfiguration.PromoteSameCultureDefault;

    [SettingPropertyBool(Texts.Ids.ChangeName, Order = 2, RequireRestart = false, HintText = Texts.Ids.ChangeNameHint)]
    [SettingPropertyGroup(GroupAiWanderersPromotion, GroupOrder = 2)]
    public bool ChangeName { get; set; } = ModConfiguration.ChangeNameDefault;

    [SettingPropertyInteger(Texts.Ids.NoblesPerClan, ModConfiguration.NoblesPerClanMin, ModConfiguration.NoblesPerClanMax, WholeNumberFormat, Order = 3, RequireRestart = false, HintText = Texts.Ids.NoblesPerClanHint)]
    [SettingPropertyGroup(GroupAiWanderersPromotion, GroupOrder = 2)]
    public int NoblesPerClan { get; set; } = ModConfiguration.NoblesPerClanDefault;

    [SettingPropertyInteger(Texts.Ids.NoblesPerClanTier, ModConfiguration.NoblesPerClanTierMin, ModConfiguration.NoblesPerClanTierMax, WholeNumberFormat, Order = 4, RequireRestart = false, HintText = Texts.Ids.NoblesPerClanTierHint)]
    [SettingPropertyGroup(GroupAiWanderersPromotion, GroupOrder = 2)]
    public int NoblesPerClanTier { get; set; } = ModConfiguration.NoblesPerClanTierDefault;

    [SettingPropertyBool(Texts.Ids.SaveClan, Order = 5, RequireRestart = false, HintText = Texts.Ids.SaveClanHint)]
    [SettingPropertyGroup(GroupAiWanderersPromotion, GroupOrder = 2)]
    public bool SaveClan { get; set; } = ModConfiguration.SaveClanDefault;

    [SettingPropertyFloatingInteger(Texts.Ids.FiringChance, ModConfiguration.FiringChanceMin, ModConfiguration.FiringChanceMax, PercentFormat, Order = 6, RequireRestart = false, HintText = Texts.Ids.FiringChanceHint)]
    [SettingPropertyGroup(GroupAiWanderersPromotion, GroupOrder = 2)]
    public float FiringChance { get; set; } = ModConfiguration.FiringChanceDefault;

    [SettingPropertyBool(Texts.Ids.ShowFiringMessages, Order = 7, RequireRestart = false, HintText = Texts.Ids.ShowFiringMessagesHint)]
    [SettingPropertyGroup(GroupAiWanderersPromotion, GroupOrder = 2)]
    public bool ShowFiringMessages { get; set; } = ModConfiguration.ShowFiringMessagesDefault;

    [SettingPropertyBool(Texts.Ids.TroopKit, Order = 0, RequireRestart = false, HintText = Texts.Ids.TroopKitHint)]
    [SettingPropertyGroup(GroupAiWanderersEquipment, GroupOrder = 3)]
    public bool TroopKit { get; set; } = ModConfiguration.TroopKitDefault;

    [SettingPropertyFloatingInteger(Texts.Ids.BuyChancePerPiece, ModConfiguration.BuyChancePerPieceMin, ModConfiguration.BuyChancePerPieceMax, PercentFormat, Order = 1, RequireRestart = false, HintText = Texts.Ids.BuyChancePerPieceHint)]
    [SettingPropertyGroup(GroupAiWanderersEquipment, GroupOrder = 3)]
    public float BuyChancePerPiece { get; set; } = ModConfiguration.BuyChancePerPieceDefault;

    [SettingPropertyFloatingInteger(Texts.Ids.UpgradeChancePerPiece, ModConfiguration.UpgradeChancePerPieceMin, ModConfiguration.UpgradeChancePerPieceMax, PercentFormat, Order = 2, RequireRestart = false, HintText = Texts.Ids.UpgradeChancePerPieceHint)]
    [SettingPropertyGroup(GroupAiWanderersEquipment, GroupOrder = 3)]
    public float UpgradeChancePerPiece { get; set; } = ModConfiguration.UpgradeChancePerPieceDefault;

    [SettingPropertyFloatingInteger(Texts.Ids.MinValue, ModConfiguration.MinValueMin, ModConfiguration.MinValueMax, PercentFormat, Order = 3, RequireRestart = false, HintText = Texts.Ids.MinValueHint)]
    [SettingPropertyGroup(GroupAiWanderersEquipment, GroupOrder = 3)]
    public float MinValue { get; set; } = ModConfiguration.MinValueDefault;

    [SettingPropertyFloatingInteger(Texts.Ids.MaxValue, ModConfiguration.MaxValueMin, ModConfiguration.MaxValueMax, PercentFormat, Order = 4, RequireRestart = false, HintText = Texts.Ids.MaxValueHint)]
    [SettingPropertyGroup(GroupAiWanderersEquipment, GroupOrder = 3)]
    public float MaxValue { get; set; } = ModConfiguration.MaxValueDefault;

    [SettingPropertyFloatingInteger(Texts.Ids.ItemCostMultiplier, ModConfiguration.ItemCostMultiplierMin, ModConfiguration.ItemCostMultiplierMax, OneDecimalFormat, Order = 5, RequireRestart = false, HintText = Texts.Ids.ItemCostMultiplierHint)]
    [SettingPropertyGroup(GroupAiWanderersEquipment, GroupOrder = 3)]
    public float ItemCostMultiplier { get; set; } = ModConfiguration.ItemCostMultiplierDefault;

    [SettingPropertyBool(Texts.Ids.RespectCulture, Order = 6, RequireRestart = false, HintText = Texts.Ids.RespectCultureHint)]
    [SettingPropertyGroup(GroupAiWanderersEquipment, GroupOrder = 3)]
    public bool RespectCulture { get; set; } = ModConfiguration.RespectCultureDefault;

    [SettingPropertyBool(Texts.Ids.NobleKitFullReplace, Order = 7, RequireRestart = false, HintText = Texts.Ids.NobleKitFullReplaceHint)]
    [SettingPropertyGroup(GroupAiWanderersEquipment, GroupOrder = 3)]
    public bool NobleKitFullReplace { get; set; } = ModConfiguration.NobleKitFullReplaceDefault;

    [SettingPropertyBool(Texts.Ids.DressNewWanderers, Order = 8, RequireRestart = false, HintText = Texts.Ids.DressNewWanderersHint)]
    [SettingPropertyGroup(GroupAiWanderersEquipment, GroupOrder = 3)]
    public bool DressNewWanderers { get; set; } = ModConfiguration.DressNewWanderersDefault;

    [SettingPropertyBool(Texts.Ids.EnableAiPartyRoles, Order = 0, RequireRestart = false, HintText = Texts.Ids.EnableAiPartyRolesHint)]
    [SettingPropertyGroup(GroupAiPartyRoles, GroupOrder = 4)]
    public bool EnableAiPartyRoles { get; set; } = ModConfiguration.EnableAiPartyRolesDefault;

    [SettingPropertyBool(Texts.Ids.AiRolesAssignOnJoin, Order = 1, RequireRestart = false, HintText = Texts.Ids.AiRolesAssignOnJoinHint)]
    [SettingPropertyGroup(GroupAiPartyRoles, GroupOrder = 4)]
    public bool AiRolesAssignOnJoin { get; set; } = ModConfiguration.AiRolesAssignOnJoinDefault;

    [SettingPropertyInteger(Texts.Ids.AiRolesReassignIntervalDays, ModConfiguration.AiRolesReassignIntervalDaysMin, ModConfiguration.AiRolesReassignIntervalDaysMax, DaysFormat, Order = 2, RequireRestart = false, HintText = Texts.Ids.AiRolesReassignIntervalDaysHint)]
    [SettingPropertyGroup(GroupAiPartyRoles, GroupOrder = 4)]
    public int AiRolesReassignIntervalDays { get; set; } = ModConfiguration.AiRolesReassignIntervalDaysDefault;

    [SettingPropertyInteger(Texts.Ids.AiRolesMinSkill, ModConfiguration.AiRolesMinSkillMin, ModConfiguration.AiRolesMinSkillMax, WholeNumberFormat, Order = 3, RequireRestart = false, HintText = Texts.Ids.AiRolesMinSkillHint)]
    [SettingPropertyGroup(GroupAiPartyRoles, GroupOrder = 4)]
    public int AiRolesMinSkill { get; set; } = ModConfiguration.AiRolesMinSkillDefault;

    [SettingPropertyBool(Texts.Ids.AiRolesAllowNobles, Order = 4, RequireRestart = false, HintText = Texts.Ids.AiRolesAllowNoblesHint)]
    [SettingPropertyGroup(GroupAiPartyRoles, GroupOrder = 4)]
    public bool AiRolesAllowNobles { get; set; } = ModConfiguration.AiRolesAllowNoblesDefault;

    [SettingPropertyBool(Texts.Ids.PreferRoleWanderers, Order = 5, RequireRestart = false, HintText = Texts.Ids.PreferRoleWanderersHint)]
    [SettingPropertyGroup(GroupAiPartyRoles, GroupOrder = 4)]
    public bool PreferRoleWanderers { get; set; } = ModConfiguration.PreferRoleWanderersDefault;

    [SettingPropertyFloatingInteger(Texts.Ids.RoleHireChanceMultiplier, ModConfiguration.RoleHireChanceMultiplierMin, ModConfiguration.RoleHireChanceMultiplierMax, OneDecimalFormat, Order = 6, RequireRestart = false, HintText = Texts.Ids.RoleHireChanceMultiplierHint)]
    [SettingPropertyGroup(GroupAiPartyRoles, GroupOrder = 4)]
    public float RoleHireChanceMultiplier { get; set; } = ModConfiguration.RoleHireChanceMultiplierDefault;

    [SettingPropertyBool(Texts.Ids.NoblesParty, Order = 5, RequireRestart = false, HintText = Texts.Ids.NoblesPartyHint)]
    [SettingPropertyGroup(GroupAiNobles, GroupOrder = 4)]
    public bool NoblesParty { get; set; } = ModConfiguration.NoblesPartyDefault;

    [SettingPropertyBool(Texts.Ids.NoblesPartyLimit, Order = 6, RequireRestart = false, HintText = Texts.Ids.NoblesPartyLimitHint)]
    [SettingPropertyGroup(GroupAiNobles, GroupOrder = 4)]
    public bool NoblesPartyLimit { get; set; } = ModConfiguration.NoblesPartyLimitDefault;

    [SettingPropertyFloatingInteger(Texts.Ids.NoblesPartyChance, ModConfiguration.NoblesPartyChanceMin, ModConfiguration.NoblesPartyChanceMax, PercentFormat, Order = 7, RequireRestart = false, HintText = Texts.Ids.NoblesPartyChanceHint)]
    [SettingPropertyGroup(GroupAiNobles, GroupOrder = 4)]
    public float NoblesPartyChance { get; set; } = ModConfiguration.NoblesPartyChanceDefault;

    [SettingPropertyInteger(Texts.Ids.NoblesMaxPerParty, ModConfiguration.NoblesMaxPerPartyMin, ModConfiguration.NoblesMaxPerPartyMax, WholeNumberFormat, Order = 8, RequireRestart = false, HintText = Texts.Ids.NoblesMaxPerPartyHint)]
    [SettingPropertyGroup(GroupAiNobles, GroupOrder = 4)]
    public int NoblesMaxPerParty { get; set; } = ModConfiguration.NoblesMaxPerPartyDefault;

    [SettingPropertyDropdown(Texts.Ids.NoblesWhichPartyMode, Order = 9, RequireRestart = false, HintText = Texts.Ids.NoblesWhichPartyModeHint)]
    [SettingPropertyGroup(GroupAiNobles, GroupOrder = 4)]
    public Dropdown<string> NoblesWhichPartyMode { get; set; } = PartyModeDropdown(ModConfiguration.NoblesWhichPartyDefault);

    [SettingPropertyFloatingInteger(Texts.Ids.NoblesVisitJoinChance, ModConfiguration.NoblesVisitJoinChanceMin, ModConfiguration.NoblesVisitJoinChanceMax, PercentFormat, Order = 10, RequireRestart = false, HintText = Texts.Ids.NoblesVisitJoinChanceHint)]
    [SettingPropertyGroup(GroupAiNobles, GroupOrder = 4)]
    public float NoblesVisitJoinChance { get; set; } = ModConfiguration.NoblesVisitJoinChanceDefault;

    [SettingPropertyDropdown(Texts.Ids.NoblesPartySwapMode, Order = 11, RequireRestart = false, HintText = Texts.Ids.NoblesPartySwapModeHint)]
    [SettingPropertyGroup(GroupAiNobles, GroupOrder = 4)]
    public Dropdown<string> NoblesPartySwapMode { get; set; } = SwapModeDropdown(ModConfiguration.NoblesPartySwapDefault);

    [SettingPropertyBool(Texts.Ids.NoblesRoamTownCenter, Order = 12, RequireRestart = false, HintText = Texts.Ids.NoblesRoamTownCenterHint)]
    [SettingPropertyGroup(GroupAiNobles, GroupOrder = 4)]
    public bool NoblesRoamTownCenter { get; set; } = ModConfiguration.NoblesRoamTownCenterDefault;

    [SettingPropertyFloatingInteger(Texts.Ids.NobleRoamChance, ModConfiguration.NobleRoamChanceMin, ModConfiguration.NobleRoamChanceMax, PercentFormat, Order = 13, RequireRestart = false, HintText = Texts.Ids.NobleRoamChanceHint)]
    [SettingPropertyGroup(GroupAiNobles, GroupOrder = 4)]
    public float NobleRoamChance { get; set; } = ModConfiguration.NobleRoamChanceDefault;

    [SettingPropertyInteger(Texts.Ids.MaxRoamingNobles, ModConfiguration.MaxRoamingNoblesMin, ModConfiguration.MaxRoamingNoblesMax, WholeNumberFormat, Order = 14, RequireRestart = false, HintText = Texts.Ids.MaxRoamingNoblesHint)]
    [SettingPropertyGroup(GroupAiNobles, GroupOrder = 4)]
    public int MaxRoamingNobles { get; set; } = ModConfiguration.MaxRoamingNoblesDefault;

    [SettingPropertyDropdown(Texts.Ids.NoblesPartyLeaveMode, Order = 0, RequireRestart = false, HintText = Texts.Ids.NoblesPartyLeaveModeHint)]
    [SettingPropertyGroup(GroupAiNoblesLeave, GroupOrder = 5)]
    public Dropdown<string> NoblesPartyLeaveMode { get; set; } = LeaveModeDropdown(ModConfiguration.NoblesPartyLeaveDefault);

    [SettingPropertyFloatingInteger(Texts.Ids.NoblesPartyLeaveConsider, ModConfiguration.NoblesPartyLeaveConsiderMin, ModConfiguration.NoblesPartyLeaveConsiderMax, PercentFormat, Order = 1, RequireRestart = false, HintText = Texts.Ids.NoblesPartyLeaveConsiderHint)]
    [SettingPropertyGroup(GroupAiNoblesLeave, GroupOrder = 5)]
    public float NoblesPartyLeaveConsider { get; set; } = ModConfiguration.NoblesPartyLeaveConsiderDefault;

    [SettingPropertyFloatingInteger(Texts.Ids.NoblesPartyLeaveChance, ModConfiguration.NoblesPartyLeaveChanceMin, ModConfiguration.NoblesPartyLeaveChanceMax, PercentFormat, Order = 2, RequireRestart = false, HintText = Texts.Ids.NoblesPartyLeaveChanceHint)]
    [SettingPropertyGroup(GroupAiNoblesLeave, GroupOrder = 5)]
    public float NoblesPartyLeaveChance { get; set; } = ModConfiguration.NoblesPartyLeaveChanceDefault;

    [SettingPropertyBool(Texts.Ids.NoblesPartyPregnant, Order = 0, RequireRestart = false, HintText = Texts.Ids.NoblesPartyPregnantHint)]
    [SettingPropertyGroup(GroupAiNoblesFilters, GroupOrder = 6)]
    public bool NoblesPartyPregnant { get; set; } = ModConfiguration.NoblesPartyPregnantDefault;

    [SettingPropertyDropdown(Texts.Ids.PartyGenderNobleMode, Order = 1, RequireRestart = false, HintText = Texts.Ids.PartyGenderNobleModeHint)]
    [SettingPropertyGroup(GroupAiNoblesFilters, GroupOrder = 6)]
    public Dropdown<string> PartyGenderNobleMode { get; set; } = GenderFilterDropdown(ModConfiguration.PartyGenderNobleDefault);

    [SettingPropertyBool(Texts.Ids.TavernSpawn, Order = 0, RequireRestart = false, HintText = Texts.Ids.TavernSpawnHint)]
    [SettingPropertyGroup(GroupTavernSpawns, GroupOrder = 7)]
    public bool TavernSpawn { get; set; } = ModConfiguration.TavernSpawnDefault;

    [SettingPropertyInteger(Texts.Ids.MinTavernWanderers, ModConfiguration.MinTavernWanderersMin, ModConfiguration.MinTavernWanderersMax, WholeNumberFormat, Order = 1, RequireRestart = false, HintText = Texts.Ids.MinTavernWanderersHint)]
    [SettingPropertyGroup(GroupTavernSpawns, GroupOrder = 7)]
    public int MinTavernWanderers { get; set; } = ModConfiguration.MinTavernWanderersDefault;

    [SettingPropertyInteger(Texts.Ids.MaxTavernWanderers, ModConfiguration.MaxTavernWanderersMin, ModConfiguration.MaxTavernWanderersMax, WholeNumberFormat, Order = 2, RequireRestart = false, HintText = Texts.Ids.MaxTavernWanderersHint)]
    [SettingPropertyGroup(GroupTavernSpawns, GroupOrder = 7)]
    public int MaxTavernWanderers { get; set; } = ModConfiguration.MaxTavernWanderersDefault;

    [SettingPropertyBool(Texts.Ids.TavernCultureMatch, Order = 3, RequireRestart = false, HintText = Texts.Ids.TavernCultureMatchHint)]
    [SettingPropertyGroup(GroupTavernSpawns, GroupOrder = 7)]
    public bool TavernCultureMatch { get; set; } = ModConfiguration.TavernCultureMatchDefault;

    [SettingPropertyBool(Texts.Ids.TavernUniqueWanderers, Order = 4, RequireRestart = false, HintText = Texts.Ids.TavernUniqueWanderersHint)]
    [SettingPropertyGroup(GroupTavernSpawns, GroupOrder = 7)]
    public bool TavernUniqueWanderers { get; set; } = ModConfiguration.TavernUniqueWanderersDefault;

    [SettingPropertyButton(Texts.Ids.RefreshWanderers, Content = Texts.Ids.RefreshWanderersButton, Order = 5, RequireRestart = false, HintText = Texts.Ids.RefreshWanderersHint)]
    [SettingPropertyGroup(GroupTavernSpawns, GroupOrder = 7)]
    public Action? RefreshWanderers { get; set; }

    [SettingPropertyBool(Texts.Ids.WanderersRoamTownCenter, Order = 6, RequireRestart = false, HintText = Texts.Ids.WanderersRoamTownCenterHint)]
    [SettingPropertyGroup(GroupTavernSpawns, GroupOrder = 7)]
    public bool WanderersRoamTownCenter { get; set; } = ModConfiguration.WanderersRoamTownCenterDefault;

    [SettingPropertyBool(Texts.Ids.KeepMetWanderers, Order = 7, RequireRestart = false, HintText = Texts.Ids.KeepMetWanderersHint)]
    [SettingPropertyGroup(GroupTavernSpawns, GroupOrder = 7)]
    public bool KeepMetWanderers { get; set; } = ModConfiguration.KeepMetWanderersDefault;

    [SettingPropertyBool(Texts.Ids.WandererContinuity, Order = 8, RequireRestart = false, HintText = Texts.Ids.WandererContinuityHint)]
    [SettingPropertyGroup(GroupTavernSpawns, GroupOrder = 7)]
    public bool WandererContinuity { get; set; } = ModConfiguration.WandererContinuityDefault;

    [SettingPropertyInteger(Texts.Ids.YearlyNewWanderers, ModConfiguration.YearlyNewWanderersMin, ModConfiguration.YearlyNewWanderersMax, WholeNumberFormat, Order = 9, RequireRestart = false, HintText = Texts.Ids.YearlyNewWanderersHint)]
    [SettingPropertyGroup(GroupTavernSpawns, GroupOrder = 7)]
    public int YearlyNewWanderers { get; set; } = ModConfiguration.YearlyNewWanderersDefault;

    [SettingPropertyBool(Texts.Ids.EnableCompanions, Order = 0, RequireRestart = false, HintText = Texts.Ids.EnableCompanionsHint)]
    [SettingPropertyGroup(GroupPlayer, GroupOrder = 8)]
    public bool EnableCompanions { get; set; } = ModConfiguration.EnableCompanionsDefault;

    [SettingPropertyInteger(Texts.Ids.MaxCompanions, ModConfiguration.MaxCompanionsMin, ModConfiguration.MaxCompanionsMax, WholeNumberFormat, Order = 1, RequireRestart = false, HintText = Texts.Ids.MaxCompanionsHint)]
    [SettingPropertyGroup(GroupPlayer, GroupOrder = 8)]
    public int MaxCompanions { get; set; } = ModConfiguration.MaxCompanionsDefault;

    [SettingPropertyInteger(Texts.Ids.MaxCompanionsTier, ModConfiguration.MaxCompanionsTierMin, ModConfiguration.MaxCompanionsTierMax, WholeNumberFormat, Order = 2, RequireRestart = false, HintText = Texts.Ids.MaxCompanionsTierHint)]
    [SettingPropertyGroup(GroupPlayer, GroupOrder = 8)]
    public int MaxCompanionsTier { get; set; } = ModConfiguration.MaxCompanionsTierDefault;

    [SettingPropertyFloatingInteger(Texts.Ids.PlayerCostMultiplier, ModConfiguration.PlayerCostMultiplierMin, ModConfiguration.PlayerCostMultiplierMax, OneDecimalFormat, Order = 3, RequireRestart = false, HintText = Texts.Ids.PlayerCostMultiplierHint)]
    [SettingPropertyGroup(GroupPlayer, GroupOrder = 8)]
    public float PlayerCostMultiplier { get; set; } = ModConfiguration.PlayerCostMultiplierDefault;

    [SettingPropertyBool(Texts.Ids.CompanionTransfer, Order = 4, RequireRestart = false, HintText = Texts.Ids.CompanionTransferHint)]
    [SettingPropertyGroup(GroupPlayer, GroupOrder = 8)]
    public bool CompanionTransfer { get; set; } = ModConfiguration.CompanionTransferDefault;

    [SettingPropertyBool(Texts.Ids.FollowersEnterLordsHall, Order = 5, RequireRestart = false, HintText = Texts.Ids.FollowersEnterLordsHallHint)]
    [SettingPropertyGroup(GroupPlayer, GroupOrder = 8)]
    public bool FollowersEnterLordsHall { get; set; } = ModConfiguration.FollowersEnterLordsHallDefault;

    [SettingPropertyBool(Texts.Ids.EnableMakeFamilyDialogues, Order = 0, RequireRestart = false, HintText = Texts.Ids.EnableMakeFamilyDialoguesHint)]
    [SettingPropertyGroup(GroupPlayerDialogues, GroupOrder = 9)]
    public bool EnableMakeFamilyDialogues { get; set; } = ModConfiguration.EnableMakeFamilyDialoguesDefault;

    [SettingPropertyBool(Texts.Ids.EnableMakeNobleDialogue, Order = 1, RequireRestart = false, HintText = Texts.Ids.EnableMakeNobleDialogueHint)]
    [SettingPropertyGroup(GroupPlayerDialogues, GroupOrder = 9)]
    public bool EnableMakeNobleDialogue { get; set; } = ModConfiguration.EnableMakeNobleDialogueDefault;

    [SettingPropertyBool(Texts.Ids.EnableHeroXpMultipliers, Order = 0, RequireRestart = false, HintText = Texts.Ids.EnableHeroXpMultipliersHint)]
    [SettingPropertyGroup(GroupHeroExperience, GroupOrder = 10)]
    public bool EnableHeroXpMultipliers { get; set; } = ModConfiguration.EnableHeroXpMultipliersDefault;

    [SettingPropertyFloatingInteger(Texts.Ids.XpPlayer, ModConfiguration.XpPlayerMin, ModConfiguration.XpPlayerMax, OneDecimalFormat, Order = 1, RequireRestart = false, HintText = Texts.Ids.XpPlayerHint)]
    [SettingPropertyGroup(GroupHeroExperience, GroupOrder = 10)]
    public float XpPlayer { get; set; } = ModConfiguration.XpPlayerDefault;

    [SettingPropertyFloatingInteger(Texts.Ids.XpPlayerClanCompanions, ModConfiguration.XpPlayerClanCompanionsMin, ModConfiguration.XpPlayerClanCompanionsMax, OneDecimalFormat, Order = 2, RequireRestart = false, HintText = Texts.Ids.XpPlayerClanCompanionsHint)]
    [SettingPropertyGroup(GroupHeroExperience, GroupOrder = 10)]
    public float XpPlayerClanCompanions { get; set; } = ModConfiguration.XpPlayerClanCompanionsDefault;

    [SettingPropertyFloatingInteger(Texts.Ids.XpPlayerClanNobles, ModConfiguration.XpPlayerClanNoblesMin, ModConfiguration.XpPlayerClanNoblesMax, OneDecimalFormat, Order = 3, RequireRestart = false, HintText = Texts.Ids.XpPlayerClanNoblesHint)]
    [SettingPropertyGroup(GroupHeroExperience, GroupOrder = 10)]
    public float XpPlayerClanNobles { get; set; } = ModConfiguration.XpPlayerClanNoblesDefault;

    [SettingPropertyFloatingInteger(Texts.Ids.XpAiLords, ModConfiguration.XpAiLordsMin, ModConfiguration.XpAiLordsMax, OneDecimalFormat, Order = 4, RequireRestart = false, HintText = Texts.Ids.XpAiLordsHint)]
    [SettingPropertyGroup(GroupHeroExperience, GroupOrder = 10)]
    public float XpAiLords { get; set; } = ModConfiguration.XpAiLordsDefault;

    [SettingPropertyFloatingInteger(Texts.Ids.XpAiWanderers, ModConfiguration.XpAiWanderersMin, ModConfiguration.XpAiWanderersMax, OneDecimalFormat, Order = 5, RequireRestart = false, HintText = Texts.Ids.XpAiWanderersHint)]
    [SettingPropertyGroup(GroupHeroExperience, GroupOrder = 10)]
    public float XpAiWanderers { get; set; } = ModConfiguration.XpAiWanderersDefault;

    [SettingPropertyFloatingInteger(Texts.Ids.XpMercenaries, ModConfiguration.XpMercenariesMin, ModConfiguration.XpMercenariesMax, OneDecimalFormat, Order = 6, RequireRestart = false, HintText = Texts.Ids.XpMercenariesHint)]
    [SettingPropertyGroup(GroupHeroExperience, GroupOrder = 10)]
    public float XpMercenaries { get; set; } = ModConfiguration.XpMercenariesDefault;

    [SettingPropertyBool(Texts.Ids.EnableWandererDevelopment, Order = 0, RequireRestart = false, HintText = Texts.Ids.EnableWandererDevelopmentHint)]
    [SettingPropertyGroup(GroupWandererDevelopment, GroupOrder = 11)]
    public bool EnableWandererDevelopment { get; set; } = ModConfiguration.EnableWandererDevelopmentDefault;

    [SettingPropertyInteger(Texts.Ids.WandererMinAge, ModConfiguration.WandererMinAgeMin, ModConfiguration.WandererMinAgeMax, WholeNumberFormat, Order = 1, RequireRestart = false, HintText = Texts.Ids.WandererMinAgeHint)]
    [SettingPropertyGroup(GroupWandererDevelopment, GroupOrder = 11)]
    public int WandererMinAge { get; set; } = ModConfiguration.WandererMinAgeDefault;

    [SettingPropertyInteger(Texts.Ids.WandererMaxAge, ModConfiguration.WandererMaxAgeMin, ModConfiguration.WandererMaxAgeMax, WholeNumberFormat, Order = 2, RequireRestart = false, HintText = Texts.Ids.WandererMaxAgeHint)]
    [SettingPropertyGroup(GroupWandererDevelopment, GroupOrder = 11)]
    public int WandererMaxAge { get; set; } = ModConfiguration.WandererMaxAgeDefault;

    [SettingPropertyInteger(Texts.Ids.WandererPrimarySkillBonus, ModConfiguration.WandererPrimarySkillBonusMin, ModConfiguration.WandererPrimarySkillBonusMax, WholeNumberFormat, Order = 3, RequireRestart = false, HintText = Texts.Ids.WandererPrimarySkillBonusHint)]
    [SettingPropertyGroup(GroupWandererDevelopment, GroupOrder = 11)]
    public int WandererPrimarySkillBonus { get; set; } = ModConfiguration.WandererPrimarySkillBonusDefault;

    [SettingPropertyInteger(Texts.Ids.WandererSecondarySkillBonus, ModConfiguration.WandererSecondarySkillBonusMin, ModConfiguration.WandererSecondarySkillBonusMax, WholeNumberFormat, Order = 4, RequireRestart = false, HintText = Texts.Ids.WandererSecondarySkillBonusHint)]
    [SettingPropertyGroup(GroupWandererDevelopment, GroupOrder = 11)]
    public int WandererSecondarySkillBonus { get; set; } = ModConfiguration.WandererSecondarySkillBonusDefault;

    [SettingPropertyInteger(Texts.Ids.WandererSkillCap, ModConfiguration.WandererSkillCapMin, ModConfiguration.WandererSkillCapMax, WholeNumberFormat, Order = 5, RequireRestart = false, HintText = Texts.Ids.WandererSkillCapHint)]
    [SettingPropertyGroup(GroupWandererDevelopment, GroupOrder = 11)]
    public int WandererSkillCap { get; set; } = ModConfiguration.WandererSkillCapDefault;

    [SettingPropertyBool(Texts.Ids.WandererAgeScaling, Order = 6, RequireRestart = false, HintText = Texts.Ids.WandererAgeScalingHint)]
    [SettingPropertyGroup(GroupWandererDevelopment, GroupOrder = 11)]
    public bool WandererAgeScaling { get; set; } = ModConfiguration.WandererAgeScalingDefault;

    [SettingPropertyBool(Texts.Ids.WandererAutoAttributes, Order = 7, RequireRestart = false, HintText = Texts.Ids.WandererAutoAttributesHint)]
    [SettingPropertyGroup(GroupWandererDevelopment, GroupOrder = 11)]
    public bool WandererAutoAttributes { get; set; } = ModConfiguration.WandererAutoAttributesDefault;

    [SettingPropertyBool(Texts.Ids.RecruitBEVillageWanderers, Order = 0, RequireRestart = false, HintText = Texts.Ids.RecruitBEVillageWanderersHint)]
    [SettingPropertyGroup(GroupCompatibility, GroupOrder = 12)]
    public bool RecruitBEVillageWanderers { get; set; } = ModConfiguration.RecruitBEVillageWanderersDefault;

    [SettingPropertyInteger(Texts.Ids.MaxTotalWanderers, ModConfiguration.MaxTotalWanderersMin, ModConfiguration.MaxTotalWanderersMax, WholeNumberFormat, Order = 0, RequireRestart = false, HintText = Texts.Ids.MaxTotalWanderersHint)]
    [SettingPropertyGroup(GroupCleanupTools, GroupOrder = 13)]
    public int MaxTotalWanderers { get; set; } = ModConfiguration.MaxTotalWanderersDefault;

    [SettingPropertyBool(Texts.Ids.AllClans, Order = 1, RequireRestart = false, HintText = Texts.Ids.AllClansHint)]
    [SettingPropertyGroup(GroupCleanupTools, GroupOrder = 13)]
    public bool AllClans { get; set; } = ModConfiguration.AllClansDefault;

    [SettingPropertyButton(Texts.Ids.ClearWanderers, Content = Texts.Ids.ClearWanderersButton, Order = 2, RequireRestart = false, HintText = Texts.Ids.ClearWanderersHint)]
    [SettingPropertyGroup(GroupCleanupTools, GroupOrder = 13)]
    public Action? ClearWanderers { get; set; }

    // "Technical settings" is always the last group and "Logging for debugging" its last entry.
    [SettingPropertyBool(Texts.Ids.LoggingEnabled, Order = 0, RequireRestart = false, HintText = Texts.Ids.LoggingEnabledHint)]
    [SettingPropertyGroup(GroupTechnical, GroupOrder = 14)]
    public bool LoggingEnabled { get; set; } = ModConfiguration.LoggingEnabledDefault;
}
