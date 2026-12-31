# API for other mods

Your mod can send a wanderer away from his clan, the player's companions included, and it can hear when wanderers are hired, leave or become lords.
Hiring, contracts and wages stay with Nobles and Wanderers in AI Parties.

- Everything is in one public static class: `WanderersInParties.WanderersIntegration`, in the assembly `NoblesAndWanderersInAIParties`.
- You do not need our DLL. The calls only use types of the game and of .NET, so you can find them by name. Without our mod your mod just goes on.
- Calls may be added, but none is ever changed or removed. `ApiVersion` is 2 (since v1.5.8.2). Version 1 (v1.5.8.0) had only `RequestRelease`, `IsLeaving`, `RegisterListener` and `RemoveListener`.
- No call throws.

## Send a wanderer away

```csharp
string RequestRelease(string modId, Hero wanderer, bool inAnger)
bool IsLeaving(Hero hero)
```

| Answer | Meaning |
|---|---|
| `Released` | He has left, or he had no clan. |
| `Pending` | He can't leave yet. He leaves by himself as soon as he can. |
| `Refused` | Nothing happens: he is no wanderer (a lord, or a child), he is dead, he leads a clan, or no campaign is running. |

- He keeps his gear, his skills and his relations. He goes home to the town he was born in, and anybody can hire him again.
- A party or caravan he leads goes to a lord of his clan in it, else to a fit wanderer in it. With nobody to take over, it disbands.
- A companion who runs an alley for the player waits until the player names another leader, at most 4 days. Then he leaves and the alley is lost. The player sees the game's own message "... left your clan."
- `Pending` while he is in a battle or siege, a prisoner, travelling, solving an issue for the player, running an alley for him or a hostage of Bellum Civile, and while a party he leads is in an army
  or at sea. We try again every hour. While the player is in a conversation, a mission or another screen, he leaves as soon as that is over and time runs on the map again.
- The player is told once when his companion has to wait.
- Until he has left he still works for his clan. `IsLeaving` tells you that he waits, also after a save was loaded.
- `inAnger`: he does not work for that clan again for one year. **Ask for the release first and lower the relation afterwards.** Below -10 he would leave by himself, and then
  the reason is `BadRelation` and not `Request`.
- Asking twice does no harm. A second call in anger makes him angry.
- When he already waits for a reason of our own, for example `ContractEnded`, your request takes its place: `Left` comes with `Request` then.
- **Married wanderers** (since `ApiVersion` 2): a spouse hired by the same clan leaves with him, on the same day and to the same town. `Released` means both have left, `Pending` that one of them can't leave yet, so both wait.
  Each gets notices of his own with the same reason. Only the one you asked for is angry. Children are left to the mod that made the marriage.

## Listen

```csharp
bool RegisterListener(string modId, Action<string, Hero, Clan, string> listener)
bool RemoveListener(string modId)
```

Your listener gets the kind, the wanderer, the clan and the reason.

