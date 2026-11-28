using System;

namespace WanderersInParties.Data;

// Shape of ModConfiguration.xml and the only place where defaults and ranges live (MCMSettings uses them too).
// One section per MCM group, same names, same order.
public class ModConfiguration
{
    public const bool OnlyClanLeadersCanHireWanderersDefault = false;
    public const float RecruitmentProbabilityDefault = 0.15f;
    public const float RecruitmentProbabilityMin = 0.0f;
    public const float RecruitmentProbabilityMax = 1.0f;
    public const float CostMultiplierDefault = 1.0f;
    public const float CostMultiplierMin = 0.0f;
    public const float CostMultiplierMax = 10.0f;
    public const bool SameCultureDefault = false;
    public const bool ShowRecruitmentMessagesDefault = true;
    public const int MaxWanderersClanDefault = 2;
    public const int MaxWanderersClanMin = 0;
    public const int MaxWanderersClanMax = 100;
    public const int MaxWanderersClanTierDefault = 2;
    public const int MaxWanderersClanTierMin = 0;
    public const int MaxWanderersClanTierMax = 100;
    public const PartyMode WhichPartyDefault = PartyMode.HiringParty;
    public const bool FireNoPartyDefault = false;
    public const int StartingWanderersPerPartyDefault = 2;
    public const int StartingWanderersPerPartyMin = 0;
    public const int StartingWanderersPerPartyMax = 20;
    public const bool StartingWanderersLeaderOnlyDefault = false;
    public const bool PartyPregnantDefault = false;
    public const GenderFilter PartyGenderWandererDefault = GenderFilter.Any;
    public const float PromotionChanceDefault = 0.02f;
    public const float PromotionChanceMin = 0.0f;
    public const float PromotionChanceMax = 1.0f;
    public const bool PromoteSameCultureDefault = false;
    public const bool ChangeNameDefault = true;
    public const int NoblesPerClanDefault = 14;
    public const int NoblesPerClanMin = 0;
    public const int NoblesPerClanMax = 100;
    public const int NoblesPerClanTierDefault = 2;
    public const int NoblesPerClanTierMin = 0;
    public const int NoblesPerClanTierMax = 100;
    public const bool SaveClanDefault = false;
    public const float FiringChanceDefault = 0.01f;
    public const float FiringChanceMin = 0.0f;
    public const float FiringChanceMax = 1.0f;
    public const bool ShowFiringMessagesDefault = true;
    public const bool TroopKitDefault = false;
    public const float BuyChancePerPieceDefault = 0.2f;
    public const float BuyChancePerPieceMin = 0.0f;
    public const float BuyChancePerPieceMax = 1.0f;
    public const float UpgradeChancePerPieceDefault = 0.1f;
    public const float UpgradeChancePerPieceMin = 0.0f;
    public const float UpgradeChancePerPieceMax = 1.0f;
    public const float MinValueDefault = 0.02f;
    public const float MinValueMin = 0.0f;
    public const float MinValueMax = 1.0f;
    public const float MaxValueDefault = 0.25f;
    public const float MaxValueMin = 0.0f;
    public const float MaxValueMax = 1.0f;
    public const float ItemCostMultiplierDefault = 1.0f;
    public const float ItemCostMultiplierMin = 0.0f;
    public const float ItemCostMultiplierMax = 10.0f;
    public const bool RespectCultureDefault = true;
    public const bool NobleKitFullReplaceDefault = true;
    public const bool DressNewWanderersDefault = true;
    public const bool EnableAiPartyRolesDefault = true;
    public const bool AiRolesAssignOnJoinDefault = true;
    public const int AiRolesReassignIntervalDaysDefault = 1;
    public const int AiRolesReassignIntervalDaysMin = 0;
    public const int AiRolesReassignIntervalDaysMax = 30;
    public const int AiRolesMinSkillDefault = 0;
    public const int AiRolesMinSkillMin = 0;
    public const int AiRolesMinSkillMax = 300;
    public const bool AiRolesAllowNoblesDefault = true;
    public const bool PreferRoleWanderersDefault = true;
    public const float RoleHireChanceMultiplierDefault = 2.0f;
    public const float RoleHireChanceMultiplierMin = 1.0f;
    public const float RoleHireChanceMultiplierMax = 5.0f;
    public const bool NoblesPartyDefault = true;
    public const bool NoblesPartyLimitDefault = false;
    public const float NoblesPartyChanceDefault = 0.02f;
    public const float NoblesPartyChanceMin = 0.0f;
    public const float NoblesPartyChanceMax = 1.0f;
    public const int NoblesMaxPerPartyDefault = 0;
    public const int NoblesMaxPerPartyMin = 0;
    public const int NoblesMaxPerPartyMax = 20;
    public const PartyMode NoblesWhichPartyDefault = PartyMode.HiringParty;
    public const float NoblesVisitJoinChanceDefault = 0.5f;
    public const float NoblesVisitJoinChanceMin = 0.0f;
    public const float NoblesVisitJoinChanceMax = 1.0f;
    public const SwapMode NoblesPartySwapDefault = SwapMode.CommandThenAge;
    public const bool NoblesRoamTownCenterDefault = true;
    public const float NobleRoamChanceDefault = 0.25f;
    public const float NobleRoamChanceMin = 0.0f;
    public const float NobleRoamChanceMax = 1.0f;
    public const int MaxRoamingNoblesDefault = 3;
    public const int MaxRoamingNoblesMin = 1;
    public const int MaxRoamingNoblesMax = 20;
    public const LeaveMode NoblesPartyLeaveDefault = LeaveMode.NoFreeNoblesOrBetterCandidate;
    public const float NoblesPartyLeaveConsiderDefault = 0.0f;
    public const float NoblesPartyLeaveConsiderMin = 0.0f;
    public const float NoblesPartyLeaveConsiderMax = 1.0f;
    public const float NoblesPartyLeaveChanceDefault = 0.01f;
    public const float NoblesPartyLeaveChanceMin = 0.0f;
    public const float NoblesPartyLeaveChanceMax = 1.0f;
    public const bool NoblesPartyPregnantDefault = false;
    public const GenderFilter PartyGenderNobleDefault = GenderFilter.Any;
    public const bool TavernSpawnDefault = true;
    public const int MinTavernWanderersDefault = 3;
    public const int MinTavernWanderersMin = 0;
    public const int MinTavernWanderersMax = 100;
    public const int MaxTavernWanderersDefault = 6;
    public const int MaxTavernWanderersMin = 0;
    public const int MaxTavernWanderersMax = 200;
    public const bool TavernCultureMatchDefault = true;
    public const bool TavernUniqueWanderersDefault = false;
    public const bool WanderersRoamTownCenterDefault = true;
    public const bool KeepMetWanderersDefault = true;
    public const bool WandererContinuityDefault = true;
    public const int YearlyNewWanderersDefault = 5;
    public const int YearlyNewWanderersMin = 0;
    public const int YearlyNewWanderersMax = 100;
    public const bool EnableCompanionsDefault = true;
    public const int MaxCompanionsDefault = 3;
    public const int MaxCompanionsMin = 0;
    public const int MaxCompanionsMax = 100;
    public const int MaxCompanionsTierDefault = 1;
    public const int MaxCompanionsTierMin = 0;
    public const int MaxCompanionsTierMax = 100;
    public const float PlayerCostMultiplierDefault = 1.0f;
    public const float PlayerCostMultiplierMin = 0.0f;
    public const float PlayerCostMultiplierMax = 10.0f;
    public const bool CompanionTransferDefault = true;
    public const bool FollowersEnterLordsHallDefault = true;
    public const bool EnableMakeFamilyDialoguesDefault = true;
    public const bool EnableMakeNobleDialogueDefault = true;
    public const bool EnableHeroXpMultipliersDefault = false;
    public const float XpPlayerDefault = 1.0f;
    public const float XpPlayerMin = 0.1f;
    public const float XpPlayerMax = 10.0f;
    public const float XpPlayerClanCompanionsDefault = 1.0f;
    public const float XpPlayerClanCompanionsMin = 0.1f;
    public const float XpPlayerClanCompanionsMax = 10.0f;
    public const float XpPlayerClanNoblesDefault = 1.0f;
    public const float XpPlayerClanNoblesMin = 0.1f;
    public const float XpPlayerClanNoblesMax = 10.0f;
    public const float XpAiLordsDefault = 1.0f;
    public const float XpAiLordsMin = 0.1f;
    public const float XpAiLordsMax = 10.0f;
    public const float XpAiWanderersDefault = 1.0f;
    public const float XpAiWanderersMin = 0.1f;
    public const float XpAiWanderersMax = 10.0f;
    public const float XpMercenariesDefault = 1.0f;
    public const float XpMercenariesMin = 0.1f;
    public const float XpMercenariesMax = 10.0f;
    public const bool EnableWandererDevelopmentDefault = true;
    public const int WandererMinAgeDefault = 22;
    public const int WandererMinAgeMin = 18;
    public const int WandererMinAgeMax = 60;
    public const int WandererMaxAgeDefault = 38;
    public const int WandererMaxAgeMin = 18;
    public const int WandererMaxAgeMax = 60;
    public const int WandererPrimarySkillBonusDefault = 30;
    public const int WandererPrimarySkillBonusMin = 0;
    public const int WandererPrimarySkillBonusMax = 100;
    public const int WandererSecondarySkillBonusDefault = 15;
    public const int WandererSecondarySkillBonusMin = 0;
    public const int WandererSecondarySkillBonusMax = 100;
    public const int WandererSkillCapDefault = 200;
    public const int WandererSkillCapMin = 50;
    public const int WandererSkillCapMax = 300;
    public const bool WandererAgeScalingDefault = true;
    public const bool WandererAutoAttributesDefault = true;
    public const bool RecruitBEVillageWanderersDefault = true;
    public const int MaxTotalWanderersDefault = 200;
    public const int MaxTotalWanderersMin = 0;
    public const int MaxTotalWanderersMax = 1000;
    public const bool AllClansDefault = false;
    public const bool LoggingEnabledDefault = false;

