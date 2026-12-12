using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using HarmonyLib;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;
using WanderersInParties.Behaviors;
using WanderersInParties.Compat;

namespace WanderersInParties.Diagnostics;

// Party integrity diagnostics: log file only, never repairs anything. Finds parties whose state makes vanilla throw a
// NullReferenceException in DefaultPartyWageModel.GetTotalWage (leader.Clan.Kingdom, troop.Culture.IsBandit, a garrison's
// settlement Owner.Culture, SiegeEvent.BesiegerCamp; same in 1.4.8 and 1.5.7) or in AiVisitSettlementBehavior.AiHourlyTick
// (MapFaction), and parties led by a wanderer hired by an AI clan. Records with a stack trace who left a party leader without a
// clan, put such a wanderer in command or created a party for one.
internal static class PartyIntegrity
{
    private const string Tag = "[party check]";
    private const string Indent = "    ";
    private const string None = "none";
    private const string Separator = "; ";

    // Campaigns started in this game process, never reset: tells the first load from a reload in the same session.
    private static int _session;
    // Findings already written this campaign session: a lasting problem is written once per session.
    private static readonly HashSet<string> Reported = [];
    private static bool _failureLogged;

    internal static void StartSession()
    {
        _session++;
        Reported.Clear();
        _failureLogged = false;
        if (WipLog.IsDebugEnabled) WipLog.Debug($"{Tag} Campaign session #{_session} in this game process.");
    }

    // Who patches the game code that chooses or changes party leaders (Harmony owner ids and patch classes): a party led by a
    // hired wanderer that vanilla would not create points at one of them.
    internal static void LogLeaderPatchOwners()
    {
        if (!WipLog.IsDebugEnabled) return;
        try
        {
            StringBuilder text = new();
            text.Append(Tag).Append(" Harmony patches on party-leader code (session #").Append(_session).AppendLine("):");
            AppendPatches(text, typeof(HeroSpawnCampaignBehavior), "GetBestAvailableCommander", "SpawnLordParty", "ConsiderSpawningLordParties", "TrySpawnHeroesAndParties", "GetHeroPartyCommandScore");
            AppendPatches(text, typeof(DisbandPartyCampaignBehavior), "OnPartyDisbandStarted");
            AppendPatches(text, typeof(TeleportationCampaignBehavior), "DailyTickParty", "OnHeroComesOfAge", "HourlyTick");
            AppendPatches(text, typeof(KillCharacterAction), "MakeDead");
            AppendPatches(text, typeof(TeleportHeroAction), "ApplyDelayedTeleportToPartyAsPartyLeader", "ApplyImmediateTeleportToPartyAsPartyLeader");
            AppendPatches(text, typeof(ChangeClanLeaderAction), "ApplyInternal");
            AppendPatches(text, typeof(MobilePartyHelper), "SpawnLordParty", "CreateNewClanMobileParty");
            AppendPatches(text, typeof(LordPartyComponent), "CreateLordParty");
            AppendPatches(text, typeof(PartyComponent), "ChangePartyLeader");
            AppendPatches(text, typeof(MobileParty), "ChangePartyLeader");
            AppendPatches(text, typeof(Hero), "CanLeadParty", "get_Occupation", "get_IsWanderer", "get_IsLord");
            AppendPatches(text, typeof(CharacterObject), "get_Occupation");
            WipLog.Debug(text.ToString());
        }
        catch (Exception e)
        {
            LogFailure("patch owner list", e);
        }
    }

