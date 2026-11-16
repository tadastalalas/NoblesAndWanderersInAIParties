namespace WanderersInParties.Core;

// Vanilla string ids the mod looks up (locations, spawn tags, action sets, game texts, conversation tokens).
internal static class VanillaIds
{
    // Location ids in LocationComplex.
    internal const string CenterLocation = "center";
    internal const string TavernLocation = "tavern";
    internal const string LordsHallLocation = "lordshall";
    internal const string VillageCenterLocation = "village_center";

    // Spawn point tags.
    internal const string NotableSpawnTag = "sp_notable";
    internal const string CommonSpawnTag = "npc_common";

    // Suffixes for FaceGen.GetMonsterWithSuffix / ActionSetCode.GenerateActionSetNameWithSuffix.
    internal const string SettlementMonsterSuffix = "_settlement";
    internal const string LordActionSetSuffix = "_lord";

    // GameTexts id: wanderer templates with a backstory have a "prebackstory" variation for their StringId.
    internal const string PreBackstoryText = "prebackstory";

    // GameTexts ids for inquiry buttons.
    internal const string OkText = "str_ok";
    internal const string CancelText = "str_cancel";

    // Vanilla conversation tokens.
    internal const string HeroMainOptionsToken = "hero_main_options";
    internal const string LordPretalkToken = "lord_pretalk";
}
