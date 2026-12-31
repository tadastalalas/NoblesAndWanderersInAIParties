namespace WanderersInParties.Core;

// Vanilla string ids the mod looks up (locations, spawn tags, action sets, game texts, conversation tokens).
internal static class VanillaIds
{
    // Location ids in LocationComplex.
    internal const string CenterLocation = "center";
    internal const string TavernLocation = "tavern";
    internal const string LordsHallLocation = "lordshall";
    internal const string VillageCenterLocation = "village_center";

    // Spawn point tags.
    internal const string NotableSpawnTag = "sp_notable";
    internal const string CommonSpawnTag = "npc_common";

    // Suffixes for FaceGen.GetMonsterWithSuffix / ActionSetCode.GenerateActionSetNameWithSuffix.
    internal const string SettlementMonsterSuffix = "_settlement";
    internal const string LordActionSetSuffix = "_lord";

    // GameTexts id: wanderer templates with a backstory have a "prebackstory" variation for their StringId.
    internal const string PreBackstoryText = "prebackstory";

    // ItemModifier ids vanilla puts on new companions' gear (CompanionsCampaignBehavior.AdjustEquipmentModifiers).
    internal const string CompanionArmorModifier = "companion_armor";
    internal const string CompanionWeaponModifier = "companion_weapon";
    internal const string CompanionHorseModifier = "companion_horse";

    // GameTexts ids for inquiry buttons.
    internal const string OkText = "str_ok";
    internal const string CancelText = "str_cancel";

    // DefaultNotificationsCampaignBehavior.OnCompanionRemoved: the message about a dismissed companion, translated by the game.
    internal const string CompanionLeftText = "{=4zdyeTGn}{COMPANION.NAME} left your clan.";

    // AlleyCampaignBehavior.OnHeroKilled: the map notice about an alley without a leader, translated by the game.
    internal const string AlleyWithoutLeaderText = "{=EAPYyktd}One of your alleys has lost its leader or is lacking troops";

    internal const string RelationSound = "event:/ui/notification/relation";

    // Vanilla conversation tokens.
    internal const string HeroMainOptionsToken = "hero_main_options";
    internal const string LordPretalkToken = "lord_pretalk";

    // LordConversationsCampaignBehavior: an unmet hero introduces himself.
    internal const string LordIntroductionToken = "lord_introduction";

    // LordConversationsCampaignBehavior: the wanderer's answer to "I can use someone like you in my company."
    internal const string CompanionHireToken = "companion_hire";

    // CompanionRolesCampaignBehavior: the companion's answer to a dismissal, and what the player can say then.
    internal const string CompanionFireToken = "companion_fire";
    internal const string CompanionFireAnswerToken = "companion_fire2";

    // War Sails (NavalDLC NavalPerks): governor perks that don't work in every town and castle.
    internal const string MasterShipwrightPerk = "MasterShipwright";
    internal const string SalvagePerk = "Salvage";
    internal const string ShipwrightsHandPerk = "ShipwrightsHand";
    internal const string PortAuthorityPerk = "PortAuthority";
    internal const string BlessingsOfTheSeaPerk = "BlessingsOfTheSea";
    internal const string NightRaiderPerk = "NightRaider";
    internal const string StreamlinedOperationsPerk = "StreamlinedOperations";
    internal const string MerchantPrincePerk = "MerchantPrince";
    internal const string MerchantFleetPerk = "MerchantFleet";
    internal const string AccuracyTrainingPerk = "Accuracytraining"; // lowercase t in the game
    internal const string NavalFightingTrainingPerk = "NavalFightingTraining";
    internal const string FairWindsPerk = "FairWinds";
    internal const string FavorableTidePerk = "FavorableTide";
    internal const string TheCorsairsEdgePerk = "TheCorsairsEdge";
    internal const string GhostShipPerk = "GhostShip";
    internal const string MasterAnglerPerk = "MasterAngler";
    internal const string TheHelmsmansShieldPerk = "TheHelmsmansShield";
    internal const string RavenEyePerk = "RavenEye";
}
