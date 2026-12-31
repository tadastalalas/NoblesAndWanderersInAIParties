using TaleWorlds.Localization;

namespace WanderersInParties.Core;

// Every user-facing string of the mod. Text ids are released: never rename or reuse them.
internal static class Texts
{
    #region Settings
    public static readonly TextObject ModName = new(Ids.ModName);
    #endregion

    // Set for {PARTNER} in Ids.PartnerLeavesToo and Ids.Married*.
    internal const string PartnerVariable = "PARTNER";

    #region Notifications
    internal static TextObject RecruitMessage(TextObject lord, TextObject wanderer, TextObject settlement) =>
        new TextObject(Ids.RecruitMessage).SetTextVariable("LORD", lord).SetTextVariable("WANDERER", wanderer).SetTextVariable("SETTLEMENT", settlement);
    public static readonly TextObject UnknownLocation = new(Ids.UnknownLocation);
    internal static TextObject RefreshDone(int cleared, int spawned) =>
        new TextObject(Ids.RefreshDone).SetTextVariable("CLEAR", cleared).SetTextVariable("SPAWN", spawned);
    internal static TextObject ExcessWanderers(int count, int max) =>
        new TextObject(Ids.ExcessWanderers).SetTextVariable("COUNT", count).SetTextVariable("MAX", max);
    internal static TextObject ClearDone(int removed, int max) =>
        new TextObject(Ids.ClearDone).SetTextVariable("REMOVE", removed).SetTextVariable("MAX", max);
    internal static TextObject DepartureMessage(TextObject wanderer, TextObject clan) =>
        new TextObject(Ids.DepartureMessage).SetTextVariable("WANDERER", wanderer).SetTextVariable("CLAN", clan);
    internal static TextObject LeavingSoonMessage(TextObject wanderer) =>
        new TextObject(Ids.LeavingSoonMessage).SetTextVariable("WANDERER", wanderer);
    internal static TextObject PromotionMessage(TextObject leader, TextObject wanderer, TextObject clan) =>
        new TextObject(Ids.PromotionMessage).SetTextVariable("LEADER", leader).SetTextVariable("WANDERER", wanderer).SetTextVariable("CLAN", clan);
    internal static TextObject GovernorConflict() => new TextObject(Ids.GovernorConflict).SetTextVariable("MOD", ModName);
    #endregion

    #region Encyclopedia
    // years < 0 = service length unknown (hired before the mod tracked him); place null = no recorded victory.
    internal static TextObject PromotionRecord(TextObject clan, TextObject leader, int year, int years, int won, int defeated, TextObject? place) =>
        new TextObject(Ids.PromotionRecord)
            .SetTextVariable("CLAN", clan).SetTextVariable("LEADER", leader).SetTextVariable("YEAR", year)
            .SetTextVariable("HAS_YEARS", years >= 0 ? 1 : 0).SetTextVariable("YEARS", years).SetTextVariable("YEARS_PLURAL", years != 1 ? 1 : 0)
            .SetTextVariable("WON", won).SetTextVariable("WON_PLURAL", won != 1 ? 1 : 0)
            .SetTextVariable("DEFEATED", defeated).SetTextVariable("DEFEATED_PLURAL", defeated != 1 ? 1 : 0)
            .SetTextVariable("HAS_PLACE", place != null ? 1 : 0).SetTextVariable("PLACE", place ?? TextObject.GetEmpty());
    internal static TextObject EncyclopediaTextWithRecord(TextObject text, TextObject record) =>
        new TextObject(Ids.EncyclopediaTextWithRecord).SetTextVariable("TEXT", text).SetTextVariable("RECORD", record);
    public static readonly TextObject DefeatedLabel = new(Ids.DefeatedLabel);
    internal static TextObject DefeatedValue(int total, int troops, int bandits, int mercenaries, int heroes) =>
        new TextObject(Ids.DefeatedValue).SetTextVariable("TOTAL", total).SetTextVariable("TROOPS", troops).SetTextVariable("BANDITS", bandits)
            .SetTextVariable("MERCENARIES", mercenaries).SetTextVariable("HEROES", heroes);
    public static readonly TextObject BattlesLabel = new(Ids.BattlesLabel);
    internal static TextObject BattlesValue(int won, int fought) =>
        new TextObject(Ids.BattlesValue).SetTextVariable("WON", won).SetTextVariable("FOUGHT", fought);
    public static readonly TextObject LargestVictoryLabel = new(Ids.LargestVictoryLabel);
    internal static TextObject LargestVictoryValue(TextObject place, int year, int size) =>
        new TextObject(Ids.LargestVictoryValue).SetTextVariable("PLACE", place).SetTextVariable("YEAR", year).SetTextVariable("SIZE", size);
    public static readonly TextObject SortDefeated = new(Ids.SortDefeated);
    #endregion

