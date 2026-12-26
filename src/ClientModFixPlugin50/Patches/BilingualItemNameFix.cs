using EFT.HandBook;
using EFT.UI;
using EFT.UI.Insurance;
using EFT.UI.Ragfair;
using HarmonyLib;
using TMPro;

namespace GoLani.KoreanModFix50.Patches;

/// <summary>Makes room for the two-line item names of the bilingual edition.</summary>
/// <remarks>
/// A name there is the Korean text, a line break and the English text in brackets. Boxes made for one line cut off
/// the English or, with the ellipsis overflow mode, may hide the whole name. The Korean edition is left alone.
/// </remarks>
internal static class BilingualItemNameFix
{
    private const float MarketRowHeight = 40f;
    private const float HandbookMinFontSize = 11f;

    internal static void Enable(Harmony harmony)
    {
        var fix = typeof(BilingualItemNameFix);
        harmony.RunAfter(typeof(OfferItemDescription), nameof(OfferItemDescription.SetItemName), fix, nameof(AfterOfferName));
        harmony.RunAfter(typeof(SubcategoryView), nameof(SubcategoryView.Show), fix, nameof(AfterMarketRow));
        harmony.RunAfter(typeof(EntityListElement), nameof(EntityListElement.Show), fix, nameof(AfterHandbookRow));
        harmony.RunAfter(typeof(ItemSpecificationPanel), nameof(ItemSpecificationPanel.UpdateNameLabel), fix, nameof(AfterInspectTitle));
        harmony.RunAfter(typeof(RepairWindow), nameof(RepairWindow.UpdateInfoWindowParameters), fix, nameof(AfterRepairTitle));
        harmony.RunAfter(typeof(InsuranceWindow), nameof(InsuranceWindow.UpdateInfoWindowParameters), fix, nameof(AfterInsuranceTitle));
    }

    /// <summary>Puts a name on one line where a second line cannot fit.</summary>
    internal static void JoinLines(TMP_Text? text)
    {
        if (text != null && HasTwoLines(text))
        {
            text.text = text.text.Replace('\n', ' ');
        }
    }

    private static void AfterOfferName(OfferItemDescription __instance) => Run(() =>
    {
        var name = __instance._offerItemName;
        if (name != null && HasTwoLines(name))
        {
            name.overflowMode = TextOverflowModes.Overflow;
        }
    });

    // The game sets the row height again on every call, so a reused row needs no reset.
    private static void AfterMarketRow(SubcategoryView __instance) => Run(() =>
    {
        var name = __instance.CategoryElementName;
        var row = __instance._mainLayoutElement;
        if (name != null && row != null && HasTwoLines(name))
        {
            row.preferredHeight = MarketRowHeight;
        }
    });

    private static void AfterHandbookRow(EntityListElement __instance) => Run(() =>
    {
        var name = __instance._name;
        if (name != null && HasTwoLines(name) && !name.enableAutoSizing)
        {
            name.fontSizeMin = HandbookMinFontSize;
            name.fontSizeMax = name.fontSize;
            name.enableAutoSizing = true;
        }
    });

    private static void AfterInspectTitle(ItemSpecificationPanel __instance) => Run(() => JoinTitle(__instance._itemLabels));

    private static void AfterRepairTitle(RepairWindow __instance) => Run(() => JoinTitle(__instance._itemLabels));

    private static void AfterInsuranceTitle(InsuranceWindow __instance) => Run(() => JoinTitle(__instance._itemLabels));

    private static void JoinTitle(ItemInfoWindowLabels? labels)
    {
        if (labels != null)
        {
            JoinLines(labels._caption);
        }
    }

    private static bool HasTwoLines(TMP_Text text) => text.text?.Contains('\n') == true;

    // An error in a fix must not reach the game code that shows the window.
    private static void Run(Action adjust)
    {
        try
        {
            if (GameLanguage.IsBilingual)
            {
                adjust();
            }
        }
        catch (Exception exception)
        {
            Plugin.Logger.LogError($"Bilingual item name could not be adjusted: {exception}");
        }
    }
}
