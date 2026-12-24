using EFT.HandBook;
using EFT.UI;
using EFT.UI.Insurance;
using EFT.UI.Ragfair;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace GoLani.KoreanModFix50.Patches;

/// <summary>Makes room for the two-line item names of the bilingual edition.</summary>
/// <remarks>
/// A name there is the Korean text, a line break and the English text in brackets. Boxes made for one line cut off
/// the English or, with the ellipsis overflow mode, may hide the whole name. The Korean edition is left alone.
/// </remarks>
internal static class BilingualItemNameFix
{
    // Pulls both lines together; Korean glyphs come with a lot of empty space above and below.
    private const float LineSpacing = -30f;
    private const float VerticalOverhang = 4f;
    private const float MarketRowHeight = 40f;
    private const float HandbookMinFontSize = 11f;

    internal static void Enable(Harmony harmony)
    {
        Patch(harmony, typeof(OfferItemDescription), nameof(OfferItemDescription.SetItemName), nameof(AfterOfferName));
        Patch(harmony, typeof(SubcategoryView), nameof(SubcategoryView.Show), nameof(AfterMarketRow));
        Patch(harmony, typeof(SubcategoryView), nameof(SubcategoryView.SetExpandedStatus), nameof(AfterMarketRow));
        Patch(harmony, typeof(EntityListElement), nameof(EntityListElement.Show), nameof(AfterHandbookRow));
        Patch(harmony, typeof(ItemSpecificationPanel), nameof(ItemSpecificationPanel.UpdateNameLabel), nameof(AfterInspectTitle));
        Patch(harmony, typeof(RepairWindow), nameof(RepairWindow.UpdateInfoWindowParameters), nameof(AfterRepairTitle));
        Patch(harmony, typeof(InsuranceWindow), nameof(InsuranceWindow.UpdateInfoWindowParameters), nameof(AfterInsuranceTitle));
    }

    /// <summary>Puts a name on one line where a second line cannot fit.</summary>
    internal static void JoinLines(TMP_Text? text)
    {
        if (text != null && HasTwoLines(text))
        {
            text.text = text.text.Replace('\n', ' ');
        }
    }

    private static void Patch(Harmony harmony, Type type, string method, string postfix)
    {
        var target = AccessTools.DeclaredMethod(type, method) ?? throw new MissingMethodException(type.Name, method);
        harmony.Patch(target, postfix: new HarmonyMethod(typeof(BilingualItemNameFix), postfix));
    }

    private static void AfterOfferName(OfferItemDescription __instance) => Run(() =>
    {
        var name = __instance._offerItemName;
        if (name != null && HasTwoLines(name))
        {
            name.overflowMode = TextOverflowModes.Overflow;
            name.lineSpacing = LineSpacing;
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
            name.lineSpacing = LineSpacing;
            var margin = name.margin;
            name.margin = new Vector4(margin.x, -VerticalOverhang, margin.z, -VerticalOverhang);
        }
    });

    private static void AfterHandbookRow(EntityListElement __instance) => Run(() =>
    {
        var name = __instance._name;
        if (name != null && HasTwoLines(name) && !name.enableAutoSizing)
        {
            name.fontSizeMin = HandbookMinFontSize;
            name.fontSizeMax = name.fontSize;
            name.lineSpacing = LineSpacing;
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