    #region Encyclopedia wanderer description
    internal static TextObject WandererOrigin(bool female, TextObject wanderer, TextObject settlement) =>
        new TextObject(Ids.WandererOrigin).SetTextVariable("FEMALE", female ? 1 : 0).SetTextVariable("WANDERER", wanderer).SetTextVariable("SETTLEMENT", settlement);
    internal static TextObject ServesLord(bool female, TextObject lord, TextObject clan) =>
        new TextObject(Ids.ServesLord).SetTextVariable("FEMALE", female ? 1 : 0).SetTextVariable("LORD", lord).SetTextVariable("CLAN", clan);
    internal static TextObject ServesClan(bool female, TextObject clan) =>
        new TextObject(Ids.ServesClan).SetTextVariable("FEMALE", female ? 1 : 0).SetTextVariable("CLAN", clan);
    internal static TextObject LeadsParty(bool female, TextObject party) =>
        new TextObject(Ids.LeadsParty).SetTextVariable("FEMALE", female ? 1 : 0).SetTextVariable("PARTY", party);
    internal static TextObject RidesWithRoles(bool female, TextObject party, TextObject roles) =>
        new TextObject(Ids.RidesWithRoles).SetTextVariable("FEMALE", female ? 1 : 0).SetTextVariable("PARTY", party).SetTextVariable("ROLES", roles);
    internal static TextObject RidesAsFighter(bool female, TextObject party) =>
        new TextObject(Ids.RidesAsFighter).SetTextVariable("FEMALE", female ? 1 : 0).SetTextVariable("PARTY", party);
    internal static TextObject LookingForWork(bool female, TextObject settlement) =>
        new TextObject(Ids.LookingForWork).SetTextVariable("FEMALE", female ? 1 : 0).SetTextVariable("SETTLEMENT", settlement);
    internal static TextObject JoinSentences(TextObject first, TextObject second) =>
        new TextObject(Ids.JoinSentences).SetTextVariable("FIRST", first).SetTextVariable("SECOND", second);
    internal static TextObject JoinList(TextObject list, TextObject item) =>
        new TextObject(Ids.JoinList).SetTextVariable("LIST", list).SetTextVariable("ITEM", item);
    #endregion

    #region Encyclopedia service history
    internal static TextObject HistoryHired(bool female, TextObject wanderer, TextObject lord, TextObject clan) =>
        new TextObject(Ids.HistoryHired).SetTextVariable("FEMALE", female ? 1 : 0).SetTextVariable("WANDERER", wanderer).SetTextVariable("LORD", lord).SetTextVariable("CLAN", clan);
    #endregion

    #region Encyclopedia battle records
    public static readonly TextObject BattleRecordsTitle = new(Ids.BattleRecordsTitle);
    #endregion

    #region Clan screen
    public static readonly TextObject FollowMe = new(Ids.FollowMe);
    public static readonly TextObject FollowMeHint = new(Ids.FollowMeHint);
    #endregion

    #region Married wanderers
    internal static TextObject MarriedTo(TextObject partner) => new TextObject(Ids.MarriedTo).SetTextVariable(PartnerVariable, partner);
    internal static TextObject MarriedHiredTogether(TextObject partner) => new TextObject(Ids.MarriedHiredTogether).SetTextVariable(PartnerVariable, partner);
    internal static TextObject MarriedStayTogether(TextObject partner) => new TextObject(Ids.MarriedStayTogether).SetTextVariable(PartnerVariable, partner);
    #endregion

