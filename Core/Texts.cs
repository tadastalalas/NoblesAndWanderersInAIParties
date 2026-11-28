using TaleWorlds.Localization;

namespace WanderersInParties.Core;

// Every user-facing string of the mod. Text ids are released: never rename or reuse them.
internal static class Texts
{
    #region Settings
    public static readonly TextObject ModName = new(Ids.ModName);
    #endregion

    #region Notifications
    internal static TextObject RecruitMessage(TextObject lord, TextObject wanderer, TextObject settlement) =>
        new TextObject(Ids.RecruitMessage).SetTextVariable("LORD", lord).SetTextVariable("WANDERER", wanderer).SetTextVariable("SETTLEMENT", settlement);
    public static readonly TextObject UnknownLocation = new(Ids.UnknownLocation);
    internal static TextObject FiringMessage(string clan, string wanderer) =>
        new TextObject(Ids.FiringMessage).SetTextVariable("CLAN", clan).SetTextVariable("WANDERER", wanderer);
    internal static TextObject RefreshDone(int cleared, int spawned) =>
        new TextObject(Ids.RefreshDone).SetTextVariable("CLEAR", cleared).SetTextVariable("SPAWN", spawned);
    internal static TextObject ExcessWanderers(int count, int max) =>
        new TextObject(Ids.ExcessWanderers).SetTextVariable("COUNT", count).SetTextVariable("MAX", max);
    internal static TextObject ClearDone(int removed, int max) =>
        new TextObject(Ids.ClearDone).SetTextVariable("REMOVE", removed).SetTextVariable("MAX", max);
    #endregion

    #region Clan screen
    public static readonly TextObject FollowMe = new(Ids.FollowMe);
    public static readonly TextObject FollowMeHint = new(Ids.FollowMeHint);
    #endregion

    #region Party tooltip
    public static readonly TextObject TooltipRoles = new(Ids.TooltipRoles);
    #endregion

    #region Vanilla (vanilla ids with the exact vanilla English text; vanilla supplies the translations)
    public static readonly TextObject RoleScout = new(Ids.RoleScout);
    public static readonly TextObject RoleSurgeon = new(Ids.RoleSurgeon);
    public static readonly TextObject RoleEngineer = new(Ids.RoleEngineer);
    public static readonly TextObject RoleQuartermaster = new(Ids.RoleQuartermaster);
    public static readonly TextObject RoleFirstMate = new(Ids.RoleFirstMate);
    public static readonly TextObject RoleNavigator = new(Ids.RoleNavigator);
    #endregion

