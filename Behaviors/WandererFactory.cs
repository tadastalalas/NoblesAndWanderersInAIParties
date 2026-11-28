using System.Collections.Generic;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;
using WanderersInParties.Core;
using WanderersInParties.Data;

namespace WanderersInParties.Behaviors;

// Creates new wanderer heroes from vanilla wanderer templates (tavern spawns and starting wanderers).
internal static class WandererFactory
{
    // Culture templates first; falls back to every allowed template when the culture has none.
    // mainCulturesOnly: with no preferred culture, pick only from main-culture templates (falls back to all).
    internal static CharacterObject? SelectTemplate(CultureObject? preferredCulture, bool uniqueOnly,
        GenderFilter gender = GenderFilter.Any, bool mainCulturesOnly = false)
    {
        List<CharacterObject> allTemplates = [];
        List<CharacterObject> preferredTemplates = [];
        HashSet<CharacterObject> alive = uniqueOnly ? GetAliveWandererTemplates() : [];

        foreach (CharacterObject character in MBObjectManager.Instance.GetObjectTypeList<CharacterObject>())
        {
            if (!character.IsTemplate || character.Occupation != Occupation.Wanderer || alive.Contains(character))
                continue;

            // Story/DLC templates (e.g. lore_companion_*) have no backstory texts → broken tavern dialog.
            if (!GameTexts.TryGetText(VanillaIds.PreBackstoryText, out _, character.StringId))
                continue;

            if ((gender == GenderFilter.MaleOnly && character.IsFemale)
                || (gender == GenderFilter.FemaleOnly && !character.IsFemale))
                continue;

            allTemplates.Add(character);

            if (preferredCulture != null
                    ? character.Culture == preferredCulture
                    : mainCulturesOnly && character.Culture != null && character.Culture.IsMainCulture)
                preferredTemplates.Add(character);
        }

        List<CharacterObject> pool = preferredTemplates.Count > 0 ? preferredTemplates : allTemplates;

        return pool.Count > 0
            ? pool[MBRandom.RandomInt(pool.Count)]
            : null;
    }

    // Active wanderer with no location; the caller places it (tavern or party).
    internal static Hero? Create(CharacterObject template, Settlement? fallbackBornSettlement)
    {
        Settlement? bornSettlement =
            Town.AllTowns.GetRandomElementWithPredicate(t => t.Culture == template.Culture)?.Settlement
            ?? fallbackBornSettlement;

        Hero hero = HeroCreator.CreateSpecialHero(template, bornSettlement, null, null,
            MBRandom.RandomInt(Campaign.Current.Models.AgeModel.HeroComesOfAge,
                               Campaign.Current.Models.AgeModel.BecomeOldAge));

        if (hero == null)
            return null;

        CompanionsCampaignBehavior vanilla = Campaign.Current.GetCampaignBehavior<CompanionsCampaignBehavior>();
        if (vanilla != null)
            Traverse.Create(vanilla).Method("AdjustEquipments", [typeof(Hero)]).GetValue(hero); // private in vanilla; same call the culture patch already uses

        hero.SetNewOccupation(Occupation.Wanderer);
        hero.ChangeState(Hero.CharacterStates.Active);
        return hero;
    }

    internal static HashSet<CharacterObject> GetAliveWandererTemplates()
    {
        HashSet<CharacterObject> set = [];
        MBReadOnlyList<Hero> heroes = Hero.AllAliveHeroes;
        for (int i = 0; i < heroes.Count; i++)
        {
            // Promoted wanderers are Lords now but still hold the template — keep their face/name unique.
            CharacterObject t = heroes[i].Template;
            if (t != null && t.Occupation == Occupation.Wanderer)
                set.Add(t);
        }
        return set;
    }
}
