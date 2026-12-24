using EFT.UI.Prestige;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace GoLani.KoreanModFix50.Patches;

/// <summary>Shows the type and name on prestige reward cards.</summary>
/// <remarks>
/// Both lines share a 43 px header and use the ellipsis overflow mode, which hides the whole text when a line is
/// taller than its box. A Korean line needs 20.7 px at 14 pt but gets about 18.5 px; a Latin line needs 15.4 px.
/// </remarks>
internal static class PrestigeRewardTitleFix
{
    // The empty space above and below Korean glyphs may extend past the box.
    private const float VerticalOverhang = 2f;
    private const float MaxFontSize = 14f;
    private const float MinFontSize = 9f;

    internal static void Enable(Harmony harmony)
    {
        var target = AccessTools.Method(typeof(PrestigeRewardView), nameof(PrestigeRewardView.Show))
            ?? throw new MissingMethodException(nameof(PrestigeRewardView), nameof(PrestigeRewardView.Show));
        harmony.Patch(target, postfix: new HarmonyMethod(typeof(PrestigeRewardTitleFix), nameof(AfterShow)));
    }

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

        var margin = text.margin;
        text.margin = new Vector4(margin.x, -VerticalOverhang, margin.z, -VerticalOverhang);

        // Long names shrink before they are cut off with an ellipsis.
        text.fontSizeMin = MinFontSize;
        text.fontSizeMax = MaxFontSize;
        text.enableAutoSizing = true;
    }
}
