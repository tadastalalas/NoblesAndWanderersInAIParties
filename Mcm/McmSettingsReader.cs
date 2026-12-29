using System;
using WanderersInParties.Core;
using WanderersInParties.Data;

namespace WanderersInParties.Mcm;

// Created by McmBridge.Load. Reads the live values, players change them in the middle of a game.
internal sealed class McmSettingsReader : McmBridge
{
    internal override bool HasSettings() => MCMSettings.Instance != null;

    internal override void SetButtons(Action refreshWanderers, Action clearWanderers)
    {
        MCMSettings? settings = MCMSettings.Instance;
        if (settings == null) return;
        settings.RefreshWanderers = refreshWanderers;
        settings.ClearWanderers = clearWanderers;
    }

    internal override bool OnlyClanLeadersCanHireWanderers() => MCMSettings.Instance?.OnlyClanLeadersCanHireWanderers ?? ModConfiguration.OnlyClanLeadersCanHireWanderersDefault;

    internal override bool SameCulture() => MCMSettings.Instance?.SameCulture ?? ModConfiguration.SameCultureDefault;

    internal override GenderFilter PartyGenderWanderer() => MCMSettings.Instance is { } settings ? (GenderFilter)settings.PartyGenderWandererMode.SelectedIndex : ModConfiguration.PartyGenderWandererDefault;

    internal override float HiringPriceMultiplier() => MCMSettings.Instance?.HiringPriceMultiplier ?? ModConfiguration.HiringPriceMultiplierDefault;

    internal override float MaxHireGoldShare() => MCMSettings.Instance?.MaxHireGoldShare ?? ModConfiguration.MaxHireGoldShareDefault;

    internal override int FighterMinCombatSkill() => MCMSettings.Instance?.FighterMinCombatSkill ?? ModConfiguration.FighterMinCombatSkillDefault;

    internal override PartyMode WhichParty() => MCMSettings.Instance is { } settings ? (PartyMode)settings.WhichPartyMode.SelectedIndex : ModConfiguration.WhichPartyDefault;

    internal override int StartingWanderersPerParty() => MCMSettings.Instance?.StartingWanderersPerParty ?? ModConfiguration.StartingWanderersPerPartyDefault;

    internal override bool StartingWanderersLeaderOnly() => MCMSettings.Instance?.StartingWanderersLeaderOnly ?? ModConfiguration.StartingWanderersLeaderOnlyDefault;

    internal override bool ShowHireDepartureMessages() => MCMSettings.Instance?.ShowHireDepartureMessages ?? ModConfiguration.ShowHireDepartureMessagesDefault;

    internal override bool PromoteSameCulture() => MCMSettings.Instance?.PromoteSameCulture ?? ModConfiguration.PromoteSameCultureDefault;

    internal override bool ChangeName() => MCMSettings.Instance?.ChangeName ?? ModConfiguration.ChangeNameDefault;

    internal override int ContractYears() => MCMSettings.Instance?.ContractYears ?? ModConfiguration.ContractYearsDefault;

    internal override int UnpaidWageDays() => MCMSettings.Instance?.UnpaidWageDays ?? ModConfiguration.UnpaidWageDaysDefault;

    internal override int PromotionYearsOfService() => MCMSettings.Instance?.PromotionYearsOfService ?? ModConfiguration.PromotionYearsOfServiceDefault;

    internal override int PromotionBattlesWon() => MCMSettings.Instance?.PromotionBattlesWon ?? ModConfiguration.PromotionBattlesWonDefault;

    internal override int PromotionEnemiesDefeated() => MCMSettings.Instance?.PromotionEnemiesDefeated ?? ModConfiguration.PromotionEnemiesDefeatedDefault;

    internal override bool PromotionRoleHalvesRequirements() => MCMSettings.Instance?.PromotionRoleHalvesRequirements ?? ModConfiguration.PromotionRoleHalvesRequirementsDefault;

    internal override int NobleCapOverride() => MCMSettings.Instance?.NobleCapOverride ?? ModConfiguration.NobleCapOverrideDefault;

    internal override bool ShowPromotionMessages() => MCMSettings.Instance?.ShowPromotionMessages ?? ModConfiguration.ShowPromotionMessagesDefault;

    internal override bool TroopKit() => MCMSettings.Instance?.TroopKit ?? ModConfiguration.TroopKitDefault;

    internal override float BuyChancePerPiece() => MCMSettings.Instance?.BuyChancePerPiece ?? ModConfiguration.BuyChancePerPieceDefault;

    internal override float UpgradeChancePerPiece() => MCMSettings.Instance?.UpgradeChancePerPiece ?? ModConfiguration.UpgradeChancePerPieceDefault;

    internal override float MinValue() => MCMSettings.Instance?.MinValue ?? ModConfiguration.MinValueDefault;

