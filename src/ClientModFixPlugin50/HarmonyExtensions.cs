using System.Reflection;
using HarmonyLib;

namespace GoLani.KoreanModFix50;

internal static class HarmonyExtensions
{
    /// <summary>
    /// Calls a method of a fix after a game method. By default it runs after the patches of other mods, so a fix
    /// adjusts what they show and does not get in their way.
    /// </summary>
    internal static void RunAfter(
        this Harmony harmony, Type gameType, string gameMethod, Type fix, string fixMethod, int priority = Priority.Last) =>
        harmony.Patch(Find(gameType, gameMethod), postfix: new HarmonyMethod(fix, fixMethod) { priority = priority });

    /// <summary>Calls a method of a fix before a game method.</summary>
    internal static void RunBefore(
        this Harmony harmony, Type gameType, string gameMethod, Type fix, string fixMethod, int priority = Priority.Normal) =>
        harmony.Patch(Find(gameType, gameMethod), prefix: new HarmonyMethod(fix, fixMethod) { priority = priority });

    private static MethodInfo Find(Type type, string method) =>
        AccessTools.DeclaredMethod(type, method) ?? throw new MissingMethodException(type.Name, method);
}
