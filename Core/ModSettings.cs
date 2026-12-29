using System;
using System.IO;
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
    private static ModConfiguration _xml = new();
    private static XmlSerializer? _serializer;
    private static McmBridge? _mcm;

    // True when the settings come from MCM (MCM-only tools such as the Refresh/Clear buttons exist).
    internal static bool UsesMcm => _mcm != null;

    internal static bool OnlyClanLeadersCanHireWanderers => _mcm != null ? _mcm.OnlyClanLeadersCanHireWanderers() : _xml.AiWanderers.OnlyClanLeadersCanHireWanderers;

    internal static bool SameCulture => _mcm != null ? _mcm.SameCulture() : _xml.AiWanderers.SameCulture;

    internal static GenderFilter PartyGenderWanderer => _mcm != null ? _mcm.PartyGenderWanderer() : _xml.AiWanderers.PartyGenderWanderer;

    internal static float HiringPriceMultiplier => _mcm != null ? _mcm.HiringPriceMultiplier() : _xml.AiWanderers.HiringPriceMultiplier;

    internal static float MaxHireGoldShare => _mcm != null ? _mcm.MaxHireGoldShare() : _xml.AiWanderers.MaxHireGoldShare;

    internal static int FighterMinCombatSkill => _mcm != null ? _mcm.FighterMinCombatSkill() : _xml.AiWanderers.FighterMinCombatSkill;

    internal static PartyMode WhichParty => _mcm != null ? _mcm.WhichParty() : _xml.AiWanderers.WhichParty;

    internal static int StartingWanderersPerParty => _mcm != null ? _mcm.StartingWanderersPerParty() : _xml.AiWanderers.StartingWanderersPerParty;

    internal static bool StartingWanderersLeaderOnly => _mcm != null ? _mcm.StartingWanderersLeaderOnly() : _xml.AiWanderers.StartingWanderersLeaderOnly;

    internal static bool ShowHireDepartureMessages => _mcm != null ? _mcm.ShowHireDepartureMessages() : _xml.AiWanderers.ShowHireDepartureMessages;

    internal static int ContractYears => _mcm != null ? _mcm.ContractYears() : _xml.AiWanderersContracts.ContractYears;

    internal static int UnpaidWageDays => _mcm != null ? _mcm.UnpaidWageDays() : _xml.AiWanderersContracts.UnpaidWageDays;

    internal static int PromotionYearsOfService => _mcm != null ? _mcm.PromotionYearsOfService() : _xml.AiWanderersPromotion.PromotionYearsOfService;

    internal static int PromotionBattlesWon => _mcm != null ? _mcm.PromotionBattlesWon() : _xml.AiWanderersPromotion.PromotionBattlesWon;

    internal static int PromotionEnemiesDefeated => _mcm != null ? _mcm.PromotionEnemiesDefeated() : _xml.AiWanderersPromotion.PromotionEnemiesDefeated;

    internal static bool PromotionRoleHalvesRequirements => _mcm != null ? _mcm.PromotionRoleHalvesRequirements() : _xml.AiWanderersPromotion.PromotionRoleHalvesRequirements;

    internal static int NobleCapOverride => _mcm != null ? _mcm.NobleCapOverride() : _xml.AiWanderersPromotion.NobleCapOverride;

    internal static bool PromoteSameCulture => _mcm != null ? _mcm.PromoteSameCulture() : _xml.AiWanderersPromotion.PromoteSameCulture;

    internal static bool ChangeName => _mcm != null ? _mcm.ChangeName() : _xml.AiWanderersPromotion.ChangeName;

    internal static bool ShowPromotionMessages => _mcm != null ? _mcm.ShowPromotionMessages() : _xml.AiWanderersPromotion.ShowPromotionMessages;

    internal static bool TroopKit => _mcm != null ? _mcm.TroopKit() : _xml.AiWanderersEquipment.TroopKit;

    internal static float BuyChancePerPiece => _mcm != null ? _mcm.BuyChancePerPiece() : _xml.AiWanderersEquipment.BuyChancePerPiece;

    internal static float UpgradeChancePerPiece => _mcm != null ? _mcm.UpgradeChancePerPiece() : _xml.AiWanderersEquipment.UpgradeChancePerPiece;

    internal static float MinValue => _mcm != null ? _mcm.MinValue() : _xml.AiWanderersEquipment.MinValue;

    internal static float MaxValue => _mcm != null ? _mcm.MaxValue() : _xml.AiWanderersEquipment.MaxValue;

    internal static float ItemCostMultiplier => _mcm != null ? _mcm.ItemCostMultiplier() : _xml.AiWanderersEquipment.ItemCostMultiplier;

    internal static bool RespectCulture => _mcm != null ? _mcm.RespectCulture() : _xml.AiWanderersEquipment.RespectCulture;

    internal static bool NobleKitFullReplace => _mcm != null ? _mcm.NobleKitFullReplace() : _xml.AiWanderersEquipment.NobleKitFullReplace;

    internal static bool DressNewWanderers => _mcm != null ? _mcm.DressNewWanderers() : _xml.AiWanderersEquipment.DressNewWanderers;

    internal static bool EnableAiPartyRoles => _mcm != null ? _mcm.EnableAiPartyRoles() : _xml.AiPartyRoles.EnableAiPartyRoles;

    internal static bool AiRolesAssignOnJoin => _mcm != null ? _mcm.AiRolesAssignOnJoin() : _xml.AiPartyRoles.AiRolesAssignOnJoin;

    internal static int AiRolesReassignIntervalDays => _mcm != null ? _mcm.AiRolesReassignIntervalDays() : _xml.AiPartyRoles.AiRolesReassignIntervalDays;

    internal static int AiRolesMinSkill => _mcm != null ? _mcm.AiRolesMinSkill() : _xml.AiPartyRoles.AiRolesMinSkill;

    internal static bool AiRolesAllowNobles => _mcm != null ? _mcm.AiRolesAllowNobles() : _xml.AiPartyRoles.AiRolesAllowNobles;

    internal static bool PreferRoleWanderers => _mcm != null ? _mcm.PreferRoleWanderers() : _xml.AiPartyRoles.PreferRoleWanderers;

    internal static bool NoblesParty => _mcm != null ? _mcm.NoblesParty() : _xml.AiNobles.NoblesParty;

    internal static bool NoblesPartyLimit => _mcm != null ? _mcm.NoblesPartyLimit() : _xml.AiNobles.NoblesPartyLimit;

    internal static int NoblewomenMinCombatSkill => _mcm != null ? _mcm.NoblewomenMinCombatSkill() : _xml.AiNobles.NoblewomenMinCombatSkill;

    internal static int NoblesMaxPerParty => _mcm != null ? _mcm.NoblesMaxPerParty() : _xml.AiNobles.NoblesMaxPerParty;

    internal static PartyMode NoblesWhichParty => _mcm != null ? _mcm.NoblesWhichParty() : _xml.AiNobles.NoblesWhichParty;

    internal static SwapMode NoblesPartySwap => _mcm != null ? _mcm.NoblesPartySwap() : _xml.AiNobles.NoblesPartySwap;

    internal static bool NoblesRoamTownCenter => _mcm != null ? _mcm.NoblesRoamTownCenter() : _xml.AiNobles.NoblesRoamTownCenter;

    internal static float NobleRoamChance => _mcm != null ? _mcm.NobleRoamChance() : _xml.AiNobles.NobleRoamChance;

    internal static int MaxRoamingNobles => _mcm != null ? _mcm.MaxRoamingNobles() : _xml.AiNobles.MaxRoamingNobles;

    internal static bool AiGovernors => _mcm != null ? _mcm.AiGovernors() : _xml.AiNobles.AiGovernors;

    internal static bool GovernorCulture => _mcm != null ? _mcm.GovernorCulture() : _xml.AiNobles.GovernorCulture;

    internal static bool WandererGovernors => _mcm != null ? _mcm.WandererGovernors() : _xml.AiNobles.WandererGovernors;

    internal static bool WandererPartyLeaders => _mcm != null ? _mcm.WandererPartyLeaders() : _xml.AiNobles.WandererPartyLeaders;

    internal static LeaveMode NoblesPartyLeave => _mcm != null ? _mcm.NoblesPartyLeave() : _xml.AiNoblesLeave.NoblesPartyLeave;

    internal static float NoblesPartyLeaveConsider => _mcm != null ? _mcm.NoblesPartyLeaveConsider() : _xml.AiNoblesLeave.NoblesPartyLeaveConsider;

    internal static bool TavernSpawn => _mcm != null ? _mcm.TavernSpawn() : _xml.TavernSpawns.TavernSpawn;

    internal static int WanderersPerTown => _mcm != null ? _mcm.WanderersPerTown() : _xml.TavernSpawns.WanderersPerTown;

    internal static bool TavernCultureMatch => _mcm != null ? _mcm.TavernCultureMatch() : _xml.TavernSpawns.TavernCultureMatch;

    internal static bool TavernUniqueWanderers => _mcm != null ? _mcm.TavernUniqueWanderers() : _xml.TavernSpawns.TavernUniqueWanderers;

    internal static bool WanderersRoamTownCenter => _mcm != null ? _mcm.WanderersRoamTownCenter() : _xml.TavernSpawns.WanderersRoamTownCenter;

    internal static bool KeepMetWanderers => _mcm != null ? _mcm.KeepMetWanderers() : _xml.TavernSpawns.KeepMetWanderers;

    internal static bool WandererContinuity => _mcm != null ? _mcm.WandererContinuity() : _xml.TavernSpawns.WandererContinuity;

    internal static bool EnableCompanions => _mcm != null ? _mcm.EnableCompanions() : _xml.Player.EnableCompanions;

    internal static int MaxCompanions => _mcm != null ? _mcm.MaxCompanions() : _xml.Player.MaxCompanions;

    internal static int MaxCompanionsTier => _mcm != null ? _mcm.MaxCompanionsTier() : _xml.Player.MaxCompanionsTier;

    internal static bool CompanionTransfer => _mcm != null ? _mcm.CompanionTransfer() : _xml.Player.CompanionTransfer;

    internal static bool FollowersEnterLordsHall => _mcm != null ? _mcm.FollowersEnterLordsHall() : _xml.Player.FollowersEnterLordsHall;

    internal static bool EnableMakeFamilyDialogues => _mcm != null ? _mcm.EnableMakeFamilyDialogues() : _xml.PlayerDialogues.EnableMakeFamilyDialogues;

    internal static bool EnableMakeNobleDialogue => _mcm != null ? _mcm.EnableMakeNobleDialogue() : _xml.PlayerDialogues.EnableMakeNobleDialogue;

    internal static bool EnableHeroXpMultipliers => _mcm != null ? _mcm.EnableHeroXpMultipliers() : _xml.HeroExperience.EnableHeroXpMultipliers;

    internal static float XpPlayer => _mcm != null ? _mcm.XpPlayer() : _xml.HeroExperience.XpPlayer;

    internal static float XpPlayerClanCompanions => _mcm != null ? _mcm.XpPlayerClanCompanions() : _xml.HeroExperience.XpPlayerClanCompanions;

    internal static float XpPlayerClanNobles => _mcm != null ? _mcm.XpPlayerClanNobles() : _xml.HeroExperience.XpPlayerClanNobles;

    internal static float XpAiLords => _mcm != null ? _mcm.XpAiLords() : _xml.HeroExperience.XpAiLords;

    internal static float XpAiWanderers => _mcm != null ? _mcm.XpAiWanderers() : _xml.HeroExperience.XpAiWanderers;

    internal static float XpMercenaries => _mcm != null ? _mcm.XpMercenaries() : _xml.HeroExperience.XpMercenaries;

    internal static bool EnableWandererDevelopment => _mcm != null ? _mcm.EnableWandererDevelopment() : _xml.WandererDevelopment.EnableWandererDevelopment;

    internal static int WandererMinAge => _mcm != null ? _mcm.WandererMinAge() : _xml.WandererDevelopment.WandererMinAge;

    internal static int WandererMaxAge => _mcm != null ? _mcm.WandererMaxAge() : _xml.WandererDevelopment.WandererMaxAge;

    internal static int WandererPrimarySkillBonus => _mcm != null ? _mcm.WandererPrimarySkillBonus() : _xml.WandererDevelopment.WandererPrimarySkillBonus;

    internal static int WandererSecondarySkillBonus => _mcm != null ? _mcm.WandererSecondarySkillBonus() : _xml.WandererDevelopment.WandererSecondarySkillBonus;

    internal static int WandererSkillCap => _mcm != null ? _mcm.WandererSkillCap() : _xml.WandererDevelopment.WandererSkillCap;

    internal static bool WandererAgeScaling => _mcm != null ? _mcm.WandererAgeScaling() : _xml.WandererDevelopment.WandererAgeScaling;

    internal static bool WandererAutoAttributes => _mcm != null ? _mcm.WandererAutoAttributes() : _xml.WandererDevelopment.WandererAutoAttributes;

    internal static bool RecruitBEVillageWanderers => _mcm != null ? _mcm.RecruitBEVillageWanderers() : _xml.Compatibility.RecruitBEVillageWanderers;

    internal static int MaxTotalWanderers => _mcm != null ? _mcm.MaxTotalWanderers() : _xml.CleanupTools.MaxTotalWanderers;

    internal static bool AllClans => _mcm != null ? _mcm.AllClans() : _xml.CleanupTools.AllClans;

    internal static bool WanderersJoinInPerson => WhichParty == PartyMode.HiringParty;

    internal static bool NoblesJoinInPerson => NoblesWhichParty == PartyMode.HiringParty;

    internal static bool LoggingEnabled => _mcm != null ? _mcm.LoggingEnabled() : _xml.TechnicalSettings.LoggingEnabled;

    private static XmlSerializer Serializer => _serializer ??= new XmlSerializer(typeof(ModConfiguration));

    // Called on every campaign start.
    internal static void Reload()
    {
        _mcm = null;
        _xml = new ModConfiguration();

        if (McmBridge.Current is { } mcm)
        {
            if (mcm.HasSettings())
            {
                _mcm = mcm;
                return;
            }

            WipLog.Warn("MCM is loaded but returned no settings for this mod. Using " + ModInfo.ConfigurationFileName + " instead.");
        }

        _xml = LoadFromFile();
    }

    // MCM buttons (Refresh All Taverns Now, Clear Excess Wanderers). Without MCM there are no buttons.
    internal static void SetMcmButtons(Action refreshWanderers, Action clearWanderers)
    {
        _mcm?.SetButtons(refreshWanderers, clearWanderers);
    }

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
