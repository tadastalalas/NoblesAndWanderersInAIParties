using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using HarmonyLib;
using TaleWorlds.CampaignSystem; using TaleWorlds.CampaignSystem.Actions; using TaleWorlds.CampaignSystem.CampaignBehaviors; using TaleWorlds.CampaignSystem.Party; using TaleWorlds.CampaignSystem.Settlements; using TaleWorlds.Core; using TaleWorlds.Localization;
using WanderersInParties; using WanderersInParties.Behaviors; using WanderersInParties.Compat; using WanderersInParties.Core;
using BellumCivile; using BellumCivile.Behaviors; using BC = BellumCivile.BellumIntegration; using static World;

// Both real mods in one small campaign of real game objects: what one of them does must be right for the other. Lines with "test:" only check the test itself.
static class Entry {
  static int Main() {
    var dirs = typeof(Entry).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().First(x => x.Key == "Dirs").Value.Split(';');
    AppDomain.CurrentDomain.AssemblyResolve += (s, e) => { var n = new AssemblyName(e.Name).Name; var l = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(x => x.GetName().Name == n); if (l != null) return l; foreach (var d in dirs) { var p = d + n + ".dll"; if (File.Exists(p)) return Assembly.LoadFrom(p); } return null; };
    return RealBellum.Run(); }
}

static class RealBellum {
  static int _ok, _bad;
  static CompanionLoyaltyBehavior Loyalty; static LordshipBehavior Lordship;
  static ContractService Contracts => WanderersInPartiesBehavior.Instance.Contracts;
  static void Is(bool c, string what) { if (c) _ok++; else { _bad++; Console.WriteLine($"  FAILED: {what}\n     notes: {string.Join("; ", Notes)}"); } }
  static void Case(string name, Action a) { int b = _bad; try { Start(); a(); } catch (Exception e) { _bad++; Console.WriteLine("  EXCEPTION " + string.Join("\n", (e.InnerException ?? e).ToString().Split((char)10).Take(9))); } Console.WriteLine($"{(b == _bad ? "ok  " : "BAD ")} {name}"); }

  static void Start() {
    World.Create(); var all = ((CampaignBehaviorManager)C._campaignBehaviorManager)._campaignBehaviors;
    Lordship = new LordshipBehavior(); Loyalty = new CompanionLoyaltyBehavior(); all.Add(new MarriageOfferCampaignBehavior()); all.Add(new BellumIntegrationBehavior()); all.Add(new HostagePactBehavior()); all.Add(Lordship); all.Add(Loyalty);
    Lordship.RegisterEvents(); Lordship._ready = true; Loyalty.RegisterEvents(); Loyalty.ConnectWanderers(WandererEmployment.FindApi());
    World.Set(C._gameModels, "ClanPoliticsModel", new BellumClanPoliticsModel(C._gameModels.ClanPoliticsModel)); HouseholdMembership.Invalidate(); Fresh(); }

