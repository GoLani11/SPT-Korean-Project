using EFT;
using HarmonyLib;
using TMPro;

namespace GoLani.KoreanModFix50.Patches;

/// <summary>Keeps Korean visible in text boxes that were made for the height of Latin text.</summary>
/// <remarks>
/// With the ellipsis and truncate overflow modes, TextMeshPro drops a line that is taller than its box. A Korean line
/// is 1.48 times as high as the font size and a Latin one 1.1 times, only because of the empty space in the Korean font.
/// So the text disappeared, or only "…" was left, where the same box shows English. The check now accepts the
/// difference. The box itself, the position of the text and the width check stay as they are.
/// </remarks>
internal static class HiddenLineFix
{
    // Line heights of Noto Sans CJK KR and Bender for a font size of 1: (71.04 - 52.8) / 48.
    private const float ExtraLineHeight = 0.38f;

    private static bool _active;

    internal static void Enable(Harmony harmony)
    {
        var fonts = AccessTools.Method(typeof(LocalizationManager), nameof(LocalizationManager.UpdateFonts), [typeof(string)])
            ?? throw new MissingMethodException(nameof(LocalizationManager), nameof(LocalizationManager.UpdateFonts));
        var layout = AccessTools.DeclaredMethod(typeof(TextMeshProUGUI), nameof(TextMeshProUGUI.GenerateTextMesh))
            ?? throw new MissingMethodException(nameof(TextMeshProUGUI), nameof(TextMeshProUGUI.GenerateTextMesh));
        harmony.Patch(
            layout,
            prefix: new HarmonyMethod(typeof(HiddenLineFix), nameof(BeforeLayout)),
            postfix: new HarmonyMethod(typeof(HiddenLineFix), nameof(AfterLayout)));
        harmony.Patch(fonts, postfix: new HarmonyMethod(typeof(HiddenLineFix), nameof(AfterUpdateFonts)));
    }

    // Texts are laid out before the game has a language. Asking LocalizationManager then would create it too early.
    private static void AfterUpdateFonts(string __0) => _active = GameLanguage.IsKoreanId(__0);

    // Runs for every text the game lays out, and once for each font size it tries when a text shrinks to fit.
    private static void BeforeLayout(TextMeshProUGUI __instance, out float? __state)
    {
        __state = null;
        if (!_active)
        {
            return;
        }

        try
        {
            if (__instance.m_overflowMode is TextOverflowModes.Ellipsis or TextOverflowModes.Truncate)
            {
                var height = __instance.m_marginHeight;
                __instance.m_marginHeight = height + (__instance.m_fontSize * ExtraLineHeight);
                __state = height;
            }
        }
        catch (Exception exception)
        {
            // One message instead of one for every text.
            _active = false;
            Plugin.Logger.LogError($"Text boxes could not be adjusted: {exception}");
        }
    }

    private static void AfterLayout(TextMeshProUGUI __instance, float? __state)
    {
        if (__state is { } height)
        {
            __instance.m_marginHeight = height;
        }
    }
}
