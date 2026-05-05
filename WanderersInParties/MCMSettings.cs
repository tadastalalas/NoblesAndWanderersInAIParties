using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Attributes;
using MCM.Abstractions.Base.Global;
using TaleWorlds.Localization;
using System;

namespace WanderersInParties
{
    public sealed class MCMSettings : AttributeGlobalSettings<MCMSettings>
    {
        public override string Id => "WanderersInParties";
        public override string DisplayName => new TextObject("{=WP_WANDERERS_IN_PARTIES}Wanderers In Parties").ToString();
        public override string FolderName => "WanderersInParties";
        public override string FormatType => "json";

        // ============================================================
        // GENERAL SETTINGS
        // ============================================================

        [SettingPropertyFloatingInteger(
            "{=WP_MCM_RECRUIT}Recruitment Probability", 0f, 1f, "#0%",
            Order = 0, RequireRestart = false,
            HintText = "{=WP_MCM_RECRUIT_HINT}Chance each wanderer joins when lord enters a settlement. (Default: 0.10)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General", GroupOrder = 0)]
        public float RecruitmentProbability { get; set; } = 0.10f;

        [SettingPropertyBool(
            "{=WP_MCM_RECRUIT_MESSAGE}Show Recruitment Messages",
            Order = 1, RequireRestart = false,
            HintText = "{=WP_MCM_RECRUIT_MESSAGE_HINT}Display a message when a lord hires a wanderer. (Default: true)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General", GroupOrder = 0)]
        public bool ShowRecruitmentMessages { get; set; } = true;

        [SettingPropertyBool(
            "{=WP_MCM_RECRUIT_CULTURE}Recruit Same Culture",
            Order = 2, RequireRestart = false,
            HintText = "{=WP_MCM_RECRUIT_CULTURE_HINT}Should clans recruit wanderers with the same culture? (Default: false)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General", GroupOrder = 0)]
        public bool SameCulture { get; set; } = false;

        [SettingPropertyFloatingInteger(
            "{=WP_MCM_COST}Cost Multiplier", 0f, 10f,
            Order = 3, RequireRestart = false,
            HintText = "{=WP_MCM_COST_HINT}Multiplier applied to (level × equipmentValue) when recruiting. (Default: 1)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General", GroupOrder = 0)]
        public float CostMultiplier { get; set; } = 1f;

        [SettingPropertyInteger(
            "{=WP_MCM_MAX_AI}Base Max Wanderers In AI Clans", 0, 100,
            Order = 4, RequireRestart = false,
            HintText = "{=WP_MCM_MAX_AI_HINT}Base maximum wanderers for AI clans. (Default: 2)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General", GroupOrder = 0)]
        public int MaxWanderersClan { get; set; } = 2;

        [SettingPropertyInteger(
            "{=WP_MCM_MAX_AI_BONUS}Max Wanderers In AI Clans Bonus Per Tier", 0, 100,
            Order = 5, RequireRestart = false,
            HintText = "{=WP_MCM_MAX_AI_BONUS_HINT}Bonus maximum wanderers for AI clans per tier level. (Default: 2)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General", GroupOrder = 0)]
        public int MaxWanderersClanTier { get; set; } = 2;

        [SettingPropertyInteger(
            "{=WP_MCM_PARTY_WHICH}Which Party To Join", 0, 4,
            Order = 7, RequireRestart = false,
            HintText = "{=WP_MCM_PARTY_WHICH_HINT}0 = random, 1 = lowest troops, 2 = lowest heroes, 3 = clan leader, 4 = best relation (Default: 0)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General", GroupOrder = 0)]
        public int WhichParty { get; set; } = 0;

        [SettingPropertyInteger(
            "{=WP_MCM_HEROES_LIMIT}Wanderers Limit Per Party", 0, 100,
            Order = 8, RequireRestart = false,
            HintText = "{=WP_MCM_HEROES_LIMIT_HINT}Maximum heroes per party for wanderers. (Default: 20)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General", GroupOrder = 0)]
        public int WanderersLimitPerParty { get; set; } = 20;