    public AiWanderersSection AiWanderers { get; set; } = new();

    public AiWanderersFiltersSection AiWanderersFilters { get; set; } = new();

    public AiWanderersPromotionSection AiWanderersPromotion { get; set; } = new();

    public AiWanderersEquipmentSection AiWanderersEquipment { get; set; } = new();

    public AiPartyRolesSection AiPartyRoles { get; set; } = new();

    public AiNoblesSection AiNobles { get; set; } = new();

    public AiNoblesLeaveSection AiNoblesLeave { get; set; } = new();

    public AiNoblesFiltersSection AiNoblesFilters { get; set; } = new();

    public TavernSpawnsSection TavernSpawns { get; set; } = new();

    public PlayerSection Player { get; set; } = new();

    public PlayerDialoguesSection PlayerDialogues { get; set; } = new();

    public HeroExperienceSection HeroExperience { get; set; } = new();

    public WandererDevelopmentSection WandererDevelopment { get; set; } = new();

    public CompatibilitySection Compatibility { get; set; } = new();

    public CleanupToolsSection CleanupTools { get; set; } = new();

    // Always the last section.
    public TechnicalSettingsSection TechnicalSettings { get; set; } = new();

    internal void Clamp()
    {
        AiWanderers.RecruitmentProbability = ClampFloat(AiWanderers.RecruitmentProbability, RecruitmentProbabilityMin, RecruitmentProbabilityMax, RecruitmentProbabilityDefault);
        AiWanderers.CostMultiplier = ClampFloat(AiWanderers.CostMultiplier, CostMultiplierMin, CostMultiplierMax, CostMultiplierDefault);
        AiWanderers.MaxWanderersClan = Math.Min(Math.Max(AiWanderers.MaxWanderersClan, MaxWanderersClanMin), MaxWanderersClanMax);
        AiWanderers.MaxWanderersClanTier = Math.Min(Math.Max(AiWanderers.MaxWanderersClanTier, MaxWanderersClanTierMin), MaxWanderersClanTierMax);
        if (!Enum.IsDefined(typeof(PartyMode), AiWanderers.WhichParty)) AiWanderers.WhichParty = WhichPartyDefault;
        AiWanderers.StartingWanderersPerParty = Math.Min(Math.Max(AiWanderers.StartingWanderersPerParty, StartingWanderersPerPartyMin), StartingWanderersPerPartyMax);
        if (!Enum.IsDefined(typeof(GenderFilter), AiWanderersFilters.PartyGenderWanderer)) AiWanderersFilters.PartyGenderWanderer = PartyGenderWandererDefault;
        AiWanderersPromotion.PromotionChance = ClampFloat(AiWanderersPromotion.PromotionChance, PromotionChanceMin, PromotionChanceMax, PromotionChanceDefault);
        AiWanderersPromotion.NoblesPerClan = Math.Min(Math.Max(AiWanderersPromotion.NoblesPerClan, NoblesPerClanMin), NoblesPerClanMax);
        AiWanderersPromotion.NoblesPerClanTier = Math.Min(Math.Max(AiWanderersPromotion.NoblesPerClanTier, NoblesPerClanTierMin), NoblesPerClanTierMax);
        AiWanderersPromotion.FiringChance = ClampFloat(AiWanderersPromotion.FiringChance, FiringChanceMin, FiringChanceMax, FiringChanceDefault);
        AiWanderersEquipment.BuyChancePerPiece = ClampFloat(AiWanderersEquipment.BuyChancePerPiece, BuyChancePerPieceMin, BuyChancePerPieceMax, BuyChancePerPieceDefault);
        AiWanderersEquipment.UpgradeChancePerPiece = ClampFloat(AiWanderersEquipment.UpgradeChancePerPiece, UpgradeChancePerPieceMin, UpgradeChancePerPieceMax, UpgradeChancePerPieceDefault);
        AiWanderersEquipment.MinValue = ClampFloat(AiWanderersEquipment.MinValue, MinValueMin, MinValueMax, MinValueDefault);
        AiWanderersEquipment.MaxValue = ClampFloat(AiWanderersEquipment.MaxValue, MaxValueMin, MaxValueMax, MaxValueDefault);
        AiWanderersEquipment.ItemCostMultiplier = ClampFloat(AiWanderersEquipment.ItemCostMultiplier, ItemCostMultiplierMin, ItemCostMultiplierMax, ItemCostMultiplierDefault);
        AiPartyRoles.AiRolesReassignIntervalDays = Math.Min(Math.Max(AiPartyRoles.AiRolesReassignIntervalDays, AiRolesReassignIntervalDaysMin), AiRolesReassignIntervalDaysMax);
        AiPartyRoles.AiRolesMinSkill = Math.Min(Math.Max(AiPartyRoles.AiRolesMinSkill, AiRolesMinSkillMin), AiRolesMinSkillMax);
        AiPartyRoles.RoleHireChanceMultiplier = ClampFloat(AiPartyRoles.RoleHireChanceMultiplier, RoleHireChanceMultiplierMin, RoleHireChanceMultiplierMax, RoleHireChanceMultiplierDefault);
        AiNobles.NoblesPartyChance = ClampFloat(AiNobles.NoblesPartyChance, NoblesPartyChanceMin, NoblesPartyChanceMax, NoblesPartyChanceDefault);
        AiNobles.NoblesMaxPerParty = Math.Min(Math.Max(AiNobles.NoblesMaxPerParty, NoblesMaxPerPartyMin), NoblesMaxPerPartyMax);
        if (!Enum.IsDefined(typeof(PartyMode), AiNobles.NoblesWhichParty)) AiNobles.NoblesWhichParty = NoblesWhichPartyDefault;
        AiNobles.NoblesVisitJoinChance = ClampFloat(AiNobles.NoblesVisitJoinChance, NoblesVisitJoinChanceMin, NoblesVisitJoinChanceMax, NoblesVisitJoinChanceDefault);
        if (!Enum.IsDefined(typeof(SwapMode), AiNobles.NoblesPartySwap)) AiNobles.NoblesPartySwap = NoblesPartySwapDefault;
        AiNobles.NobleRoamChance = ClampFloat(AiNobles.NobleRoamChance, NobleRoamChanceMin, NobleRoamChanceMax, NobleRoamChanceDefault);
        AiNobles.MaxRoamingNobles = Math.Min(Math.Max(AiNobles.MaxRoamingNobles, MaxRoamingNoblesMin), MaxRoamingNoblesMax);
        if (!Enum.IsDefined(typeof(LeaveMode), AiNoblesLeave.NoblesPartyLeave)) AiNoblesLeave.NoblesPartyLeave = NoblesPartyLeaveDefault;
        AiNoblesLeave.NoblesPartyLeaveConsider = ClampFloat(AiNoblesLeave.NoblesPartyLeaveConsider, NoblesPartyLeaveConsiderMin, NoblesPartyLeaveConsiderMax, NoblesPartyLeaveConsiderDefault);
        AiNoblesLeave.NoblesPartyLeaveChance = ClampFloat(AiNoblesLeave.NoblesPartyLeaveChance, NoblesPartyLeaveChanceMin, NoblesPartyLeaveChanceMax, NoblesPartyLeaveChanceDefault);
        if (!Enum.IsDefined(typeof(GenderFilter), AiNoblesFilters.PartyGenderNoble)) AiNoblesFilters.PartyGenderNoble = PartyGenderNobleDefault;
        TavernSpawns.MinTavernWanderers = Math.Min(Math.Max(TavernSpawns.MinTavernWanderers, MinTavernWanderersMin), MinTavernWanderersMax);
        TavernSpawns.MaxTavernWanderers = Math.Min(Math.Max(TavernSpawns.MaxTavernWanderers, MaxTavernWanderersMin), MaxTavernWanderersMax);
        TavernSpawns.YearlyNewWanderers = Math.Min(Math.Max(TavernSpawns.YearlyNewWanderers, YearlyNewWanderersMin), YearlyNewWanderersMax);
        Player.MaxCompanions = Math.Min(Math.Max(Player.MaxCompanions, MaxCompanionsMin), MaxCompanionsMax);
        Player.MaxCompanionsTier = Math.Min(Math.Max(Player.MaxCompanionsTier, MaxCompanionsTierMin), MaxCompanionsTierMax);
        Player.PlayerCostMultiplier = ClampFloat(Player.PlayerCostMultiplier, PlayerCostMultiplierMin, PlayerCostMultiplierMax, PlayerCostMultiplierDefault);
        HeroExperience.XpPlayer = ClampFloat(HeroExperience.XpPlayer, XpPlayerMin, XpPlayerMax, XpPlayerDefault);
        HeroExperience.XpPlayerClanCompanions = ClampFloat(HeroExperience.XpPlayerClanCompanions, XpPlayerClanCompanionsMin, XpPlayerClanCompanionsMax, XpPlayerClanCompanionsDefault);
        HeroExperience.XpPlayerClanNobles = ClampFloat(HeroExperience.XpPlayerClanNobles, XpPlayerClanNoblesMin, XpPlayerClanNoblesMax, XpPlayerClanNoblesDefault);
        HeroExperience.XpAiLords = ClampFloat(HeroExperience.XpAiLords, XpAiLordsMin, XpAiLordsMax, XpAiLordsDefault);
        HeroExperience.XpAiWanderers = ClampFloat(HeroExperience.XpAiWanderers, XpAiWanderersMin, XpAiWanderersMax, XpAiWanderersDefault);
        HeroExperience.XpMercenaries = ClampFloat(HeroExperience.XpMercenaries, XpMercenariesMin, XpMercenariesMax, XpMercenariesDefault);
        WandererDevelopment.WandererMinAge = Math.Min(Math.Max(WandererDevelopment.WandererMinAge, WandererMinAgeMin), WandererMinAgeMax);
        WandererDevelopment.WandererMaxAge = Math.Min(Math.Max(WandererDevelopment.WandererMaxAge, WandererMaxAgeMin), WandererMaxAgeMax);
        WandererDevelopment.WandererPrimarySkillBonus = Math.Min(Math.Max(WandererDevelopment.WandererPrimarySkillBonus, WandererPrimarySkillBonusMin), WandererPrimarySkillBonusMax);
        WandererDevelopment.WandererSecondarySkillBonus = Math.Min(Math.Max(WandererDevelopment.WandererSecondarySkillBonus, WandererSecondarySkillBonusMin), WandererSecondarySkillBonusMax);
        WandererDevelopment.WandererSkillCap = Math.Min(Math.Max(WandererDevelopment.WandererSkillCap, WandererSkillCapMin), WandererSkillCapMax);
        CleanupTools.MaxTotalWanderers = Math.Min(Math.Max(CleanupTools.MaxTotalWanderers, MaxTotalWanderersMin), MaxTotalWanderersMax);
    }