  static (Hero, Hero) Couple(Clan clan, MobileParty party, Settlement at = null) { var a = Wanderer("Adam", clan, party, at); var b = Wanderer("Berta", clan, party, at); b.IsFemale = true; a.Spouse = b; foreach (var x in new[] { a, b }) x.Level = 10; return (a, b); }
  static Hero Child(Hero father, Hero mother, Settlement at = null) { var k = NewHero("kid", "Kid", Occupation.Lord); k._birthDay = CampaignTime.Now - CampaignTime.Years(5); k._defaultAge = 5f; k.Clan = father.Clan; k.Father = father; if (mother != null) k.Mother = mother; k.StayingInSettlement = at ?? Other; HouseholdMembership.Invalidate(); return k; }
  static void Jail(Hero h, bool on) => h._heroState = on ? Hero.CharacterStates.Prisoner : Hero.CharacterStates.Active;
  static (Hero, Action) Rival() { var clan = NewClan("clan_rival", "Rivals"); var lord = NewHero("lord_rival", "Rival", Occupation.Lord); lord.Clan = clan; clan._leader = lord; lord._gold = 100000; ModSettings._xml.AiWanderers.MaxHireGoldShare = 1f; var p = NewParty(clan, lord);
    return (lord, () => AccessTools.Method(typeof(WanderersInPartiesBehavior), "TryHire").Invoke(WanderersInPartiesBehavior.Instance, new object[] { lord, p, Home })); }
  static PersonalLordshipRecord Grant(Hero holder, bool marriage) { var village = new Settlement(new TextObject("Village"), null, null); village.StringId = "village_1"; var v = Raw<Village>(); village.Village = v; Set(village, "SettlementComponent", v); Set(v, "_owner", village.Party); v._bound = Other; Other.Town._ownerClan = AiClan;
    var grant = new PersonalLordshipRecord { Holder = holder, Village = village, Parent = Other, GrantingClan = AiClan, IsMarriageSettlement = marriage }; Lordship._grants.Add(grant); Lordship.Reindex(); return grant; }
  // Every call we look for by name; a call that throws is dropped (null) or noted, and we go on without it.
  static void Connected() { foreach (var f in new[] { "_getHostageStatus", "_isLoyaltyEnabled", "_getHousehold", "_isFamilyPending", "_isRetainer", "_hasContract", "_canLeave", "_getGrant", "_isMarriageSettlement", "_getInstance", "_getReady", "_getCommanderPreference", "_ensureCommandSupport", "_blocksReplacement", "_findVacancy" }) Is(typeof(BellumCompat).GetField(f, BindingFlags.Static | BindingFlags.NonPublic).GetValue(null) != null, f); Is(!BellumCompat._callFailureLogged && !BellumCompat._lordshipFailureLogged, "no call failed"); }
  static void FreeVillage(Settlement town, string id) { var village = new Settlement(new TextObject("Village"), null, null); village.StringId = id; var v = Raw<Village>(); village.Village = v; Set(village, "SettlementComponent", v); Set(v, "_owner", village.Party); v._bound = town; town._boundVillages.Add(v); }
  static bool Home_(Hero h) => h.IsAlive && h.Clan == null && h.CurrentSettlement == Home;

