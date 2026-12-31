using System; using System.Collections.Generic; using System.Linq; using HarmonyLib; using TaleWorlds.CampaignSystem; using TaleWorlds.CampaignSystem.CampaignBehaviors; using WanderersInParties.Compat;

// Stand-in for Bellum Civile v1.5.11: the calls this mod asks for, and its patch on the bad relation rule of the game.
namespace BellumCivile {
  public static class BellumIntegration {
    public static bool LoyaltyOn; public static List<Hero> Family = new();
    public static object GetHostageStatus(Hero hero) => null;
    public static bool IsCompanionLoyaltyEnabled() => LoyaltyOn;
    public static Hero[] GetRetainerHousehold(Hero hero) => Family.Contains(hero) ? Family.OrderByDescending(h => h == hero).ToArray() : Array.Empty<Hero>();
  }
}

static class Bellum {
  static readonly Harmony Its = new("com.bellumcivile.patch");
  static bool Prefix() => !BellumCivile.BellumIntegration.LoyaltyOn;
  // Without it: as if Bellum Civile were not installed.
  public static void Remove() { Its.UnpatchAll(Its.Id); BellumCivile.BellumIntegration.Family.Clear(); BellumCompat._isLoyaltyEnabled = null; BellumCompat._getHousehold = null; BellumCompat._getHostageStatus = null; BellumCompat._resolved = true; }
  public static void Install(bool loyalty) { BellumCivile.BellumIntegration.LoyaltyOn = loyalty; BellumCompat._resolved = false; Patch(); }
  // A version with the patch, but without the new calls.
  public static void InstallOld() { BellumCivile.BellumIntegration.LoyaltyOn = true; Patch(); }
  static void Patch() => Its.Patch(AccessTools.Method(typeof(CompanionRolesCampaignBehavior), "OnHeroRelationChanged"), prefix: new HarmonyMethod(typeof(Bellum), nameof(Prefix)));
}