    private static float ClampFloat(float value, float min, float max, float fallback) =>
        float.IsNaN(value) ? fallback : Math.Min(Math.Max(value, min), max);

    public class AiWanderersSection
    {
        public bool OnlyClanLeadersCanHireWanderers { get; set; } = OnlyClanLeadersCanHireWanderersDefault;
        public float RecruitmentProbability { get; set; } = RecruitmentProbabilityDefault;
        public float CostMultiplier { get; set; } = CostMultiplierDefault;
        public bool SameCulture { get; set; } = SameCultureDefault;
        public bool ShowRecruitmentMessages { get; set; } = ShowRecruitmentMessagesDefault;
        public int MaxWanderersClan { get; set; } = MaxWanderersClanDefault;
        public int MaxWanderersClanTier { get; set; } = MaxWanderersClanTierDefault;
        public PartyMode WhichParty { get; set; } = WhichPartyDefault;
        public bool FireNoParty { get; set; } = FireNoPartyDefault;
        public int StartingWanderersPerParty { get; set; } = StartingWanderersPerPartyDefault;
        public bool StartingWanderersLeaderOnly { get; set; } = StartingWanderersLeaderOnlyDefault;
    }

    public class AiWanderersFiltersSection
    {
        public bool PartyPregnant { get; set; } = PartyPregnantDefault;
        public GenderFilter PartyGenderWanderer { get; set; } = PartyGenderWandererDefault;
    }

