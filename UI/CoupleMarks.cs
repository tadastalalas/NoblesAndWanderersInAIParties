using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Overlay;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using WanderersInParties.Behaviors;
using WanderersInParties.Compat;
using WanderersInParties.Core;

namespace WanderersInParties.UI;

// WIP-FEATURE: Married wanderers are marked in the town menu and the clan screen, couples stand side by side in the town menu | gate: always (no couple, no mark)
internal static class CoupleMarks
{
    // The game's ring, for a BrushWidget. The picture is pure black (the game never uses it) and a Color only multiplies, so it would stay black.
    // Value lifts black to full brightness, Hue and Saturation make it gold (the game's shader `two_dimensional_ui.rs`).
    internal const string RingBrush = @"Brush.Sprite=""SPGeneral\Clan\Status\Married"" Brush.HueFactor=""40"" Brush.SaturationFactor=""60"" Brush.ValueFactor=""360""";

    // What the player reads about a married wanderer, null for everybody else.
    internal static TextObject? GetText(Hero? hero)
    {
        if (hero == null || !hero.IsAlive || !hero.IsWanderer) return null;
        if (Households.GetHiredPartner(hero) is Hero hired) return Texts.MarriedStayTogether(hired.Name);
        // Only Bellum Civile makes the player hire both, and only a family it knows.
        if (Households.GetFreePartner(hero) is Hero free && BellumCompat.GetFreeFamily(hero).Contains(free)) return Texts.MarriedHiredTogether(free.Name);
        // Married to a noble, or the two work in different places: nothing binds them.
        return hero.Spouse is Hero spouse && spouse.IsAlive ? Texts.MarriedTo(spouse.Name) : null;
    }

    // Moves the partner behind the first one of each couple; everybody else keeps the order of the game.
    internal static void PlaceSideBySide(MBBindingList<GameMenuPartyItemVM> portraits)
    {
        Dictionary<Hero, GameMenuPartyItemVM>? married = null;
        for (int i = 0; i < portraits.Count; i++)
        {
            Hero? hero = portraits[i].Character?.HeroObject;
            if (hero != null && GetPartner(hero) != null) (married ??= [])[hero] = portraits[i];
        }
        if (married == null) return;

        Dictionary<GameMenuPartyItemVM, int> places = new(portraits.Count);
        for (int i = 0; i < portraits.Count; i++)
        {
            GameMenuPartyItemVM portrait = portraits[i];
            if (places.ContainsKey(portrait)) continue;
            places[portrait] = places.Count;

            Hero? hero = portrait.Character?.HeroObject;
            if (hero != null && GetPartner(hero) is Hero partner && married.TryGetValue(partner, out GameMenuPartyItemVM? beside) && !places.ContainsKey(beside))
                places[beside] = places.Count;
        }
        // Sort instead of remove and insert: the portraits are not drawn anew. It does nothing when the order is right already.
        portraits.Sort(Comparer<GameMenuPartyItemVM>.Create((x, y) => places[x].CompareTo(places[y])));
    }

    private static Hero? GetPartner(Hero hero) =>
        hero.IsWanderer ? Households.GetHiredPartner(hero) ?? Households.GetFreePartner(hero) : null;
}
