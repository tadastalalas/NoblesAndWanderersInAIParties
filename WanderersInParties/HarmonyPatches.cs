using HarmonyLib;
using Helpers;
using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.CampaignBehaviors.AiBehaviors;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace WanderersInParties.Patches
{
    [HarmonyPatch(typeof(DefaultClanTierModel), nameof(DefaultClanTierModel.GetCompanionLimit))]
    static class CompanionLimitPatch
    {
        static void Postfix(Clan clan, ref int __result)
        {
            var s = MCMSettings.Instance;
            if (s == null) return;
            if (!s.EnableCompanions) return;

            int vanillaBase = clan.Tier + 3;

            int perkBonus = __result - vanillaBase;

            int newBase = vanillaBase;
            if (s.MaxCompanions >= 0)
                newBase = s.MaxCompanions;
            if (s.MaxCompanionsTier >= 0)
                newBase += clan.Tier * s.MaxCompanionsTier;

            if (newBase == 0) __result = newBase;
            else __result = newBase + perkBonus;
        }
    }

    [HarmonyPatch(typeof(CompanionsCampaignBehavior), "get__desiredTotalCompanionCount")]
    public static class CompanionDesiredTotalCompanionPatch
    {
        [HarmonyPostfix]
        private static void Postfix(ref float __result)
        {
            var settings = MCMSettings.Instance;

            if (settings == null)
                return;

            if (settings.TavernSpawn && settings.MaxTavernWanderers != 0 && settings.MinTavernWanderers <= settings.MaxTavernWanderers)
            {
                var desired = (settings.MinTavernWanderers + settings.MaxTavernWanderers) / 2;
                __result = (float)(desired * Town.AllTowns.Count);
            }
        }
    }

    [HarmonyPatch(typeof(CompanionsCampaignBehavior), "OnNewGameCreated")]
    static class CompanionsCampaignBehaviorNewGameCreatedPatch
    {
        [HarmonyPrefix]
        static bool Prefix()
        {
            var s = MCMSettings.Instance;
            if (s == null) return true;
            if (!s.TavernSpawn) return true;
            if (s.MinTavernWanderers > s.MaxTavernWanderers) return true;
            if (s.MaxTavernWanderers <= 0) return true;
            return false;
        }
    }

    static class LiberateWanderersPatches
    {
        [HarmonyPostfix]
        [HarmonyPatch("conversation_liberate_known_hero_on_condition")]
        static void KnownHero_Postfix(ref bool __result)
        {
            if (!__result)
            {
                var hero = Hero.OneToOneConversationHero;
                if (hero != null
                    && Campaign.Current.CurrentConversationContext == ConversationContext.FreeOrCapturePrisonerHero
                    && !Campaign.Current.ConversationManager.CurrentConversationIsFirst
                    && (hero.Occupation == Occupation.Lord || hero.Occupation == Occupation.Wanderer))
                {
                    __result = true;
                }
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch("conversation_liberate_unmet_hero_on_condition")]
        static void UnmetHero_Postfix(ref bool __result)
        {
            if (!__result)
            {
                var hero = Hero.OneToOneConversationHero;
                if (hero != null
                    && Campaign.Current.CurrentConversationContext == ConversationContext.FreeOrCapturePrisonerHero
                    && Campaign.Current.ConversationManager.CurrentConversationIsFirst
                    && (hero.Occupation == Occupation.Lord || hero.Occupation == Occupation.Wanderer))
                {
                    __result = true;
                }
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch("conversation_hero_hire_on_condition")]
        static void HireHero_Postfix(ref bool __result)
        {
            if (__result)
            {
                var hero = Hero.OneToOneConversationHero;
                if (hero != null 
                    && !hero.IsPlayerCompanion 
                    && hero.Clan != null)
                {
                    __result = false;
                }
            }
        }
    }

    [HarmonyPatch(typeof(AiVisitSettlementBehavior), "AiHourlyTick")]
    static class AiVisitSettlementBehavior_Finalizer
    {
        [HarmonyFinalizer]
        static Exception Finalizer(Exception __exception, MobileParty mobileParty)
        {
            if (__exception == null || mobileParty == null)
                return null;

            var settings = MCMSettings.Instance;

            if (settings?.Debug == true) InformationManager.DisplayMessage(new InformationMessage($"[WIP] Skipped AiVisitSettlementBehavior for {mobileParty.Name} from {mobileParty?.ActualClan?.Name}: {__exception.Message}", Colors.Red));

            if (mobileParty.Army != null && mobileParty.Army.LeaderParty == mobileParty)
                DisbandArmyAction.ApplyByUnknownReason(mobileParty.Army);

            mobileParty.Army = null;

            if (mobileParty.Party.IsActive)
            {
                DisbandPartyAction.StartDisband(mobileParty);
                mobileParty.Party.SetCustomOwner(null);
                DestroyPartyAction.Apply(null, mobileParty);
            }

            return null;
        }
    }

    [HarmonyPatch(typeof(AiPartyThinkBehavior), "PartyHourlyAiTick")]
    static class AiPartyThinkBehavior_Finalizer
    {
        [HarmonyFinalizer]
        static Exception Finalizer(Exception __exception, MobileParty mobileParty)
        {
            if (__exception == null || mobileParty == null)
                return null;

            var s = MCMSettings.Instance;
            if (s?.Debug == true)
                InformationManager.DisplayMessage(
                    new InformationMessage($"[WIP] Skipped PartyHourlyAiTick for {mobileParty.Name} from {mobileParty.ActualClan?.Name}: {__exception.Message}", Colors.Red)
                );

            if (mobileParty.Army != null && mobileParty.Army.LeaderParty == mobileParty)
                DisbandArmyAction.ApplyByUnknownReason(mobileParty.Army);
            mobileParty.Army = null;

            if (mobileParty.Party.IsActive)
            {
                DisbandPartyAction.StartDisband(mobileParty);
                mobileParty.Party.SetCustomOwner(null);
                DestroyPartyAction.Apply(null, mobileParty);
            }

            return null;
        }
    }

    [HarmonyPatch(typeof(MapEventSide), "HandleMapEventEndForPartyInternal")]
    static class HandleMapEventEndForPartyInternal_Finalizer
    {
        [HarmonyFinalizer]
        static Exception Finalizer(Exception __exception, PartyBase party)
        {
            if (__exception != null)
            {
                var settings = MCMSettings.Instance;
                if (settings == null || party == null) return null;

                var name = party?.Name?.ToString() ?? "unknown party";

                if (settings.Debug) InformationManager.DisplayMessage(new InformationMessage($"[WIP] Swallowed exception in HandleMapEventEndForPartyInternal for {name} from {party?.Owner?.Clan?.Name}: {__exception.Message}", Colors.Red));
            }
            return null;
        }
    }

    [HarmonyPatch(typeof(DefaultCompanionHiringPriceCalculationModel), nameof(DefaultCompanionHiringPriceCalculationModel.GetCompanionHiringPrice))]
    static class GetCompanionHiringPrice_Postfix
    {
        [HarmonyPostfix]
        static void Postfix(Hero companion, ref int __result)
        {
            var settings = MCMSettings.Instance;
            if (settings == null || __result <= 0 || settings.PlayerCostMultiplier <= 0f)
                return;

            long scaled = (long)(__result * (double)settings.PlayerCostMultiplier);

            if (scaled > int.MaxValue) scaled = int.MaxValue;
            if (scaled < 0) scaled = 0;

            __result = (int)scaled;
        }
    }

    [HarmonyPatch(typeof(HeroSpawnCampaignBehavior), "GetBestAvailableCommander")]
    static class WandererLeadParty_GetBestAvailableCommanderPatch
    {
        [HarmonyPrefix]
        static bool Prefix(Clan clan, ref Hero __result)
        {
            var s = MCMSettings.Instance;
            if (s == null || !s.LeadParty) return true;

            Hero hero = null;
            float num = 0f;
            foreach (Hero hero2 in clan.Heroes)
            {
                if (hero2.IsActive && hero2.IsAlive && hero2.PartyBelongedTo == null && hero2.PartyBelongedToAsPrisoner == null && hero2.CanLeadParty() && hero2.Age > (float)Campaign.Current.Models.AgeModel.HeroComesOfAge && (hero2.CharacterObject.Occupation == Occupation.Lord || hero2.CharacterObject.Occupation == Occupation.Wanderer))
                {
                    float heroPartyCommandScore = GetHeroPartyCommandScore(hero2);
                    if (heroPartyCommandScore > num)
                    {
                        num = heroPartyCommandScore;
                        hero = hero2;
                    }
                }
            }
            if (clan != Clan.PlayerClan)
            {
                foreach (Hero hero3 in clan.Heroes)
                {
                    if (hero3.IsActive && hero3.IsAlive && hero3.PartyBelongedTo == null
                        && hero3.PartyBelongedToAsPrisoner == null && hero3.Age > (float)Campaign.Current.Models.AgeModel.HeroComesOfAge
                        && (hero3.CharacterObject.Occupation == Occupation.Lord || hero3.CharacterObject.Occupation == Occupation.Wanderer)
                        && hero3.CanLeadParty())
                    {
                        float heroPartyCommandScore2 = GetHeroPartyCommandScore(hero3);
                        if (heroPartyCommandScore2 > num)
                        {
                            num = heroPartyCommandScore2;
                            hero = hero3;
                        }
                    }
                }
            }
            if (hero == null) return true;

            __result = hero;

            if (s.Debug && hero.IsWanderer)
                InformationManager.DisplayMessage(new InformationMessage($"New leader is : {hero.Name}."));

            return false;
        }

        private static float GetHeroPartyCommandScore(Hero hero)
        {
            return 3f * (float)hero.GetSkillValue(DefaultSkills.Tactics) + 2f * (float)hero.GetSkillValue(DefaultSkills.Leadership) + (float)hero.GetSkillValue(DefaultSkills.Scouting) + (float)hero.GetSkillValue(DefaultSkills.Steward) + (float)hero.GetSkillValue(DefaultSkills.OneHanded) + (float)hero.GetSkillValue(DefaultSkills.TwoHanded) + (float)hero.GetSkillValue(DefaultSkills.Polearm) + (float)hero.GetSkillValue(DefaultSkills.Riding) + ((hero.Clan.Leader == hero) ? 1000f : 0f) + ((hero.GovernorOf == null) ? 500f : 0f);
        }
    }

    [HarmonyPatch(typeof(PartyScreenHelper), nameof(PartyScreenHelper.ClanManageTroopAndPrisonerTransferableDelegate))]
    static class ClanManageTroopAndPrisonerTransferableDelegate_Postfix
    {
        [HarmonyPostfix]
        static void Postfix(CharacterObject character, PartyScreenLogic.TroopType type, PartyScreenLogic.PartyRosterSide side, PartyBase LeftOwnerParty, ref bool __result)
        {
            var s = MCMSettings.Instance;
            if (s == null || !s.CompanionTransfer) return;
            if (__result) return;
            if (!character.IsHero) return;
            if (character.HeroObject.IsPartyLeader) return;

            var ownerClan = LeftOwnerParty?.LeaderHero?.Clan ?? LeftOwnerParty?.Owner?.Clan;
            if (ownerClan != Clan.PlayerClan) return;

            __result = true;

            if (s.Debug)
                InformationManager.DisplayMessage(new InformationMessage($"Transfer for {character.Name} is: {__result}."));
        }
    }
}