    // Every declared overload of each name; "not found" when the game version has none.
    private static void AppendPatches(StringBuilder text, Type type, params string[] names)
    {
        List<MethodInfo> methods = AccessTools.GetDeclaredMethods(type);
        for (int n = 0; n < names.Length; n++)
        {
            bool found = false;
            for (int i = 0; i < methods.Count; i++)
            {
                MethodInfo method = methods[i];
                if (method.Name != names[n]) continue;
                found = true;
                text.Append(Indent).Append(type.Name).Append('.').Append(method.Name).Append('(').Append(ParameterList(method)).Append("): ");

                HarmonyLib.Patches? info = Harmony.GetPatchInfo(method);
                if (info == null || info.Owners.Count == 0)
                {
                    text.AppendLine("not patched");
                    continue;
                }
                text.AppendLine();
                AppendPatchList(text, "prefix", info.Prefixes);
                AppendPatchList(text, "postfix", info.Postfixes);
                AppendPatchList(text, "transpiler", info.Transpilers);
                AppendPatchList(text, "finalizer", info.Finalizers);
            }
            if (!found) text.Append(Indent).Append(type.Name).Append('.').Append(names[n]).AppendLine(": not found");
        }
    }

    private static void AppendPatchList(StringBuilder text, string kind, IList<Patch> patches)
    {
        for (int i = 0; i < patches.Count; i++)
        {
            Patch patch = patches[i];
            MethodInfo patchMethod = patch.PatchMethod;
            text.Append(Indent).Append(Indent).Append(kind).Append(" owner ").Append(patch.owner)
                .Append(", ").Append(patchMethod.DeclaringType?.FullName).Append('.').Append(patchMethod.Name)
                .Append(" (").Append(patchMethod.DeclaringType?.Assembly.GetName().Name).Append(", priority ").Append(patch.priority).AppendLine(")");
        }
    }

    private static string ParameterList(MethodInfo method)
    {
        ParameterInfo[] parameters = method.GetParameters();
        StringBuilder text = new();
        for (int i = 0; i < parameters.Length; i++)
        {
            if (i > 0) text.Append(", ");
            text.Append(parameters[i].ParameterType.Name);
        }
        return text.ToString();
    }

    // Every active party. Allocates only when a party has a problem.
    internal static void ScanAll(string when)
    {
        try
        {
            MBReadOnlyList<MobileParty> parties = MobileParty.All;
            for (int i = 0; i < parties.Count; i++)
            {
                MobileParty party = parties[i];
                if (party == null || !party.IsActive) continue;

                List<string>? problems = null;
                Inspect(party, ref problems);
                if (problems == null) continue;

                string summary = string.Join(Separator, problems);
                if (Reported.Add(party.StringId + Separator + summary))
                    WipLog.Warn($"{Header()} {when}: {party.StringId} - {summary}{Environment.NewLine}{Describe(party)}");
            }
        }
        catch (Exception e)
        {
            LogFailure("scan", e);
        }
    }

    // CampaignEventDispatcher.AiHourlyTick threw for this party: everything about it, with the original exception.
    internal static void ReportAiTickException(MobileParty? party, Exception exception)
    {
        try
        {
            if (!Reported.Add("exception" + Separator + (party?.StringId ?? None) + Separator + exception.GetType().FullName)) return;

            List<string>? problems = null;
            if (party != null) Inspect(party, ref problems);
            string found = problems == null ? "none of the known problems" : string.Join(Separator, problems);
            string details = party == null ? string.Empty : Describe(party);
            WipLog.Error($"{Header()} The AI hourly tick of {party?.StringId ?? "no party"} threw (problems found: {found}).{Environment.NewLine}{details}", exception);
        }
        catch (Exception e)
        {
            LogFailure("exception report", e);
        }
    }

    // After any clan change of the hero (Hero.Clan event, Hero.CompanionOf setter): a party leader without a clan.
    internal static void CheckClanlessLeader(Hero? hero, string change)
    {
        try
        {
            MobileParty? party = hero?.PartyBelongedTo;
            if (hero == null || party == null || party.LeaderHero != hero || hero.Clan != null) return;
            ReportWithStack(party, $"{Name(hero)} has no clan after {change} while leading {party.StringId}");
        }
        catch (Exception e)
        {
            LogFailure("clan change check", e);
        }
    }

