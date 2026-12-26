using EFT;
using HarmonyLib;
using TMPro;

namespace GoLani.KoreanModFix50.Patches;

/// <summary>Gives a line of Korean the height of a Latin one, so that it fits the text boxes of the game.</summary>
/// <remarks>
/// The game made its boxes for the Bender fonts, whose lines are 1.1 times as high as the font size. The Korean font
/// claims 1.48 times, only because of empty space: every Hangul syllable stays between 0.84 above and 0.11 below the
/// baseline, inside the Latin line. TextMeshPro drops a line that is taller than its box, so Korean disappeared where
/// the same box shows English. With the Latin values in the font itself, no text or box needs to be watched.
/// </remarks>
internal static class KoreanLineHeightFix
{
    // The same in all Bender fonts, for a font size of 1.
    private static readonly LineHeight Latin = new(Ascent: 0.92f, Descent: -0.18f, Total: 1.13f);

    private static LineHeight? _original;

    // After KoreanBoldFontFix, which creates the bold typeface.
    internal static void Enable(Harmony harmony) =>
        harmony.RunAfter(
            typeof(LocalizationManager), nameof(LocalizationManager.UpdateFonts),
            typeof(KoreanLineHeightFix), nameof(AfterUpdateFonts));

    private static void AfterUpdateFonts(LocalizationManager __instance, string __0)
    {
        try
        {
            var fonts = __instance._languageSpecificFallBacks;
            if (fonts == null || !fonts.ContainsKey(GameLanguage.Korean))
            {
                Plugin.Logger.LogWarning("The game lists no Korean font; the line height is unchanged.");
                return;
            }

            // Other languages get the values of the game back.
            var korean = fonts[GameLanguage.Korean];
            _original ??= LineHeight.Of(korean);
            var height = GameLanguage.IsKoreanId(__0) ? Latin : _original;
            height.ApplyTo(korean);

            var bold = korean.fontWeightTable[KoreanBoldFontFix.FirstBoldSlot].regularTypeface;
            if (bold != null)
            {
                height.ApplyTo(bold);
            }

            // Read back from the font, so that the log shows whether the change arrived.
            var result = LineHeight.Of(korean);
            Plugin.Logger.LogInfo($"Line height of {korean.name}: {result.Ascent - result.Descent:0.00}, bold: {bold != null}");
        }
        catch (Exception exception)
        {
            Plugin.Logger.LogError($"Korean line height could not be changed: {exception}");
        }
    }

    private sealed record LineHeight(float Ascent, float Descent, float Total)
    {
        internal static LineHeight Of(TMP_FontAsset font)
        {
            var face = font.faceInfo;
            return new LineHeight(
                face.ascentLine / face.pointSize, face.descentLine / face.pointSize, face.lineHeight / face.pointSize);
        }

        internal void ApplyTo(TMP_FontAsset font)
        {
            var face = font.faceInfo;
            face.ascentLine = Ascent * face.pointSize;
            face.descentLine = Descent * face.pointSize;
            face.lineHeight = Total * face.pointSize;
            font.faceInfo = face;
        }
    }
}