    internal static class Ids
    {
        #region Settings
        public const string ModName = "{=WP_WANDERERS_IN_PARTIES}Nobles and Wanderers in AI Parties";
        public const string GroupAiWanderers = "{=MCM_GENERAL}AI Wanderers";
        public const string GroupAiWanderersFilters = "{=MCM_FILTERS}Eligibility Filters";
        public const string GroupAiWanderersPromotion = "{=MCM_PROMOTION}Promotion & Firing";
        public const string GroupAiWanderersEquipment = "{=MCM_EQUIPMENT}Equipment";
        public const string GroupAiPartyRoles = "{=MCM_AI_ROLES}AI Party Roles";
        public const string GroupAiNobles = "{=MCM_NOBLES_IN_PARTIES}AI Nobles";
        public const string GroupAiNoblesLeave = "{=MCM_NOBLES_LEAVE}Leave Settings";
        public const string GroupAiNoblesFilters = "{=MCM_NOBLES_FILTERS}Eligibility Filters";
        public const string GroupTavernSpawns = "{=MCM_TAVERN_SPAWNS}Tavern Spawns";
        public const string GroupPlayer = "{=MCM_PLAYER}Player";
        public const string GroupPlayerDialogues = "{=MCM_DIALOGUES}Dialogues";
        public const string GroupHeroExperience = "{=MCM_XP}Hero Experience";
        public const string GroupWandererDevelopment = "{=MCM_WANDERER_DEV}Wanderer Development";
        public const string GroupCompatibility = "{=MCM_COMPATIBILITIES}Compatibility";
        public const string GroupCleanupTools = "{=MCM_CLEANUP}Cleanup Tools";
        public const string PartyModeRandom = "{=WP_MCM_MODE_RANDOM}Random";
        public const string PartyModeFewestTroops = "{=WP_MCM_MODE_LOW_TROOPS}Fewest Troops";
        public const string PartyModeFewestHeroes = "{=WP_MCM_MODE_LOW_HEROES}Fewest Heroes";
        public const string PartyModeClanLeaderParty = "{=WP_MCM_MODE_CLAN_LEADER}Clan Leader's Party";
        public const string PartyModeBestRelation = "{=WP_MCM_MODE_RELATION}Best Relation";
        public const string PartyModeHiringParty = "{=WP_MCM_MODE_HIRING_PARTY}Hiring Party";
        public const string GenderAny = "{=WP_MCM_GENDER_ANY}Any";
        public const string GenderMaleOnly = "{=WP_MCM_GENDER_MALE}Male Only";
        public const string GenderFemaleOnly = "{=WP_MCM_GENDER_FEMALE}Female Only";
        public const string LeaveNever = "{=WP_MCM_LEAVE_NEVER}Never";
        public const string LeaveNoFreeNobles = "{=WP_MCM_LEAVE_NO_FREE}No Free Nobles To Lead";
        public const string LeaveNoFreeNoblesOrBetterCandidate = "{=WP_MCM_LEAVE_NO_FREE_OR_BETTER}No Free Nobles Or Better Candidate";
        public const string LeaveAlways = "{=WP_MCM_LEAVE_ALWAYS}Always (Random)";
        public const string SwapNever = "{=WP_MCM_SWAP_NEVER}Never";
        public const string SwapCommandThenAge = "{=WP_MCM_SWAP_CMD_AGE}Command → Age";
        public const string SwapAgeThenCommand = "{=WP_MCM_SWAP_AGE_CMD}Age → Command";
        public const string OnlyClanLeadersCanHireWanderers = "{=WP_MCM_CLAN_LEADERS_CAN_HIRE}Only Clan Leaders Can Hire";
        public const string OnlyClanLeadersCanHireWanderersHint = "{=WP_MCM_CLAN_LEADERS_CAN_HIRE_HINT}Only clan leaders hire wanderers; other lords never do. (Default: Off)";
        public const string RecruitmentProbability = "{=WP_MCM_RECRUIT}Recruitment Chance";
        public const string RecruitmentProbabilityHint = "{=WP_MCM_RECRUIT_HINT}Chance per wanderer to be hired when a lord enters the settlement. (Default: 15%)";
        public const string CostMultiplier = "{=WP_MCM_COST}Recruitment Cost Multiplier";
        public const string CostMultiplierHint = "{=WP_MCM_COST_HINT}Multiplier applied to (level × equipment value) when a lord hires a wanderer. (Default: 1.0)";
        public const string SameCulture = "{=WP_MCM_RECRUIT_CULTURE}Hire Same Culture Only";
        public const string SameCultureHint = "{=WP_MCM_RECRUIT_CULTURE_HINT}Clans only hire wanderers of their own culture. (Default: Off)";
        public const string ShowRecruitmentMessages = "{=WP_MCM_RECRUIT_MESSAGE}Show Recruitment Messages";
        public const string ShowRecruitmentMessagesHint = "{=WP_MCM_RECRUIT_MESSAGE_HINT}Log a message when a lord hires a wanderer. (Default: On)";
        public const string MaxWanderersClan = "{=WP_MCM_MAX_AI}Max Wanderers Per Clan";
        public const string MaxWanderersClanHint = "{=WP_MCM_MAX_AI_HINT}Base number of wanderers an AI clan may keep. Excess wanderers are dismissed daily. (Default: 2)";
        public const string MaxWanderersClanTier = "{=WP_MCM_MAX_AI_BONUS}Max Wanderers Bonus Per Clan Tier";
        public const string MaxWanderersClanTierHint = "{=WP_MCM_MAX_AI_BONUS_HINT}Extra wanderer slots per clan tier, added to the base value. (Default: 2)";
        public const string WhichPartyMode = "{=WP_MCM_PARTY_WHICH}Which Party To Join";
        public const string WhichPartyModeHint = "{=WP_MCM_PARTY_WHICH_HINT}Which clan party a wanderer joins. Hiring Party: he joins the party of the lord who hired him (not hired if that party is full). A hired wanderer who lost his party joins the next clan party that comes to his settlement. (Default: Hiring Party)";
        public const string FireNoParty = "{=WP_MCM_FIRE_NO_PARTY}Dismiss If No Party Available";
        public const string FireNoPartyHint = "{=WP_MCM_FIRE_NO_PARTY_HINT}Wanderers that cannot find any clan party to join are dismissed instead of waiting. (Default: Off)";
        public const string StartingWanderersPerParty = "{=WIP_s4Wn7Kp}Starting Wanderers Per Party";
        public const string StartingWanderersPerPartyHint = "{=WIP_h2Tr9Qx}New campaigns only. Each lord party of an AI kingdom clan starts with this many new wanderers, free, up to the clan's wanderer limit. Ruling clans and higher-tier clans are filled first. Uses Hire Same Culture Only and Eligible Wanderer Gender. 0 = off. (Default: 2)";
        public const string StartingWanderersLeaderOnly = "{=WIP_c8Lp3Vd}Starting Wanderers Only For Clan Leaders";
        public const string StartingWanderersLeaderOnlyHint = "{=WIP_m5Jy6Bz}Only the clan leader's own party gets starting wanderers. (Default: Off)";
        public const string PartyPregnant = "{=WP_MCM_PREGNANT}Allow Pregnant Wanderers";
        public const string PartyPregnantHint = "{=WP_MCM_PREGNANT_HINT}Pregnant wanderers may join and stay in parties. (Default: Off)";
        public const string PartyGenderWandererMode = "{=WP_MCM_GENDER}Eligible Wanderer Gender";
        public const string PartyGenderWandererModeHint = "{=WP_MCM_GENDER_HINT}Restrict which wanderers AI clans hire and keep in parties. (Default: Any)";
        public const string PromotionChance = "{=WP_MCM_PROMOTE}Promotion Chance";
        public const string PromotionChanceHint = "{=WP_MCM_PROMOTE_HINT}Daily chance for a clan wanderer to be made a noble of that clan. (Default: 2%)";
        public const string PromoteSameCulture = "{=WP_MCM_PROMOTE_CULTURE}Promote Same Culture Only";
        public const string PromoteSameCultureHint = "{=WP_MCM_PROMOTE_CULTURE_HINT}Clans only promote wanderers whose culture matches the clan's. (Default: Off)";
        public const string ChangeName = "{=WP_MCM_CHANGE_NAME}Remove Nickname On Promotion";
        public const string ChangeNameHint = "{=WP_MCM_CHANGE_NAME_HINT}Promoted wanderers drop their nickname (e.g. 'the Swift'). (Default: On)";
        public const string NoblesPerClan = "{=WP_MCM_NOBLES_LIMIT}Max Nobles Per Clan";
        public const string NoblesPerClanHint = "{=WP_MCM_NOBLES_LIMIT_HINT}Promotions stop once the clan has this many adult nobles. (Default: 14)";
        public const string NoblesPerClanTier = "{=WP_MCM_NOBLES_TIER_LIMIT}Max Nobles Bonus Per Clan Tier";
        public const string NoblesPerClanTierHint = "{=WP_MCM_NOBLES_TIER_LIMIT_HINT}Extra noble slots per clan tier, added to the base value. (Default: 2)";
        public const string SaveClan = "{=WP_MCM_NOBLE_SAVE}Promote To Save Clan";
        public const string SaveClanHint = "{=WP_MCM_NOBLE_SAVE_HINT}When a clan's last noble dies, its best wanderer becomes the new clan leader instead of the clan being destroyed. (Default: Off)";
        public const string FiringChance = "{=WP_MCM_FIRE}Dismissal Chance";
        public const string FiringChanceHint = "{=WP_MCM_FIRE_HINT}Daily chance for a clan wanderer to be dismissed and return to a tavern. (Default: 1%)";
        public const string ShowFiringMessages = "{=WP_MCM_FIRING_MESSAGE}Show Dismissal Messages";
        public const string ShowFiringMessagesHint = "{=WP_MCM_FIRING_MESSAGE_HINT}Log a message when a clan dismisses a wanderer. (Default: On)";
        public const string TroopKit = "{=WP_MCM_TROOP}Give Troop Equipment On Join";
        public const string TroopKitHint = "{=WP_MCM_TROOP_HINT}When an AI clan hires a wanderer, their battle gear is replaced by a tier 3-5 troop outfit of the kingdom's culture that fits their best weapon skill and riding (mercenary or minor faction troops if none fits). Bows and crossbows come with 2 ammo stacks. Half of the old gear's value goes to the clan leader. While on, wanderers don't buy missing gear. (Default: Off)";
        public const string BuyChancePerPiece = "{=WP_MCM_BUY}Buy Missing Equipment Chance";
        public const string BuyChancePerPieceHint = "{=WP_MCM_BUY_HINT}Chance per empty slot to buy an item when the party enters a settlement. Only gear the wanderer can use; bows and crossbows come with ammo, horses only for riders. Not used while Give Troop Equipment On Join is on. (Default: 20%)";
        public const string UpgradeChancePerPiece = "{=WP_MCM_UPGRADE}Upgrade Equipment Chance";
        public const string UpgradeChancePerPieceHint = "{=WP_MCM_UPGRADE_HINT}Chance per equipped slot to upgrade an item when the party enters a settlement. (Default: 10%)";
        public const string MinValue = "{=WP_MCM_MIN_GOLD}Min Item Price (% Of Lord's Gold)";
        public const string MinValueHint = "{=WP_MCM_MIN_GOLD_HINT}Cheapest item considered, as a share of the lord's gold. (Default: 2%)";
        public const string MaxValue = "{=WP_MCM_MAX_GOLD}Max Item Price (% Of Lord's Gold)";
        public const string MaxValueHint = "{=WP_MCM_MAX_GOLD_HINT}Most expensive item considered, as a share of the lord's gold. Must be above Min or nothing is bought. (Default: 25%)";
        public const string ItemCostMultiplier = "{=WP_MCM_ITEM_COST}Item Cost Multiplier";
        public const string ItemCostMultiplierHint = "{=WP_MCM_ITEM_COST_HINT}Multiplier applied to item value when buying or upgrading. (Default: 1.0)";
        public const string RespectCulture = "{=WP_MCM_CULTURE}Culture-Matched Equipment Only";
        public const string RespectCultureHint = "{=WP_MCM_CULTURE_HINT}Only buy or upgrade items of the wanderer's culture or items without a culture. (Default: On)";
        public const string NobleKitFullReplace = "{=WIP_q7Hk2Nd}Full Gear Replacement On Promotion";
        public const string NobleKitFullReplaceHint = "{=WIP_v3Rm8Lc}When a wanderer becomes a lord, their whole battle gear is replaced by a lord's gear, and slots the lord has empty are emptied too. Off: only the lord's filled slots are copied. Half of the replaced gear's value goes to the new lord. (Default: On)";
        public const string DressNewWanderers = "{=WIP_d6Nw4Rk}Dress New Wanderers";
        public const string DressNewWanderersHint = "{=WIP_k9Ds2Vy}Every new wanderer starts in a troop outfit of their own culture that fits their best weapon skill and level (tier 3-5; a horse only if Riding is higher than Athletics). Battle gear only. Quest and story characters keep their gear. When an AI clan hires them with Give Troop Equipment On Join on, the outfit is replaced only if the clan's culture is different. (Default: On)";
        public const string EnableAiPartyRoles = "{=WP_MCM_AI_ROLES}Enable AI Party Roles";
        public const string EnableAiPartyRolesHint = "{=WP_MCM_AI_ROLES_HINT}AI parties assign Scout/Surgeon/Engineer/Quartermaster to the best-skilled hero instead of the leader. (Default: On)";
        public const string AiRolesAssignOnJoin = "{=WP_MCM_AI_ROLES_ON_JOIN}Assign When Hero Joins";
        public const string AiRolesAssignOnJoinHint = "{=WP_MCM_AI_ROLES_ON_JOIN_HINT}Re-evaluate roles immediately when a hero joins a party. (Default: On)";
        public const string AiRolesReassignIntervalDays = "{=WP_MCM_AI_ROLES_INTERVAL}Reassign Interval (Days)";
        public const string AiRolesReassignIntervalDaysHint = "{=WP_MCM_AI_ROLES_INTERVAL_HINT}Re-evaluate roles every N days. 0 = only on join. (Default: 1)";
        public const string AiRolesMinSkill = "{=WP_MCM_AI_ROLES_MIN_SKILL}Minimum Skill For Role";
        public const string AiRolesMinSkillHint = "{=WP_MCM_AI_ROLES_MIN_SKILL_HINT}A hero needs at least this much relevant skill to take the role from the leader. (Default: 0)";
        public const string AiRolesAllowNobles = "{=WP_MCM_AI_ROLES_NOBLES}Nobles Can Hold Roles";
        public const string AiRolesAllowNoblesHint = "{=WP_MCM_AI_ROLES_NOBLES_HINT}Off = only wanderers are considered for roles. (Default: On)";
        public const string PreferRoleWanderers = "{=WP_MCM_AI_ROLES_HIRE}Prefer Wanderers Who Fill A Role";
        public const string PreferRoleWanderersHint = "{=WP_MCM_AI_ROLES_HIRE_HINT}When hiring, lords first pick wanderers more skilled than anyone in their party for a role, in this order: Surgeon, Quartermaster, Scout, Engineer. Needs Enable AI Party Roles. (Default: On)";
        public const string RoleHireChanceMultiplier = "{=WP_MCM_AI_ROLES_HIRE_MULT}Role Wanderer Hire Chance Multiplier";
        public const string RoleHireChanceMultiplierHint = "{=WP_MCM_AI_ROLES_HIRE_MULT_HINT}Recruitment Chance is multiplied by this for a wanderer who would fill a role. (Default: 2.0)";
        public const string NoblesParty = "{=WP_MCM_NOBLES}Enable Nobles In Parties";
        public const string NoblesPartyHint = "{=WP_MCM_NOBLES_HINT}Idle clan nobles join their clan's parties as companions. (Default: On)";
        public const string NoblesPartyLimit = "{=WP_MCM_NOBLES_JOIN_EARLY}Join Even Below Party Limit";
        public const string NoblesPartyLimitHint = "{=WP_MCM_NOBLES_JOIN_EARLY_HINT}Nobles join parties even while the clan could still field more parties. Off = only when the clan's party limit is reached. (Default: Off)";
        public const string NoblesPartyChance = "{=WP_MCM_NOBLES_CHANCE}Join Chance";
        public const string NoblesPartyChanceHint = "{=WP_MCM_NOBLES_CHANCE_HINT}Daily chance for an idle noble to join a party. Not used with Hiring Party. (Default: 2%)";
        public const string NoblesMaxPerParty = "{=WP_MCM_NOBLES_MAX_PARTY}Max Nobles Per Party";
        public const string NoblesMaxPerPartyHint = "{=WP_MCM_NOBLES_MAX_PARTY_HINT}Maximum non-leader nobles a single party may hold. 0 = unlimited. (Default: 0)";
        public const string NoblesWhichPartyMode = "{=WP_MCM_NOBLES_PARTY_WHICH}Which Party To Join";
        public const string NoblesWhichPartyModeHint = "{=WP_MCM_NOBLES_PARTY_WHICH_HINT}Which clan party a noble joins. Hiring Party: an idle noble joins the clan party that comes to his settlement and takes him in. (Default: Hiring Party)";
        public const string NoblesVisitJoinChance = "{=WP_MCM_NOBLES_VISIT_CHANCE}Join Chance On Visit";
        public const string NoblesVisitJoinChanceHint = "{=WP_MCM_NOBLES_VISIT_CHANCE_HINT}Chance for an idle noble to join a clan party that enters his settlement. Used with Hiring Party. (Default: 50%)";
        public const string NoblesPartySwapMode = "{=WP_MCM_NOBLES_SWAP}Leadership Swap";
        public const string NoblesPartySwapModeHint = "{=WP_MCM_NOBLES_SWAP_HINT}When a joining noble takes over party leadership, using the game's own party-command score. Older saves: re-select this option. (Default: Command → Age)";
        public const string NoblesRoamTownCenter = "{=WIP_n5Hd2Lp}Nobles Roam Town Streets";
        public const string NoblesRoamTownCenterHint = "{=WIP_q8Zr3Mv}Some lords visiting a town walk around the town center during the day instead of waiting in the keep. The governor, the town owner and the ruler stay at their posts. (Default: On)";
        public const string NobleRoamChance = "{=WIP_b3Tx9Kw}Noble Roam Chance";
        public const string NobleRoamChanceHint = "{=WIP_y6Gm4Rd}Daily chance for each visiting lord to walk the streets. (Default: 25%)";
        public const string MaxRoamingNobles = "{=WIP_c7Jp2Nf}Max Roaming Nobles Per Town";
        public const string MaxRoamingNoblesHint = "{=WIP_v4Ls8Qe}Most lords walking a town's streets at once. (Default: 3)";
        public const string NoblesPartyLeaveMode = "{=WP_MCM_NOBLES_LEAVE}Leave Party When";
        public const string NoblesPartyLeaveModeHint = "{=WP_MCM_NOBLES_LEAVE_HINT}When a noble riding in a party leaves it so the clan can field a new party. Checked only while the clan is below its party limit; the game spawns the party next day. (Default: No Free Nobles Or Better Candidate)";
        public const string NoblesPartyLeaveConsider = "{=WP_MCM_NOBLES_LEAVE_CONSIDER}Consider Leaving At Party Size";
        public const string NoblesPartyLeaveConsiderHint = "{=WP_MCM_NOBLES_LEAVE_CONSIDER_HINT}Only consider leaving once the party is at least this full. 0% = ignore size. (Default: 0%)";
        public const string NoblesPartyLeaveChance = "{=WP_MCM_NOBLES_LEAVE_CHANCE}Leave Chance";
        public const string NoblesPartyLeaveChanceHint = "{=WP_MCM_NOBLES_LEAVE_CHANCE_HINT}Daily chance to leave once the conditions above are met. (Default: 1%)";
        public const string NoblesPartyPregnant = "{=WP_MCM_NOBLES_PREGNANT}Allow Pregnant Nobles";
        public const string NoblesPartyPregnantHint = "{=WP_MCM_NOBLES_PREGNANT_HINT}Pregnant nobles may join and stay in parties. (Default: Off)";
        public const string PartyGenderNobleMode = "{=WP_MCM_NOBLES_GENDER}Eligible Noble Gender";
        public const string PartyGenderNobleModeHint = "{=WP_MCM_NOBLES_GENDER_HINT}Restrict which nobles join parties. (Default: Any)";
        public const string TavernSpawn = "{=WP_MCM_TAVERN_ENABLE}Enable Tavern Spawns";
        public const string TavernSpawnHint = "{=WP_MCM_TAVERN_ENABLE_HINT}Daily top-up / trim of wanderers in every town tavern. (Default: On)";
        public const string MinTavernWanderers = "{=WP_MCM_MIN_TAVERN}Min Wanderers Per Tavern";
        public const string MinTavernWanderersHint = "{=WP_MCM_MIN_TAVERN_HINT}Taverns below this are topped up daily. Must be ≤ Max or spawning is skipped. (Default: 3)";
        public const string MaxTavernWanderers = "{=WP_MCM_MAX_TAVERN}Max Wanderers Per Tavern";
        public const string MaxTavernWanderersHint = "{=WP_MCM_MAX_TAVERN_HINT}Taverns above this have excess wanderers removed daily. (Default: 6)";
        public const string TavernCultureMatch = "{=WP_MCM_TAVERN_CULTURE}Culture-Matched Spawns";
        public const string TavernCultureMatchHint = "{=WP_MCM_TAVERN_CULTURE_HINT}Spawned wanderers match the town's culture. Applies to mod and vanilla spawns; falls back to any culture if no matching template exists. (Default: On)";
        public const string TavernUniqueWanderers = "{=WP_MCM_TAVERN_UNIQUE}Unique Wanderers Only";
        public const string TavernUniqueWanderersHint = "{=WP_MCM_TAVERN_UNIQUE_HINT}Never spawn a wanderer whose template already has a living hero (prevents duplicates). Spawn is skipped if no free template exists. (Default: Off)";
        public const string RefreshWanderers = "{=WP_MCM_REFRESH_TAVERN}Refresh All Taverns Now";
        public const string RefreshWanderersButton = "{=WP_MCM_REFRESH_TAVERN_BTN}Refresh";
        public const string RefreshWanderersHint = "{=WP_MCM_REFRESH_TAVERN_HINT}Apply the Min/Max limits to every tavern immediately.";
        public const string WanderersRoamTownCenter = "{=WIP_Rt4vN8q}Wanderers Roam Town Streets";
        public const string WanderersRoamTownCenterHint = "{=WIP_h2KcW7s}Hireable wanderers walk around the town center during the day and return to the tavern at night or in heavy rain and blizzards. (Default: On)";
        public const string KeepMetWanderers = "{=WIP_q7Lm2Xa}Keep Met Wanderers";
        public const string KeepMetWanderersHint = "{=WIP_Z9dk4Rf}Wanderers you have met are never removed: not by vanilla's daily cleanup, the tavern Max trim, or Clear Excess Wanderers. (Default: On)";
        public const string WandererContinuity = "{=WIP_c3Vt8Hn}Wanderer Continuity";
        public const string WandererContinuityHint = "{=WIP_P5wq1Ld}Wanderers are never removed for no reason: no random removals, no Max trim, no daily spawns, and dead wanderers keep their encyclopedia entry. Taverns are filled on a new game, then topped up once a year on the first day of summer. Off = daily top-up and trim. (Default: On)";
        public const string YearlyNewWanderers = "{=WIP_k8Yr2Ms}Yearly New Wanderers";
        public const string YearlyNewWanderersHint = "{=WIP_T4gx9Bz}Most wanderers added across the world on the first day of summer. Towns below Min get them first, then towns below Max. Needs Wanderer Continuity. (Default: 5)";
        public const string EnableCompanions = "{=WP_MCM_PLAYER_MAX_ENABLE}Override Companion Limit";
        public const string EnableCompanionsHint = "{=WP_MCM_PLAYER_MAX_ENABLE_HINT}Use the two values below instead of the vanilla companion limit. (Default: On)";
        public const string MaxCompanions = "{=WP_MCM_PLAYER_MAX}Base Max Companions";
        public const string MaxCompanionsHint = "{=WP_MCM_PLAYER_MAX_HINT}Companion slots at clan tier 0. (Vanilla & Default: 3)";
        public const string MaxCompanionsTier = "{=WP_MCM_PLAYER_TIER}Bonus Companions Per Clan Tier";
        public const string MaxCompanionsTierHint = "{=WP_MCM_PLAYER_TIER_HINT}Extra companion slots per clan tier. (Vanilla & Default: 1)";
        public const string PlayerCostMultiplier = "{=WP_MCM_PLAYER_COST}Hiring Cost Multiplier";
        public const string PlayerCostMultiplierHint = "{=WP_MCM_PLAYER_COST_HINT}Multiplier on the price you pay to hire wanderers. (Default: 1.0)";
        public const string CompanionTransfer = "{=WP_MCM_PLAYER_COMPANION_TRANSFER}Allow Hero Transfer Between Clan Parties";
        public const string CompanionTransferHint = "{=WP_MCM_PLAYER_COMPANION_TRANSFER_HINT}Move companions and family between your clan's parties and garrisons from the party screen. (Default: On)";
        public const string FollowersEnterLordsHall = "{=WIP_k9Wd5Hm}Followers Enter Lord's Hall";
        public const string FollowersEnterLordsHallHint = "{=WIP_g2Rv7Xt}Clan lords and companions following you also come into the lord's hall. They still stay out of the arena. (Default: On)";
        public const string EnableMakeFamilyDialogues = "{=WP_MCM_DIAL_FAMILY}'Make Family' Dialogue";
        public const string EnableMakeFamilyDialoguesHint = "{=WP_MCM_DIAL_FAMILY_HINT}Adds a dialogue to adopt a companion into your family. Takes effect after reloading the save. (Default: On)";
        public const string EnableMakeNobleDialogue = "{=WP_MCM_DIAL_NOBLE}'Make Noble' Dialogue";
        public const string EnableMakeNobleDialogueHint = "{=WP_MCM_DIAL_NOBLE_HINT}Adds a dialogue to ennoble a companion. Takes effect after reloading the save. (Default: On)";
        public const string EnableHeroXpMultipliers = "{=WP_MCM_XP_ENABLE}Enable Hero XP Multipliers";
        public const string EnableHeroXpMultipliersHint = "{=WP_MCM_XP_ENABLE_HINT}Scale all skill XP heroes gain (battles, sieges, tournaments, hideouts, simulated battles and non-combat skills) per category below. (Default: Off)";
        public const string XpPlayer = "{=WP_MCM_XP_PLAYER}Player";
        public const string XpPlayerHint = "{=WP_MCM_XP_PLAYER_HINT}XP multiplier for your own character. (Default: 1.0)";
        public const string XpPlayerClanCompanions = "{=WP_MCM_XP_PLAYER_COMPANIONS}Player Clan Companions";
        public const string XpPlayerClanCompanionsHint = "{=WP_MCM_XP_PLAYER_COMPANIONS_HINT}XP multiplier for wanderers in your clan. (Default: 1.0)";
        public const string XpPlayerClanNobles = "{=WP_MCM_XP_PLAYER_NOBLES}Player Clan Nobles";
        public const string XpPlayerClanNoblesHint = "{=WP_MCM_XP_PLAYER_NOBLES_HINT}XP multiplier for family members and nobles in your clan. (Default: 1.0)";
        public const string XpAiLords = "{=WP_MCM_XP_AI_LORDS}AI Lords";
        public const string XpAiLordsHint = "{=WP_MCM_XP_AI_LORDS_HINT}XP multiplier for nobles of kingdom clans. (Default: 1.0)";
        public const string XpAiWanderers = "{=WP_MCM_XP_AI_WANDERERS}AI Wanderers";
        public const string XpAiWanderersHint = "{=WP_MCM_XP_AI_WANDERERS_HINT}XP multiplier for wanderers hired by AI kingdom clans. (Default: 1.0)";
        public const string XpMercenaries = "{=WP_MCM_XP_MERCENARIES}Mercenaries & Minor Factions";
        public const string XpMercenariesHint = "{=WP_MCM_XP_MERCENARIES_HINT}XP multiplier for lords and wanderers of mercenary / minor-faction clans. (Default: 1.0)";
        public const string EnableWandererDevelopment = "{=WP_MCM_DEV_ENABLE}Enable Wanderer Development";
        public const string EnableWandererDevelopmentHint = "{=WP_MCM_DEV_ENABLE_HINT}On spawn, strengthen a wanderer's existing template skills (a Healer stays a healer) and derive matching focus, attributes and level. (Default: On)";
        public const string WandererMinAge = "{=WP_MCM_DEV_MIN_AGE}Min Age";
        public const string WandererMinAgeHint = "{=WP_MCM_DEV_MIN_AGE_HINT}Wanderers younger than this are re-rolled into the range. (Default: 22)";
        public const string WandererMaxAge = "{=WP_MCM_DEV_MAX_AGE}Max Age";
        public const string WandererMaxAgeHint = "{=WP_MCM_DEV_MAX_AGE_HINT}Wanderers older than this are re-rolled into the range. (Default: 38)";
        public const string WandererPrimarySkillBonus = "{=WP_MCM_DEV_PRIMARY}Primary Skills Bonus (%)";
        public const string WandererPrimarySkillBonusHint = "{=WP_MCM_DEV_PRIMARY_HINT}Bonus applied to the wanderer's 2 strongest template skills. (Default: 30)";
        public const string WandererSecondarySkillBonus = "{=WP_MCM_DEV_SECONDARY}Secondary Skills Bonus (%)";
        public const string WandererSecondarySkillBonusHint = "{=WP_MCM_DEV_SECONDARY_HINT}Bonus applied to the next 3 strongest template skills. (Default: 15)";
        public const string WandererSkillCap = "{=WP_MCM_DEV_CAP}Skill Cap";
        public const string WandererSkillCapHint = "{=WP_MCM_DEV_CAP_HINT}Bonuses never push a skill above this value. (Default: 200)";
        public const string WandererAgeScaling = "{=WP_MCM_DEV_AGE_SCALING}Age Scaling";
        public const string WandererAgeScalingHint = "{=WP_MCM_DEV_AGE_SCALING_HINT}Bonus scales with age: Min Age gets half the bonus, Max Age gets the full bonus. (Default: On)";
        public const string WandererAutoAttributes = "{=WP_MCM_DEV_AUTO_ATTR}Match Focus, Attributes & Level";
        public const string WandererAutoAttributesHint = "{=WP_MCM_DEV_AUTO_ATTR_HINT}Raise focus points and attributes so each skill sits within its learning limit, and recompute level from skills. Never lowers vanilla values. (Default: On)";
        public const string RecruitBEVillageWanderers = "{=WP_MCM_COMPAT_BE_INNS}Recruit 'BE – Settlement Interactions' Village Wanderers";
        public const string RecruitBEVillageWanderersHint = "{=WP_MCM_COMPAT_BE_INNS_HINT}If Bannerlord Expanded – Settlement Interactions is installed, AI lords entering a village may hire the wanderers it spawns there. (Default: On)";
        public const string MaxTotalWanderers = "{=WP_MCM_MAX_CLEAN}Max Total Wanderers";
        public const string MaxTotalWanderersHint = "{=WP_MCM_MAX_CLEAN_HINT}Target for the 'Clear Excess Wanderers' button. (Default: 200)";
        public const string AllClans = "{=WP_MCM_CLEAN_CLAN}Count Clan Wanderers";
        public const string AllClansHint = "{=WP_MCM_CLEAN_CLAN_HINT}Wanderers already hired by AI clans count toward the limit above. (Default: Off)";
        public const string ClearWanderers = "{=WP_MCM_CLEAN}Clear Excess Wanderers";
        public const string ClearWanderersButton = "{=WP_MCM_CLEAN_BTN}Clear";
        public const string ClearWanderersHint = "{=WP_MCM_CLEAN_HINT}Remove unhired wanderers until the total is at or below the limit above.";
        public const string GroupTechnical = "{=WIP_t4Hn8Qe}Technical settings";
        public const string LoggingEnabled = "{=WIP_L2xw9Pk}Logging for debugging";
        public const string LoggingEnabledHint = "{=WIP_s7Gd3Vy}Writes mod activity to a log file in the mod's logs folder (English only). (Default: Off)";
        #endregion