        [SettingPropertyBool(
            "{=WP_MCM_LEAD_PARTY}Wanderers Can Lead Parties",
            Order = 9, RequireRestart = false,
            HintText = "{=WP_MCM_LEAD_PARTY_HINT}If true, wanderers can lead parties. (Default: false)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General", GroupOrder = 0)]
        public bool LeadParty { get; set; } = false;

        [SettingPropertyBool(
            "{=WP_MCM_FIRE_NO_PARTY}Fire If No Party Available",
            Order = 10, RequireRestart = false,
            HintText = "{=WP_MCM_FIRE_NO_PARTY_HINT}Fire wanderers if they can't rejoin because no party was found. (Default: false)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General", GroupOrder = 0)]
        public bool FireNoParty { get; set; } = false;

        // GENERAL / WANDERER ELIGIBILITY FILTERS

        [SettingPropertyInteger(
            "{=WP_MCM_AGE}Minimum Wanderer Age", 18, 127,
            Order = 0, RequireRestart = false,
            HintText = "{=WP_MCM_AGE_HINT}Minimum age for wanderers to join parties. (Default: 18)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General/{=MCM_FILTERS}Eligibility Filters", GroupOrder = 1)]
        public int PartyAge { get; set; } = 18;

        [SettingPropertyInteger(
            "{=WP_MCM_GENDER}Wanderer Gender Filter", 0, 2,
            Order = 1, RequireRestart = false,
            HintText = "{=WP_MCM_GENDER_HINT}0 = all, 1 = male only, 2 = female only (Default: 0)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General/{=MCM_FILTERS}Eligibility Filters", GroupOrder = 1)]
        public int PartyGender { get; set; } = 0;

        [SettingPropertyBool(
            "{=WP_MCM_PREGNANT}Allow Pregnant Wanderers",
            Order = 2, RequireRestart = false,
            HintText = "{=WP_MCM_PREGNANT_HINT}Should pregnant wanderers be allowed in parties? (Default: false)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General/{=MCM_FILTERS}Eligibility Filters", GroupOrder = 1)]
        public bool PartyPregnant { get; set; } = false;

        // GENERAL / PROMOTION & FIRING

        [SettingPropertyFloatingInteger(
            "{=WP_MCM_PROMOTE}Promotion Chance", 0f, 1f, "#0%",
            Order = 0, RequireRestart = false,
            HintText = "{=WP_MCM_PROMOTE_HINT}Daily chance for a wanderer to become a noble. (Default: 0.01)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General/{=MCM_PROMOTION}Promotion & Firing", GroupOrder = 2)]
        public float PromotionChance { get; set; } = 0.01f;

        [SettingPropertyBool(
            "{=WP_MCM_CHANGE_NAME}Remove Nickname On Promotion",
            Order = 1, RequireRestart = false,
            HintText = "{=WP_MCM_CHANGE_NAME_HINT}Should wanderers lose their nicknames when promoted? (Default: true)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General/{=MCM_PROMOTION}Promotion & Firing", GroupOrder = 2)]
        public bool ChangeName { get; set; } = true;

        [SettingPropertyInteger(
            "{=WP_MCM_NOBLES_LIMIT}Max Nobles Per Clan", 0, 100,
            Order = 2, RequireRestart = false,
            HintText = "{=WP_MCM_NOBLES_LIMIT_HINT}Maximum adult nobles per clan before stopping promotions. (Default: 14)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General/{=MCM_PROMOTION}Promotion & Firing", GroupOrder = 2)]
        public int NoblesPerClan { get; set; } = 14;

