import hashlib
import json
from pathlib import Path
import sys
import tempfile
import unittest
from unittest import mock
import zipfile

PROJECT_ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(PROJECT_ROOT / "tools"))

import package_server_mod50 as package  # noqa: E402
import verify_server_mod50 as verify  # noqa: E402


def write(path: Path, value: dict) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(value, ensure_ascii=False), encoding="utf-8")


class ServerMod50PackageTests(unittest.TestCase):
    def setUp(self):
        self.temporary = tempfile.TemporaryDirectory()
        self.addCleanup(self.temporary.cleanup)
        self.root = Path(self.temporary.name)
        self.texts = {
            "global": ({"a Name": "Item", "shop.x": "Offer", "blank": ""}, {"a Name": "아이템", "shop.x": "상품", "blank": ""}),
            "quests": ({"q name": "Quest"}, {"q name": "퀘스트 (Quest)"}),
            "dialogue": ({"d": "Hello"}, {"d": "안녕"}),
            "menu": ({"EXIT": "EXIT"}, {"EXIT": "종료"}),
        }
        for name, (english, korean) in self.texts.items():
            write(self.root / f"input/spt-5.0.0/{name}.en.json", english)
            write(self.root / f"output/spt-5.0.0/{name}.kr.json", korean)
        write(self.root / "output/spt-5.0.0/shop.kr.json", {"shop.x": "상품"})
        self.bilingual = {"a Name": "아이템\n(Item)", "shop.x": "상품", "blank": ""}
        write(self.root / "output/spt-5.0.0/global.kr-en.json", self.bilingual)

    def test_both_editions_are_packaged(self):
        payloads = package.check_translations(self.root)
        expected = [f"locale/{name}.kr.json" for name in package.SOURCES]
        expected += [f"locale/{name}.kr-en.json" for name in package.BILINGUAL_SOURCES]
        self.assertEqual(sorted(payloads), sorted(expected))

    def test_bilingual_file_contains_only_the_texts_that_differ(self):
        for name, data in package.check_translations(self.root).items():
            path = self.root / name
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(data)
        self.assertEqual(json.loads((self.root / "locale/global.kr-en.json").read_bytes()), {"a Name": "아이템\n(Item)"})
        texts = verify.packaged_texts(self.root / "locale")
        self.assertEqual(texts["kr"]["global"], self.texts["global"][1])
        self.assertEqual(texts["kr-en"], {**texts["kr"], "global": self.bilingual})

    def test_bilingual_edition_must_keep_the_korean_text(self):
        path = self.root / "output/spt-5.0.0/global.kr-en.json"
        korean = self.texts["global"][1]
        for value in ({**self.bilingual, "a Name": "Item"}, korean, {"a Name": "아이템\n(Item)"}):
            write(path, value)
            with self.subTest(value), self.assertRaises(SystemExit):
                package.check_translations(self.root)
        write(path, self.bilingual)
        package.check_translations(self.root)
        write(self.root / "output/spt-5.0.0/quests.kr-en.json", {"q name": "퀘스트 (Quest)"})
        with self.assertRaises(SystemExit):
            package.check_translations(self.root)

    def test_missing_blank_and_unknown_texts_are_rejected(self):
        cases = {
            "quests": {},
            "dialogue": {"d": " "},
            "shop": {"shop.unknown": "상품"},
            "global": {"shop.x": "상품", "a Name": "아이템", "blank": ""},
        }
        for name, value in cases.items():
            path = self.root / f"output/spt-5.0.0/{name}.kr.json"
            original = path.read_bytes()
            write(path, value)
            with self.subTest(name), self.assertRaises(SystemExit):
                package.check_translations(self.root)
            path.write_bytes(original)

    def test_older_release_is_packaged_unchanged(self):
        archive = self.root / package.OLDER_ARCHIVE
        with self.assertRaises(SystemExit):
            package.read_older_release(archive)
        files = {str(package.OLDER_PLUGIN): b"plugin", str(package.PLUGIN_FOLDER / "manifest.json"): b"{}"}
        package.write_archive(archive, files)
        with self.assertRaises(SystemExit):
            package.read_older_release(archive)
        with mock.patch.object(package, "OLDER_SHA256", hashlib.sha256(archive.read_bytes()).hexdigest()):
            self.assertEqual(package.read_older_release(archive), files)

    def test_server_finds_only_the_loader_at_the_top_of_the_mod_folder(self):
        # SPT 4.1 stops loading the mod when it finds the assembly for 5.0 there.
        self.assertEqual(package.SPT50_FOLDER.parent, package.MOD_FOLDER)
        loader = (package.LOADER_PROJECT / "KoreanLocalizationMod.cs").read_text(encoding="utf-8")
        self.assertIn(f'"{package.SPT50_FOLDER.name}/{package.DLL_NAME}"', loader)
        project = (package.LOADER_PROJECT / "ServerLocaleLoader.csproj").read_text(encoding="utf-8")
        self.assertIn('Include="SPTarkov.Server.Core" Version="4.1.0"', project)

    def test_archive_is_deterministic_and_stays_in_the_two_folders(self):
        payloads = {
            str(package.MOD_FOLDER / package.LOADER_NAME): b"dll",
            str(package.SPT50_FOLDER / "locale/global.kr.json"): b"{}",
            str(package.PLUGIN_FOLDER / package.PLUGIN_NAME): b"plugin",
            str(package.OLDER_PLUGIN): b"older plugin",
        }
        archives = [self.root / f"{index}.zip" for index in (1, 2)]
        for archive in archives:
            package.write_archive(archive, payloads)
            package.verify_archive(archive, payloads)
        self.assertEqual(archives[0].read_bytes(), archives[1].read_bytes())
        with zipfile.ZipFile(archives[0]) as archive:
            self.assertEqual({name.split("/")[0] for name in archive.namelist()}, {"SPT_Runtime", "BepInEx"})
        with self.assertRaises(SystemExit):
            package.verify_archive(archives[0], {**payloads, "SPT_Runtime/extra.txt": b""})
        for name in ("BepInEx/plugins/other.dll", "/etc/file", str(package.MOD_FOLDER / "../file")):
            package.write_archive(archives[0], {name: b""})
            with self.subTest(name), self.assertRaises(SystemExit):
                package.verify_archive(archives[0], {name: b""})

    def test_versions_match(self):
        package.check_version_consistency()

    def test_server_mod_and_client_plugin_use_the_guid_of_the_forge(self):
        package.check_guid_consistency()
        with mock.patch.object(package, "MOD_GUID", "com.golani.korean"), self.assertRaises(SystemExit):
            package.check_guid_consistency()

    def test_only_messages_of_this_mod_are_collected(self):
        lines = [
            f"[2026-12-27 09:00:00.000][Information]{verify.LOGGER_NAME}KoreanLocalizationMod] {verify.START_MESSAGE}",
            "[2026-12-27 09:00:00.000][Information][SPTarkov.Server.Core] [GET] /client/languages",
        ]
        self.assertEqual(verify.own_messages(lines), [verify.START_MESSAGE])

    def test_server_comparison_detects_unserved_text(self):
        expected = {"menu": {"EXIT": "종료"}, "quests": {"q name": "퀘스트"}}
        served = {"menu": {"EXIT": "종료"}, "quests": {"q name": "퀘스트", "mod": "모드"}}
        self.assertEqual(verify.compare(served, expected)["quests"], {"matched": 1, "served": 2})
        case_pair = {**expected, "global": {"Role/Boss": "카반\n", "role/boss": "카반"}}
        self.assertEqual(verify.compare({**served, "global": {"Role/Boss": "카반"}}, case_pair)["global"]["served"], 1)
        with self.assertRaises(SystemExit):
            verify.compare({**served, "global": {"Role/Boss": "Kaban"}}, case_pair)
        with self.assertRaises(SystemExit):
            verify.compare({**served, "quests": {"q name": "Quest"}}, expected)

    def test_report_must_contain_both_languages(self):
        def texts(name):
            other = {verify.OTHER_MOD_KEY: "모드"}
            return {"global": {"a Name": name, **other}, "quests": {"q name": name, **other}, "menu": {"EXIT": "종료"}}

        expected = {
            "kr": {"global": {"a Name": "이름"}, "quests": {"q name": "이름"}, "menu": {"EXIT": "종료"}},
            "kr-en": {"global": {"a Name": "이름 (Name)"}, "quests": {"q name": "이름 (Name)"}, "menu": {"EXIT": "종료"}},
        }
        report = {
            "languages": {"en": "English", **verify.LANGUAGE_NAMES, "ru": "Русский"},
            "english": {"EXIT": "EXIT"}, "kr": texts("이름"), "kr-en": texts("이름 (Name)"),
        }
        self.assertEqual(set(verify.check_report(report, expected)), {"kr", "kr-en"})
        broken = {
            "Korean only": {**report, "kr-en": texts("이름")},
            "other mod": {**report, "kr-en": {**report["kr-en"], "quests": {"q name": "이름 (Name)"}}},
            "name": {**report, "languages": {**report["languages"], "kr-en": "kr-en"}},
            "order": {**report, "languages": {"kr-en": verify.LANGUAGE_NAMES["kr-en"], "kr": verify.LANGUAGE_NAMES["kr"]}},
            "missing": {**report, "languages": {"kr": verify.LANGUAGE_NAMES["kr"]}},
            "english": {**report, "english": {"EXIT": "종료"}},
        }
        for name, value in broken.items():
            with self.subTest(name), self.assertRaises(SystemExit):
                verify.check_report(value, expected)


if __name__ == "__main__":
    unittest.main()