        #region Notifications
        public const string RecruitMessage = "{=wp_recruit_message}{LORD} hired {WANDERER} in {SETTLEMENT}.";
        public const string UnknownLocation = "{=WIP_e5Kq1Zm}an unknown location";
        public const string FiringMessage = "{=wp_firing_message}{CLAN} fired {WANDERER}.";
        public const string RefreshDone = "{=wp_refresh_done}Cleared {CLEAR} and spawned {SPAWN} wanderers across all towns.";
        public const string ExcessWanderers = "{=wp_excess_wanderers}No excess wanderers to clear ({COUNT}/{MAX}).";
        public const string ClearDone = "{=wp_clear_done}Cleared {REMOVE} wanderers (kept {MAX}).";
        #endregion

        #region Family dialog
        public const string FamilyRoot = "{=wp_family_root}I want to make you part of my family.";
        public const string FamilyMenuNpc = "{=wp_family_menu_npc}Very well - how shall I join your family?";
        public const string FamilyAsParent = "{=wp_family_as_parent}...as my parent.";
        public const string FamilyAsSibling = "{=wp_family_as_sibling}...as my sibling.";
        public const string FamilyAsChild = "{=wp_family_as_child}...as my child.";
        public const string FamilyCancel = "{=wp_family_cancel}Actually, never mind.";
        public const string FamilySiblingError = "{=wp_family_sibling_error}Can't, no parents for both heroes.";
        public const string FamilyConfirm = "{=wp_family_confirm}I am grateful to have become a member of your family";
        #endregion

