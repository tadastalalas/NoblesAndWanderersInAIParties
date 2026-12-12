using System;
using System.Collections.Generic;
using System.Reflection;
using Bannerlord.UIExtenderEx.Attributes;
using Bannerlord.UIExtenderEx.ViewModels;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.LogEntries;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Items;
using TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using WanderersInParties.Behaviors;
using WanderersInParties.Core;

namespace WanderersInParties.UI;

// WIP-FEATURE: Wanderer encyclopedia page: a description (origin; the lord he serves now = leader of the clan party he rides with, else only his clan, you for your companions; party and roles, or where he looks for work), a raised wanderer's current party and roles, and service history events (hired, left, raised to nobility) with their dates | gate: always (description: alive, details known, wanderer or raised wanderer; events: the hero's own page) | Wrapper: mixin on RefreshValues, after vanilla and other mods (Dramalord) wrote the page
// Appends after RefreshValues. Vanilla rewrites InformationText and rebuilds History each time, but some setups refresh without
// that reset (player report: doubled description), so our earlier text and events are removed first. The VM's own first
// RefreshValues runs before mixins exist; older UIExtenderEx skips it, 3.0.3 replays OnRefresh right after our constructor call, so both run. Events are display only (never in the game's log history).
[ViewModelMixin(nameof(EncyclopediaHeroPageVM.RefreshValues))]
public sealed class EncyclopediaHeroPageServiceMixin : BaseViewModelMixin<EncyclopediaHeroPageVM>
{
    // Vanilla keeps the event's log private; its time orders our events among the vanilla ones. Missing → our events go on top.
    private static readonly FieldInfo? LogField = AccessTools.Field(typeof(EncyclopediaHistoryEventVM), "_log");

    private readonly Hero? _hero;
    private string? _added;

    public EncyclopediaHeroPageServiceMixin(EncyclopediaHeroPageVM vm) : base(vm)
    {
        _hero = vm.Obj as Hero;
        Refresh();
    }

    public override void OnRefresh() => Refresh();

    private void Refresh()
    {
        EncyclopediaHeroPageVM? vm = ViewModel;
        Hero? hero = _hero;
        ServiceRecordsBehavior? records = ServiceRecordsBehavior.Instance;
        if (vm == null || hero == null || records == null || Campaign.Current == null) return;

        AppendDescription(vm, hero, records);
        AddHistory(vm, hero, records);
    }

    private void AppendDescription(EncyclopediaHeroPageVM vm, Hero hero, ServiceRecordsBehavior records)
    {
        TextObject? text = !hero.IsAlive || vm.IsInformationHidden ? null
            : hero.IsWanderer ? BuildDescription(hero)
            : records.HasPromotionRecord(hero) ? BuildRaisedDescription(hero)
            : null;
        string? added = text?.ToString();

        string current = RemovePart(RemovePart(vm.InformationText ?? string.Empty, _added), added);
        _added = added;
        if (!string.IsNullOrEmpty(added)) current = current.Length == 0 ? added! : current + "\n" + added;
        vm.InformationText = current;
    }

    // Every copy of a line we wrote: the whole text, the first line, or after a line break.
    private static string RemovePart(string current, string? part)
    {
        if (string.IsNullOrEmpty(part)) return current;
        if (current == part) return string.Empty;
        if (current.StartsWith(part + "\n", StringComparison.Ordinal)) current = current.Substring(part!.Length + 1);
        return current.Replace("\n" + part, string.Empty);
    }

    private static TextObject? BuildDescription(Hero hero)
    {
        TextObject? text = null;
        Settlement? birthplace = hero.BornSettlement;
        if (birthplace != null) text = Texts.WandererOrigin(hero.IsFemale, hero.Name, birthplace.EncyclopediaLinkWithName);

        Clan? clan = hero.CompanionOf;
        if (clan != null)
        {
            Hero? lord = ServiceRecordsBehavior.GetServedLord(hero);
            text = Join(text, lord != null
                ? Texts.ServesLord(hero.IsFemale, lord.EncyclopediaLinkWithName, clan.EncyclopediaLinkWithName)
                : Texts.ServesClan(hero.IsFemale, clan.EncyclopediaLinkWithName));

            MobileParty? party = hero.PartyBelongedTo;
            if (party != null) text = Join(text, PartyText(hero, party));
        }
        else if (hero.CurrentSettlement != null && !hero.IsPrisoner)
        {
            text = Join(text, Texts.LookingForWork(hero.IsFemale, hero.CurrentSettlement.EncyclopediaLinkWithName));
        }
        return text;
    }

    // Vanilla's lord text and the promotion line tell who he is; only his current party is added.
    private static TextObject? BuildRaisedDescription(Hero hero)
    {
        MobileParty? party = hero.PartyBelongedTo;
        return party != null ? PartyText(hero, party) : null;
    }

    private static TextObject PartyText(Hero hero, MobileParty party)
    {
        if (party.LeaderHero == hero) return Texts.LeadsParty(hero.IsFemale, party.Name);
        List<TextObject> roles = PartyRoleText.HeldRoleNames(party, hero);
        return roles.Count > 0
            ? Texts.RidesWithRoles(hero.IsFemale, party.Name, PartyRoleText.Join(roles))
            : Texts.RidesAsFighter(hero.IsFemale, party.Name);
    }

    private static TextObject Join(TextObject? first, TextObject second) =>
        first == null ? second : Texts.JoinSentences(first, second);

    // History is newest first: each event goes above the first older entry.
    private static void AddHistory(EncyclopediaHeroPageVM vm, Hero hero, ServiceRecordsBehavior records)
    {
        List<ServiceEvent> events = records.GetHistory(hero);
        MBBindingList<EncyclopediaHistoryEventVM> history = vm.History;
        if (history == null) return;
        RemoveOwnEvents(history);
        if (events.Count == 0) return;

        for (int i = 0; i < events.Count; i++)
        {
            ServiceEvent e = events[i];
            Clan? clan = Campaign.Current.CampaignObjectManager.Find<Clan>(e.ClanId);
            if (clan == null) continue;
            Hero? lord = e.LordId.Length > 0 ? Hero.Find(e.LordId) : null;
            ServiceHistoryLog log = new(hero, e, lord, clan);
            history.Insert(InsertIndex(history, log.GameTime), new EncyclopediaHistoryEventVM(log));
        }
    }

    private static void RemoveOwnEvents(MBBindingList<EncyclopediaHistoryEventVM> history)
    {
        if (LogField == null) return;
        for (int i = history.Count - 1; i >= 0; i--)
            if (LogField.GetValue(history[i]) is ServiceHistoryLog) history.RemoveAt(i);
    }

    // Same-day service events: the later one (written later) goes above.
    private static int InsertIndex(MBBindingList<EncyclopediaHistoryEventVM> history, CampaignTime time)
    {
        if (LogField == null) return 0;
        for (int i = 0; i < history.Count; i++)
        {
            if (LogField.GetValue(history[i]) is not IEncyclopediaLog log) continue;
            if (log is ServiceHistoryLog ? log.GameTime <= time : log.GameTime < time) return i;
        }
        return history.Count;
    }
}