    internal override float MaxValue() => MCMSettings.Instance?.MaxValue ?? ModConfiguration.MaxValueDefault;

    internal override float ItemCostMultiplier() => MCMSettings.Instance?.ItemCostMultiplier ?? ModConfiguration.ItemCostMultiplierDefault;

    internal override bool RespectCulture() => MCMSettings.Instance?.RespectCulture ?? ModConfiguration.RespectCultureDefault;

    internal override bool NobleKitFullReplace() => MCMSettings.Instance?.NobleKitFullReplace ?? ModConfiguration.NobleKitFullReplaceDefault;

    internal override bool DressNewWanderers() => MCMSettings.Instance?.DressNewWanderers ?? ModConfiguration.DressNewWanderersDefault;

    internal override bool EnableAiPartyRoles() => MCMSettings.Instance?.EnableAiPartyRoles ?? ModConfiguration.EnableAiPartyRolesDefault;

    internal override bool AiRolesAssignOnJoin() => MCMSettings.Instance?.AiRolesAssignOnJoin ?? ModConfiguration.AiRolesAssignOnJoinDefault;

    internal override int AiRolesReassignIntervalDays() => MCMSettings.Instance?.AiRolesReassignIntervalDays ?? ModConfiguration.AiRolesReassignIntervalDaysDefault;

    internal override int AiRolesMinSkill() => MCMSettings.Instance?.AiRolesMinSkill ?? ModConfiguration.AiRolesMinSkillDefault;

    internal override bool AiRolesAllowNobles() => MCMSettings.Instance?.AiRolesAllowNobles ?? ModConfiguration.AiRolesAllowNoblesDefault;

    internal override bool PreferRoleWanderers() => MCMSettings.Instance?.PreferRoleWanderers ?? ModConfiguration.PreferRoleWanderersDefault;

    internal override bool NoblesParty() => MCMSettings.Instance?.NoblesParty ?? ModConfiguration.NoblesPartyDefault;

    internal override bool NoblesPartyLimit() => MCMSettings.Instance?.NoblesPartyLimit ?? ModConfiguration.NoblesPartyLimitDefault;

    internal override int NoblewomenMinCombatSkill() => MCMSettings.Instance?.NoblewomenMinCombatSkill ?? ModConfiguration.NoblewomenMinCombatSkillDefault;

    internal override int NoblesMaxPerParty() => MCMSettings.Instance?.NoblesMaxPerParty ?? ModConfiguration.NoblesMaxPerPartyDefault;

    internal override PartyMode NoblesWhichParty() => MCMSettings.Instance is { } settings ? (PartyMode)settings.NoblesWhichPartyMode.SelectedIndex : ModConfiguration.NoblesWhichPartyDefault;

    internal override SwapMode NoblesPartySwap() => MCMSettings.Instance is { } settings ? (SwapMode)settings.NoblesPartySwapMode.SelectedIndex : ModConfiguration.NoblesPartySwapDefault;

    internal override bool NoblesRoamTownCenter() => MCMSettings.Instance?.NoblesRoamTownCenter ?? ModConfiguration.NoblesRoamTownCenterDefault;

    internal override float NobleRoamChance() => MCMSettings.Instance?.NobleRoamChance ?? ModConfiguration.NobleRoamChanceDefault;

    internal override int MaxRoamingNobles() => MCMSettings.Instance?.MaxRoamingNobles ?? ModConfiguration.MaxRoamingNoblesDefault;

    internal override bool AiGovernors() => MCMSettings.Instance?.AiGovernors ?? ModConfiguration.AiGovernorsDefault;

    internal override bool GovernorCulture() => MCMSettings.Instance?.GovernorCulture ?? ModConfiguration.GovernorCultureDefault;

    internal override bool WandererGovernors() => MCMSettings.Instance?.WandererGovernors ?? ModConfiguration.WandererGovernorsDefault;

    internal override bool WandererPartyLeaders() => MCMSettings.Instance?.WandererPartyLeaders ?? ModConfiguration.WandererPartyLeadersDefault;

    internal override LeaveMode NoblesPartyLeave() => MCMSettings.Instance is { } settings ? (LeaveMode)settings.NoblesPartyLeaveMode.SelectedIndex : ModConfiguration.NoblesPartyLeaveDefault;

    internal override float NoblesPartyLeaveConsider() => MCMSettings.Instance?.NoblesPartyLeaveConsider ?? ModConfiguration.NoblesPartyLeaveConsiderDefault;

    internal override bool TavernSpawn() => MCMSettings.Instance?.TavernSpawn ?? ModConfiguration.TavernSpawnDefault;

    internal override int WanderersPerTown() => MCMSettings.Instance?.WanderersPerTown ?? ModConfiguration.WanderersPerTownDefault;

    internal override bool TavernCultureMatch() => MCMSettings.Instance?.TavernCultureMatch ?? ModConfiguration.TavernCultureMatchDefault;