    // After a party leader change: the new leader has no clan, or is a wanderer hired by an AI clan (the mod keeps vanilla from
    // choosing them; this names any other code that still does).
    internal static void CheckNewLeader(MobileParty? party, Hero? oldLeader)
    {
        try
        {
            Hero? leader = party?.LeaderHero;
            if (party == null || leader == null) return;

            bool clanless = leader.Clan == null;
            if (!clanless && !ClanRules.IsHiredAiWanderer(leader)) return;

            string how = clanless ? "without a clan" : "as a wanderer hired by an AI clan";
            ReportWithStack(party, $"{Name(leader)} took command of {party.StringId} {how} (previous leader: {(oldLeader == null ? None : Name(oldLeader))})");
        }
        catch (Exception e)
        {
            LogFailure("leader change check", e);
        }
    }

    // A new party led or owned by a wanderer hired by an AI clan: neither vanilla nor this mod creates one, so the stack trace names the code that did.
    internal static void CheckNewParty(MobileParty? party)
    {
        try
        {
            if (party == null) return;
            Hero? leader = party.LeaderHero;
            Hero? owner = party.Party?.Owner;
            Hero? hero = ClanRules.IsHiredAiWanderer(leader) ? leader : ClanRules.IsHiredAiWanderer(owner) ? owner : null;
            if (hero == null) return;
            ReportWithStack(party, $"{party.StringId} was created with {Name(hero)}, a wanderer hired by an AI clan, as its {(hero == leader ? "leader" : "owner")}");
        }
        catch (Exception e)
        {
            LogFailure("new party check", e);
        }
    }

    // Each check is a null that vanilla dereferences without a check on this party's AI tick.
    private static void Inspect(MobileParty party, ref List<string>? problems)
    {
        Hero? leader = party.LeaderHero;
        if (leader != null)
        {
            if (leader.Clan == null) Add(ref problems, "leader has no clan");
            if (!leader.IsAlive) Add(ref problems, "leader is dead");
            if (leader.PartyBelongedTo != party) Add(ref problems, "leader is not in this party");
            if (leader.Culture == null) Add(ref problems, "leader has no culture");
            if (ClanRules.IsHiredAiWanderer(leader)) Add(ref problems, "leader is a wanderer hired by an AI clan");
        }

        if (party.MapFaction == null) Add(ref problems, "party has no map faction");
        if (party.SiegeEvent != null && party.SiegeEvent.BesiegerCamp == null) Add(ref problems, "siege without a besieger camp");

        Settlement? settlement = party.CurrentSettlement;
        if (party.IsGarrison && settlement?.Town != null && settlement.OwnerClan?.Leader?.Culture == null)
            Add(ref problems, "garrison of a fief without an owner clan, clan leader or leader culture");

        TroopRoster roster = party.MemberRoster;
        for (int i = 0; i < roster.Count; i++)
        {
            CharacterObject? troop = roster.GetCharacterAtIndex(i);
            if (troop == null) Add(ref problems, $"roster slot {i} has no troop");
            else if (!troop.IsHero && troop.Culture == null) Add(ref problems, $"troop {troop.StringId} has no culture");
        }
    }

    private static void Add(ref List<string>? problems, string problem) => (problems ??= []).Add(problem);

    private static void ReportWithStack(MobileParty party, string what)
    {
        if (!Reported.Add(what)) return;
        WipLog.Warn($"{Header()} {what}. Called from:{Environment.NewLine}{new StackTrace(false)}{Environment.NewLine}{Describe(party)}");
    }

    private static string Header() => $"{Tag} [session #{_session}, {CampaignTime.Now}]";

