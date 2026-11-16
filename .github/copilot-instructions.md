Nobles and Wanderers in AI Parties: workspace instructions. They override the global file.

- <Prefix>: WIP (Wip in type names). <Root> namespace and ModuleId: WanderersInParties.
- Logger: `Diagnostics\WipLog.cs` (Debug / Warn / Error, `IsDebugEnabled` for hot paths).
- PatchAll runs in `SubModule.OnSubModuleLoad`. Optional-mod patches (`Compat\`, BE - Settlement Interactions)
  run TryApply once in `SubModule.OnBeforeInitialModuleScreenSetAsRoot`.
- UIExtenderEx is required (Clan screen Follow Me toggle); it is registered in `SubModule.OnSubModuleLoad`.
- Layout deviation: the repo folder is `NoblesAndWanderersInAIParties\` (git root = .sln + csproj), but the csproj stays
  `WanderersInParties.csproj` so ModuleId stays `WanderersInParties` (saves, MCM, deployed folder).
- Settings: `Data\ModConfiguration.cs` (defaults/ranges), `Data\MCMSettings.cs`, `Core\ModSettings.cs`. Dropdowns map to
  the enums in `Data\` (PartyMode, GenderFilter, LeaveMode, SwapMode); enum values = MCM dropdown index, append only.
  The Refresh All Taverns Now / Clear Excess Wanderers buttons exist only with MCM.
- Gameplay numbers live in `Core\Balance.cs` (partial, one nested class per area); vanilla ids in `Core\VanillaIds.cs`.
- Original author: cezary-1 (remote `cezary-1`: github.com/cezary-1/Wanderers-In-AI-Parties-And-Nobles-).
  Own repo (remote `origin`, private): github.com/tadastalalas/NoblesAndWanderersInAIParties.
- Saves data: SyncData keys `WIP_PendingCleanup`, `wip_EmployedDeadWanderers` (main behavior),
  `wip_followplayer_heroes` (FollowPlayerBehavior).
- Kept exceptions (released, never change):
  - MCM Id and FolderName "WanderersInParties", FormatType "json", and every MCMSettings property name (MCM saves by name).
  - The SyncData keys above (they break the `<prefix>_<field>` rule).
  - Behavior class names `WanderersInPartiesBehavior`, `AiPartyRoleBehavior`, `FollowPlayerBehavior`, `TownRoamBehavior`.
  - Text ids WP_*, MCM_*, wp_*, WIP_* as shipped.
  - Harmony id "WanderersInPartiesHarmonyPatch".
  - MCM GroupOrder values as shipped (AI Party Roles and AI Nobles both use 4).
  - Player changelog keeps the old headers up to `WIP v1.8.0`; versions follow the VERSION rule from `WIP v1.5.7.0` on.