    public class AiWanderersPromotionSection
    {
        public float PromotionChance { get; set; } = PromotionChanceDefault;
        public bool PromoteSameCulture { get; set; } = PromoteSameCultureDefault;
        public bool ChangeName { get; set; } = ChangeNameDefault;
        public int NoblesPerClan { get; set; } = NoblesPerClanDefault;
        public int NoblesPerClanTier { get; set; } = NoblesPerClanTierDefault;
        public bool SaveClan { get; set; } = SaveClanDefault;
        public float FiringChance { get; set; } = FiringChanceDefault;
        public bool ShowFiringMessages { get; set; } = ShowFiringMessagesDefault;
    }

    public class AiWanderersEquipmentSection
    {
        public bool TroopKit { get; set; } = TroopKitDefault;
        public float BuyChancePerPiece { get; set; } = BuyChancePerPieceDefault;
        public float UpgradeChancePerPiece { get; set; } = UpgradeChancePerPieceDefault;
        public float MinValue { get; set; } = MinValueDefault;
        public float MaxValue { get; set; } = MaxValueDefault;
        public float ItemCostMultiplier { get; set; } = ItemCostMultiplierDefault;
        public bool RespectCulture { get; set; } = RespectCultureDefault;
        public bool NobleKitFullReplace { get; set; } = NobleKitFullReplaceDefault;
        public bool DressNewWanderers { get; set; } = DressNewWanderersDefault;
    }