    private static string Describe(MobileParty party)
    {
        StringBuilder text = new();
        try
        {
            text.Append(Indent).Append("party ").Append(party.StringId).Append(" \"").Append(party.Name).Append('"')
                .Append(", type ").Append(party.PartyComponent?.GetType().Name ?? None)
                .Append(", active ").Append(party.IsActive)
                .Append(", lord party ").Append(party.IsLordParty)
                .Append(", garrison ").Append(party.IsGarrison)
                .Append(", caravan ").Append(party.IsCaravan)
                .Append(", clan ").Append(Id(party.ActualClan))
                .Append(", faction ").Append(party.MapFaction?.StringId ?? None)
                .Append(", owner ").Append(OwnerOf(party))
                .Append(", army of ").Append(party.Army?.LeaderParty?.StringId ?? None)
                .Append(", in battle ").Append(party.MapEvent != null)
                .Append(", in siege ").Append(party.SiegeEvent != null)
                .Append(", settlement ").Append(Id(party.CurrentSettlement))
                .AppendLine();
            text.Append(Indent).Append("leader: ").AppendLine(DescribeHero(party.LeaderHero));

            TroopRoster roster = party.MemberRoster;
            for (int i = 0; i < roster.Count; i++)
            {
                CharacterObject? troop = roster.GetCharacterAtIndex(i);
                text.Append(Indent).Append("roster ").Append(i).Append(": ");
                if (troop == null) text.AppendLine("no troop");
                else if (troop.IsHero) text.AppendLine(DescribeHero(troop.HeroObject));
                else text.Append(troop.StringId).Append(" x").Append(roster.GetElementNumber(i))
                    .Append(", culture ").AppendLine(Id(troop.Culture));
            }
        }
        catch (Exception e)
        {
            text.Append(Indent).Append("(description failed: ").Append(e.Message).AppendLine(")");
        }
        return text.ToString();
    }

    private static string DescribeHero(Hero? hero)
    {
        if (hero == null) return None;
        StringBuilder text = new();
        try
        {
            ServiceRecordsBehavior? records = ServiceRecordsBehavior.Instance;
            text.Append(Name(hero))
                .Append(", alive ").Append(hero.IsAlive)
                .Append(", state ").Append(hero.HeroState)
                .Append(", occupation ").Append(hero.Occupation)
                .Append(", clan ").Append(Id(hero.Clan))
                .Append(", companion of ").Append(Id(hero.CompanionOf))
                .Append(", kingdom ").Append(Id(hero.Clan?.Kingdom))
                .Append(", culture ").Append(Id(hero.Culture))
                .Append(", party ").Append(Id(hero.PartyBelongedTo))
                .Append(", prisoner of ").Append(PartyId(hero.PartyBelongedToAsPrisoner))
                .Append(", Bellum Civile hostage ").Append(BellumCompat.IsHostage(hero))
                .Append(", WIP: leaving ").Append(WanderersInPartiesBehavior.Instance?.IsLeaving(hero) == true)
                .Append(", raised ").Append(records?.HasPromotionRecord(hero) == true)
                .Append(", service days ").Append(records?.GetServiceDays(hero) ?? -1)
                .Append(", history ").Append(History(hero, records));
        }
        catch (Exception e)
        {
            text.Append(" (description failed: ").Append(e.Message).Append(')');
        }
        return text.ToString();
    }

    private static string History(Hero hero, ServiceRecordsBehavior? records)
    {
        List<ServiceEvent> events = records?.GetHistory(hero) ?? [];
        if (events.Count == 0) return None;
        StringBuilder text = new();
        for (int i = 0; i < events.Count; i++)
        {
            ServiceEvent e = events[i];
            if (i > 0) text.Append(Separator);
            text.Append(e.Kind).Append(" day ").Append(e.Day).Append(' ').Append(e.ClanId);
            if (!string.IsNullOrEmpty(e.LordId)) text.Append(" by ").Append(e.LordId);
        }
        return text.ToString();
    }

    private static string OwnerOf(MobileParty party)
    {
        try
        {
            return Id(party.Party?.Owner);
        }
        catch (Exception e)
        {
            return "(failed: " + e.Message + ")";
        }
    }

    private static string Name(Hero hero) => $"{hero.StringId} \"{hero.Name}\"";

    private static string Id(MBObjectBase? obj) => obj?.StringId ?? None;

    private static string PartyId(PartyBase? party) => party?.MobileParty?.StringId ?? party?.Settlement?.StringId ?? None;

    private static void LogFailure(string what, Exception e)
    {
        if (_failureLogged) return;
        _failureLogged = true;
        WipLog.Error($"{Tag} The party check failed ({what}); further failures this session are not logged.", e);
    }
}
