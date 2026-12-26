using EFT.UI.Gestures;
using HarmonyLib;

namespace GoLani.KoreanModFix50.Patches;

/// <summary>Shrinks phrases that are too wide for the voice command menu.</summary>
/// <remarks>
/// The labels are 98 px wide and cut the text off with an ellipsis. All English phrases fit at 12 pt, but
/// "응급처치 키트가 필요해!" needs 120 px. <see cref="HiddenLineFix"/> makes the labels visible in the first place.
/// </remarks>
internal static class GesturePhraseFix
{
    private const float MinFontSize = 8f;

    internal static void Enable(Harmony harmony)
    {
        var target = AccessTools.DeclaredMethod(typeof(GesturesAudioSubItem), nameof(GesturesAudioSubItem.Show))
            ?? throw new MissingMethodException(nameof(GesturesAudioSubItem), nameof(GesturesAudioSubItem.Show));
        harmony.Patch(target, postfix: new HarmonyMethod(typeof(GesturePhraseFix), nameof(AfterShow)));
    }

    private static void AfterShow(GesturesAudioSubItem __instance)
    {
        try
        {
            var phrase = __instance._textField;
            if (GameLanguage.IsKorean && phrase != null && !phrase.enableAutoSizing)
            {
                phrase.fontSizeMin = MinFontSize;
                phrase.fontSizeMax = phrase.fontSize;
                phrase.enableAutoSizing = true;
            }
        }
        catch (Exception exception)
        {
            Plugin.Logger.LogError($"Voice command could not be adjusted: {exception}");
        }
    }
}