  public static int Run() {
    ModSettings._xml.TechnicalSettings.LoggingEnabled = true;
    var harmony = new Harmony(ModInfo.HarmonyId); int n = 0; foreach (var t in AccessTools.GetTypesFromAssembly(typeof(WanderersInParties.SubModule).Assembly).Where(x => x.Namespace != "WanderersInParties.Compat")) n += harmony.CreateClassProcessor(t).Patch()?.Count ?? 0;
    var theirs = new Harmony("com.bellumcivile.patch"); foreach (var name in new[] { "CompanyDesertion", "CompanyDismissal", "CompanyRehire" }) n += theirs.CreateClassProcessor(typeof(BC).Assembly.GetType("BellumCivile.Patches." + name, true)).Patch()?.Count ?? 0;
    BellumCivile.Patches.LordshipAppointmentPatches.Initialize(); // who may govern or lead a party
    new Harmony("tests").Patch(AccessTools.Method(typeof(TaleWorlds.CampaignSystem.GameComponents.DefaultPartySizeLimitModel), "GetPartyMemberSizeLimit"), prefix: new HarmonyMethod(typeof(RealBellum), nameof(PartySize)));
    new Harmony("tests").Patch(AccessTools.PropertyGetter(typeof(Campaign), "CurrentMenuContext"), prefix: new HarmonyMethod(typeof(RealBellum), nameof(NoMenu)));
    Console.WriteLine($"{n} patches; Bellum Civile {typeof(BC).Assembly.Location}");

    Case("1 every call we look for is in the real DLL, and it finds ours", () => {
      BellumCompat.IsLoyaltyEnabled(); BellumCompat.CanLead(Player);
      Connected();
      Is(Loyalty.EmploymentActive, "it is connected to our API"); Is(Loyalty._employment._continuity.Method.Name == "IsWandererContinuityEnabled" && Loyalty._employment._cultureMatch.Method.Name == "IsTavernCultureMatchEnabled", "it uses the two public queries"); });

    foreach (bool asked in new[] { false, true }) Case($"2 a couple with a child leaves an AI clan ({(asked ? "asked for by another mod" : "our review")}): Bellum Civile brings the child, a lord hires them all", () => {
      var (a, b) = Couple(AiClan, NewParty(AiClan, AiLeader)); var kid = Child(a, b); var (lord, visit) = Rival(); Is(BC.CanLeaveService(a) && BC.CanLeaveService(b) && !BC.HasHouseholdIndenture(a), "test: they may leave");
      if (asked) Is(WanderersIntegration.RequestRelease("BellumCivile", a, true) == "Released", "released"); else Is(Contracts.Depart(a, "ContractEnded"), "gone");
      Is(Home_(a) && Home_(b) && kid.Clan == AiClan, "both home, the child still in the old clan"); visit(); Is(a.Clan == null && b.Clan == null, "nobody hires them before Bellum Civile heard of it");
      Tick(); Is(kid.Clan == null && kid.CurrentSettlement == Home, "the child is with them"); Is(BC.GetRetainerHousehold(a).Length == 3 && !BC.IsPendingHouseholdDeparture(a) && !BC.IsPendingHouseholdDeparture(b), "one family of three");
      Is(!EligibilityChecker.IsHireable(kid, lord.Clan) && EligibilityChecker.IsHireable(a, lord.Clan) && EligibilityChecker.IsHireable(b, lord.Clan), "the parents can be hired"); visit(); Tick(); Is(a.CompanionOf == lord.Clan && b.CompanionOf == lord.Clan, "a lord hires both"); Is(kid.Clan == lord.Clan && kid.IsLord, "the child goes with them"); Is(BC.GetRetainerHousehold(a).Length == 3, "still a family of three"); });

    Case("3 the child is in prison: our review waits, then all go", () => {
      var (a, b) = Couple(AiClan, NewParty(AiClan, AiLeader)); var kid = Child(a, b); Jail(kid, true); Fresh(); Is(!BC.CanLeaveService(a), "test: it says no"); Is(!Contracts.Depart(a, "ContractEnded"), "not now"); Hours(30); Is(a.CompanionOf == AiClan && b.CompanionOf == AiClan && WanderersIntegration.IsLeaving(a) && WanderersIntegration.IsLeaving(b), "both wait");
      Jail(kid, false); Hours(1); Tick(); Is(Home_(a) && Home_(b) && kid.Clan == null && kid.CurrentSettlement == Home, "all three home"); });

    Case("4 the child is in prison, another mod asks: the parents go, nobody hires them until the child is there", () => {
      var (a, b) = Couple(AiClan, NewParty(AiClan, AiLeader)); var kid = Child(a, b); Jail(kid, true); var (lord, visit) = Rival(); Is(WanderersIntegration.RequestRelease("other", b, false) == "Released", "released"); Tick(); Is(kid.Clan == AiClan && BC.IsPendingHouseholdDeparture(a) && BC.IsPendingHouseholdDeparture(b), "the child is missing"); visit(); Is(a.Clan == null && b.Clan == null, "nobody hires them");
      Loyalty.ReviewHouseholds(); Is(kid.Clan == AiClan, "still in prison"); Jail(kid, false); Loyalty.ReviewHouseholds(); Is(kid.Clan == null && kid.CurrentSettlement == Home && !BC.IsPendingHouseholdDeparture(a), "the child has come"); visit(); Tick(); Is(a.CompanionOf == lord.Clan && b.CompanionOf == lord.Clan && kid.Clan == lord.Clan, "all three hired"); });

    Case("5 a single parent whose child is in prison: not hired, not removed; then both are hired", () => {
      var a = Wanderer("Adam", AiClan, NewParty(AiClan, AiLeader)); a.Level = 10; var kid = Child(a, null); Jail(kid, true); var (lord, visit) = Rival(); WanderersIntegration.RequestRelease("other", a, false); Tick(); Is(BC.GetRetainerHousehold(a).Length == 1 && BC.IsPendingHouseholdDeparture(a), "test: alone, it waits"); Is(Households.HasFreeFamily(a), "counts as a family"); visit(); Is(a.Clan == null, "not hired");
      Jail(kid, false); Loyalty.ReviewHouseholds(); visit(); Tick(); Is(a.CompanionOf == lord.Clan && kid.Clan == lord.Clan, "hired with the child"); });

    Case("6 a real contract of an AI commander: our reviews keep both until it ends", () => {
      var (a, b) = Couple(AiClan, NewParty(AiClan, AiLeader)); AiLeader._gold = 20000; Is(Lordship.EnsureNpcCommandSupport(a) && AiLeader.Gold == 15000, "test: signed and paid"); Is(BC.HasHouseholdIndenture(a) && BC.HasHouseholdIndenture(b) && !BC.CanLeaveService(b), "test: binds both"); Fresh();
      foreach (var r in new[] { "ContractEnded", "UnpaidWages", "OverLimit", "BadRelation" }) foreach (var x in new[] { a, b }) Is(!Contracts.Depart(x, r), r); Hours(2); Is(a.CompanionOf == AiClan && b.CompanionOf == AiClan && Contracts.PendingCleanup.Count == 0 && Notes.Count == 0, "both stay");
      C.MapTimeTracker.Tick(3600f * 24 * (CampaignTime.DaysInYear + 1)); Is(!BC.HasHouseholdIndenture(a) && BC.CanLeaveService(a), "test: a year later it is over"); Is(Contracts.Depart(b, "ContractEnded") && Home_(a) && Home_(b), "now they go"); });

    Case("6b a real contract: another mod and the end of the clan are stronger", () => {
      var (a, b) = Couple(AiClan, NewParty(AiClan, AiLeader)); AiLeader._gold = 20000; Lordship.EnsureNpcCommandSupport(a); Is(WanderersIntegration.RequestRelease("other", b, false) == "Released" && Home_(a) && Home_(b), "asked for"); Is(!BC.HasHouseholdIndenture(a) && !BC.HasActiveIndenture(a), "the contract is over"); });

    Case("7 a real lordship from a marriage keeps both, one for service doesn't", () => {
      var (a, b) = Couple(AiClan, NewParty(AiClan, AiLeader)); var grant = Grant(b, true); Is(BC.HoldsLordship(b) && !BC.HoldsLordship(a) && !BC.CanLeaveService(a) && !BC.HasHouseholdIndenture(a), "test: hers, for life"); Fresh();
      Is(!Contracts.Depart(a, "ContractEnded") && !Contracts.Depart(b, "OverLimit") && Contracts.PendingCleanup.Count == 0 && Notes.Count == 0, "both stay"); grant.IsMarriageSettlement = false; Is(BC.HoldsLordship(b) && BC.CanLeaveService(a), "test: now for service"); Is(Contracts.Depart(a, "ContractEnded") && Home_(a) && Home_(b), "both go"); });

    Case("7b a real lordship for service, and she is pregnant: both wait, then both go", () => {
      var (a, b) = Couple(AiClan, NewParty(AiClan, AiLeader)); Grant(b, false); b.IsPregnant = true; Is(BC.HoldsLordship(b) && !BC.CanLeaveService(a) && !BC.CanLeaveService(b) && !BC.HasHouseholdIndenture(a), "test: hers for service, she can't travel"); Fresh();
      Is(!Contracts.Depart(a, "ContractEnded"), "not now"); Hours(30); Is(a.CompanionOf == AiClan && b.CompanionOf == AiClan && WanderersIntegration.IsLeaving(a) && WanderersIntegration.IsLeaving(b), "both wait"); b.IsPregnant = false; Hours(1); Tick(); Is(Home_(a) && Home_(b) && !BC.HoldsLordship(b), "both go, her village is free again"); });

    Case("8 a minor faction: it says no for everybody, so it isn't asked", () => { var h = Wanderer("Solo", AiClan, NewParty(AiClan, AiLeader)); Set(AiClan, "IsMinorFaction", true); HouseholdMembership.Invalidate(); Is(!BC.IsRetainer(h) && !BC.CanLeaveService(h), "test: no"); Is(Contracts.Depart(h, "MinorFaction") && Home_(h), "he goes"); });

    Case("9 your companions: a couple with a child sent away through our API, as Bellum Civile plans it", () => {
      var (a, b) = Couple(PlayerClan, Main); var kid = Child(a, b); Fresh(); Is(WanderersIntegration.RequestRelease("BellumCivile", a, true) == "Released", "released"); Is(a.Clan == null && b.Clan == null, "both are out before the first notice"); Tick(); Is(string.Join(",", Notes) == "Left/Request/Adam/Playerclan,Left/Request/Berta/Playerclan", "two notices"); Is(kid.Clan == null && kid.CurrentSettlement == a.CurrentSettlement && b.CurrentSettlement == a.CurrentSettlement, "all three in one town"); Is(Loyalty.Wandering(a).Together, "together");
      Is(WanderersIntegration.RefusesToServe(a, Player) && !WanderersIntegration.RefusesToServe(b, Player), "only he is angry"); });

    Case("10 bad relation with its loyalty system on: your companion is left to it, an AI wanderer leaves below -40, not under contract", () => {
      Is(CompanionLoyaltyBehavior.Enabled && BellumCompat.IsLoyaltyEnabled() == true, "test: on"); var mine = Wanderer("Mia", PlayerClan, Main); ChangeRelationAction.ApplyRelationChangeBetweenHeroes(mine, Player, -50); Hours(2); Is(mine.IsAlive && mine.CompanionOf == PlayerClan && !WanderersIntegration.IsLeaving(mine), "yours stays");
      AiLeader._gold = 20000; var p = NewParty(AiClan, AiLeader); var h = Wanderer("Hans", AiClan, p); var g = Wanderer("Gert", AiClan, p); Lordship.EnsureNpcCommandSupport(g); foreach (var x in new[] { h, g }) ChangeRelationAction.ApplyRelationChangeBetweenHeroes(x, AiLeader, -45); Hours(2); Is(Home_(h), "he leaves"); Is(g.CompanionOf == AiClan && !WanderersIntegration.IsLeaving(g), "one under contract stays"); });

    foreach (var (villages, first, second) in new[] { (2, true, true), (1, true, false), (0, false, false), (-1, true, true) }) Case($"11 AI lords hire governors: {(villages < 0 ? "its lordships are not ready" : villages + " free villages")}", () => {
      Fief(AiClan, Home); Fief(AiClan, Other); Home.Town.Prosperity = 5000; for (int i = 0; i < villages; i++) FreeVillage(Home, "village_" + i); if (villages < 0) Lordship._ready = false; ModSettings._xml.AiWanderers.MaxHireGoldShare = 1f;
      AbleLord(AiLeader); var brother = AbleLord(NewHero("brother", "Brother", Occupation.Lord)); brother.Clan = AiClan; brother.Father = AiLeader.Father = NewHero("father", "Father", Occupation.Lord); var gus = Steward("Gus", 150, Home); var hugo = Steward("Hugo", 140, Other); var his = NewParty(AiClan, AiLeader); var brothers = NewParty(AiClan, brother); HouseholdMembership.Invalidate(); Fresh(); Is(!BC.IsRetainer(brother), "test: the brother is family");
      Visit(AiLeader, his, Home); Visit(brother, brothers, Other); Tick();
      foreach (var (man, lord, town, yes) in new[] { (gus, AiLeader, Home, first), (hugo, brother, Other, second) }) { Is(man.CompanionOf == (yes ? AiClan : null), man.Name + (yes ? " hired" : " not hired")); Is(lord.Gold == (yes ? 99900 : 100000), yes ? "paid" : "nothing paid"); Is(town.Town.Governor == (yes ? man : null), yes ? "he governs" : "no governor"); Is(BC.HoldsLordship(man) == (yes && villages > 0), "his village"); }
      if (villages >= 0) { Lordship.OnClanDay(AiClan); Is(Home.Town.Governor == (first ? gus : null) && Other.Town.Governor == (second ? hugo : null), "the same on the next day"); } });

    foreach (var village in new[] { true, false }) Case($"11b a married governor, {(village ? "one free village" : "no free village")}", () => { Fief(AiClan, Home); if (village) FreeVillage(Home, "village_0"); ModSettings._xml.AiWanderers.MaxHireGoldShare = 1f; AbleLord(AiLeader);
      var gus = Steward("Gus", 150, Home); var wife = Steward("Gerda", 10, Home); wife.IsFemale = true; gus.Spouse = wife; var his = NewParty(AiClan, AiLeader); HouseholdMembership.Invalidate(); Fresh(); Visit(AiLeader, his, Home); Tick(); if (village) Lordship.OnClanDay(AiClan);
      if (village) { Is(gus.CompanionOf == AiClan && Home.Town.Governor == gus && BC.HoldsLordship(gus), "he governs"); Is(wife.CompanionOf == AiClan && wife.PartyBelongedTo == his && !BC.HoldsLordship(wife), "she rides along"); Is(AiLeader.Gold == 99800, "both paid once"); }
      else Is(Home_(gus) && Home_(wife) && Home.Town.Governor == null && AiLeader.Gold == 100000, "nobody hired, nothing paid"); });

    Case("12 no call of Bellum Civile failed in all these cases", Connected);

    Console.WriteLine($"{_ok} checks passed, {_bad} failed"); return _bad == 0 ? 0 : 1; }
  static bool NoMenu(ref TaleWorlds.CampaignSystem.GameState.MenuContext __result) { __result = null; return false; } // no menu is open
  static bool PartySize(ref ExplainedNumber __result) { __result = new ExplainedNumber(50); return false; }
}
