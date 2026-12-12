# WIP Redesign Spec — realistic, reason-based wanderers and nobles

Mod: Nobles and Wanderers in AI Parties. ModuleId `NoblesAndWanderersInAIParties` (was `WanderersInParties` before v1.5.7.3), root namespace `WanderersInParties`, prefix WIP.
Repo: `D:\Modding\Bannerlord\My Mod Creation\NoblesAndWanderersInAIParties`.
Supported game versions: 1.5.7, 1.4.8, 1.4.7 (`..\supported-game-versions.txt`).
Decompiled vanilla: `D:\Modding\Bannerlord\BannerlordSource1.4.8`, `...\BannerlordSource1.5.7` (no 1.4.7 source).
Build every version with `..\Build-AllVersions.ps1` and fix all failures before reporting.

## 1. Goals

- Every AI decision has a reason. No daily dice rolls for hiring, promotion, firing, or nobles joining/leaving parties.
- Same rules for AI and player wherever possible: companion limit, hiring price, relation effects.
- Vanilla first: reuse vanilla models and values; never change who leads parties, marriages, succession, or relations.
- Work alongside Bellum Civile (BC) without touching its systems. BC philosophy: periodic, explainable decisions; saved decisions are never rerolled on load; record real history, never invent it.

## 2. References (read before coding)

- BC maintainer README: `D:\Modding\Bannerlord\Docs\BellumCivile_README.md`. Relevant sections: Critical Invariants, Lordships and Indentured Retainers, Regency and Adulthood, Strategic Marriage, Cadet Households and Mercenary Companies, Relations, Supported Mod API.
- KillCounters source (MIT, "Copyright 2022 Lesser Scholar"): `D:\Modding\Bannerlord\Mods to look at their code\KillCounters-SourceCode`. If code is reused, include its license text in a third-party notice and credit it in the Nexus description.
- Nemesis relation patch, for reference only (do NOT duplicate it): `..\Nemesis\Patches\DefaultDiplomacyModelPatch.cs`.

## 3. Why the redesign (current problems)

- 2% daily promotion + 1% daily firing → a wanderer stays about 33 days on average; about 8% remain after one year. Most become lords.
- Noble cap 14 + 2 × tier never binds.
- AI hire price = level × gear value (e.g. 90,000) vs the vanilla player price of about 3,600 → hiring is blocked. The gold is deleted instead of going to the wanderer.
- With Wanderer Continuity on, vanilla's daily spawn is off and only 5 new wanderers appear per year worldwide.
- `OnBeforeHeroKilled` treats a clan whose only heir is a child as dead. SaveClan then makes a wanderer leader, overriding BC's regency; without it, all wanderers are fired.
- Minor factions hire and promote, filling vanilla's minor-faction lord slots (`MinorFactionHeroLimit` = 4) and blocking vanilla/BC officer top-ups.

## 4. Vanilla facts (verified in 1.4.8 and 1.5.7; re-verify for 1.4.7 by build and runtime)

