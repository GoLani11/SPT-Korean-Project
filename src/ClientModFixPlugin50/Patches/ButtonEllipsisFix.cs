using EFT.UI;
using HarmonyLib;
using TMPro;

namespace GoLani.KoreanModFix50.Patches;

/// <summary>Shows the whole text of the buttons that replaced it with "…", such as the purchase button of the flea market.</summary>
/// <remarks>
/// The width of a button label comes from a second, hidden label in bold and is too small for Korean. Nearly all
/// buttons of this kind let the text pass the edge of the label, so nobody notices. Only five cut it off, and all of
/// them have a short Korean text and a wide button around the label. They now behave like the others.
/// </remarks>
internal static class ButtonEllipsisFix
{
    internal static void Enable(Harmony harmony)
    {
        // The first sets the overflow mode once. The second also runs when a button is shown again or the language changes.
        Patch(harmony, nameof(DefaultUIButton.UpdateEllipsis));
        Patch(harmony, nameof(DefaultUIButton.UpdateText));
    }

    private static void Patch(Harmony harmony, string method)
    {
        var target = AccessTools.DeclaredMethod(typeof(DefaultUIButton), method)
            ?? throw new MissingMethodException(nameof(DefaultUIButton), method);
        harmony.Patch(target, postfix: new HarmonyMethod(typeof(ButtonEllipsisFix), nameof(AfterUpdate)));
    }

    private static void AfterUpdate(DefaultUIButton __instance)
    {
        try
        {
            if (!__instance._useEllipsis)
            {
                return;
            }

            var mode = GameLanguage.IsKorean ? TextOverflowModes.Overflow : TextOverflowModes.Ellipsis;
            SetMode(__instance._headerLabel, mode);
            SetMode(__instance._sizeLabel, mode);
        }
        catch (Exception exception)
        {
            Plugin.Logger.LogError($"Button text could not be adjusted: {exception}");
        }
    }

    private static void SetMode(TMP_Text? label, TextOverflowModes mode)
    {
        if (label != null)
        {
            label.overflowMode = mode;
        }
    }
}
