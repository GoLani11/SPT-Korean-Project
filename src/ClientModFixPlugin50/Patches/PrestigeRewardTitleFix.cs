using EFT.UI.Prestige;
using HarmonyLib;
using TMPro;

namespace GoLani.KoreanModFix50.Patches;

/// <summary>Shrinks names that are too long for a prestige reward card.</summary>
/// <remarks>The type and the name have one line each, which the game cuts off with an ellipsis.</remarks>
internal static class PrestigeRewardTitleFix
{
    private const float MaxFontSize = 14f;
    private const float MinFontSize = 9f;

    internal static void Enable(Harmony harmony) =>
        harmony.RunAfter(
            typeof(PrestigeRewardView), nameof(PrestigeRewardView.Show), typeof(PrestigeRewardTitleFix), nameof(AfterShow));

    private static void AfterShow(PrestigeRewardView __instance)
    {
        try
        {
            if (!GameLanguage.IsKorean)
            {
                return;
            }

            // The header has no room for the second line of a bilingual name.
            BilingualItemNameFix.JoinLines(__instance._rewardName);
            Fit(__instance._rewardType);
            Fit(__instance._rewardName);
        }
        catch (Exception exception)
        {
            Plugin.Logger.LogError($"Prestige reward title could not be adjusted: {exception}");
        }
    }

    private static void Fit(TMP_Text text)
    {
        if (text == null)
        {
            return;
        }

        text.fontSizeMin = MinFontSize;
        text.fontSizeMax = MaxFontSize;
        text.enableAutoSizing = true;
    }
}