        [SettingPropertyInteger(
            "{=WP_MCM_NOBLES_TIER_LIMIT}Max Nobles Bonus Per Tier", 0, 100,
            Order = 3, RequireRestart = false,
            HintText = "{=WP_MCM_NOBLES_TIER_LIMIT_HINT}Bonus nobles per clan tier. (Default: 1)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General/{=MCM_PROMOTION}Promotion & Firing", GroupOrder = 2)]
        public int NoblesPerClanTier { get; set; } = 1;

        [SettingPropertyBool(
            "{=WP_MCM_NOBLE_SAVE}Promote To Save Clan",
            Order = 4, RequireRestart = false,
            HintText = "{=WP_MCM_NOBLE_SAVE_HINT}Should wanderers become nobles to save clan from destruction? (Default: false)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General/{=MCM_PROMOTION}Promotion & Firing", GroupOrder = 2)]
        public bool SaveClan { get; set; } = false;

        [SettingPropertyFloatingInteger(
            "{=WP_MCM_FIRE}Firing Chance", 0f, 1f, "#0%",
            Order = 5, RequireRestart = false,
            HintText = "{=WP_MCM_FIRE_HINT}Daily chance for a wanderer to be dismissed. (Default: 0.01)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General/{=MCM_PROMOTION}Promotion & Firing", GroupOrder = 2)]
        public float FiringChance { get; set; } = 0.01f;

        [SettingPropertyBool(
            "{=WP_MCM_FIRING_MESSAGE}Show Firing Messages",
            Order = 6, RequireRestart = false,
            HintText = "{=WP_MCM_FIRING_MESSAGE_HINT}Display a message when a lord fires a wanderer. (Default: true)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General/{=MCM_PROMOTION}Promotion & Firing", GroupOrder = 2)]
        public bool ShowFiringMessages { get; set; } = true;

        // GENERAL / EQUIPMENT MANAGEMENT

        [SettingPropertyBool(
            "{=WP_MCM_TROOP}Give Troop Equipment On Join?",
            Order = 0, RequireRestart = false,
            HintText = "{=WP_MCM_TROOP_HINT}Should wanderer get troop equipment upon joining? (Random troop from party leader's culture with same tier) (Default: false)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General", GroupOrder = 0)]
        public bool TroopKit { get; set; } = false;

        [SettingPropertyFloatingInteger(
            "{=WP_MCM_BUY}Buy Missing Equipment Chance", 0f, 1f, "#0%",
            Order = 1, RequireRestart = false,
            HintText = "{=WP_MCM_BUY_HINT}Chance to purchase missing equipment when entering settlement. (Default: 0.2)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General/{=MCM_EQUIPMENT}Equipment Management", GroupOrder = 3)]
        public float BuyChancePerPiece { get; set; } = 0.2f;

        [SettingPropertyFloatingInteger(
            "{=WP_MCM_UPGRADE}Upgrade Equipment Chance", 0f, 1f, "#0%",
            Order = 2, RequireRestart = false,
            HintText = "{=WP_MCM_UPGRADE_HINT}Chance to upgrade equipment when entering settlement. (Default: 0.1)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General/{=MCM_EQUIPMENT}Equipment Management", GroupOrder = 3)]
        public float UpgradeChancePerPiece { get; set; } = 0.1f;

        [SettingPropertyFloatingInteger(
            "{=WP_MCM_MIN_GOLD}Min Gold Percentage For Items", 0f, 1f, "#0%",
            Order = 3, RequireRestart = false,
            HintText = "{=WP_MCM_MIN_GOLD_HINT}Minimum item value as % of lord's gold (lord gold × MinValue). (Default: 0.25)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General/{=MCM_EQUIPMENT}Equipment Management", GroupOrder = 3)]
        public float MinValue { get; set; } = 0.25f;

