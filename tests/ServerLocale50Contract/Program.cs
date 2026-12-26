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

// Bilingual: English is added only to our own Korean. Texts without a bilingual one, and texts changed or added by
// other mods, are copied.
var texts = new Dictionary<string, BilingualText>
{
    ["item Name"] = new("새 이름", "새 이름\n(New name)"),
    ["item Note"] = new("쪽지", "쪽지 (Note)"),
    ["other Name"] = new("다른 이름", "다른 이름\n(Other)"),
};
global["item Note"] = "모드가 바꾼 쪽지";
var bilingual = new Dictionary<string, string>();
LocalePatcher.CopyWithEnglish(global, bilingual, texts);
Require(bilingual["item Name"] == "새 이름\n(New name)" && global["item Name"] == "새 이름", "bilingual text");
Require(bilingual["item Note"] == "모드가 바꾼 쪽지" && bilingual["mod Name"] == "모드 이름", "other mods' texts");
Require(bilingual.Count == global.Count && !bilingual.ContainsKey("other Name"), "bilingual ownership");

// Quests, dialogues and the shop have the same texts in both editions, including those of other mods.
LocalePatcher.ShareKorean(quest);
Require(ReferenceEquals(quest["kr-en"], quest["kr"]) && quest["kr-en"]["q1 mod"] == "모드 문구", "shared Korean table");
var provided = new Dictionary<string, Dictionary<string, string>> { ["kr"] = new() { ["q1 name"] = "이름" }, ["kr-en"] = [] };
LocalePatcher.ShareKorean(provided);
Require(provided["kr-en"].Count == 0, "bilingual table of another mod");
LocalePatcher.ShareKorean(unrelated);
LocalePatcher.ShareKorean<string>(null);
Require(!unrelated.ContainsKey("kr-en"), "block without Korean");

// Language menu: the bilingual edition follows Korean and is listed once, whatever was there before.
var languages = new Dictionary<string, string> { ["en"] = "English", ["kr"] = "한국어", ["ru"] = "Русский" };
LocalePatcher.InsertBilingualLanguage(languages, "병기");
LocalePatcher.InsertBilingualLanguage(languages, "한영 병기");
Require(languages.Keys.SequenceEqual(["en", "kr", "kr-en", "ru"]) && languages["kr-en"] == "한영 병기", "language order");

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

    // Bilingual texts are paired with the Korean ones, and of two keys that differ only by case the last one wins.
    // The file leaves out texts that are the same in both editions.
    var korean = new Dictionary<string, string> { ["Boss"] = "보스\n", ["boss"] = "보스", ["a"] = "이름" };
    File.WriteAllText(Path.Combine(temporary.FullName, "global.kr-en.json"), """{"Boss":"보스\n (Boss)","boss":"보스 (Boss)"}""");
    var paired = LocalePatcher.LoadBilingual(temporary.FullName, "global.kr-en.json", korean);
    Require(paired.Count == 1 && paired["BOSS"] == new BilingualText("보스", "보스 (Boss)"), "bilingual pairs");
    File.WriteAllText(Path.Combine(temporary.FullName, "global.kr-en.json"), """{"other":"이름 (Name)"}""");
    try
    {
        LocalePatcher.LoadBilingual(temporary.FullName, "global.kr-en.json", korean);
        Require(false, "unpaired bilingual text was accepted");
    }
    catch (InvalidDataException)
    {
    }
}
finally
{
    temporary.Delete(recursive: true);
}

Console.WriteLine("SPT50 LOCALE CONTRACT PASS");
