import json
from pathlib import Path
import sys
import tempfile
import unittest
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
            "quests": ({"q name": "Quest"}, {"q name": "퀘스트"}),
            "dialogue": ({"d": "Hello"}, {"d": "안녕"}),
            "menu": ({"EXIT": "EXIT"}, {"EXIT": "종료"}),
        }
        for name, (english, korean) in self.texts.items():
            write(self.root / f"input/spt-5.0.0/{name}.en.json", english)
            write(self.root / f"output/spt-5.0.0/{name}.kr.json", korean)
        write(self.root / "output/spt-5.0.0/shop.kr.json", {"shop.x": "상품"})
        self.bilingual = {
            "global": {"a Name": "아이템\n(Item)", "shop.x": "상품", "blank": ""},
            "quests": {"q name": "퀘스트 (Quest)"},
        }
        for name, value in self.bilingual.items():
            write(self.root / f"output/spt-5.0.0/{name}.kr-en.json", value)

    def test_both_editions_are_packaged(self):
        payloads = package.check_translations(self.root)
        expected = [f"locale/{name}.kr.json" for name in package.SOURCES]
        expected += [f"locale/{name}.kr-en.json" for name in package.BILINGUAL_SOURCES]
        self.assertEqual(sorted(payloads), sorted(expected))

    def test_bilingual_edition_must_keep_the_korean_text(self):
        path = self.root / "output/spt-5.0.0/quests.kr-en.json"
        for value in ({"q name": "Quest"}, {"q name": "퀘스트"}, {"other": "퀘스트 (Quest)"}):
            write(path, value)
            with self.subTest(value), self.assertRaises(SystemExit):
                package.check_translations(self.root)
        write(path, self.bilingual["quests"])
        write(self.root / "output/spt-5.0.0/shop.kr-en.json", {"shop.x": "상품 (Offer)"})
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

    def test_archive_is_deterministic_and_stays_in_the_mod_folder(self):
        payloads = {"mod.dll": b"dll", "locale/global.kr.json": b"{}"}
        archives = [self.root / f"{index}.zip" for index in (1, 2)]
        for archive in archives:
            package.write_archive(archive, payloads)
            package.verify_archive(archive, payloads)
        self.assertEqual(archives[0].read_bytes(), archives[1].read_bytes())
        with zipfile.ZipFile(archives[0]) as archive:
            self.assertTrue(all(name.startswith("SPT_Runtime/user/mods/SPT-Korean/") for name in archive.namelist()))
        with self.assertRaises(SystemExit):
            package.verify_archive(archives[0], {**payloads, "extra.txt": b""})

    def test_versions_match(self):
        package.check_version_consistency()

    def test_server_comparison_detects_unserved_text(self):
        expected = {"menu": {"EXIT": "종료"}, "quests": {"q name": "퀘스트"}}
        report = {
            "menu": {"EXIT": "종료"}, "quests": {"q name": "퀘스트", "mod": "모드"},
            "languages": {"kr": verify.LANGUAGE_NAMES[False]}, "english": {"EXIT": "EXIT"},
        }
        self.assertEqual(verify.compare(report, expected)["quests"], {"matched": 1, "served": 2})
        with self.assertRaises(SystemExit):
            verify.compare(report, expected, bilingual=True)
        case_pair = {**expected, "global": {"Role/Boss": "카반\n", "role/boss": "카반"}}
        self.assertEqual(verify.compare({**report, "global": {"Role/Boss": "카반"}}, case_pair)["global"]["served"], 1)
        with self.assertRaises(SystemExit):
            verify.compare({**report, "global": {"Role/Boss": "Kaban"}}, case_pair)
        with self.assertRaises(SystemExit):
            verify.compare({**report, "quests": {"q name": "Quest"}}, expected)


if __name__ == "__main__":
    unittest.main()