        [SettingPropertyFloatingInteger(
            "{=WP_MCM_MAX_GOLD}Max Gold Percentage For Items", 0f, 1f, "#0%",
            Order = 4, RequireRestart = false,
            HintText = "{=WP_MCM_MAX_GOLD_HINT}Maximum item value as % of lord's gold (lord gold × MaxValue). (Default: 0.25)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General/{=MCM_EQUIPMENT}Equipment Management", GroupOrder = 3)]
        public float MaxValue { get; set; } = 0.25f;

        [SettingPropertyFloatingInteger(
            "{=WP_MCM_ITEM_COST}Item Cost Multiplier", 0f, 10f,
            Order = 5, RequireRestart = false,
            HintText = "{=WP_MCM_ITEM_COST_HINT}Multiplier applied to item value when buying/upgrading. (Default: 1)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General/{=MCM_EQUIPMENT}Equipment Management", GroupOrder = 3)]
        public float ItemCostMultiplier { get; set; } = 1f;

        [SettingPropertyBool(
            "{=WP_MCM_CULTURE}Respect Culture For Equipment",
            Order = 6, RequireRestart = false,
            HintText = "{=WP_MCM_CULTURE_HINT}Only buy/upgrade items from wanderer's culture. (Default: false)")]
        [SettingPropertyGroup("{=MCM_GENERAL}General/{=MCM_EQUIPMENT}Equipment Management", GroupOrder = 3)]
        public bool RespectCulture { get; set; } = false;

        // ============================================================
        // NOBLES IN PARTIES
        // ============================================================

        [SettingPropertyBool(
            "{=WP_MCM_NOBLES}Enable Nobles In Parties",
            Order = 0, RequireRestart = false,
            HintText = "{=WP_MCM_NOBLES_HINT}Should nobles without parties join other parties? (Default: true)")]
        [SettingPropertyGroup("{=MCM_NOBLES_IN_PARTIES}Nobles In Parties", GroupOrder = 4)]
        public bool NoblesParty { get; set; } = true;

        [SettingPropertyBool(
            "{=WP_MCM_NOBLES_CLANLEADER}Allow Clan Leaders",
            Order = 1, RequireRestart = false,
            HintText = "{=WP_MCM_NOBLES_CLANLEADER_HINT}Should clan leaders be allowed to join other parties? (Default: false)")]
        [SettingPropertyGroup("{=MCM_NOBLES_IN_PARTIES}Nobles In Parties", GroupOrder = 4)]
        public bool NoblesPartyClanLeader { get; set; } = false;

        [SettingPropertyBool(
            "{=WP_MCM_NOBLES_LIMIT}Join Before Party Limit?",
            Order = 2, RequireRestart = false,
            HintText = "{=WP_MCM_NOBLES_LIMIT_HINT}Should nobles join even when clan hasn't reached party limit? (Default: false)")]
        [SettingPropertyGroup("{=MCM_NOBLES_IN_PARTIES}Nobles In Parties", GroupOrder = 4)]
        public bool NoblesPartyLimit { get; set; } = false;

        [SettingPropertyFloatingInteger(
            "{=WP_MCM_NOBLES_CHANCE}Noble Join Chance", 0f, 1f, "#0%",
            Order = 3, RequireRestart = false,
            HintText = "{=WP_MCM_NOBLES_CHANCE_HINT}Daily chance for noble to join party. (Default: 0.02)")]
        [SettingPropertyGroup("{=MCM_NOBLES_IN_PARTIES}Nobles In Parties", GroupOrder = 4)]
        public float NoblesPartyChance { get; set; } = 0.02f;

        [SettingPropertyInteger(
            "{=WP_MCM_NOBLES_HEROES_LIMIT}Lords Limit Per Party (Nobles)", 0, 100,
            Order = 4, RequireRestart = false,
            HintText = "{=WP_MCM_NOBLES_HEROES_LIMIT_HINT}Maximum heroes per party for nobles. (Default: 20)")]
        [SettingPropertyGroup("{=MCM_NOBLES_IN_PARTIES}Nobles In Parties", GroupOrder = 4)]
        public int LordsLimitPerParty { get; set; } = 20;

