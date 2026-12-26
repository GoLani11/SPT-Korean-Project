# SPT Korean Localization / SPT 한글화 프로젝트

**2.1.1 배포 준비 완료 — 공개 업로드 대기**

[Releases](../../releases) · [Issues](../../issues) · [설치 안내](docs/releases/2.1.1-install.md)

Golani가 제작하고 Gomeng이 배포를 돕는 SPT 한글화 프로젝트입니다. **`SPT-KR-2.1.1.zip` 하나**에 기본 한글판, 전체 한영 병기판과 한국어 UI 보정을 제공합니다.

**SPT 5.0.0은 별도의 패키지(2.4.8)를 사용합니다.** 아래 [SPT 5.0](#spt-50) 항목을 따르세요. `SPT-KR-2.1.1.zip`은 5.0에서 작동하지 않습니다.

## SPT 5.0

5.0은 게임 구조가 바뀌어 **서버 모드**가 모든 문구를 한글화하고, **클라이언트 플러그인**이 글꼴과 글자 칸을 보정합니다. 둘 다 `SPT-KR-2.4.8-SPT5.0.zip` 하나에 들어 있습니다. 전역 문구와 함께 퀘스트, 스토리 대화, 상점, 로그인 화면까지 적용합니다.

1. 게임과 서버를 종료합니다.
2. ZIP 안의 **SPT_Runtime과 BepInEx 폴더를 `EscapeFromTarkov.exe`가 있는 게임 폴더로** 끌어다 놓습니다. 설치 위치는 `SPT_Runtime/user/mods/SPT-Korean`과 `BepInEx/plugins/SPT-Korean`입니다.
3. 서버를 실행해 "고라니 SPT 한글화 프로젝트가 정상적으로 적용되었습니다"라는 문구를 확인합니다.
4. 게임의 `설정 > 게임 > 인터페이스 언어`에서 `한국어 (Korean)` 또는 `한국어 (한영 병기)`를 선택합니다.

두 방식의 표기 규칙은 4.x와 같습니다. `한국어 (Korean)`도 퀘스트 이름과 목표, 아이템 설명 첫 줄, 레이드 탈출구에는 영문을 함께 보여 주고, `한국어 (한영 병기)`는 아이템·업적·지역 이름과 일부 메뉴에도 영문을 더합니다. 두 방식은 게임 설정에서 언제든 바꿀 수 있습니다.

게임 파일을 고치지 않으므로 두 `SPT-Korean` 폴더만 지우면 원래 한국어로 돌아갑니다. **한영 병기를 쓰고 있었다면 지우기 전에 게임 언어를 `한국어 (Korean)`로 바꾸세요.** 모드가 없으면 서버에 한영 병기 언어가 없어 메뉴 문구를 불러오지 못합니다.

다른 모드가 바꾸거나 추가한 문구는 한국어에서도 그대로 유지됩니다. 한글화를 다른 모드보다 먼저 적용하기 때문입니다. 화면을 바꾸는 다른 모드와 겹치면 게임을 한 번 실행한 뒤 `BepInEx/config/com.GoLani.koreanpatchfix.cfg`에서 해당 보정만 `false`로 끌 수 있습니다.

두 언어의 전체 문구가 적용되는지는 정식 서버에서 자동으로 검증했습니다. 게임 화면은 2.4.7까지 일부 화면만 확인했고, 2.4.8에서 통일한 은신처 꾸미기 이름은 아직 화면에서 확인하지 않았습니다. 구현과 검증 범위는 [5.0 한글화 문서](docs/server-locale-5.0.md)를 참고하세요.

## 설치와 업데이트 (3.8.3~4.1.5)

1. 게임과 서버를 종료합니다.
2. 기존 서버 한글화 모드, 테스트용 서버 안내 모듈과 중복 클라이언트 DLL을 모드 검색 경로 밖에 백업한 후 제거합니다. 정확한 경로는 [설치 안내](docs/releases/2.1.1-install.md)를 따르세요.
3. ZIP 안의 **BepInEx 폴더를 `EscapeFromTarkov.exe`가 있는 게임 폴더로** 끌어다 놓습니다.
4. 평소처럼 서버와 게임을 실행하고 `설정 > 게임 > 인터페이스 언어`에서 `한국어 (Korean)` 또는 `한국어 (한영 병기)`를 선택합니다.

두 방식은 게임 재시작이나 재설치 없이 전환할 수 있습니다. ZIP은 `BepInEx/plugins` 아래의 DLL·번역·라이선스만 포함합니다. 설치 방법은 릴리즈 안내에서 확인할 수 있습니다. 설치 프로그램과 서버 모듈은 없습니다.

서버 콘솔 안내 대신 게임의 `BepInEx/LogOutput.log`에 모드 버전과 번역 초기화 결과를 기록합니다.

## 다른 모드와 함께 사용하기

2.1.1부터 다른 모드가 수정하거나 추가한 문구는 자동으로 보존하고, 기본 문구에는 한글화를 적용합니다. 별도 설정이나 열쇠 번역 삭제는 필요하지 않습니다. 한국어·한영 병기 전환과 이후의 부분 업데이트에도 같은 규칙을 적용합니다.

다른 모드의 문구는 제공된 언어 그대로 표시됩니다. 게임 화면을 직접 바꾸는 클라이언트 모드나 기본 비교 파일 자체를 수정하는 방식까지 모두 감지하는 것은 아닙니다.

## 지원 범위

번역 프로필은 **3.8.3, 3.9.8, 3.10.5, 3.11.4, 4.0.13, 4.1.0, 4.1.2, 4.1.3, 4.1.5**입니다. 플러그인이 설치 버전을 확인해 번역을 선택합니다.

미등록 안정판 4.1.x는 4.1.2 이상~4.2.0 미만에서 게임 빌드·영어 원문·필요한 게임 함수가 호환될 때만 기존 프로필을 사용합니다. 4.1.1, 시험판, 4.2 이상은 제외합니다. **같은 설치 폴더에 해당 버전의 로컬 SPT 서버 데이터가 필요합니다.**

3.8.3·3.9.8·3.10.5·3.11.4·4.1.5의 설치 파일과 Unity Mono 실행 환경을 자동 검증했습니다. 나머지 프로필은 번역 데이터와 모의 동작을 검증했으며, 실제 게임 화면 검증을 뜻하지 않습니다. 서버나 다른 모드가 직접 만든 일부 문장은 번역되지 않을 수 있습니다.

상세 변경 사항은 [2.1.1 릴리즈 본문](docs/releases/2.1.1-release-notes.md), 구현과 검증 범위는 [클라이언트 한글화 문서](docs/client-locale-prototype.md)를 참고하세요.

## 빌드

.NET 10 SDK, Python, Windows .NET Framework 4.8, SPT 3.8.3 참조 클라이언트와 같은 상위 폴더의 `spt-korean-translate` 저장소가 필요합니다. WSL에서는 Windows 연동을 사용합니다.

```powershell
python .\tools\package_release.py --spt-383-root D:\SPT_3.8.3 --spt-415-root D:\SPT
```

또는 `make-release-packages.bat`을 실행합니다. 결과는 `artifacts/release-2.1.1`에 저장되며 Git에 포함하지 않습니다. 배포 경로는 공통 ZIP 한 개를 생성하고, Windows 및 발견된 게임의 Unity Mono 환경에서 검증한 뒤 압축을 다시 풀어 검사합니다. 이전 서버 배포 프로젝트와 `package_release_versions.py`는 과거 구현이며 현재 릴리즈 경로가 아닙니다.

SPT 5.0 패키지는 .NET 10 SDK, Python과 한 번 이상 실행한 SPT 5.0 게임 폴더가 필요합니다.

```powershell
python .\tools\package_server_mod50.py --game-root D:\SPT
```

An isolated **SPT 5.0 IL2CPP test plugin** and its build/verification command are
documented in [the 5.0 locale probe guide](docs/client-locale-probe-5.0.md).
It is separate from the stable release and only marks three Korean menu labels.

## English

Version 2.1.1 is prepared for publication. Install the single `SPT-KR-2.1.1.zip` by copying its BepInEx folder into the game root. Back up and remove the previous Korean server mod and duplicate plugin DLLs first. Both Korean and Korean–English modes are available in the native language setting. The matching local SPT server database is required. See the linked installation guide for supported profiles and verification limits.

SPT 5.0.0 uses a separate package, `SPT-KR-2.4.8-SPT5.0.zip`. Copy its SPT_Runtime and BepInEx folders into the game root and select `한국어 (Korean)` or `한국어 (한영 병기)` in the game settings. As in 4.x, the first one shows English in quest names and objectives, item-description headers and raid exits; the second one adds it to item, achievement and location names. Select another language before removing the mod if the bilingual edition is active. The English in 2.4.8 has not been checked on game screens yet.

## 라이선스 및 제보

소스 코드는 [MIT License](LICENSE.md)를 따릅니다. 배포 ZIP에 모드·클라이언트·번역 라이선스를 함께 제공합니다. 클라이언트 코드를 재사용할 때 프로젝트 이름과 저장소 주소를 남겨 주세요.

오역이나 오류는 SPT 버전, 언어 모드와 발생 위치를 [Issues](../../issues)에 남겨 주세요.