    public class AiPartyRolesSection
    {
        public bool EnableAiPartyRoles { get; set; } = EnableAiPartyRolesDefault;
        public bool AiRolesAssignOnJoin { get; set; } = AiRolesAssignOnJoinDefault;
        public int AiRolesReassignIntervalDays { get; set; } = AiRolesReassignIntervalDaysDefault;
        public int AiRolesMinSkill { get; set; } = AiRolesMinSkillDefault;
        public bool AiRolesAllowNobles { get; set; } = AiRolesAllowNoblesDefault;
        public bool PreferRoleWanderers { get; set; } = PreferRoleWanderersDefault;
        public float RoleHireChanceMultiplier { get; set; } = RoleHireChanceMultiplierDefault;
    }

    public class AiNoblesSection
    {
        public bool NoblesParty { get; set; } = NoblesPartyDefault;
        public bool NoblesPartyLimit { get; set; } = NoblesPartyLimitDefault;
        public float NoblesPartyChance { get; set; } = NoblesPartyChanceDefault;
        public int NoblesMaxPerParty { get; set; } = NoblesMaxPerPartyDefault;
        public PartyMode NoblesWhichParty { get; set; } = NoblesWhichPartyDefault;
        public float NoblesVisitJoinChance { get; set; } = NoblesVisitJoinChanceDefault;
        public SwapMode NoblesPartySwap { get; set; } = NoblesPartySwapDefault;
        public bool NoblesRoamTownCenter { get; set; } = NoblesRoamTownCenterDefault;
        public float NobleRoamChance { get; set; } = NobleRoamChanceDefault;
        public int MaxRoamingNobles { get; set; } = MaxRoamingNoblesDefault;
    }