        [SettingPropertyInteger(
            "{=WP_MCM_NOBLES_PARTY_WHICH}Which Party To Join?", 0, 4,
            Order = 5, RequireRestart = false,
            HintText = "{=WP_MCM_NOBLES_PARTY_WHICH_HINT}0 = random, 1 = lowest troops, 2 = lowest heroes, 3 = clan leader, 4 = best relation (Default: 0)")]
        [SettingPropertyGroup("{=MCM_NOBLES_IN_PARTIES}Nobles In Parties", GroupOrder = 4)]
        public int NoblesWhichParty { get; set; } = 0;

        [SettingPropertyInteger(
            "{=WP_MCM_NOBLES_SWAP}Leadership Swap Mode", 0, 3,
            Order = 6, RequireRestart = false,
            HintText = "{=WP_MCM_NOBLES_SWAP_HINT}0 = Never, 1 = Clan Leader, 2 = Clan Leader → Command → Age, 3 = Clan Leader → Age → Command (Default: 2)")]
        [SettingPropertyGroup("{=MCM_NOBLES_IN_PARTIES}Nobles In Parties", GroupOrder = 4)]
        public int NoblesPartySwap { get; set; } = 2;

        // NOBLES IN PARTIES / LEAVE SETTINGS

        [SettingPropertyInteger(
            "{=WP_MCM_NOBLES_LEAVE}Leave Party Mode", 0, 3,
            Order = 7, RequireRestart = false,
            HintText = "{=WP_MCM_NOBLES_LEAVE_HINT}0 = Never, 1 = No available nobles, 2 = No nobles OR more qualified, 3 = Always (Default: 2)")]
        [SettingPropertyGroup("{=MCM_NOBLES_IN_PARTIES}Nobles In Parties/{=MCM_NOBLES_LEAVE}Leave Settings", GroupOrder = 5)]
        public int NoblesPartyLeave { get; set; } = 2;

        [SettingPropertyBool(
            "{=WP_MCM_NOBLES_LEAVE_CLANLEADER}Clan Leader Leaves First?",
            Order = 8, RequireRestart = false,
            HintText = "{=WP_MCM_NOBLES_LEAVE_CLANLEADER_HINT}Should clan leader prioritize leaving to create own party? (Default: true)")]
        [SettingPropertyGroup("{=MCM_NOBLES_IN_PARTIES}Nobles In Parties/{=MCM_NOBLES_LEAVE}Leave Settings", GroupOrder = 5)]
        public bool NoblesPartyLeaveClanLeader { get; set; } = true;

        [SettingPropertyFloatingInteger(
            "{=WP_MCM_NOBLES_LEAVE_CONSIDER}Consider Leave At Party Size %", 0f, 1f, "#0%",
            Order = 9, RequireRestart = false,
            HintText = "{=WP_MCM_NOBLES_LEAVE_CONSIDER_HINT}Consider leaving when party reaches % of limit (0 = ignore size). (Default: 0)")]
        [SettingPropertyGroup("{=MCM_NOBLES_IN_PARTIES}Nobles In Parties/{=MCM_NOBLES_LEAVE}Leave Settings", GroupOrder = 5)]
        public float NoblesPartyLeaveConsider { get; set; } = 0f;

        [SettingPropertyFloatingInteger(
            "{=WP_MCM_NOBLES_LEAVE_CHANCE}Noble Leave Chance", 0f, 1f, "#0%",
            Order = 10, RequireRestart = false,
            HintText = "{=WP_MCM_NOBLES_LEAVE_CHANCE_HINT}Daily chance for noble to leave party (when conditions met). (Default: 0.01)")]
        [SettingPropertyGroup("{=MCM_NOBLES_IN_PARTIES}Nobles In Parties/{=MCM_NOBLES_LEAVE}Leave Settings", GroupOrder = 5)]
        public float NoblesPartyLeaveChance { get; set; } = 0.01f;

