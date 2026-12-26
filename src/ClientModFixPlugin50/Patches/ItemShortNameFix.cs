using System.Text.RegularExpressions;
using EFT.UI;
using EFT.UI.DragAndDrop;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace GoLani.KoreanModFix50.Patches;

/// <summary>Shows the short item names on item tiles and in the title of container windows.</summary>
/// <remarks>
/// The game made both boxes for Latin text. A line of Korean is taller than they are, and the overflow modes used
/// there drop a line that does not fit, so the whole name disappears. The tile name gets room for two lines and
/// shrinks when that is not enough; a title has one line and only shrinks.
/// </remarks>
internal static class ItemShortNameFix
{
    // One line at the size of the game (11), or two lines at 9. At 7, every short name fits the narrowest tile.
    private const float TileNameHeight = 24f;
    private const float TileMinFontSize = 7f;
    // Pulls both lines together; Korean glyphs come with a lot of empty space above and below.
    private const float LineSpacing = -30f;

    private const float TitleOverhang = 4f;
    private const float TitleMinFontSize = 8f;

    // The game reuses tiles and windows, also after a change of the language.
    private static readonly Dictionary<int, Layout> Originals = [];

    private static readonly Regex LeadingSpace = new(@"^((?:<[^>]*>)*)\s+", RegexOptions.Compiled);
    private static readonly Regex TagOrWord = new(@"<[^>]*>|[^\s<]+", RegexOptions.Compiled);

    internal static void Enable(Harmony harmony)
    {
        Patch(harmony, typeof(GridItemView), nameof(GridItemView.UpdateItemName), nameof(AfterTileName));
        Patch(harmony, typeof(GridWindow), nameof(GridWindow.Show), nameof(AfterWindowTitle));
    }

    private static void Patch(Harmony harmony, Type type, string method, string postfix)
    {
        var target = AccessTools.DeclaredMethod(type, method) ?? throw new MissingMethodException(type.Name, method);
        harmony.Patch(target, postfix: new HarmonyMethod(typeof(ItemShortNameFix), postfix));
    }

    private static void AfterTileName(GridItemView __instance) => Run(() =>
    {
        var name = __instance.Caption;
        if (Adjust(name, FitTile))
        {
            name.text = KeepWordsWhole(name.text);
        }
    });

    private static void AfterWindowTitle(GridWindow __instance) => Run(() => Adjust(__instance._caption, FitTitle));

    /// <summary>Fits a text once for Korean, or gives it back the layout of the game for another language.</summary>
    /// <returns>Whether the text is now fitted for Korean.</returns>
    private static bool Adjust(TMP_Text? text, Action<TMP_Text> fit)
    {
        if (text == null)
        {
            return false;
        }

        var id = text.GetInstanceID();
        if (!GameLanguage.IsKorean)
        {
            if (Originals.Remove(id, out var original))
            {
                original.ApplyTo(text);
            }

            return false;
        }

        if (Originals.TryAdd(id, Layout.Of(text)))
        {
            fit(text);
        }

        return true;
    }

    private static void FitTile(TMP_Text name)
    {
        // The box keeps its upper edge. In the text-only slots a layout group sets the box.
        var box = name.rectTransform;
        if (box.pivot.y == 1f && box.anchorMax.y == 1f)
        {
            box.anchorMin = new Vector2(box.anchorMin.x, 1f);
            box.sizeDelta = new Vector2(box.sizeDelta.x, TileNameHeight);
        }

        name.textWrappingMode = TextWrappingModes.Normal;
        name.lineSpacing = LineSpacing;
        name.overflowMode = TextOverflowModes.Overflow;
        Shrink(name, TileMinFontSize);
    }

    private static void FitTitle(TMP_Text title)
    {
        var margin = title.margin;
        title.margin = new Vector4(margin.x, -TitleOverhang, margin.z, -TitleOverhang);
        Shrink(title, TitleMinFontSize);
    }

    private static void Shrink(TMP_Text text, float minFontSize)
    {
        text.fontSizeMax = text.fontSize;
        text.fontSizeMin = minFontSize;
        text.enableAutoSizing = true;
    }

    /// <summary>Allows line breaks between words only.</summary>
    /// <remarks>
    /// The game breaks Korean between any two letters. A space at the start would leave the first line empty when the
    /// first word is long.
    /// </remarks>
    private static string KeepWordsWhole(string text) => TagOrWord.Replace(
        LeadingSpace.Replace(text, "$1"),
        match => match.Value[0] == '<' ? match.Value : $"<nobr>{match.Value}</nobr>");

    // An error in a fix must not reach the game code that shows the item.
    private static void Run(Action adjust)
    {
        try
        {
            adjust();
        }
        catch (Exception exception)
        {
            Plugin.Logger.LogError($"Item short name could not be adjusted: {exception}");
        }
    }

    private sealed record Layout(
        Vector2 AnchorMin,
        Vector2 SizeDelta,
        Vector4 Margin,
        TextWrappingModes Wrapping,
        TextOverflowModes Overflow,
        float LineSpacing,
        float FontSize,
        float FontSizeMin,
        float FontSizeMax,
        bool AutoSizing)
    {
        internal static Layout Of(TMP_Text text) => new(
            text.rectTransform.anchorMin,
            text.rectTransform.sizeDelta,
            text.margin,
            text.textWrappingMode,
            text.overflowMode,
            text.lineSpacing,
            text.fontSize,
            text.fontSizeMin,
            text.fontSizeMax,
            text.enableAutoSizing);

        internal void ApplyTo(TMP_Text text)
        {
            text.rectTransform.anchorMin = AnchorMin;
            text.rectTransform.sizeDelta = SizeDelta;
            text.margin = Margin;
            text.textWrappingMode = Wrapping;
            text.overflowMode = Overflow;
            text.lineSpacing = LineSpacing;
            text.enableAutoSizing = AutoSizing;
            text.fontSizeMin = FontSizeMin;
            text.fontSizeMax = FontSizeMax;
            text.fontSize = FontSize;
        }
    }
}
