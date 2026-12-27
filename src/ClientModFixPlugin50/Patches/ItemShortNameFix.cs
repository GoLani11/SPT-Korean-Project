using System.Text.RegularExpressions;
using EFT.UI;
using EFT.UI.DragAndDrop;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace GoLani.KoreanModFix50.Patches;

/// <summary>Fits long short names into item tiles, quick slots and the title of container windows.</summary>
/// <remarks>
/// The game cuts off what is wider than the box. A tile name gets room for two lines and shrinks when that is not
/// enough; quick slots and titles have one line, so their names only shrink.
/// </remarks>
internal static class ItemShortNameFix
{
    // Two lines at nearly the size of the game (11). At 7, every short name fits the narrowest tile.
    private const float TileNameHeight = 24f;
    private const float TileMinFontSize = 7f;
    private const float TitleMinFontSize = 8f;

    // A name with so few letters fits every tile on one line.
    private const int AlwaysFits = 4;
    private const string NoBreak = "<nobr>";

    // The game reuses tiles and windows, also after a change of the language.
    private static readonly Dictionary<int, Layout> Originals = [];

    private static readonly Regex LeadingSpace = new(@"^((?:<[^>]*>)*)\s+", RegexOptions.Compiled);
    private static readonly Regex TagOrWord = new(@"<[^>]*>|[^\s<]+", RegexOptions.Compiled);

    internal static void Enable(Harmony harmony)
    {
        harmony.RunAfter(typeof(GridItemView), nameof(GridItemView.UpdateItemName), typeof(ItemShortNameFix), nameof(AfterTileName));
        harmony.RunAfter(typeof(QuickSlotView), nameof(QuickSlotView.SetItem), typeof(ItemShortNameFix), nameof(AfterQuickSlotItem));
        harmony.RunAfter(typeof(GridWindow), nameof(GridWindow.Show), typeof(ItemShortNameFix), nameof(AfterWindowTitle));
    }

    private static void AfterTileName(GridItemView __instance) => Run(() =>
    {
        var name = __instance.Caption;
        if (!Adjust(name, FitTile))
        {
            return;
        }

        var text = name.text;
        if (text != null && text.Length > AlwaysFits && !text.Contains(NoBreak))
        {
            name.text = KeepWordsWhole(text);
        }
    });

    // The game writes the name after this. The compiler copied ShowInfoPanel into BoundItemView.Show, so a hook there
    // would miss the numbered slots.
    private static void AfterQuickSlotItem(QuickSlotView __instance) => Run(() => Adjust(__instance.Caption, name =>
    {
        name.overflowMode = TextOverflowModes.Overflow;
        Shrink(name, TileMinFontSize);
    }));

    private static void AfterWindowTitle(GridWindow __instance) =>
        Run(() => Adjust(__instance._caption, title => Shrink(title, TitleMinFontSize)));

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
        name.overflowMode = TextOverflowModes.Overflow;
        Shrink(name, TileMinFontSize);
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
        match => match.Value[0] == '<' ? match.Value : $"{NoBreak}{match.Value}</nobr>");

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
        TextWrappingModes Wrapping,
        TextOverflowModes Overflow,
        float FontSize,
        float FontSizeMin,
        float FontSizeMax,
        bool AutoSizing)
    {
        internal static Layout Of(TMP_Text text) => new(
            text.rectTransform.anchorMin,
            text.rectTransform.sizeDelta,
            text.textWrappingMode,
            text.overflowMode,
            text.fontSize,
            text.fontSizeMin,
            text.fontSizeMax,
            text.enableAutoSizing);

        internal void ApplyTo(TMP_Text text)
        {
            text.rectTransform.anchorMin = AnchorMin;
            text.rectTransform.sizeDelta = SizeDelta;
            text.textWrappingMode = Wrapping;
            text.overflowMode = Overflow;
            text.enableAutoSizing = AutoSizing;
            text.fontSizeMin = FontSizeMin;
            text.fontSizeMax = FontSizeMax;
            text.fontSize = FontSize;
        }
    }
}