    #region Party tooltip
    public static readonly TextObject TooltipRoles = new(Ids.TooltipRoles);
    public static readonly TextObject AllRoles = new(Ids.AllRoles);
    public static readonly TextObject OtherRoles = new(Ids.OtherRoles);
    #endregion

    #region Hero tooltip
    public static readonly TextObject TooltipParty = new(Ids.TooltipParty);
    public static readonly TextObject TooltipRole = new(Ids.TooltipRole);
    public static readonly TextObject RoleLeader = new(Ids.RoleLeader);
    public static readonly TextObject RoleFighter = new(Ids.RoleFighter);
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
        public const string GroupAiWanderersContracts = "{=WIP_fX0toXb}Contracts";
        public const string GroupAiWanderersPromotion = "{=MCM_PROMOTION}Promotion";
        public const string GroupAiWanderersEquipment = "{=MCM_EQUIPMENT}Equipment";
        public const string GroupAiPartyRoles = "{=MCM_AI_ROLES}AI Party Roles";
        public const string GroupAiNobles = "{=MCM_NOBLES_IN_PARTIES}AI Nobles";
        public const string GroupAiNoblesLeave = "{=MCM_NOBLES_LEAVE}Leave Settings";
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
        public const string LeaveAlways = "{=WP_MCM_LEAVE_ALWAYS}Always";
        public const string SwapNever = "{=WP_MCM_SWAP_NEVER}Never";
        public const string SwapCommandThenAge = "{=WP_MCM_SWAP_CMD_AGE}Command → Age";
        public const string SwapAgeThenCommand = "{=WP_MCM_SWAP_AGE_CMD}Age → Command";
        public const string OnlyClanLeadersCanHireWanderers = "{=WP_MCM_CLAN_LEADERS_CAN_HIRE}Only Clan Leaders Can Hire";
        public const string OnlyClanLeadersCanHireWanderersHint = "{=WP_MCM_CLAN_LEADERS_CAN_HIRE_HINT}Only clan leaders hire wanderers; other lords never do. (Default: Off)";
        public const string SameCulture = "{=WP_MCM_RECRUIT_CULTURE}Hire Same Culture Only";
        public const string SameCultureHint = "{=WP_MCM_RECRUIT_CULTURE_HINT}Clans only hire wanderers of their own culture. When off, wanderers of the clan's culture are still preferred. (Default: On)";
        public const string PartyGenderWandererMode = "{=WP_MCM_GENDER}Eligible Wanderer Gender";
        public const string PartyGenderWandererModeHint = "{=WP_MCM_GENDER_HINT}AI clans only hire wanderers of this gender. Also applies to starting wanderers. Those already hired stay. (Default: Any)";
        public const string HiringPriceMultiplier = "{=WIP_DY8fQsv}Hiring Price Multiplier";
        public const string HiringPriceMultiplierHint = "{=WIP_cMo7LA9}Multiplies the price of hiring a wanderer, for AI lords and for you. The base price is the game's own (gear value and level). Relation with the hirer changes it: -10 or worse +20%, +10 or better -20%, +20 or better -50%; at -20 or worse the wanderer refuses. (Default: 100%)";
        public const string MaxHireGoldShare = "{=WIP_tFk2Twi}Max Share Of Gold For One Hire";
        public const string MaxHireGoldShareHint = "{=WIP_xX2ZMuP}An AI lord hires a wanderer only if the price is at most this share of his own gold. The same rule applies when a contract is renewed. (Default: 50%)";
        public const string FighterMinCombatSkill = "{=WIP_0L35izH}Fighter Minimum Combat Skill";
        public const string FighterMinCombatSkillHint = "{=WIP_i45FEqu}A wanderer or noble whose best combat skill (One Handed, Two Handed, Polearm, Bow, Crossbow or Throwing) is at least this counts as a fighter: a reason for AI lords to hire him or take him into a party. Noblewomen also need Minimum Combat Skill For Noblewomen to ride along. (Default: 100)";
        public const string ShowHireDepartureMessages = "{=WIP_0Bmry6j}Show AI Hire And Departure Messages";
        public const string ShowHireDepartureMessagesHint = "{=WIP_KwJ91zV}Show a message when an AI lord hires a wanderer or a wanderer leaves an AI clan. (Default: Off)";
        public const string ContractYears = "{=WIP_MgB2J6Y}Contract Length (Years)";
        public const string ContractYearsHint = "{=WIP_C1Ize46}AI lords hire wanderers for this many years. On the first day of summer, an expired contract is renewed and paid again if the wanderer holds a party role, governs a fief or is a fighter and the clan can afford him; otherwise he goes home. (Default: 1)";
        public const string UnpaidWageDays = "{=WIP_gjY0DpG}Unpaid Wage Days Before Leaving";
        public const string UnpaidWageDaysHint = "{=WIP_L3nnElm}On the first day of each season, wanderers leave an AI party that could not pay its wages on at least this many days of the past season. Wanderers who govern a fief leave when the clan leader could not pay them that often. (Default: 7)";
        public const string PromotionYearsOfService = "{=WIP_zIdFB8f}Years Of Service";
        public const string PromotionYearsOfServiceHint = "{=WIP_8zDItIZ}On the first day of summer, each AI clan leader may raise one of his wanderers to the nobility. The wanderer needs at least this many years with the clan. The best record wins: most battles won, then most enemies defeated, then longest service. (Default: 3)";
        public const string PromotionBattlesWon = "{=WIP_No9CuuL}Battles Won";
        public const string PromotionBattlesWonHint = "{=WIP_0Fhcs7w}Battles the wanderer must have won to be raised to the nobility. Raids, hideouts and fights against fewer than 5 enemies don't count. Counting starts when the mod is installed. (Default: 20)";
        public const string PromotionEnemiesDefeated = "{=WIP_2qVpiNl}Enemies Defeated";
        public const string PromotionEnemiesDefeatedHint = "{=WIP_oYqAG7n}Enemies the wanderer must have killed or knocked out to be raised to the nobility. (Default: 10)";
        public const string PromotionRoleHalvesRequirements = "{=WIP_GV3V6tZ}Party Role Halves Battle Requirements";
        public const string PromotionRoleHalvesRequirementsHint = "{=WIP_4PFEBbv}A wanderer who holds a party role (surgeon, quartermaster, scout, engineer...) needs only half the battles won and enemies defeated. (Default: On)";
        public const string NobleCapOverride = "{=WIP_Ok1BxZN}Noble Cap Override";
        public const string NobleCapOverrideHint = "{=WIP_02oyiSw}No promotion while the clan has this many living lords or more, children included. 0 = the game's own family size limit: 4 + 4 × clan tier. (Default: 0)";
        public const string ShowPromotionMessages = "{=WIP_MB0Fmbs}Show Promotion Messages";
        public const string ShowPromotionMessagesHint = "{=WIP_WPP1vWA}Show a message when an AI clan raises a wanderer to the nobility. (Default: On)";
        public const string WhichPartyMode = "{=WP_MCM_PARTY_WHICH}Which Party To Join";
        public const string WhichPartyModeHint = "{=WP_MCM_PARTY_WHICH_HINT}Which clan party a wanderer joins. Each party holds at most its share of the clan's companion limit (the clan leader's party twice as much). Hiring Party: he joins the party of the lord who hired him (not hired if that party is full). A hired wanderer who lost his party joins the next clan party that comes to his settlement. (Default: Hiring Party)";
        public const string StartingWanderersPerParty = "{=WIP_s4Wn7Kp}Starting Wanderers Per Party";
        public const string StartingWanderersPerPartyHint = "{=WIP_h2Tr9Qx}New campaigns only. Each lord party of an AI kingdom clan starts with this many new wanderers, free, up to the clan's companion limit. Ruling clans and higher-tier clans are filled first. Uses Hire Same Culture Only. 0 = off: AI clans start without wanderers, like you. (Default: 0)";
        public const string StartingWanderersLeaderOnly = "{=WIP_c8Lp3Vd}Starting Wanderers Only For Clan Leaders";
        public const string StartingWanderersLeaderOnlyHint = "{=WIP_m5Jy6Bz}Only the clan leader's own party gets starting wanderers. (Default: Off)";
        public const string PromoteSameCulture = "{=WP_MCM_PROMOTE_CULTURE}Promote Same Culture Only";
        public const string PromoteSameCultureHint = "{=WP_MCM_PROMOTE_CULTURE_HINT}Clans only raise wanderers of their own culture to the nobility. (Default: On)";
        public const string ChangeName = "{=WP_MCM_CHANGE_NAME}Remove Nickname On Promotion";
        public const string ChangeNameHint = "{=WP_MCM_CHANGE_NAME_HINT}Promoted wanderers drop their nickname (e.g. 'the Swift'). (Default: On)";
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
        public const string PreferRoleWanderersHint = "{=WP_MCM_AI_ROLES_HIRE_HINT}AI lords hire a wanderer only for a reason: he is more skilled than anyone in the party for a role (Surgeon, Quartermaster, Scout, Engineer, in this order), or he is a fighter. On: role wanderers first, then fighters. Off: fighters first. Roles need Enable AI Party Roles. (Default: On)";
        public const string NoblesParty = "{=WP_MCM_NOBLES}Enable Nobles In Parties";
        public const string NoblesPartyHint = "{=WP_MCM_NOBLES_HINT}Idle clan nobles join their clan's parties when they fill a party role or are fighters, and leave when they no longer do. Nobles needed as governors of an empty fief stay home. The clan leader, governors, the first heir, pregnant nobles, hostages and children are never moved, and one adult lord always stays home. (Default: On)";
        public const string NoblesPartyLimit = "{=WP_MCM_NOBLES_JOIN_EARLY}Join Even Below Party Limit";
        public const string NoblesPartyLimitHint = "{=WP_MCM_NOBLES_JOIN_EARLY_HINT}Nobles join parties even while the clan could still field more parties. Off = only when the clan's party limit is reached. (Default: Off)";
        public const string NoblewomenMinCombatSkill = "{=WIP_h2Wn6Fc}Minimum Combat Skill For Noblewomen";
        public const string NoblewomenMinCombatSkillHint = "{=WIP_u7Kd3Xq}Noblewomen of AI clans ride along as fighters only from this combat skill; the general minimum for fighters still counts when it is higher. Those who fill a party role still ride, and leading their own party is not affected. (Default: 150)";
        public const string NoblesMaxPerParty = "{=WP_MCM_NOBLES_MAX_PARTY}Max Nobles Per Party";
        public const string NoblesMaxPerPartyHint = "{=WP_MCM_NOBLES_MAX_PARTY_HINT}Maximum non-leader nobles a single party may hold. 0 = unlimited. (Default: 0)";
        public const string NoblesWhichPartyMode = "{=WP_MCM_NOBLES_PARTY_WHICH}Which Party To Join";
        public const string NoblesWhichPartyModeHint = "{=WP_MCM_NOBLES_PARTY_WHICH_HINT}Which clan party a noble joins. Hiring Party: an idle noble joins the clan party that comes to his settlement and takes him in. (Default: Hiring Party)";
        public const string NoblesPartySwapMode = "{=WP_MCM_NOBLES_SWAP}Leadership Swap";
        public const string NoblesPartySwapModeHint = "{=WP_MCM_NOBLES_SWAP_HINT}When a joining noble takes over party leadership, using the game's own party-command score. Older saves: re-select this option. (Default: Command → Age)";
        public const string NoblesRoamTownCenter = "{=WIP_n5Hd2Lp}Nobles Roam Town Streets";
        public const string NoblesRoamTownCenterHint = "{=WIP_q8Zr3Mv}Some lords visiting a town walk around the town center during the day instead of waiting in the keep. The governor, the town owner and the ruler stay at their posts. (Default: On)";
        public const string NobleRoamChance = "{=WIP_b3Tx9Kw}Noble Roam Chance";
        public const string NobleRoamChanceHint = "{=WIP_y6Gm4Rd}Daily chance for each visiting lord to walk the streets. (Default: 25%)";
        public const string MaxRoamingNobles = "{=WIP_c7Jp2Nf}Max Roaming Nobles Per Town";
        public const string MaxRoamingNoblesHint = "{=WIP_v4Ls8Qe}Most lords walking a town's streets at once. (Default: 3)";
        public const string AiGovernors = "{=WIP_g4Vr8Ts}AI Clans Appoint Proper Governors";
        public const string AiGovernorsHint = "{=WIP_m9Pb2Ja}AI clans choose governors whose perks and skills help that town or castle, call idle riders back to an empty fief, and let a governor lead a party only when someone can replace him. Off = the game chooses. (Default: On)";
        public const string GovernorCulture = "{=WIP_r8Kd5Wm}Prefer Governors of the Same Culture";
        public const string GovernorCultureHint = "{=WIP_y2Nf6Cx}When AI clans choose a governor, they prefer someone of the same culture as that town or castle, but only when he is also good at the job. Off = culture doesn't matter. Needs AI Clans Appoint Proper Governors. (Default: On)";
        public const string WandererGovernors = "{=WIP_d6Qy5Le}Wanderers Can Be Governors";
        public const string WandererGovernorsHint = "{=WIP_z3Hc7Ug}AI clans also appoint their hired wanderers as governors and hire wanderers for an empty fief. The clan leader pays them a daily wage. Needs AI Clans Appoint Proper Governors. (Default: On)";
        public const string WandererPartyLeaders = "{=WIP_k4Wn8Rt}Wanderers Can Lead Parties";
        public const string WandererPartyLeadersHint = "{=WIP_u7Fe3Lq}When no lord of an AI clan can take a free party slot, its best hired wanderer leads the party. He never starts an army and hands the party over to a lord who joins it. Off = no new parties for wanderers; those who already lead one keep it. (Default: On)";
        public const string NoblesPartyLeaveMode = "{=WP_MCM_NOBLES_LEAVE}Leave Party When";
        public const string NoblesPartyLeaveModeHint = "{=WP_MCM_NOBLES_LEAVE_HINT}When a noble riding in a party leaves it so the clan can field a new party. Checked only while the clan is below its party limit; the game spawns the party next day. (Default: No Free Nobles Or Better Candidate)";
        public const string NoblesPartyLeaveConsider = "{=WP_MCM_NOBLES_LEAVE_CONSIDER}Consider Leaving At Party Size";
        public const string NoblesPartyLeaveConsiderHint = "{=WP_MCM_NOBLES_LEAVE_CONSIDER_HINT}Only consider leaving once the party is at least this full. 0% = ignore size. (Default: 0%)";
        public const string TavernSpawn = "{=WP_MCM_TAVERN_ENABLE}Enable Tavern Spawns";
        public const string TavernSpawnHint = "{=WP_MCM_TAVERN_ENABLE_HINT}The mod keeps Wanderers Per Town in every town tavern. Off = the game's own wanderer count. (Default: On)";
        public const string WanderersPerTown = "{=WIP_Yqd8n8o}Wanderers Per Town";
        public const string WanderersPerTownHint = "{=WIP_p3Y5B3W}Wanderers waiting in each town's tavern. A new game fills every town to this number. With Wanderer Continuity, each kingdom gets one new wanderer on the first day of every season, in its capital or in its nearest town below this number; without it, every tavern is topped up and trimmed daily. (Default: 6)";
        public const string TavernCultureMatch = "{=WP_MCM_TAVERN_CULTURE}Culture-Matched Spawns";
        public const string TavernCultureMatchHint = "{=WP_MCM_TAVERN_CULTURE_HINT}Spawned wanderers match the town's culture. Applies to mod and vanilla spawns; falls back to any culture if no matching template exists. (Default: On)";
        public const string TavernUniqueWanderers = "{=WP_MCM_TAVERN_UNIQUE}Unique Wanderers Only";
        public const string TavernUniqueWanderersHint = "{=WP_MCM_TAVERN_UNIQUE_HINT}Never spawn a wanderer whose template already has a living hero (prevents duplicates). Spawn is skipped if no free template exists. (Default: Off)";
        public const string RefreshWanderers = "{=WP_MCM_REFRESH_TAVERN}Refresh All Taverns Now";
        public const string RefreshWanderersButton = "{=WP_MCM_REFRESH_TAVERN_BTN}Refresh";
        public const string RefreshWanderersHint = "{=WP_MCM_REFRESH_TAVERN_HINT}Fill every tavern up to Wanderers Per Town now. Without Wanderer Continuity, extra wanderers are also removed.";
        public const string WanderersRoamTownCenter = "{=WIP_Rt4vN8q}Wanderers Roam Town Streets";
        public const string WanderersRoamTownCenterHint = "{=WIP_h2KcW7s}Hireable wanderers walk around the town center during the day and return to the tavern at night or in heavy rain and blizzards. (Default: On)";
        public const string KeepMetWanderers = "{=WIP_q7Lm2Xa}Keep Met Wanderers";
        public const string KeepMetWanderersHint = "{=WIP_Z9dk4Rf}Wanderers you have met are never removed: not by vanilla's daily cleanup, the daily tavern trim, or Clear Excess Wanderers. (Default: On)";
        public const string WandererContinuity = "{=WIP_c3Vt8Hn}Wanderer Continuity";
        public const string WandererContinuityHint = "{=WIP_P5wq1Ld}Wanderers are never removed for no reason: no random removals, no tavern trim, no daily spawns, and dead wanderers keep their encyclopedia entry. Taverns are filled on a new game; then each kingdom gets one new wanderer on the first day of every season (see Wanderers Per Town). Off = daily top-up and trim. (Default: On)";
        public const string EnableCompanions = "{=WP_MCM_PLAYER_MAX_ENABLE}Override Companion Limit";
        public const string EnableCompanionsHint = "{=WP_MCM_PLAYER_MAX_ENABLE_HINT}Use the two values below instead of the vanilla companion limit, for you and for every AI clan (AI lords hire up to the same limit). (Default: On)";
        public const string MaxCompanions = "{=WP_MCM_PLAYER_MAX}Base Max Companions";
        public const string MaxCompanionsHint = "{=WP_MCM_PLAYER_MAX_HINT}Companion slots at clan tier 0. (Vanilla & Default: 3)";
        public const string MaxCompanionsTier = "{=WP_MCM_PLAYER_TIER}Bonus Companions Per Clan Tier";
        public const string MaxCompanionsTierHint = "{=WP_MCM_PLAYER_TIER_HINT}Extra companion slots per clan tier. (Vanilla & Default: 1)";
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
        public const string RefreshDone = "{=wp_refresh_done}Cleared {CLEAR} and spawned {SPAWN} wanderers across all towns.";
        public const string ExcessWanderers = "{=wp_excess_wanderers}No excess wanderers to clear ({COUNT}/{MAX}).";
        public const string ClearDone = "{=wp_clear_done}Cleared {REMOVE} wanderers (kept {MAX}).";
        public const string DepartureMessage = "{=WIP_8wCZPjo}{WANDERER} left the service of {CLAN}.";
        public const string LeavingSoonMessage = "{=WIP_q7Lw3Hd}{WANDERER} will leave your clan as soon as possible.";
        public const string PromotionMessage = "{=WIP_3qYiic1}{LEADER} raised {WANDERER} to the nobility of {CLAN}.";
        public const string GovernorConflict = "{=WIP_e5Tb9Vn}{MOD}: the governor choice of Harvest And Production could not be turned off, so both mods may choose governors for AI clans. Please report this on the mod's page.";
        #endregion