        // NOBLES IN PARTIES / ELIGIBILITY FILTERS

        [SettingPropertyInteger(
            "{=WP_MCM_NOBLES_AGE}Minimum Noble Age", 18, 127,
            Order = 0, RequireRestart = false,
            HintText = "{=WP_MCM_NOBLES_AGE_HINT}Minimum age for nobles to join parties. (Default: 22)")]
        [SettingPropertyGroup("{=MCM_NOBLES_IN_PARTIES}Nobles In Parties/{=MCM_NOBLES_FILTERS}Eligibility Filters", GroupOrder = 6)]
        public int NoblesPartyAge { get; set; } = 18;

        [SettingPropertyInteger(
            "{=WP_MCM_NOBLES_GENDER}Noble Gender Filter", 0, 2,
            Order = 1, RequireRestart = false,
            HintText = "{=WP_MCM_NOBLES_GENDER_HINT}0 = all, 1 = male only, 2 = female only (Default: 0)")]
        [SettingPropertyGroup("{=MCM_NOBLES_IN_PARTIES}Nobles In Parties/{=MCM_NOBLES_FILTERS}Eligibility Filters", GroupOrder = 6)]
        public int NoblesPartyGender { get; set; } = 0;

        [SettingPropertyBool(
            "{=WP_MCM_NOBLES_PREGNANT}Allow Pregnant Nobles?",
            Order = 2, RequireRestart = false,
            HintText = "{=WP_MCM_NOBLES_PREGNANT_HINT}Should pregnant nobles be allowed in parties? (Default: false)")]
        [SettingPropertyGroup("{=MCM_NOBLES_IN_PARTIES}Nobles In Parties/{=MCM_NOBLES_FILTERS}Eligibility Filters", GroupOrder = 6)]
        public bool NoblesPartyPregnant { get; set; } = false;

        // ============================================================
        // TAVERN SPAWNS
        // ============================================================

        [SettingPropertyBool(
            "{=WP_MCM_TAVERN_ENABLE}Enable Tavern Spawns",
            Order = 0, RequireRestart = false,
            HintText = "{=WP_MCM_TAVERN_ENABLE_HINT}Enable/disable daily tavern spawn mechanics. (Default: true)")]
        [SettingPropertyGroup("{=MCM_TAVERN_SPAWNS}Tavern Spawns", GroupOrder = 7)]
        public bool TavernSpawn { get; set; } = true;

        [SettingPropertyInteger(
            "{=WP_MCM_MIN_TAVERN}Min Tavern Wanderers", 0, 100,
            Order = 1, RequireRestart = false,
            HintText = "{=WP_MCM_MIN_TAVERN_HINT}Minimum wanderers per town tavern (checked daily). (Default: 3)")]
        [SettingPropertyGroup("{=MCM_TAVERN_SPAWNS}Tavern Spawns", GroupOrder = 7)]
        public int MinTavernWanderers { get; set; } = 3;

        [SettingPropertyInteger(
            "{=WP_MCM_MAX_TAVERN}Max Tavern Wanderers", 0, 200,
            Order = 2, RequireRestart = false,
            HintText = "{=WP_MCM_MAX_TAVERN_HINT}Maximum wanderers per town tavern (checked daily). (Default: 12)")]
        [SettingPropertyGroup("{=MCM_TAVERN_SPAWNS}Tavern Spawns", GroupOrder = 7)]
        public int MaxTavernWanderers { get; set; } = 12;

        [SettingPropertyBool(
            "{=WP_MCM_TAVERN_CULTURE}Spawn Culture-Matched Wanderers",
            Order = 3, RequireRestart = false,
            HintText = "{=WP_MCM_TAVERN_CULTURE_HINT}Wanderers spawned in towns will match that town's culture. Applies to both mod-spawned tavern wanderers and vanilla-spawned wanderers. Falls back to any culture if no matching template exists. (Default: true)")]
        [SettingPropertyGroup("{=MCM_TAVERN_SPAWNS}Tavern Spawns", GroupOrder = 7)]
        public bool TavernCultureMatch { get; set; } = true;

