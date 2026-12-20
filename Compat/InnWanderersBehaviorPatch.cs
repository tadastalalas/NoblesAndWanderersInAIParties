using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using WanderersInParties.Core;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Compat;

// WIP-FEATURE: Culture-matched BE-SI village wanderers | gate: setting:TavernCultureMatch | Prefix: BE picks a random template with no hook after the pick, so its body is replaced
internal static class InnWanderersBehaviorCreateHeroForVillagePatch
{
    private static MethodInfo? _adjustEquipment;
    private static MethodInfo? _addToList;
    private static FieldInfo? _templatesField;

    internal static void TryApply(Harmony harmony)
    {
#pragma warning disable BHA0003
        Type? type = AccessTools.TypeByName(BEInnsCompat.BehaviorTypeName);
#pragma warning restore BHA0003
        if (type == null) return;

        MethodInfo? target = AccessTools.Method(type, "CreateHeroForVillage");
        _adjustEquipment = AccessTools.Method(type, "AdjustEquipmentImp");
        _addToList = AccessTools.Method(type, "AddHeroToWandererList");
        _templatesField = AccessTools.Field(type, "_allCompanionTemplates");

        if (target == null || _adjustEquipment == null || _addToList == null || _templatesField == null)
        {
            WipLog.Warn("BE-SI InnWanderersBehavior changed; culture-matched village wanderers disabled.");
            return;
        }

        harmony.Patch(target, prefix: new HarmonyMethod(typeof(InnWanderersBehaviorCreateHeroForVillagePatch), nameof(Prefix)));
    }

    // Returns false to skip BE's random-template pick and create a culture-matched wanderer the same way BE does.
    private static bool Prefix(object __instance, Village village)
    {
        if (!ModSettings.TavernCultureMatch) return true;
        if (__instance == null || village?.Settlement == null) return true;
        if (_templatesField!.GetValue(__instance) is not List<CharacterObject> allTemplates || allTemplates.Count == 0) return true;

        CultureObject culture = village.Settlement.Culture;
        List<CharacterObject> pool = [];
        for (int i = 0; i < allTemplates.Count; i++)
            if (allTemplates[i].Culture == culture) pool.Add(allTemplates[i]);
        if (pool.Count == 0) return true;

        CharacterObject template = pool[MBRandom.RandomInt(pool.Count)];
        Hero hero = HeroCreator.CreateSpecialHero(template, village.Settlement, null, null,
            Campaign.Current.Models.AgeModel.HeroComesOfAge + MBRandom.RandomInt(Balance.InnWanderers.SpawnAgeRandomRange));
        if (hero == null) return true;

        _adjustEquipment!.Invoke(__instance, [hero.BattleEquipment]);
        _adjustEquipment.Invoke(__instance, [hero.CivilianEquipment]);
        hero.SetNewOccupation(Occupation.Wanderer);
        hero.ChangeState(Hero.CharacterStates.NotSpawned);
        _addToList!.Invoke(__instance, [village, hero]);
        return false;
    }
}

// WIP-FEATURE: BE-SI inn wanderers shown with portraits | gate: always | Postfix: marks the inn pool as met when BE moves it into the village
internal static class InnWanderersBehaviorActivateInnWanderersAtVillagePatch
{
    internal static void TryApply(Harmony harmony)
    {
#pragma warning disable BHA0003
        Type? type = AccessTools.TypeByName(BEInnsCompat.BehaviorTypeName);
#pragma warning restore BHA0003
        if (type == null) return;

        MethodInfo? target = AccessTools.Method(type, "ActivateInnWanderersAtVillage");
        if (target == null)
        {
            WipLog.Warn("BE-SI ActivateInnWanderersAtVillage not found; inn portrait fix disabled.");
            return;
        }

        harmony.Patch(target, postfix: new HarmonyMethod(typeof(InnWanderersBehaviorActivateInnWanderersAtVillagePatch), nameof(Postfix)));
    }

    private static void Postfix(Village village)
    {
        if (village?.Settlement == null) return;
        foreach (Hero hero in village.Settlement.HeroesWithoutParty)
            if (hero.IsWanderer && hero.IsAlive && !hero.HasMet) hero.SetHasMet();
    }
}