| Topic | Where | Fact |
|---|---|---|
| Companion limit | `DefaultClanTierModel.GetCompanionLimit`, `Clan.CompanionLimit` | tier + 3, + clan leader perks Leadership.WePledgeOurSwords (primary) and Charm.Camaraderie (secondary) |
| Hire price | `DefaultCompanionHiringPriceCalculationModel` | (town price of battle + first civilian gear) / 2 + level × 10; × Steward.PaidInPromise if Hero.MainHero leads a party; Trade.GreatInvestor party bonus. Player-centric (reads Hero.MainHero) |
| Player hire | `LordConversationsCampaignBehavior` `conversation_hero_hire_on_condition`, `conversation_companion_hire_on_condition` (needs Gold > price), `..._on_consequence` (GiveGoldAction player → wanderer) | |
| Relations | `DefaultDiplomacyModel.GetHeroesForEffectiveRelation` | different clans → both replaced by their clan leaders; a clanless wanderer stays himself |
| Gold | `Clan.Gold => Leader.Gold`; `MobileParty.PartyTradeGold` = leader's gold; `DefaultClanFinanceModel.PartyGoldLowerThreshold` = 5000 | each party leader has his own purse, topped up from the clan treasury toward 5,000 |
| Hero wages | `DefaultPartyWageModel` | every hero in a party except the clan leader costs a daily wage |
| Unpaid wages | `MobileParty.HasUnpaidWages` (float field) | > 0 when wages weren't paid |
| Party creation | `HeroSpawnCampaignBehavior.ConsiderSpawningLordParties`, `GetBestAvailableCommander`, `GetHeroPartyCommandScore` | daily, up to `GetPartyLimitForTier`; best free adult Lord: 3×Tactics + 2×Leadership + Scouting + Steward + 1H + 2H + Polearm + Riding, +1000 clan leader, +500 non-governor, −5000 noncombatant; spawns if score + clan score > 100 |
| Tier | `Clan.AddRenown` | tier only rises |
| Birth brake | `DefaultPregnancyModel.GetDailyChanceOfPregnancyForHero` | soft cap 4 + 4 × tier living lords (`AliveLords`, children included); hard 2 × that; player exempt |
| Heirs | `Clan.GetHeirApparents()` (Dictionary<Hero,int>) | BC patches it to return its legal heirs |
| Encyclopedia text | `EncyclopediaHeroPageVM.UpdateInformationText` | shows `Hero.EncyclopediaText` if non-empty, else `Hero.SetHeroEncyclopediaTextAndLinks(hero)` for lords. BC postfixes the latter |
| Auto-resolve kills | `MapEventSide.ApplySimulatedHitRewardToSelectedTroop(CharacterObject, CharacterObject, int, bool)` (internal); `SelectRandomSimulationTroop` uniform | a hero gets ≈ enemy casualties ÷ own side size per battle (slow) |
| Live-battle kills | `Mission.OnAgentRemoved(Agent, Agent, AgentState, KillingBlow)` (internal) | |
| Tavern target | `CompanionsCampaignBehavior._desiredTotalCompanionCount` | vanilla 0.6 × towns; our postfix replaces it |
| Capital fallback | `Kingdom.InitialHomeSettlement` | |
| Minor factions | `Clan.IsMinorFaction` (data flag); `IsUnderMercenaryService` = currently serving | rebel clans (`IsRebelClan`) are not minor factions |

## 5. Decisions

### 5.1 Which clans
- All AI clans except the player clan, bandits, eliminated clans, and **minor factions** (`IsMinorFaction`, including BC noble mercenary companies). Minor factions get no hiring, contracts, promotions, or nobles-in-parties logic.
- Wanderers already employed by minor factions go home at the next summer review.
- Rebel clans follow normal rules.

### 5.2 Companion limit and party share
- AI uses `clan.CompanionLimit`, identical to the player. `WipClanTierModel` stays the single source (it already applies MaxCompanions / MaxCompanionsTier to all clans).
- Count = living wanderers in `clan.Companions`, prisoners included (as now).
- Party share = ceil(limit ÷ clan war parties). The clan leader's party gets × 2. The clan limit always applies.

### 5.3 Hiring (AI)
- Trigger: a lord who leads a party enters a settlement (existing flow, including the BE village pool). Not hostile or raiding.
- At most one hire per party per visit and one hire per lord per season (saved). The clan must be below its limit and the party below its share.
- Reason order, no random roll:
    1. **Role gap:** the wanderer's skill for Surgeon / Quartermaster / Scout / Engineer beats the party's best by ≥ 1 (existing RoleHireRanker order and gain).
    2. Otherwise, **fighter:** best combat skill (1H, 2H, Polearm, Bow, Crossbow, Throwing) ≥ 100 (setting).
    3. Same culture breaks ties (setting "Prefer same culture", default on). The strict SameCulture option stays, default off.