    internal override bool TavernUniqueWanderers() => MCMSettings.Instance?.TavernUniqueWanderers ?? ModConfiguration.TavernUniqueWanderersDefault;

    internal override bool WanderersRoamTownCenter() => MCMSettings.Instance?.WanderersRoamTownCenter ?? ModConfiguration.WanderersRoamTownCenterDefault;

    internal override bool KeepMetWanderers() => MCMSettings.Instance?.KeepMetWanderers ?? ModConfiguration.KeepMetWanderersDefault;

    internal override bool WandererContinuity() => MCMSettings.Instance?.WandererContinuity ?? ModConfiguration.WandererContinuityDefault;

    internal override bool EnableCompanions() => MCMSettings.Instance?.EnableCompanions ?? ModConfiguration.EnableCompanionsDefault;

    internal override int MaxCompanions() => MCMSettings.Instance?.MaxCompanions ?? ModConfiguration.MaxCompanionsDefault;

    internal override int MaxCompanionsTier() => MCMSettings.Instance?.MaxCompanionsTier ?? ModConfiguration.MaxCompanionsTierDefault;

    internal override bool CompanionTransfer() => MCMSettings.Instance?.CompanionTransfer ?? ModConfiguration.CompanionTransferDefault;

    internal override bool FollowersEnterLordsHall() => MCMSettings.Instance?.FollowersEnterLordsHall ?? ModConfiguration.FollowersEnterLordsHallDefault;

    internal override bool EnableMakeFamilyDialogues() => MCMSettings.Instance?.EnableMakeFamilyDialogues ?? ModConfiguration.EnableMakeFamilyDialoguesDefault;

    internal override bool EnableMakeNobleDialogue() => MCMSettings.Instance?.EnableMakeNobleDialogue ?? ModConfiguration.EnableMakeNobleDialogueDefault;

    internal override bool EnableHeroXpMultipliers() => MCMSettings.Instance?.EnableHeroXpMultipliers ?? ModConfiguration.EnableHeroXpMultipliersDefault;

    internal override float XpPlayer() => MCMSettings.Instance?.XpPlayer ?? ModConfiguration.XpPlayerDefault;

    internal override float XpPlayerClanCompanions() => MCMSettings.Instance?.XpPlayerClanCompanions ?? ModConfiguration.XpPlayerClanCompanionsDefault;

    internal override float XpPlayerClanNobles() => MCMSettings.Instance?.XpPlayerClanNobles ?? ModConfiguration.XpPlayerClanNoblesDefault;

    internal override float XpAiLords() => MCMSettings.Instance?.XpAiLords ?? ModConfiguration.XpAiLordsDefault;

    internal override float XpAiWanderers() => MCMSettings.Instance?.XpAiWanderers ?? ModConfiguration.XpAiWanderersDefault;

    internal override float XpMercenaries() => MCMSettings.Instance?.XpMercenaries ?? ModConfiguration.XpMercenariesDefault;

    internal override bool EnableWandererDevelopment() => MCMSettings.Instance?.EnableWandererDevelopment ?? ModConfiguration.EnableWandererDevelopmentDefault;

    internal override int WandererMinAge() => MCMSettings.Instance?.WandererMinAge ?? ModConfiguration.WandererMinAgeDefault;

    internal override int WandererMaxAge() => MCMSettings.Instance?.WandererMaxAge ?? ModConfiguration.WandererMaxAgeDefault;

    internal override int WandererPrimarySkillBonus() => MCMSettings.Instance?.WandererPrimarySkillBonus ?? ModConfiguration.WandererPrimarySkillBonusDefault;

    internal override int WandererSecondarySkillBonus() => MCMSettings.Instance?.WandererSecondarySkillBonus ?? ModConfiguration.WandererSecondarySkillBonusDefault;

    internal override int WandererSkillCap() => MCMSettings.Instance?.WandererSkillCap ?? ModConfiguration.WandererSkillCapDefault;

    internal override bool WandererAgeScaling() => MCMSettings.Instance?.WandererAgeScaling ?? ModConfiguration.WandererAgeScalingDefault;

    internal override bool WandererAutoAttributes() => MCMSettings.Instance?.WandererAutoAttributes ?? ModConfiguration.WandererAutoAttributesDefault;

    internal override bool RecruitBEVillageWanderers() => MCMSettings.Instance?.RecruitBEVillageWanderers ?? ModConfiguration.RecruitBEVillageWanderersDefault;

    internal override int MaxTotalWanderers() => MCMSettings.Instance?.MaxTotalWanderers ?? ModConfiguration.MaxTotalWanderersDefault;

    internal override bool AllClans() => MCMSettings.Instance?.AllClans ?? ModConfiguration.AllClansDefault;

    internal override bool LoggingEnabled() => MCMSettings.Instance?.LoggingEnabled ?? ModConfiguration.LoggingEnabledDefault;
}
