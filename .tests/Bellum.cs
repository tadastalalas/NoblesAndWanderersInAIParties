using System; using System.Collections.Generic; using System.Linq; using HarmonyLib; using TaleWorlds.CampaignSystem; using TaleWorlds.CampaignSystem.CampaignBehaviors; using TaleWorlds.CampaignSystem.Party; using TaleWorlds.CampaignSystem.Settlements; using WanderersInParties.Compat;

// Stand-in for Bellum Civile (GitHub 5faa11c): the calls this mod asks for, and its patch on the bad relation rule of the game.
namespace BellumCivile {
  public static class BellumIntegration {
    public static bool LoyaltyOn, Fails; public static List<Hero> Family = new();
    // Who signed a contract, who can't travel now, who holds a village (for his service; for life, from a marriage), who waits for the rest of his family.
    public static readonly HashSet<Hero> Contract = new(), NotNow = new(), Lordship = new(), ForLife = new(), Waiting = new();
    static bool With(HashSet<Hero> set, Hero hero) => set.Contains(hero) || (hero.Spouse?.Clan == hero.Clan && set.Contains(hero.Spouse));
    public static object GetHostageStatus(Hero hero) => null;
    public static bool IsCompanionLoyaltyEnabled() => LoyaltyOn;
    public static Hero[] GetRetainerHousehold(Hero hero) => Family.Contains(hero) ? Family.OrderByDescending(h => h == hero).ToArray() : Array.Empty<Hero>();
    public static bool IsPendingHouseholdDeparture(Hero hero) => Waiting.Contains(hero);
    public static bool IsRetainer(Hero hero) => hero?.Clan != null && hero != hero.Clan.Leader && hero.IsWanderer && (hero.Clan == Clan.PlayerClan || !hero.Clan.IsMinorFaction);
    public static bool HasHouseholdIndenture(Hero hero) => Behaviors.LordshipBehavior.IsReady && IsRetainer(hero) && With(Contract, hero);
    public static bool CanLeaveService(Hero hero) => Fails ? throw new InvalidOperationException("test") : Behaviors.LordshipBehavior.IsReady && IsRetainer(hero) && !With(Contract, hero) && !With(NotNow, hero) && !With(ForLife, hero);
  }
  public class PersonalLordshipRecord { public bool IsMarriageSettlement; }
}
namespace BellumCivile.Behaviors {
  public class LordshipBehavior {
    public static bool IsReady; public static LordshipBehavior Instance { get; } = new(); public bool Ready => IsReady;
    public int GetNpcCommanderPreference(Hero hero) => 1; public bool EnsureNpcCommandSupport(Hero hero) => true; public bool BlocksNativeRetirementReplacement(MobileParty party) => false;
    public PersonalLordshipRecord GetGrant(Hero hero) => BellumIntegration.ForLife.Contains(hero) ? new() { IsMarriageSettlement = true } : BellumIntegration.Lordship.Contains(hero) ? new() : null;
    public PersonalLordshipRecord GetGrant(Settlement village) => null;
    // The villages the clan can still give away.
    public static int Vacant; public static bool VacancyFails;
    public Settlement FindVacancy(Clan clan) => VacancyFails ? throw new InvalidOperationException("test") : Vacant > 0 ? World.Other : null;
  }
}

static class Bellum {
  static readonly Harmony Its = new("com.bellumcivile.patch");
  static bool Prefix() => !BellumCivile.BellumIntegration.LoyaltyOn;
  // As its LordshipAppointmentPatches.BeforeGovernor: a retainer with neither a village nor a contract gets a free village with the post, or the post is refused without a word.
  static bool BeforeGovernor(Hero __1) {
    if (__1 == null || !BellumCivile.Behaviors.LordshipBehavior.IsReady || !BellumCivile.BellumIntegration.IsRetainer(__1) || BellumCivile.BellumIntegration.Lordship.Contains(__1) || BellumCivile.BellumIntegration.Contract.Contains(__1)) return true;
    if (BellumCivile.Behaviors.LordshipBehavior.Vacant == 0) return false; BellumCivile.Behaviors.LordshipBehavior.Vacant--; return BellumCivile.BellumIntegration.Lordship.Add(__1); }
  // Without it: as if Bellum Civile were not installed.
  public static void Remove() { Its.UnpatchAll(Its.Id); Clear(); BellumCompat._isLoyaltyEnabled = null; BellumCompat._getHousehold = null; BellumCompat._getHostageStatus = null; BellumCompat._isFamilyPending = BellumCompat._isRetainer = BellumCompat._hasContract = BellumCompat._canLeave = null; BellumCompat._resolved = true; BellumCompat._getInstance = BellumCompat._findVacancy = null; BellumCompat._lordshipResolved = true; }
  public static void Clear() { BellumCivile.Behaviors.LordshipBehavior.IsReady = BellumCivile.Behaviors.LordshipBehavior.VacancyFails = false; BellumCivile.Behaviors.LordshipBehavior.Vacant = 0; BellumCivile.BellumIntegration.Family.Clear(); BellumCivile.BellumIntegration.Fails = false; foreach (var set in new[] { BellumCivile.BellumIntegration.Contract, BellumCivile.BellumIntegration.NotNow, BellumCivile.BellumIntegration.Lordship, BellumCivile.BellumIntegration.ForLife, BellumCivile.BellumIntegration.Waiting }) set.Clear(); }
  public static void Install(bool loyalty) { BellumCivile.BellumIntegration.LoyaltyOn = loyalty; BellumCivile.Behaviors.LordshipBehavior.IsReady = true; BellumCompat._resolved = BellumCompat._lordshipResolved = false; Patch(); }
  // A version with the patch, but without the new calls.
  public static void InstallOld() { BellumCivile.BellumIntegration.LoyaltyOn = true; Patch(); }
  static void Patch() { Its.Patch(AccessTools.Method(typeof(CompanionRolesCampaignBehavior), "OnHeroRelationChanged"), prefix: new HarmonyMethod(typeof(Bellum), nameof(Prefix)));
    Its.Patch(AccessTools.Method(typeof(TaleWorlds.CampaignSystem.Actions.ChangeGovernorAction), "Apply"), prefix: new HarmonyMethod(typeof(Bellum), nameof(BeforeGovernor))); }
}