- Pregnant heroes are never hired by AI.
- **Price** (same rules for AI and player):
    1. Vanilla formula computed for the hiring lord: his own PaidInPromise / GreatInvestor perks; the town is the wanderer's town, else the town nearest the hiring party.
    2. × relation modifier.
    3. × Hiring price multiplier (one setting, default 100%, replaces CostMultiplier and PlayerCostMultiplier; the player side goes through `WipCompanionHiringPriceCalculationModel`).
- **Relation:** `wanderer.GetRelation(hirer)`, read only, no patch. ≤ −20 refuses; −10…−19 +20%; +10…+19 −20%; ≥ +20 −50%. The player gets the same modifiers, plus a refusal line in the hire dialogue at ≤ −20.
- **Affordability:** AI price ≤ 50% of the hiring lord's Gold (setting). The player keeps vanilla's rule (Gold > price).
- **Payment:** `GiveGoldAction.ApplyBetweenCharacters(hirer, wanderer, price)`, like vanilla.
- The wanderer always accepts unless refusing on relation.

### 5.4 Contracts and departures (AI only; player companions keep vanilla behavior)
- A hire is a 1-year contract (setting). Save the hire day (per clan: moving between the clan's parties keeps it) and contract end. The payer is the lord he serves now: the leader of the clan party he rides with, else the clan leader.
- **Summer review** (first day of summer; the campaign starts in summer): for each expired contract, renew if the lord still has a reason (the wanderer holds a party role or meets the fighter threshold), the payer can afford the price again under the 50% rule, and the wanderer doesn't refuse on relation. Pay again; otherwise the wanderer leaves (no fallback payer).
- **Seasonal review** (first day of each season):
    - Every wanderer in a party with ≥ 7 days of unpaid wages that season leaves (setting).
    - If the clan is over its limit (e.g. a new leader lacks the perks), the lowest-merit wanderer leaves, one per review.
- No relation-based or random firing. Never move heroes during a battle or siege.
- **Going home:** birth settlement if it's a town not under siege; else the nearest same-culture town not under siege; else the nearest town not under siege.

### 5.5 Merit and yearly promotion (AI)
- Track all employed wanderers (AI and player) and keep their records after promotion.
- At the summer review, per clan, the clan leader decides. Candidates need:
    - ≥ 3 years of service, ≥ 20 battles won, ≥ 10 enemies defeated (all settings);
    - a party role held at review time halves the battle and defeated thresholds (10 / 5).
- Level and relation are not used.
- Best candidate: most battles won, then most defeated, then longest service. At most one promotion per clan per year.
- **Cap:** `clan.AliveLords.Count` < 4 + 4 × tier (the vanilla birth soft cap, as Balance values; an optional override setting is off by default). The player is exempt.
- **Promotion action:** existing PromoteWandererToNoble (Lord occupation, optional FirstName-only name, noble kit). It ends the contract.
    - With BC the hero becomes a "retainer". BC decides whether retainers may lead or govern; we don't interfere.
- **Player:** the existing dialogue promotion stays free (no merit, no cap) and writes the same record.
- **Encyclopedia line:** Harmony Postfix on `Hero.SetHeroEncyclopediaTextAndLinks` with low priority (after BC's postfix). Append e.g. "Raised to the nobility of {CLAN} by {LEADER} in {YEAR}, after {YEARS} years of service, {WON} battles won and {DEFEATED} enemies defeated, notably at the battle near {PLACE}." Use real recorded data only.
    - NEVER set `Hero.EncyclopediaText`: it would hide BC's description.
- On-screen promotion message on by default. AI hire and departure messages off by default.

### 5.6 Nobles in parties
- Remove all chance settings. A free noble joins a clan party only if he fills a role (beats the party's best by ≥ 1) or is a fighter (combat skill ≥ 100).
- Never move: the clan leader (and never touch his party creation), governors, the first heir (top of `GetHeirApparents()`), pregnant heroes, hostages, children.
    - Hostage check: BC `BellumCivile.BellumIntegration.GetHostageStatus(hero)` by reflection; probe the method, it may be missing in older BC; non-null = hostage. Prisoner checks always apply.
- Keep at least one adult lord of the clan at home. This applies only to riders: vanilla may still give that lord his own party.
- Leaving a party is deterministic: someone better holds his role, or the clan needs a party leader (existing ReleaseNoblesToLeadParties / LeaveMode).
- Vanilla party creation stays untouched. The "leader without a party after captivity" case is vanilla behavior.

### 5.7 Battle records (KillCounters-style)
- Hooks:
    - Postfix `MapEventSide.ApplySimulatedHitRewardToSelectedTroop` when `isFinishingStrike`.
    - Postfix `Mission.OnAgentRemoved` for AgentState Killed or Unconscious, only in battle missions of a map event. Exclude arena, tournament, and practice.
- Strikers: all heroes except notables and children, plus every troop type (for troop pages).
- Everything counts as **defeated** (killed or knocked out), split by victim: troops, bandits (`Occupation.Bandit`), mercenaries (`Occupation.Mercenary`), heroes (`IsHero`). No killed / knocked-out distinction.
- Store only 4 totals per character id, not KillCounters' per-victim dictionaries.
- Per hero, at map event end:
    - battles fought; battles won (side won);
    - counted types: field battle, siege, sally-out, naval;
    - excluded: village raids, hideouts, and battles where the enemy side had < 5 troops (Balance value).
- Largest victory per hero: overwrite when a bigger won battle happens (total troops at start). Store place ("near" settlement), year, and size.
- Display via UIExtenderEx:
    - Hero page: compact panel at KillCounters' anchor (`EncyclopediaHeroPage`, `descendant::Widget[@Id='InfoContainer']`, Append):
        - `Defeated: 414 (troops 300, bandits 90, mercenaries 22, heroes 2)`
        - `Battles: won 18 of 25`
        - `Largest victory: near Q, 1087, 640 troops`
    - Troop page: the same "Defeated" line.
    - "Defeated" sort on the hero and troop encyclopedia lists.
    - Must coexist with BC's hero-page changes; test with BC.
- Keep ours even if KillCounters is installed (that mod is unmaintained). Counting starts at install; no backfill.

### 5.8 Wanderer supply
- One setting "Wanderers per town", default 6, replaces Min/MaxTavernWanderers. The `_desiredTotalCompanionCount` postfix becomes 6 × towns. A new game fills every town to 6, culture-matched.
- On the first day of each season, for each kingdom (the player's included):
    - **Capital** = the ruling clan's HomeSettlement if it's a town owned by the kingdom; else the ruling clan's most prosperous town; else `Kingdom.InitialHomeSettlement` if the kingdom still owns it.
    - If the capital has < 6 free wanderers, spawn 1 of the capital's culture there. Otherwise spawn into the kingdom's next town below 6 (nearest to the capital).
- YearlyNewWanderers is removed. Vanilla daily spawn and kill stay off.
- Duplicate wanderer types are allowed; the existing TavernUniqueWanderers toggle stays, default off.

### 5.9 Clan death
- Remove SaveClan completely (ElevateBestWandererToClanLeader and its setting).
- Replace the "last lord died" prediction with: when a clan is actually destroyed, its wanderers go home. Keep the `WIP_PendingCleanup` key for retries.

### 5.10 Starting wanderers
- StartingWanderersPerParty default 0 (off). AI starts from zero like the player.

## 6. Settings

- **Remove:** RecruitmentProbability, PromotionChance, FiringChance, NoblesPartyChance, NoblesVisitJoinChance, NoblesPartyLeaveChance, MaxWanderersClan, MaxWanderersClanTier, NoblesPerClan, NoblesPerClanTier, SaveClan, PartyGenderWanderer, PartyGenderNoble, PartyPregnant, NoblesPartyPregnant, MinTavernWanderers, MaxTavernWanderers, YearlyNewWanderers, CostMultiplier, PlayerCostMultiplier.
- **Add** (self-explanatory names and hints; numbers in Balance / ModConfiguration):
    - Hiring price multiplier (100%)
    - Max share of a lord's gold for one hire (50%)
    - Fighter minimum combat skill (100)
    - Prefer same-culture wanderers (on)
    - Contract length in years (1)
    - Unpaid wage days before a wanderer leaves (7)
    - Promotion: years of service (3), battles won (20), enemies defeated (10), party role halves requirements (on)
    - Noble cap override (off)
    - Wanderers per town (6)
    - Starting wanderers per party (0)
    - Show promotion messages (on)
    - Show AI hire / departure messages (off)
- **Keep:** OnlyClanLeadersCanHireWanderers, WhichParty, role settings, NoblesPartyLeave modes, join-in-person settings, player companion limit settings, and everything listed as out of scope.
- Rules: never rename an existing MCM property (MCM saves by name); new meaning = new name. Mirror everything in `_Module\ModConfiguration.xml`. LoggingEnabled stays last in "Technical settings".
- Review FireNoParty and ShowFiringMessages against the contract design; remove them if obsolete.

## 7. Saves

- New SyncData keys (`wip_<behavior>_<field>`): hire records (hero id → hire day, contract end, payer id), per-lord last-hire season, per-party unpaid-wage days, promotion records, battle totals per character id, largest victory per hero, per-clan last promotion year.
- Use only container types the game already defines. No new SaveableTypeDefiner, so removing the mod keeps saves loadable.
- Backfill on load: currently employed AI wanderers get hire day = load day and contract end = load day + 1 year.
- Keep the existing keys `WIP_PendingCleanup`, `wip_EmployedDeadWanderers`, `wip_followplayer_heroes`.

## 8. Bellum Civile alignment

- Detect with `AccessTools.TypeByName("BellumCivile.BellumIntegration")`. Use only its public API (GetHostageStatus) plus vanilla `GetHeirApparents()`. Never use BC internals.
- Never touch marriages, succession, regents, clan leader choice, party leader choice, or relation values.
- Promoted wanderers = BC retainers, which BC may marry off as retainer-to-retainer. Fewer, earned promotions keep BC's household logic sane.

## 9. Multi-version

- 1.4.7 / 1.4.8 is the reference behavior. 1.5.7 differences go only into `#else` of `#if LOWER_THAN_1_5`.
- String-named or internal targets must be runtime-verified on every version: `ApplySimulatedHitRewardToSelectedTroop`, `Mission.OnAgentRemoved`, the hire dialogue conditions, `_desiredTotalCompanionCount`, and map event type names (1.5.7 naval).

## 10. Out of scope (leave untouched)

Equipment buy/upgrade chances, noble town roaming, Follow Me, tavern culture moves, XP multipliers, wanderer development, cleanup tools, family dialogues.

## 11. Suggested parts (build all versions after each)

1. Settings cleanup, new settings, minor-faction exclusion, SaveClan removal, clan-destroyed cleanup, StartingWanderers default 0.
2. Price (AI calculator, payment to the wanderer), relation modifiers and refusal (AI + player), companion limit via `clan.CompanionLimit`.
3. Hiring logic (reasons, per visit / per season, party share).
4. Battle records (hooks, storage, encyclopedia panel, sorting).
5. Contracts and seasonal departures, going home.
6. Merit, yearly promotion, encyclopedia line, player dialogue record.
7. Nobles-in-parties rules.
8. Wanderer supply.
9. Docs: feature headers, FEATURES.md, `_Module\Changelog.txt` (player), `DevChangelog.md` (dev), NexusDescription, MCM/XML texts, version per the VERSION rule, save-compat note.