Nobles and Wanderers in AI Parties: workspace instructions. They override the global file.

- <Prefix>: WIP (Wip in type names). ModuleId: NoblesAndWanderersInAIParties (since v1.5.7.3; before: WanderersInParties).
  <Root> namespace: WanderersInParties (pinned by `<RootNamespace>` in the csproj).
- Logger: `Diagnostics\WipLog.cs` (Debug / Warn / Error, `IsDebugEnabled` for hot paths).
- `PatchAll(typeof(SubModule).Assembly)` runs in `SubModule.OnSubModuleLoad`; Harmony id `ModInfo.HarmonyId` =
  "WanderersInPartiesHarmonyPatch" (kept exception, already ≠ ModuleId). Optional-mod patches (`Compat\`, BE - Settlement Interactions)
  run TryApply once in `SubModule.OnBeforeInitialModuleScreenSetAsRoot`.
- UIExtenderEx is required (Clan screen Follow Me toggle); it is registered in `SubModule.OnSubModuleLoad`.
- Layout: the repo folder, csproj (`NoblesAndWanderersInAIParties.csproj`) and ModuleId match. The .sln keeps its old
  name `WanderersInParties.sln`.
- Settings: `Data\ModConfiguration.cs` (defaults/ranges), `Data\MCMSettings.cs`, `Core\ModSettings.cs`. Dropdowns map to
  the enums in `Data\` (PartyMode, GenderFilter, LeaveMode, SwapMode); enum values = MCM dropdown index, append only.
  The Refresh All Taverns Now / Clear Excess Wanderers buttons exist only with MCM.
- Gameplay numbers live in `Core\Balance.cs` (partial, one nested class per area); vanilla ids in `Core\VanillaIds.cs`.
- Original author: cezary-1 (remote `cezary-1`: github.com/cezary-1/Wanderers-In-AI-Parties-And-Nobles-).
  Own repo (remote `origin`, private): github.com/tadastalalas/NoblesAndWanderersInAIParties.
- Saves data: SyncData keys `WIP_PendingCleanup`, `wip_EmployedDeadWanderers` (main behavior),
  `wip_followplayer_heroes` (FollowPlayerBehavior), `wip_servicerecords_*` (ServiceRecordsBehavior: hire day, contract,
  payer, hire season, unpaid wage days, promotions), `wip_battlerecords_*` (BattleRecordsBehavior). Game containers only
  (`Dictionary<string, int|float|string>`), no SaveableTypeDefiner: the mod can be removed from a save.
- Kept exceptions (released, never change):
  - MCM Id and FolderName "WanderersInParties" (`ModInfo.McmId`, the old ModuleId), FormatType "json", and every MCMSettings property name (MCM saves by name).
  - The SyncData keys above (they break the `<prefix>_<field>` rule).
  - Behavior class names `WanderersInPartiesBehavior`, `AiPartyRoleBehavior`, `FollowPlayerBehavior`, `TownRoamBehavior` (saved data is keyed by class name).
  - Text ids WP_*, MCM_*, wp_*, WIP_* as shipped.
  - Harmony id "WanderersInPartiesHarmonyPatch".
  - MCM GroupOrder values as shipped (AI Party Roles and AI Nobles both use 4).
  - Player changelog keeps the old headers up to `WIP v1.8.0`; versions follow the VERSION rule from `WIP v1.5.7.0` on.
