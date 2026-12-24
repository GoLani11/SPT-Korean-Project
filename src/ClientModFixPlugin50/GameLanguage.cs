using EFT;

namespace GoLani.KoreanModFix50;

/// <summary>The two Korean languages offered by the server mod.</summary>
internal static class GameLanguage
{
    internal const string Korean = "kr";
    internal const string Bilingual = "kr-en";

    internal static bool IsKorean => IsKoreanId(LocalizationManager.Instance.Culture);
    internal static bool IsBilingual => LocalizationManager.Instance.Culture == Bilingual;

    internal static bool IsKoreanId(string? language) => language is Korean or Bilingual;
}
