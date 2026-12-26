using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace GoLani.KoreanLocalization;

/// <summary>Translates the one text that the SPT server replaces with its own English in every language.</summary>
/// <remarks>
/// The game sends players to the website of the official game to reset a profile, SPT to its launcher. The server does
/// this after our Korean is in place.
/// </remarks>
[Injectable(TypePriority = OnLoadOrder.PostLoad + 1)]
public class ServerTextMod(LocaleTable localeTable) : IOnLoad
{
    private const string English = "To access story tasks, you have to wipe your profile in the SPT launcher.";
    private const string Korean = "스토리 퀘스트를 이용하려면 SPT 런처에서 프로필을 초기화해야 합니다.";
    private static readonly string[] Keys = ["UI/MainQuests/PvEWipeRequired", "UI/mainquest/pvewiperequired"];

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        if (localeTable.Global.TryGetValue(LocalePatcher.KoreanLocaleId, out var korean))
        {
            korean.AddTransformer(texts =>
            {
                foreach (var key in Keys)
                {
                    // Another text comes from a newer server or another mod.
                    if (texts?.GetValueOrDefault(key) == English)
                    {
                        texts[key] = Korean;
                    }
                }

                return texts;
            });
        }

        return Task.CompletedTask;
    }
}