        #region Noble promotion dialog
        public const string PromoteRoot = "{=wp_comp_promote_root}I want you to be made a noble.";
        public const string PromoteNpc = "{=wp_promote_npc}Are you sure, my Lord?";
        public const string PromoteConfirm = "{=wp_promote_confirm}Rise up - henceforth you are a noble of my realm!";
        public const string PromoteCancel = "{=wp_promote_cancel}On second thought, never mind.";
        public const string PromoteDone = "{=wp_promote_done}Thank you my lord, I won't disappoint you.";
        #endregion

        #region Party member dialog
        public const string OtherHeroRoot = "{=wp_other_hero_root}I want to speak with other member of your party.";
        public const string OtherHeroMenuNpc = "{=wp_other_hero_menu_npc}Very well - who would you like to talk to?";
        #endregion

        #region Clan screen
        public const string FollowMe = "{=WIP_Fq3kT9z}Follow Me";
        public const string FollowMeHint = "{=WIP_mL7xP2c}This hero walks with you through town, castle and village scenes (streets and tavern).";
        #endregion

        #region Party tooltip
        public const string TooltipRoles = "{=WP_TOOLTIP_ROLES}Roles";
        #endregion

        #region Vanilla
        public const string RoleScout = "{=92M0Pb5T}Scout";
        public const string RoleSurgeon = "{=QBPrRdQJ}Surgeon";
        public const string RoleEngineer = "{=7h6cXdW7}Engineer";
        public const string RoleQuartermaster = "{=redwEIlW}Quartermaster";
        public const string RoleFirstMate = "{=aBAPCS3y}First Mate";
        public const string RoleNavigator = "{=MxSalCZz}Navigator";
        #endregion
    }
}
