using EFT;
using HarmonyLib;
using Il2CppInterop.Runtime;
using TMPro;
using UnityEngine;

namespace GoLani.KoreanModFix50.Patches;

/// <summary>
/// Gives Korean its own bold typeface so that every glyph of a bold text has the same weight.
/// </summary>
/// <remarks>
/// The game has a bold font for Latin only; Korean falls back to one regular font and TextMeshPro thickens it.
/// Text that uses the Latin bold font directly also caches those regular Korean glyphs in that font.
/// TextMeshPro then takes a cached glyph for a real bold one and no longer thickens it, so the weight of each
/// syllable depended on whether it had been shown before.
/// </remarks>
internal static class KoreanBoldFontFix
{
    private const string KoreanFontName = "NotoSans-Korean";

    // TextMeshPro weight table slots for 600 to 900, the ones the game's Latin fonts map to bold.
    internal const int FirstBoldSlot = 6;
    private const int LastBoldSlot = 9;

    // Fonts whose fallback list holds the bold typeface in place of the game's Korean font.
    private static readonly List<TMP_FontAsset> ChangedFonts = [];

    private static TMP_FontAsset? _korean;
    private static TMP_FontAsset? _koreanBold;

    internal static void Enable(Harmony harmony)
    {
        var manager = typeof(LocalizationManager);
        harmony.RunBefore(manager, nameof(LocalizationManager.UpdateFonts), typeof(KoreanBoldFontFix), nameof(BeforeUpdateFonts));
        harmony.RunAfter(manager, nameof(LocalizationManager.UpdateFonts), typeof(KoreanBoldFontFix), nameof(AfterUpdateFonts), Priority.Normal);
    }

    private static void BeforeUpdateFonts(LocalizationManager __instance)
    {
        try
        {
            RestoreFallbacks();

            // The game moves the font listed for a language to the front, but knows nothing about the bilingual edition.
            var fonts = __instance._languageSpecificFallBacks;
            if (fonts != null && fonts.ContainsKey(GameLanguage.Korean) && !fonts.ContainsKey(GameLanguage.Bilingual))
            {
                fonts[GameLanguage.Bilingual] = fonts[GameLanguage.Korean];
            }
        }
        catch (Exception exception)
        {
            Plugin.Logger.LogError($"Korean fonts could not be prepared: {exception}");
        }
    }

    // The game reorders the fallback lists here at startup and on every language change.
    private static void AfterUpdateFonts(string __0)
    {
        try
        {
            if (GameLanguage.IsKoreanId(__0))
            {
                Apply();
            }
        }
        catch (Exception exception)
        {
            Plugin.Logger.LogError($"Korean bold font could not be applied: {exception}");
        }
    }

    // The game leaves its Korean font where it is and moves the others behind it. It never adds a missing one again,
    // so without this step bold fonts would have no Korean at all after a language change.
    private static void RestoreFallbacks()
    {
        foreach (var font in ChangedFonts)
        {
            var fallbacks = font.fallbackFontAssetTable;
            var index = fallbacks?.IndexOf(_koreanBold) ?? -1;
            if (index >= 0)
            {
                fallbacks![index] = _korean;
            }
        }

        ChangedFonts.Clear();
    }

    private static void Apply()
    {
        var fonts = LoadedFonts();
        _korean = fonts.FirstOrDefault(font => font != _koreanBold && font.name.Contains(KoreanFontName));
        if (_korean == null)
        {
            Plugin.Logger.LogWarning($"{KoreanFontName} was not found; bold Korean text is unchanged.");
            return;
        }

        if (_koreanBold == null)
        {
            _koreanBold = CreateBold(_korean);
        }

        foreach (var font in fonts)
        {
            var fallbacks = font.fallbackFontAssetTable;
            var index = fallbacks?.IndexOf(_korean) ?? -1;
            if (index < 0)
            {
                continue;
            }

            if (font.name.Contains("Bold"))
            {
                fallbacks![index] = _koreanBold;
                ChangedFonts.Add(font);
            }

            // Drops glyphs cached before the bold typeface was in place.
            font.ReadFontAssetDefinition();
        }

        Plugin.Logger.LogInfo($"Korean bold typeface is used by: {string.Join(", ", ChangedFonts.Select(font => font.name))}");
    }

    private static List<TMP_FontAsset> LoadedFonts()
    {
        var fonts = new List<TMP_FontAsset>();
        foreach (var loaded in Resources.FindObjectsOfTypeAll(Il2CppType.Of<TMP_FontAsset>()))
        {
            var font = loaded.TryCast<TMP_FontAsset>();
            if (font != null)
            {
                fonts.Add(font);
            }
        }

        return fonts;
    }

    private static TMP_FontAsset CreateBold(TMP_FontAsset korean)
    {
        var bold = TMP_FontAsset.CreateFontAsset(
            korean.sourceFontFile,
            (int)korean.faceInfo.pointSize,
            korean.atlasPadding,
            korean.atlasRenderMode,
            korean.atlasWidth,
            korean.atlasHeight,
            AtlasPopulationMode.Dynamic,
            true);
        if (bold == null)
        {
            throw new InvalidOperationException($"{korean.name} could not be copied.");
        }

        // Its normal weight is the weight TextMeshPro would otherwise add to bold Korean text.
        bold.name = "NotoSans-KR Bold SDF (GoLani)";
        bold.normalStyle = korean.boldStyle;
        bold.boldStyle = korean.boldStyle;
        bold.boldSpacing = korean.boldSpacing;

        // The game measures many labels with a hidden bold copy. A narrower bold typeface would cut them off with "…".
        bold.normalSpacingOffset = korean.normalSpacingOffset;
        var weight = korean.material.GetFloat(ShaderUtilities.ID_WeightBold);
        bold.material.SetFloat(ShaderUtilities.ID_WeightNormal, weight);
        bold.material.SetFloat(ShaderUtilities.ID_WeightBold, weight);

        // Keeps Unity from unloading the font between raids.
        bold.hideFlags = HideFlags.HideAndDontSave;
        bold.material.hideFlags = HideFlags.HideAndDontSave;

        var typefaces = korean.fontWeightTable;
        for (var slot = FirstBoldSlot; slot <= LastBoldSlot; slot++)
        {
            var pair = typefaces[slot];
            pair.regularTypeface = bold;
            typefaces[slot] = pair;
        }

        return bold;
    }
}