        #region Hire dialog
        public const string HireRefusal = "{=WIP_xTWQy13}I won't follow you. Find someone else.";
        #endregion

        #region Dismissal
        public const string PartnerLeavesToo = "{=WIP_m4Tq8Vb}If I go, {PARTNER} goes with me. We made a vow not to part. Did we do something wrong?[ib:closed]";
        #endregion

        #region Wanderer introduction
        public const string WandererIntroduction = "{=WIP_Rv8mQ2d}I am {CONVERSATION_HERO.FIRSTNAME}. I travel these lands and sell my skills to whoever pays for them.";
        #endregion

        #region Encyclopedia
        public const string PromotionRecord = "{=WIP_kor3KeW}Raised to the nobility of {CLAN} by {LEADER} in {YEAR}, after {?HAS_YEARS}{YEARS} {?YEARS_PLURAL}years{?}year{\\?} of service, {?}{\\?}{WON} {?WON_PLURAL}battles{?}battle{\\?} won and {DEFEATED} {?DEFEATED_PLURAL}enemies{?}enemy{\\?} defeated{?HAS_PLACE}, notably at the battle near {PLACE}{?}{\\?}.";
        // Not translatable: joins the game's encyclopedia text and the promotion record.
        public const string EncyclopediaTextWithRecord = "{=!}{TEXT} {RECORD}";
        public const string DefeatedLabel = "{=WIP_DGzHJu6}Defeated:";
        public const string DefeatedValue = "{=WIP_8fH1tPQ}{TOTAL} (troops {TROOPS}, bandits {BANDITS}, mercenaries {MERCENARIES}, heroes {HEROES})";
        public const string BattlesLabel = "{=WIP_4U7ppS5}Battles:";
        public const string BattlesValue = "{=WIP_iNL70sN}won {WON} of {FOUGHT}";
        public const string LargestVictoryLabel = "{=WIP_6nDMZ2h}Largest victory:";
        public const string LargestVictoryValue = "{=WIP_XeVOI3L}near {PLACE}, {YEAR}, {SIZE} troops";
        public const string SortDefeated = "{=WIP_1FJeKDJ}Defeated";
        #endregion

