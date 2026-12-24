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
    private const int FirstBoldSlot = 6;
    private const int LastBoldSlot = 9;

    private static TMP_FontAsset? _koreanBold;

    internal static void Enable(Harmony harmony)
    {
        var target = AccessTools.Method(typeof(LocalizationManager), nameof(LocalizationManager.UpdateFonts), [typeof(string)])
            ?? throw new MissingMethodException(nameof(LocalizationManager), nameof(LocalizationManager.UpdateFonts));
        harmony.Patch(
            target,
            prefix: new HarmonyMethod(typeof(KoreanBoldFontFix), nameof(BeforeUpdateFonts)),
            postfix: new HarmonyMethod(typeof(KoreanBoldFontFix), nameof(AfterUpdateFonts)));
    }

    // The game moves the font listed for a language to the front, but knows nothing about the bilingual edition.
    private static void BeforeUpdateFonts(LocalizationManager __instance)
    {
        try
        {
            var fonts = __instance._languageSpecificFallBacks;
            if (fonts != null && fonts.ContainsKey(GameLanguage.Korean) && !fonts.ContainsKey(GameLanguage.Bilingual))
            {
                fonts[GameLanguage.Bilingual] = fonts[GameLanguage.Korean];
            }
        }
        catch (Exception exception)
        {
            Plugin.Logger.LogError($"Korean font could not be registered for {GameLanguage.Bilingual}: {exception}");
        }
    }

    // The game rebuilds the fallback lists here at startup and on every language change.
    private static void AfterUpdateFonts(string __0)
    {
        try
        {
            Apply(GameLanguage.IsKoreanId(__0));
        }
        catch (Exception exception)
        {
            Plugin.Logger.LogError($"Korean bold font could not be applied: {exception}");
        }
    }

    private static void Apply(bool isKorean)
    {
        var fonts = LoadedFonts();
        var korean = fonts.FirstOrDefault(font => font != _koreanBold && font.name.Contains(KoreanFontName));
        if (isKorean && korean != null && _koreanBold == null)
        {
            _koreanBold = CreateBold(korean);
        }

        if (_koreanBold == null)
        {
            if (isKorean)
            {
                Plugin.Logger.LogWarning($"{KoreanFontName} was not found; bold Korean text is unchanged.");
            }

            return;
        }

        var changed = new List<string>();
        foreach (var font in fonts)
        {
            var fallbacks = font.fallbackFontAssetTable;
            if (fallbacks == null)
            {
                continue;
            }

            while (fallbacks.Remove(_koreanBold))
            {
            }

            var index = isKorean && korean != null ? fallbacks.IndexOf(korean) : -1;
            if (index < 0)
            {
                continue;
            }

            if (font.name.Contains("Bold"))
            {
                fallbacks[index] = _koreanBold;
                changed.Add(font.name);
            }

            // Drops glyphs cached before the bold typeface was in place.
            font.ReadFontAssetDefinition();
        }

        if (isKorean)
        {
            Plugin.Logger.LogInfo($"Korean bold typeface is used by: {string.Join(", ", changed)}");
        }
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