    public class AiNoblesLeaveSection
    {
        public LeaveMode NoblesPartyLeave { get; set; } = NoblesPartyLeaveDefault;
        public float NoblesPartyLeaveConsider { get; set; } = NoblesPartyLeaveConsiderDefault;
        public float NoblesPartyLeaveChance { get; set; } = NoblesPartyLeaveChanceDefault;
    }

    public class AiNoblesFiltersSection
    {
        public bool NoblesPartyPregnant { get; set; } = NoblesPartyPregnantDefault;
        public GenderFilter PartyGenderNoble { get; set; } = PartyGenderNobleDefault;
    }

    public class TavernSpawnsSection
    {
        public bool TavernSpawn { get; set; } = TavernSpawnDefault;
        public int MinTavernWanderers { get; set; } = MinTavernWanderersDefault;
        public int MaxTavernWanderers { get; set; } = MaxTavernWanderersDefault;
        public bool TavernCultureMatch { get; set; } = TavernCultureMatchDefault;
        public bool TavernUniqueWanderers { get; set; } = TavernUniqueWanderersDefault;
        public bool WanderersRoamTownCenter { get; set; } = WanderersRoamTownCenterDefault;
        public bool KeepMetWanderers { get; set; } = KeepMetWanderersDefault;
        public bool WandererContinuity { get; set; } = WandererContinuityDefault;
        public int YearlyNewWanderers { get; set; } = YearlyNewWanderersDefault;
    }

