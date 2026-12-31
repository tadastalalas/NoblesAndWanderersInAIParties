namespace WanderersInParties.Core;

internal static partial class Balance
{
    internal static class Dialogs
    {
        // Conversation line priorities: higher shows first among lines on the same input token (vanilla default is 100).
        internal const int DefaultPriority = 100;
        internal const int FamilyAsParentPriority = 90;
        internal const int FamilyAsSiblingPriority = 80;
        internal const int FamilyAsChildPriority = 70;
        internal const int FamilyCancelPriority = 60;
        internal const int PromoteRootPriority = 50;
        internal const int PromoteMenuPriority = 40;

        // Above vanilla's "companion_hire" line (default priority), so a wanderer who dislikes the player refuses first.
        internal const int HireRefusalPriority = 110;

        // Above vanilla's answer to a dismissal (default priority).
        internal const int PartnerPriority = 110;

        // Above vanilla's introductions (default priority): none of them is written for a wanderer, and the minor-faction one
        // reads his faction without a null check.
        internal const int WandererIntroductionPriority = 110;
    }
}
