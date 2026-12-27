# SPT Korean Localization / SPT 한글화 프로젝트

[Releases](../../releases) · [Issues](../../issues) · [설치 안내](docs/releases/3.0.0-install.md)

Golani가 제작하고 Gomeng이 배포를 돕는 SPT 한글화 프로젝트입니다. **`SPT-KR-3.0.0.zip` 하나**로 SPT 3.8.3부터 5.0.0까지 설치할 수 있고, 기본 한글판과 한영 병기판, 한국어 화면 보정을 함께 제공합니다.

## 설치와 업데이트

1. 게임과 서버를 종료합니다.
2. 이전에 쓰던 한글화 모드를 제거합니다. 지울 폴더는 [설치 안내](docs/releases/3.0.0-install.md)에 버전별로 적혀 있습니다.
3. ZIP 안의 **BepInEx와 SPT_Runtime 폴더를 `EscapeFromTarkov.exe`가 있는 게임 폴더로** 끌어다 놓습니다. 모든 SPT 버전에서 방법이 같습니다.
4. 평소처럼 서버와 게임을 실행하고 `설정 > 게임 > 인터페이스 언어`에서 `한국어 (Korean)` 또는 `한국어 (한영 병기)`를 선택합니다.

두 방식은 게임 재시작이나 재설치 없이 전환할 수 있습니다. 한글화가 적용됐는지는 이렇게 확인합니다.

- **SPT 5.0**: 서버 콘솔에 "고라니 SPT 한글화 프로젝트가 정상적으로 적용되었습니다"라는 문구가 한 줄 나옵니다.
- **SPT 3.8.3~4.1.5**: 게임의 `BepInEx/LogOutput.log`에 `[고라니 SPT 한글화 v2.1.1`로 시작하는 결과가 남습니다. 서버 콘솔에는 이 문구가 나오지 않습니다.

## 버전별 구성

| SPT 버전 | 번역을 적용하는 부분 | 화면을 보정하는 부분 |
| --- | --- | --- |
| 3.8.3, 3.9.8, 3.10.5, 3.11.4, 4.0.13, 4.1.0, 4.1.2, 4.1.3, 4.1.5 | `BepInEx/plugins/GoLani.KoreanModFix.dll` | 같은 플러그인 |
| 5.0.0 | `SPT_Runtime/user/mods/SPT-Korean` 서버 모드 | `BepInEx/plugins/SPT-Korean/GoLani.KoreanModFix50.dll` |

설치된 버전에 맞는 부분만 작동하고 나머지는 아무 일도 하지 않습니다. 3.8.3~4.1.5용 플러그인과 번역은 2.1.1 릴리즈의 파일 그대로입니다. 이 버전에서 2.1.1을 이미 쓰고 있다면 다시 설치하지 않아도 됩니다.

게임 파일과 서버 데이터는 고치지 않습니다. 제거하려면 게임 언어를 `한국어 (Korean)`로 바꾼 뒤 위의 파일과 두 `SPT-Korean` 폴더를 지우세요. **한영 병기를 선택한 채로 지우면** 게임이 메뉴 문구를 불러오지 못할 수 있습니다.

## 표기 방식

`한국어 (Korean)`도 퀘스트 이름과 목표, 아이템 설명 첫 줄, 레이드 탈출구에는 영문을 함께 보여 줍니다. `한국어 (한영 병기)`는 아이템·업적·지역 이름과 일부 메뉴에도 영문을 더합니다.

## 다른 모드와 함께 사용하기

다른 모드가 수정하거나 추가한 문구는 자동으로 보존하고, 기본 문구에만 한글화를 적용합니다. 별도 설정이나 번역 파일 편집이 필요하지 않습니다. 다른 모드의 문구는 제공된 언어 그대로 표시됩니다.

5.0에서 화면을 바꾸는 다른 모드와 겹치면 게임을 한 번 실행한 뒤 `BepInEx/config/com.GoLani.koreanpatchfix.cfg`에서 해당 보정만 `false`로 끌 수 있습니다. 게임 화면을 직접 바꾸는 모드까지 모두 감지하는 것은 아닙니다.

## 지원과 검증 범위

- **5.0.0**: 전체 문구가 두 언어로 적용되는지 정식 서버에서 자동으로 검증했고, 게임 화면은 주요 화면을 확인했습니다.
- **3.8.3~4.1.5**: 2.1.1에서 검증한 구성 그대로입니다. 3.8.3·3.9.8·3.10.5·3.11.4·4.1.5는 설치 파일과 Unity Mono 실행 환경으로, 나머지는 번역 데이터와 모의 동작으로 검증했습니다. 실제 게임 화면을 모두 확인했다는 뜻은 아닙니다.
- **통합 ZIP**: 4.1.2 정식 서버가 새 서버 모드를 경고나 오류 없이 불러오고 데이터가 그대로인 것을 확인했습니다. BepInEx 5와 6은 서로의 플러그인을 건너뜁니다.
- 등록되지 않은 4.1.x는 4.1.2 이상, 4.2.0 미만에서 게임 빌드·영어 원문·필요한 게임 함수가 맞을 때만 적용합니다. 4.1.1과 시험판은 제외합니다.
- 3.8.3~4.1.5에서는 **같은 설치 폴더에 해당 버전의 SPT 서버 데이터가 필요합니다.**

서버나 다른 모드가 직접 만든 일부 문장은 번역되지 않을 수 있습니다. 구현은 [5.0 한글화 문서](docs/server-locale-5.0.md)와 [클라이언트 한글화 문서](docs/client-locale-prototype.md)를 참고하세요.

## 빌드

.NET 10 SDK, Python, 한 번 이상 실행한 SPT 5.0 게임 폴더와 같은 상위 폴더의 `spt-korean-translate` 저장소가 필요합니다. 3.8.3~4.1.5용 파일은 공개된 2.1.1 ZIP에서 가져오므로 한 번 내려받아 둡니다.

```powershell
gh release download v.2.1.1 -p SPT-KR-2.1.1.zip -D artifacts\older
python .\tools\package_release.py --game-root D:\SPT
```

두 번째 명령은 `make-release-packages.bat`으로도 실행할 수 있습니다. 결과는 `artifacts/release-3.0.0`에 저장되며 Git에 포함하지 않습니다. 실제 서버로 검사하는 방법은 [운영 문서](docs/operations.md)에 있습니다.

## English

Version 3.0.0 is one package for SPT 3.8.3 to 5.0.0. Close the game and the server, remove the previous Korean mod, and copy the BepInEx and SPT_Runtime folders of `SPT-KR-3.0.0.zip` into the game root. The steps are the same for every version; only the part for the installed version becomes active. Select `한국어 (Korean)` or `한국어 (한영 병기)` in the game settings. The first one shows English in quest names and objectives, item-description headers and raid exits; the second one adds it to item, achievement and location names. The files for 3.8.3–4.1.5 are those of 2.1.1, so users of these versions do not need to update. Select `한국어 (Korean)` before removing the mod.

## 라이선스 및 제보

소스 코드는 [MIT License](LICENSE.md)를 따릅니다. 배포 ZIP에 모드·클라이언트·번역 라이선스를 함께 제공합니다. 클라이언트 코드를 재사용할 때 프로젝트 이름과 저장소 주소를 남겨 주세요.

오역이나 오류는 SPT 버전, 언어 모드와 발생 위치를 [Issues](../../issues)에 남겨 주세요.
