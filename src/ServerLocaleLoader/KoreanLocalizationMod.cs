using System.Runtime.Loader;
using Microsoft.Extensions.DependencyInjection;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;

namespace GoLani.KoreanLocalization;

/// <summary>
/// Loads the localization for the running server. One release ZIP serves every SPT version, and SPT 4.1 reads the
/// same mod folder as 5.0. The server rejects a mod that was built for a newer version, so this assembly uses only
/// what both versions have, and the part for 5.0 lies in a subfolder that the server does not search.
/// </summary>
/// <remarks>On 4.1 the client plugin supplies the texts and there is nothing to do here.</remarks>
[Injectable(InjectionType.Singleton)]
public class KoreanLocalizationMod(ISptLogger<KoreanLocalizationMod> logger, IServiceProvider services)
{
    private const string Spt50Assembly = "spt5/GoLani.KoreanLocalization.Server50.dll";

    private readonly Lazy<IServerLocalization?> _localization = new(() => Load(services));

    /// <summary>A localization failure must not stop the server; the game keeps its official Korean.</summary>
    public Task Run(string failure, Action<IServerLocalization> step)
    {
        try
        {
            if (_localization.Value is { } localization)
            {
                step(localization);
            }
        }
        catch (Exception exception)
        {
            logger.Error($"{failure}: {exception.Message}");
            logger.Error(exception.StackTrace ?? string.Empty);
        }

        return Task.CompletedTask;
    }

    private static IServerLocalization? Load(IServiceProvider services)
    {
        if (typeof(IOnLoad).Assembly.GetName().Version is not { Major: >= 5 })
        {
            return null;
        }

        var own = typeof(KoreanLocalizationMod).Assembly;
        var path = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(own.Location)!, Spt50Assembly));
        var context = AssemblyLoadContext.GetLoadContext(own) ?? AssemblyLoadContext.Default;
        var type = context.LoadFromAssemblyPath(path).GetExportedTypes().Single(typeof(IServerLocalization).IsAssignableFrom);
        return (IServerLocalization)ActivatorUtilities.CreateInstance(services, type);
    }
}

/// <summary>
/// Other mods then change our Korean the same way as the other languages, instead of having their changes to texts of
/// the game overwritten.
/// </summary>
[Injectable(TypePriority = OnLoadOrder.Preload - 1)]
public class BeforeOtherMods(KoreanLocalizationMod mod) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken) =>
        mod.Run("고라니 SPT 한글화 적용 중 오류가 발생했습니다", localization => localization.ApplyKorean());
}

[Injectable(TypePriority = OnLoadOrder.PostLoad + 1)]
public class AfterServerTexts(KoreanLocalizationMod mod) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken) =>
        mod.Run("서버 문구를 번역하지 못했습니다", localization => localization.TranslateServerTexts());
}

/// <summary>
/// The items and quests of other mods know nothing about the bilingual language, so their texts are copied from Korean.
/// </summary>
[Injectable(TypePriority = int.MaxValue - 1)]
public class AfterOtherMods(KoreanLocalizationMod mod) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken) =>
        mod.Run("한영 병기판을 등록하지 못했습니다", localization => localization.AddBilingualLanguage());
}