| Kind | When | Reasons |
|---|---|---|
| `Hired` | A clan hired him, the player's included. | empty |
| `Leaving` | He will leave but has to wait. Nothing is sent when he can go at once. | as for `Left` |
| `Left` | His clan is gone now. | `Request` (this API), `UnpaidWages`, `ContractEnded`, `OverLimit` (his clan had too many wanderers), `MinorFaction`, `ClanDestroyed`, `BadRelation`, `Dismissed`, `BecameLord` (the player gave him a clan of his own), `Other` (another mod or a quest) |
| `Promoted` | He was raised to a lord of the clan he worked for. | `Merit` (an AI clan), `Chosen` (by the player), `Family` (the player's family), `Partner` (his spouse was raised) |
| `ReleaseEnded` | He was leaving, but it will not happen any more. | `Died`, `BecameLord`, `OtherClan` (another clan has him now), `PartnerIsNoble` (his spouse is a noble of the clan now, so he stays), `Bound` (Bellum Civile binds him or his spouse to the clan now, so he stays) |

- After `Leaving` comes either `Left` or `ReleaseEnded`, never both.
- When `Left` comes he is already in the town he went to: `wanderer.CurrentSettlement`. Neither the player nor an AI lord can hire him before you got it. With `ClanDestroyed`, `BecameLord` and `Other` it can be `null`: he is still on his way, or he didn't go home.
- For `Left` and `ReleaseEnded` the clan is the one he worked for. For `ReleaseEnded` it is `null` when that clan is gone.
- There is no notice when a wanderer dies, unless he was leaving. The game has an event for that.
- `ReleaseEnded` is also missing for wanderers who were already leaving in a save from before v1.5.8.0.
- New kinds and reasons may come, so ignore a kind you do not know, and treat a reason you do not know like `Other`.

## Ask whether he would work for somebody

```csharp
bool RefusesToServe(Hero wanderer, Hero employer)
```

For mods with a hiring talk of their own. Since `ApiVersion` 2.

- `true` when he left the clan of this employer in anger less than a year ago, or when his relation with the employer is -20 or worse. The same rule holds for the player and AI lords.
- Ask for each one of a couple. AI lords hire both or nobody.

## Ask for our settings

```csharp
bool IsWandererContinuityEnabled()
bool IsTavernCultureMatchEnabled()
```

For mods that move or remove free wanderers. Both tell you what the player has set right now, so ask each time. Since `ApiVersion` 2.

- `IsWandererContinuityEnabled`: no free wanderer disappears by himself while this is on. Please don't remove any either.
- `IsTavernCultureMatchEnabled`: we replace the game's random swap of wanderers between towns (`CompanionsCampaignBehavior.SwapCompanions`). They move to towns of their own culture instead, and patches on that method may not run.

## Good to know

- Register in `OnGameStart`. In `OnSubModuleLoad` our DLL may not be loaded yet. A second registration with the same `modId` replaces the first, so doing it at every game start is fine.
- Notices are not sent in the middle of an event. They wait for the next moment on the map with time running, and they are sent before every save, so none is lost.
  That means a little time has passed, so look at the hero when it matters.
- You may call `RequestRelease` in your listener.
- If your listener throws, we write it into our log and do not call it again until you register again.
- Call everything from the thread the campaign runs on.
- **Bad relation.** In every clan a wanderer whose relation with the leader falls below -10 leaves in anger. The game itself deletes a companion of the player then, in
  `CompanionRolesCampaignBehavior.OnHeroRelationChanged`. If your mod has a prefix or transpiler on that method, our rule is off, for AI clans too, and yours counts. Call `RequestRelease` when
  you want him to go. The same holds for `companion_fire_on_consequence`, where the player dismisses a companion.
  Bellum Civile is the exception for the bad relation: we ask it. While its loyalty system is on, it decides for the player's clan and wanderers of AI clans leave below -40. While it is off, our rule is on.
- **Contracts of Bellum Civile.** While he or his spouse has a contract there (`HasHouseholdIndenture`) or a lordship for life from a marriage, we don't send him away for a reason of our own: `UnpaidWages`, `ContractEnded`, `OverLimit`, `BadRelation`.
  While somebody of the family can't travel (`CanLeaveService`), all of them wait and leave later. `RequestRelease`, a dismissal by the player and the end of the clan are stronger than that.
- To test without your mod: `wanderers.release <name> [anger]` in the console (cheat mode). With "Logging for debugging" on, our log has a line `[api]` for every request and every notice.

## Code to copy

```csharp
using System;
using System.Linq;
using System.Reflection;
using TaleWorlds.CampaignSystem;

// The calls of Nobles and Wanderers in AI Parties, found by name. Each one is null when that mod is not there or does not have it.
// Use it for the first time in OnGameStart or later, then all mods are loaded.
internal static class Wanderers
{
    private static readonly Type? Api = AppDomain.CurrentDomain.GetAssemblies()
        .FirstOrDefault(assembly => assembly.GetName().Name == "NoblesAndWanderersInAIParties")?.GetType("WanderersInParties.WanderersIntegration");

    internal static readonly int? Version = Api?.GetField("ApiVersion")?.GetValue(null) as int?;

    internal static readonly Func<string, Hero, bool, string>? RequestRelease = Find<Func<string, Hero, bool, string>>("RequestRelease");
    internal static readonly Func<Hero, bool>? IsLeaving = Find<Func<Hero, bool>>("IsLeaving");

    internal static readonly Func<string, Action<string, Hero, Clan, string>, bool>? RegisterListener =
        Find<Func<string, Action<string, Hero, Clan, string>, bool>>("RegisterListener");

    internal static readonly Func<string, bool>? RemoveListener = Find<Func<string, bool>>("RemoveListener");
    internal static readonly Func<Hero, Hero, bool>? RefusesToServe = Find<Func<Hero, Hero, bool>>("RefusesToServe");
    internal static readonly Func<bool>? IsWandererContinuityEnabled = Find<Func<bool>>("IsWandererContinuityEnabled");
    internal static readonly Func<bool>? IsTavernCultureMatchEnabled = Find<Func<bool>>("IsTavernCultureMatchEnabled");

    private static T? Find<T>(string name) where T : Delegate =>
        Api?.GetMethod(name, BindingFlags.Public | BindingFlags.Static) is { } method ? Delegate.CreateDelegate(typeof(T), method, throwOnBindFailure: false) as T : null;
}
```

An example: a companion loses his loyalty and walks out.

```csharp
protected override void OnGameStart(Game game, IGameStarter starter)
{
    base.OnGameStart(game, starter);
    if (game.GameType is Campaign) Wanderers.RegisterListener?.Invoke("MyLoyaltyMod", OnWanderer);
}

private static void WalkOut(Hero companion)
{
    Hero? leader = companion.Clan?.Leader;
    string? answer = Wanderers.RequestRelease?.Invoke("MyLoyaltyMod", companion, true);
    if (answer is "Released" or "Pending" && leader != null)
        ChangeRelationAction.ApplyRelationChangeBetweenHeroes(companion, leader, -5);
}

private static void OnWanderer(string kind, Hero wanderer, Clan clan, string reason)
{
    if (kind == "Left") Loyalty.Forget(wanderer);
    if (kind == "Hired") Loyalty.Start(wanderer, clan);
}
```

Missing something? Tell me on [Discord](https://discord.gg/NwS7yQgxvu) or open an issue here.
