# Features

| Feature | Gate | Files |
|---|---|---|
| AI lords hire wanderers when entering settlements | setting:RecruitmentProbability > 0 | `Behaviors\WanderersInPartiesBehavior.cs`, `Behaviors\RecruitmentService.cs`, `Behaviors\EligibilityChecker.cs` |
| Starting wanderers in AI kingdom lord parties on a new campaign | setting:StartingWanderersPerParty > 0 (+ StartingWanderersLeaderOnly) | `Behaviors\StartingWanderersService.cs`, `Behaviors\WandererFactory.cs`, `Behaviors\WanderersInPartiesBehavior.cs` |
| Nobles and wanderers join the hiring party / a clan party | setting:WhichPartyMode / NoblesWhichPartyMode | `Behaviors\NoblePromotionService.cs`, `Behaviors\PartyManagementService.cs`, `Behaviors\RecruitmentService.cs`, `Behaviors\WanderersInPartiesBehavior.cs` |
| AI nobles ride in clan parties, leadership swap, leave party | setting:NoblesParty | `Behaviors\NoblePromotionService.cs`, `Behaviors\PartyManagementService.cs` |
| Wanderer promotion, firing, clan rescue | setting:PromotionChance / FiringChance / SaveClan | `Behaviors\NoblePromotionService.cs` |
| AI wanderers buy and upgrade equipment; troop kit on AI hire; new wanderers dressed at creation; noble kit on promotion | setting:BuyChancePerPiece (off while TroopKit) / UpgradeChancePerPiece / TroopKit / DressNewWanderers / NobleKitFullReplace | `Behaviors\EquipmentService.cs`, `Behaviors\TroopKitBuilder.cs`, `Behaviors\WandererDresser.cs`, `Patches\HeroCreatorPatch.cs`, `Behaviors\GearRules.cs`, `Core\Balance.Equipment.cs` |
| AI party roles | setting:EnableAiPartyRoles | `Behaviors\AiPartyRoleBehavior.cs`, `Behaviors\VanillaScores.cs`, `Core\Balance.AiPartyRoles.cs`, `Core\Balance.VanillaScores.cs` |
| AI lords prefer wanderers who fill a party role | setting:PreferRoleWanderers + EnableAiPartyRoles | `Behaviors\RoleHireRanker.cs`, `Behaviors\RecruitmentService.cs` |
| AI party roles in the party map tooltip | setting:EnableAiPartyRoles | `Patches\TooltipRefresherCollectionPatch.cs`, `Core\Balance.PartyTooltip.cs` |
| Heroes in AI parties appear in the settlement scene | always | `Behaviors\SettlementLocationService.cs`, `Core\Balance.SettlementLocation.cs` |
| Tavern wanderer count, refresh / clear buttons | setting:TavernSpawn | `Behaviors\TavernManagementService.cs`, `Behaviors\WandererFactory.cs`, `Patches\CompanionsCampaignBehaviorPatch.cs` |
| Culture-matched tavern wanderers | setting:TavernCultureMatch | `Patches\CompanionsCampaignBehaviorPatch.cs` |
| Wanderer Continuity, Keep Met Wanderers | setting:WandererContinuity / KeepMetWanderers | `Patches\CompanionsCampaignBehaviorPatch.cs`, `Behaviors\TavernManagementService.cs` |
| Only wanderer templates with a backstory | always | `Patches\CompanionsCampaignBehaviorPatch.cs`, `Core\VanillaIds.cs` |
| Dead clan wanderers stay in the encyclopedia | always | `Patches\CompanionsCampaignBehaviorPatch.cs`, `Behaviors\WanderersInPartiesBehavior.cs` |
| Wanderers roam town streets by day | setting:WanderersRoamTownCenter | `Behaviors\TownRoamBehavior.cs` |
| Nobles roam town streets by day | setting:NoblesRoamTownCenter | `Behaviors\TownRoamBehavior.cs` |
| Clan screen Follow Me toggle | always (no toggle = vanilla) | `Behaviors\FollowPlayerBehavior.cs`, `Patches\ClanMemberRolesCampaignBehaviorPatch.cs`, `UI\ClanLordItemVMMixin.cs`, `UI\ClanMembersFollowTogglePrefab.cs` |
| Followers enter the lord's hall | setting:FollowersEnterLordsHall | `Patches\ClanMemberRolesCampaignBehaviorPatch.cs` |
| Make Family / Make Noble / party member dialogues | setting:EnableMakeFamilyDialogues / EnableMakeNobleDialogue / always | `Behaviors\FamilyDialogHandler.cs`, `Behaviors\NoblePromotionDialogHandler.cs`, `Behaviors\PartyMemberDialogHandler.cs`, `Core\Balance.Dialogs.cs` |
| AI clan wanderers: prisoners, liberation, not hireable by the player | always | `Patches\HeroPatch.cs`, `Patches\LordConversationsCampaignBehaviorPatch.cs` |
| Disbanded party heroes go to a settlement | always | `Patches\DisbandPartyCampaignBehaviorPatch.cs` |
| Hero transfer between clan parties and garrisons | setting:CompanionTransfer | `Patches\PartyScreenHelperPatch.cs` |
| Player companion limit | setting:EnableCompanions | `Patches\DefaultClanTierModelPatch.cs`, `Core\Balance.CompanionLimit.cs` |
| Player hiring cost multiplier | setting:PlayerCostMultiplier > 0 | `Patches\DefaultCompanionHiringPriceCalculationModelPatch.cs` |
| Hero XP multipliers | setting:EnableHeroXpMultipliers | `Patches\DefaultGenericXpModelPatch.cs` |
| Wanderer development | setting:EnableWandererDevelopment | `Patches\HeroCreatorPatch.cs`, `Patches\WandererDeveloper.cs`, `Core\Balance.WandererDevelopment.cs` |
| BE - Settlement Interactions village wanderers (hiring, culture, portraits) | BE-SI installed + setting:RecruitBEVillageWanderers / TavernCultureMatch | `Compat\BEInnsCompat.cs`, `Compat\InnWanderersBehaviorPatch.cs`, `Core\Balance.InnWanderers.cs` |
| Hero cleanup tool | button (MCM only) | `Behaviors\HeroCleanupUtility.cs`, `Behaviors\TavernManagementService.cs` |
| Settings (MCM or ModConfiguration.xml) | always | `Data\ModConfiguration.cs`, `Data\MCMSettings.cs`, `Core\ModSettings.cs`, `_Module\ModConfiguration.xml` |
| Logging for debugging | setting:LoggingEnabled | `Diagnostics\WipLog.cs` |
