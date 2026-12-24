using System.Text.Json;
using GoLani.KoreanLocalization;

static void Require(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException("SPT 5.0 locale contract failed: " + message);
    }
}

// Global: every patched key is written and another mod's key survives.
var global = new Dictionary<string, string> { ["item Name"] = "공식 이름", ["mod Name"] = "모드 이름" };
Require(LocalePatcher.Overlay(global, new Dictionary<string, string> { ["item Name"] = "새 이름" }) == 1, "global count");
Require(global["item Name"] == "새 이름" && global["mod Name"] == "모드 이름", "global overlay");

// Quest: only keys owned by that quest are written, and English-only keys gain a Korean value.
var patch = new Dictionary<string, string> { ["q1 name"] = "이름", ["q1 note"] = "쪽지", ["q2 name"] = "다른 퀘스트" };
var quest = new Dictionary<string, Dictionary<string, string>>
{
    ["en"] = new() { ["q1 name"] = "Name", ["q1 note"] = "Note", ["q1 mod"] = "Modded" },
    ["kr"] = new() { ["q1 name"] = "옛 이름", ["q1 mod"] = "모드 문구" },
};
var applied = new HashSet<string>();
Require(LocalePatcher.OverlayOwned(quest, patch, applied) == 2, "quest count");
Require(quest["kr"]["q1 name"] == "이름" && quest["kr"]["q1 note"] == "쪽지", "quest values");
Require(quest["kr"]["q1 mod"] == "모드 문구" && !quest["kr"].ContainsKey("q2 name"), "quest ownership");
Require(quest["en"]["q1 name"] == "Name" && applied.SetEquals(["q1 name", "q1 note"]), "quest isolation");

// Missing Korean table is created; blocks without texts are ignored.
var englishOnly = new Dictionary<string, Dictionary<string, string>> { ["en"] = new() { ["q1 name"] = "Name" } };
Require(LocalePatcher.OverlayOwned(englishOnly, patch) == 1 && englishOnly["kr"]["q1 name"] == "이름", "korean creation");
Require(LocalePatcher.OverlayOwned<string>(null, patch) == 0, "null localization");
var unrelated = new Dictionary<string, Dictionary<string, string>> { ["en"] = new() { ["custom"] = "Custom" } };
Require(LocalePatcher.OverlayOwned(unrelated, patch) == 0 && !unrelated.ContainsKey("kr"), "unrelated quest");

// Menu: the server stores the nested object as JsonElement and unknown keys must survive.
var menu = new Dictionary<string, object>
{
    ["menu"] = JsonSerializer.SerializeToElement(new { EXIT = "게임 종료", OTHER = "그대로" }),
};
Require(LocalePatcher.OverlayMenu(menu, new Dictionary<string, string> { ["EXIT"] = "종료" }) == 1, "menu count");
var serialized = JsonSerializer.SerializeToElement(menu).GetProperty("menu");
Require(serialized.GetProperty("EXIT").GetString() == "종료", "menu value");
Require(serialized.GetProperty("OTHER").GetString() == "그대로", "menu preservation");

// Package files: a missing or empty file must fail before anything is patched.
var temporary = Directory.CreateTempSubdirectory("spt-kr50-");
try
{
    File.WriteAllText(Path.Combine(temporary.FullName, "empty.json"), "{}");
    foreach (var (name, expected) in new[] { ("none.json", typeof(FileNotFoundException)), ("empty.json", typeof(InvalidDataException)) })
    {
        try
        {
            LocalePatcher.Load(temporary.FullName, name);
            Require(false, $"{name} was accepted");
        }
        catch (Exception exception) when (exception.GetType() == expected)
        {
        }
    }

    // Editions: bilingual files win when present, and other sources reuse the Korean file.
    File.WriteAllText(Path.Combine(temporary.FullName, "global.kr.json"), """{"a":"이름"}""");
    File.WriteAllText(Path.Combine(temporary.FullName, "global.kr-en.json"), """{"a":"이름 (Name)"}""");
    File.WriteAllText(Path.Combine(temporary.FullName, "shop.kr.json"), """{"b":"상점"}""");
    Require(LocalePatcher.LoadSource(temporary.FullName, "global", false)["a"] == "이름", "korean edition");
    Require(LocalePatcher.LoadSource(temporary.FullName, "global", true)["a"] == "이름 (Name)", "bilingual edition");
    Require(LocalePatcher.LoadSource(temporary.FullName, "shop", true)["b"] == "상점", "bilingual fallback");

    // Settings: the shipped file and a missing file select Korean, comments are allowed, bad JSON is reported.
    Require(!ModSettings.Load(AppContext.BaseDirectory).Bilingual, "shipped config");
    Require(!ModSettings.Load(temporary.FullName).Bilingual, "missing config");
    var config = Path.Combine(temporary.FullName, ModSettings.FileName);
    File.WriteAllText(config, """
        {
          // comment
          "bilingual": true,
        }
        """);
    Require(ModSettings.Load(temporary.FullName).Bilingual, "bilingual config");
    File.WriteAllText(config, "{ bilingual: yes }");
    try
    {
        ModSettings.Load(temporary.FullName);
        Require(false, "broken config was accepted");
    }
    catch (JsonException)
    {
    }
}
finally
{
    temporary.Delete(recursive: true);
}

Console.WriteLine("SPT50 LOCALE CONTRACT PASS");