        #region Encyclopedia wanderer description
        public const string WandererOrigin = "{=WIP_Hn2cV8e}{WANDERER} is a wanderer from {SETTLEMENT}.";
        public const string ServesLord = "{=WIP_z5KpM1w}{?FEMALE}She{?}He{\\?} serves {LORD} of {CLAN}.";
        public const string ServesClan = "{=WIP_r6YfN2d}{?FEMALE}She{?}He{\\?} serves {CLAN}.";
        public const string LeadsParty = "{=WIP_b9XtQ3r}{?FEMALE}She{?}He{\\?} leads {PARTY}.";
        public const string RidesWithRoles = "{=WIP_Dk6wJ0s}{?FEMALE}She{?}He{\\?} rides with {PARTY} as {ROLES}.";
        public const string RidesAsFighter = "{=WIP_m4GyL7u}{?FEMALE}She{?}He{\\?} rides with {PARTY} as a fighter.";
        public const string LookingForWork = "{=WIP_T8vNe2k}{?FEMALE}She{?}He{\\?} is looking for work in {SETTLEMENT}.";
        // Not translatable: join the description's sentences and the role names.
        public const string JoinSentences = "{=!}{FIRST} {SECOND}";
        public const string JoinList = "{=!}{LIST}, {ITEM}";
        #endregion