        [SettingPropertyButton(
            "{=WP_MCM_REFRESH_TAVERN}Refresh All Taverns Now",
            Content = "{=WP_MCM_REFRESH_TAVERN}Refresh Taverns",
            Order = 4, RequireRestart = false,
            HintText = "{=WP_MCM_REFRESH_TAVERN_HINT}Immediately refresh wanderers in all taverns.")]
        [SettingPropertyGroup("{=MCM_TAVERN_SPAWNS}Tavern Spawns", GroupOrder = 7)]
        public Action? RefreshWanderers { get; set; }

        // ============================================================
        // PLAYER SETTINGS
        // ============================================================

        [SettingPropertyBool(
            "{=WP_MCM_PLAYER_MAX_ENABLE}Enable Companion Limit Options",
            Order = 0, RequireRestart = false,
            HintText = "{=WP_MCM_PLAYER_MAX_ENABLE_HINT}Enable custom companion limit settings. (Default: true)")]
        [SettingPropertyGroup("{=MCM_PLAYER}Player Settings", GroupOrder = 8)]
        public bool EnableCompanions { get; set; } = true;

        [SettingPropertyInteger(
            "{=WP_MCM_PLAYER_MAX}Base Max Companions", 0, 100,
            Order = 1, RequireRestart = false,
            HintText = "{=WP_MCM_PLAYER_MAX_HINT}Base maximum companions. (Vanilla & Default: 3)")]
        [SettingPropertyGroup("{=MCM_PLAYER}Player Settings", GroupOrder = 8)]
        public int MaxCompanions { get; set; } = 3;

        [SettingPropertyInteger(
            "{=WP_MCM_PLAYER_TIER}Bonus Companions Per Tier", 0, 100,
            Order = 2, RequireRestart = false,
            HintText = "{=WP_MCM_PLAYER_TIER_HINT}Additional companion slots per clan tier. (Vanilla & Default: 1)")]
        [SettingPropertyGroup("{=MCM_PLAYER}Player Settings", GroupOrder = 8)]
        public int MaxCompanionsTier { get; set; } = 1;

        [SettingPropertyFloatingInteger(
            "{=WP_MCM_PLAYER_COST}Wanderer Recruitment Cost Multiplier", 0f, 100f,
            Order = 3, RequireRestart = false,
            HintText = "{=WP_MCM_PLAYER_COST_HINT}Multiplier for wanderer recruitment cost. (Default: 1)")]
        [SettingPropertyGroup("{=MCM_PLAYER}Player Settings", GroupOrder = 8)]
        public float PlayerCostMultiplier { get; set; } = 1f;

        [SettingPropertyBool(
            "{=WP_MCM_PLAYER_COMPANION_TRANSFER}Enable Companion Transfer",
            Order = 4, RequireRestart = false,
            HintText = "{=WP_MCM_PLAYER_COMPANION_TRANSFER_HINT}Allow transferring heroes to other player clan parties. (Default: true)")]
        [SettingPropertyGroup("{=MCM_PLAYER}Player Settings", GroupOrder = 8)]
        public bool CompanionTransfer { get; set; } = true;

        // PLAYER SETTINGS / DIALOGUES

        [SettingPropertyBool(
            "{=WP_MCM_DIAL_FAMILY}Enable 'Make Family' Dialogue",
            Order = 5, RequireRestart = false,
            HintText = "{=WP_MCM_DIAL_FAMILY_HINT}Show dialogue to adopt companion as family. (Requires save reload) (Default: true)")]
        [SettingPropertyGroup("{=MCM_PLAYER}Player Settings/{=MCM_DIALOGUES}Dialogues", GroupOrder = 9)]
        public bool EnableMakeFamilyDialogues { get; set; } = true;