    public class PlayerSection
    {
        public bool EnableCompanions { get; set; } = EnableCompanionsDefault;
        public int MaxCompanions { get; set; } = MaxCompanionsDefault;
        public int MaxCompanionsTier { get; set; } = MaxCompanionsTierDefault;
        public float PlayerCostMultiplier { get; set; } = PlayerCostMultiplierDefault;
        public bool CompanionTransfer { get; set; } = CompanionTransferDefault;
        public bool FollowersEnterLordsHall { get; set; } = FollowersEnterLordsHallDefault;
    }

    public class PlayerDialoguesSection
    {
        public bool EnableMakeFamilyDialogues { get; set; } = EnableMakeFamilyDialoguesDefault;
        public bool EnableMakeNobleDialogue { get; set; } = EnableMakeNobleDialogueDefault;
    }

    public class HeroExperienceSection
    {
        public bool EnableHeroXpMultipliers { get; set; } = EnableHeroXpMultipliersDefault;
        public float XpPlayer { get; set; } = XpPlayerDefault;
        public float XpPlayerClanCompanions { get; set; } = XpPlayerClanCompanionsDefault;
        public float XpPlayerClanNobles { get; set; } = XpPlayerClanNoblesDefault;
        public float XpAiLords { get; set; } = XpAiLordsDefault;
        public float XpAiWanderers { get; set; } = XpAiWanderersDefault;
        public float XpMercenaries { get; set; } = XpMercenariesDefault;
    }

    public class WandererDevelopmentSection
    {
        public bool EnableWandererDevelopment { get; set; } = EnableWandererDevelopmentDefault;
        public int WandererMinAge { get; set; } = WandererMinAgeDefault;
        public int WandererMaxAge { get; set; } = WandererMaxAgeDefault;
        public int WandererPrimarySkillBonus { get; set; } = WandererPrimarySkillBonusDefault;
        public int WandererSecondarySkillBonus { get; set; } = WandererSecondarySkillBonusDefault;
        public int WandererSkillCap { get; set; } = WandererSkillCapDefault;
        public bool WandererAgeScaling { get; set; } = WandererAgeScalingDefault;
        public bool WandererAutoAttributes { get; set; } = WandererAutoAttributesDefault;
    }

    public class CompatibilitySection
    {
        public bool RecruitBEVillageWanderers { get; set; } = RecruitBEVillageWanderersDefault;
    }

    public class CleanupToolsSection
    {
        public int MaxTotalWanderers { get; set; } = MaxTotalWanderersDefault;
        public bool AllClans { get; set; } = AllClansDefault;
    }

    public class TechnicalSettingsSection
    {
        // Always the last entry.
        public bool LoggingEnabled { get; set; } = LoggingEnabledDefault;
    }
}