        #region Encyclopedia service history
        public const string HistoryHired = "{=WIP_c3PzR6y}{WANDERER} entered the service of {LORD} of {CLAN}.";
        #endregion

        #region Encyclopedia battle records
        public const string BattleRecordsTitle = "{=WIP_q7RbT4x}Battle Records";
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

        #region Married wanderers
        public const string MarriedTo = "{=WIP_G8N3v8p}Married to {PARTNER}.";
        public const string MarriedHiredTogether = "{=WIP_0stIDNc}Married to {PARTNER}. They can only be hired together.";
        public const string MarriedStayTogether = "{=WIP_EUjEYUe}Married to {PARTNER}. They stay or leave together.";
        #endregion

        #region Party tooltip
        public const string TooltipRoles = "{=WP_TOOLTIP_ROLES}Roles";
        public const string AllRoles = "{=WIP_aR4nV7c}All roles";
        public const string OtherRoles = "{=WIP_oL8eH2m}Other roles";
        #endregion

        #region Hero tooltip
        public const string TooltipParty = "{=WIP_W1sFx5h}Party";
        public const string TooltipRole = "{=WIP_j6QaU9n}Role";
        public const string RoleLeader = "{=WIP_Y2dKo8v}Leader";
        public const string RoleFighter = "{=WIP_f0LmS3t}Fighter";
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