        [SettingPropertyBool(
            "{=WP_MCM_DIAL_NOBLE}Enable 'Make Noble' Dialogue",
            Order = 6, RequireRestart = false,
            HintText = "{=WP_MCM_DIAL_NOBLE_HINT}Show dialogue to ennoble a companion. (Requires save reload) (Default: true)")]
        [SettingPropertyGroup("{=MCM_PLAYER}Player Settings/{=MCM_DIALOGUES}Dialogues", GroupOrder = 9)]
        public bool EnableMakeNobleDialogue { get; set; } = true;

        [SettingPropertyBool(
            "{=WP_MCM_DIAL_OTHER}Enable 'Speak With Other Member' Dialogue",
            Order = 7, RequireRestart = false,
            HintText = "{=WP_MCM_DIAL_OTHER_HINT}Show dialogue to speak with other party members. (Requires save reload) (Default: true)")]
        [SettingPropertyGroup("{=MCM_PLAYER}Player Settings/{=MCM_DIALOGUES}Dialogues", GroupOrder = 9)]
        public bool EnableSpeakNobleDialogue { get; set; } = true;

        // ============================================================
        // CLEANUP TOOLS
        // ============================================================

        [SettingPropertyInteger(
            "{=WP_MCM_MAX_CLEAN}Max Total Wanderers", 0, 1000,
            Order = 0, RequireRestart = false,
            HintText = "{=WP_MCM_MAX_CLEAN_HINT}Maximum total wanderers allowed (for cleanup tools). (Default: 200)")]
        [SettingPropertyGroup("{=MCM_CLEANUP}Cleanup Tools", GroupOrder = 10)]
        public int MaxTotalWanderers { get; set; } = 200;

        [SettingPropertyBool(
            "{=WP_MCM_CLEAN_REMOVE}Include Clan Wanderers In Cleanup?",
            Order = 1, RequireRestart = false,
            HintText = "{=WP_MCM_CLEAN_REMOVE_HINT}If true, 'Clear Wanderers' also removes clan wanderers. (Default: false)")]
        [SettingPropertyGroup("{=MCM_CLEANUP}Cleanup Tools", GroupOrder = 10)]
        public bool AllWanderers { get; set; } = false;

        [SettingPropertyBool(
            "{=WP_MCM_CLEAN_CLAN}Count Clan Wanderers In Total?",
            Order = 2, RequireRestart = false,
            HintText = "{=WP_MCM_CLEAN_CLAN_HINT}If true, clan wanderers count toward MaxTotalWanderers. (Default: false)")]
        [SettingPropertyGroup("{=MCM_CLEANUP}Cleanup Tools", GroupOrder = 10)]
        public bool AllClans { get; set; } = false;

        [SettingPropertyButton(
            "{=WP_MCM_CLEAN}Clear Excess Wanderers",
            Content = "{=WP_MCM_CLEAN}Clear Wanderers",
            RequireRestart = false,
            Order = 3,
            HintText = "{=WP_MCM_CLEAN_HINT}Remove excess wanderers down to MaxTotalWanderers limit.")]
        [SettingPropertyGroup("{=MCM_CLEANUP}Cleanup Tools", GroupOrder = 10)]
        public Action? ClearWanderers { get; set; }

        // ============================================================
        // DEBUG
        // ============================================================

        [SettingPropertyBool(
            "{=MCM_DEBUG}Enable Debug Messages",
            Order = 0, RequireRestart = false,
            HintText = "{=WP_MCM_DEBUG_HINT}Show debug information in game. (Default: false)")]
        [SettingPropertyGroup("{=MCM_DEBUG}Debug", GroupOrder = 11)]
        public bool Debug { get; set; } = false;
    }
}