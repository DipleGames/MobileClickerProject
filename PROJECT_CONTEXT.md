# MobileClickerProject 현재 상태

> 마지막 확인: 2026-11-28. 이 문서는 세션 시작을 돕는 요약이며, 실제 작업 전 브랜치·Git 상태와 관련 코드를 다시 확인한다.

## 프로젝트 개요

- Unity 6000.0.61f1, C#, Android 대상 2D 방치형 클리커 RPG.
- 터치 공격과 스킬로 몬스터를 처치하고 골드로 성장하며 무한 스테이지를 진행한다.
- 주요 설계는 매니저 중심 시스템, ScriptableObject 설정 데이터, JSON 로컬 저장, 오브젝트 풀링이다.
- 개요와 구현 의도는 [README.md](README.md), 개발 규칙은 [AGENTS.md](AGENTS.md)를 참고한다.

## 주요 시스템 위치

- 진행·저장: `Assets/Scripts/Manager/GameManager.cs`, `SaveManager.cs`, `StageManager.cs`, `SaveData.cs`
- 전투·성장: `AttackManager.cs`, `Monster.cs`, `Player.cs`, `UpgradeManager.cs`, `AbilityManager.cs`
- 스킬·버프: `SkillManager.cs`, `SkillManagement.cs`, `SkillRuntime.cs`, `BuffManager.cs`, `Assets/Scripts/Skill/`
- 화면·UI: `GameView.cs`, `HUDManager.cs`, `ViewManager.cs`, `Assets/Scripts/UI/`
- 데이터·풀: `Assets/Scripts/Data/`, `PoolManager.cs`, `ObjectPool.cs`

## 진행 상황 스냅샷

- 사용자 보고로 GPGS Android Setup 완료 및 Android 빌드 시도까지 진행했다. 빌드는 GPGS `play-services-games-v2:22.1.0`의 최소 API 24 요구와 프로젝트 API 23의 충돌로 실패했다. `AndroidMinSdkVersion`을 24(Android 7.0)로 변경했다. 다음 확인은 Unity Player Settings에 24가 반영됐는지 확인 후 재빌드이며, 인증·랭킹 실기기 검증은 아직 남아 있다. 아래 XML 미적용 설명은 Setup 완료 이전의 스냅샷이다.

- 사용자 제공 GPGS Android XML을 바탕으로 Android 패키지명을 `com.diplegames.slashmonster`, 리더보드 ID를 `CgkI-ZyA-50FEAIQAQ`로 반영했다. 앱 ID는 `179841273465`이며 Unity GPGS Android Setup에서 XML 적용이 남아 있다. 현재 SDK가 생성한 앱 ID 설정은 비어 있고, 인증·점수 제출의 기기 검증은 미수행이다.

- GPGS 공식 v2.3.0 Unity 패키지의 SDK·EDM4U 파일을 추가하고 Android 심볼에 `GOOGLE_PLAY_GAMES`를 설정했다(2026-12-04). Editor 임포트·컴파일·Android 의존성 해결은 미확인이다. Play Console 접근 도구가 없어 리더보드 생성은 진행하지 못했으며, Android 리소스 XML·리더보드 ID·최종 패키지명 확보가 다음 단계다. 아래 초기 연결 설명의 SDK 미설치 상태는 이 항목으로 갱신한다.

- GPGS 작업 현황·스크립트 역할·남은 구현 및 설정 항목은 [Google Play Games Services 연동](GOOGLE_PLAY_SERVICES.md)에 정리했다(2026-12-04). 다음 확인은 SDK·콘솔 설정 및 기기 인증이며, 랭킹 최고값 영구 저장·제출 재시도·계정 보호·클라우드 저장은 후속 작업이다.

- GPGS v2 연결 기반을 추가했다. `GooglePlayManager`는 런타임에 생성되어 자동 인증을 시도하고, 게임 초기화 이후 현재 최고 스테이지와 이후 도달 스테이지를 `LeaderboardService`로 제출하도록 구성했다. `SaveManager`는 JSON 파일 처리를 `LocalSaveService`에 위임하며, 로컬 저장·복구 구조는 유지한다. GPGS 플러그인, `GOOGLE_PLAY_GAMES` 스크립팅 심볼, Play Console 리더보드 ID는 아직 설정되지 않아 온라인 인증·랭킹은 검증되지 않았다. 다음 작업은 공식 플러그인 설치와 Android 설정, 리더보드 ID 반영, 기기에서 자동 인증 및 점수 제출 확인이다. 클라우드 저장과 계정별 로컬 데이터 보호는 아직 구현하지 않았다.

- 정령 스프라이트와 UI Image용 Idle·Attack 클립을 제작했다. PoolManager가 정령 투사체 풀을 등록하며, 투사체가 몬스터에 도착하면 피해를 준다. 정령 공격력·공격 간격 강화는 각각 첫 비용 100, 레벨당 비용 1.2배로 계산하고 골드를 차감한다. 메뉴의 기존 비용 텍스트와 버튼을 연결했다. Unity에서 강화·저장·복원 흐름과 화면 배치, Device Simulator 및 실기기 확인이 필요하다.
- 정령 공격 간격용 모래시계 아이콘을 `Assets/GameDatas/UI/Sprites/UI_02/icon_attack_interval.png`에 만들었고, 사용자가 정령 메뉴 행에 연결했다.
- 정령 프로필을 고정하고 강화 행을 세로 Scroll View의 Content 아래에 배치했다. 항목 추가 시 세로로 확장된다. 에디터 화면, Device Simulator, 실기기에서 배치와 스크롤 동작을 확인해야 한다.
- 정령 메뉴 공격력은 `NumberFormatter.Format`, 공격 간격은 소수점 첫째 자리로 표시한다. Unity 화면에서 표시 결과를 확인해야 한다.
- 정령 공격 간격 강화는 최초 1레벨에서 100회 강화한 101레벨부터 추가 구매를 막고 비용 대신 `MAX`를 표시한다. 기존에 저장된 더 높은 레벨은 보존한다. Unity에서 최대 레벨 도달과 저장·복원을 확인해야 한다.

- 기본 전투, 스테이지, 성장, 스킬, 저장 구조가 프로젝트에 구현되어 있다. 작업할 때 현재 코드를 기준으로 동작을 확인한다.
- 모바일 해상도 대응, 몬스터 애니메이션, 공격 및 스킬 연출, 폰트 등의 개선 작업이 진행되어 왔다. 구체적인 완료 범위는 관련 코드·에셋과 Git 이력에서 확인한다.
- 현재 작업 트리에는 오프라인 보상 팝업 관련 `GameManager.cs`, `GameScene.unity`, 신규 `OfflineRewardPopup.cs` 변경과 폰트 SDF 변경이 감지되었다. 미커밋 상태이며, 세션 시작 시 실제 상태와 diff를 다시 확인한다.
- 오프라인 보상 구현은 저장 시각을 기준으로 경과 시간 및 골드를 계산해 재접속 때 팝업으로 보여주는 흐름이다. 씬 연결과 시간·보상 표시를 에디터 및 기기에서 검증했는지는 별도로 확인한다.

## 빌드 저장 및 스킬 초기화 (2026-11-29)

- 저장 파일이 없는 첫 실행에도 `GameManager.LoadData()`가 기본 상태로 매니저들을 초기화하고 스킬 목록 UI를 구성하도록 수정했다. 스테이지 기본 진입값은 1이다.
- `SaveManager`는 게임 초기화 완료 후 앱이 백그라운드로 전환될 때와 종료될 때 진행 상태를 저장한다. 스킬 해금 직후에도 저장한다.
- 확인 필요: Unity 에디터에서 컴파일 및 새 저장 데이터 흐름 확인, Android 빌드에서 첫 실행 스킬 메뉴 표시, 스킬 해금 후 백그라운드 복귀 및 재실행 시 저장 유지 확인. 이번 변경에서는 에디터/Android 실행 검증을 하지 않았다.

## 모바일 프레임 목표 (2026-11-29)

- `GameManager.Start()`에서 모바일 플랫폼일 때 `Application.targetFrameRate`를 60으로 설정한다. PC 에디터/빌드에는 이 제한을 적용하지 않는다.
- 확인 필요: Android 실기기에서 실제 FPS가 60에 가까운지 Profiler 또는 FPS 표시로 확인한다. 코드 변경 후 Unity 컴파일과 기기 실행 검증은 아직 하지 않았다.

## 저장 파일 교체 및 복구 보호 (2026-11-29)

- `SaveManager.Save()`는 `save.json.tmp`에 먼저 기록하고 flush한 뒤 본 저장 파일로 교체한다. 기존 저장 파일은 `save.json.bak`으로 보존하며, 파일 교체를 지원하지 않는 런타임에서는 백업 복사 후 교체를 시도한다.
- 게임 데이터 로드 전에 본 파일, 완성된 임시 파일, 백업 순서로 읽기 가능 여부를 확인하고 복구한다. 복구할 사본이 없으면 손상된 본 파일을 `save.json.corrupt`로 보존하고 기본 데이터로 시작한다. `DeleteSave()`는 본 파일·임시 파일·백업을 함께 삭제한다.
- 확인 필요: Unity 에디터 및 Android 빌드에서 저장·재실행, 저장 도중 강제 종료 후 복구, 파일 교체 대체 경로를 검증한다. 이번 변경에서는 컴파일과 에디터/기기 실행 검증을 하지 않았다.

## 분노의 광클 UI (2026-11-28)

- 세션 작업은 [개발 변경 기록](DEVELOPMENT_LOG.md)에 정리했다. `dev_Codex`의 미커밋 변경에는 기존 오프라인 보상·폰트 작업과 분노 로직·씬 UI·에셋·문서가 포함된다. 커밋·푸시는 하지 않았다.
- `RageClickManager` 기본값은 빠른 터치 기준 0.25초, 증가 0.08/회, 느린 터치 감소 0.05/회, 지속 감소 0.1/초다. 빠른 터치 중에도 지속 감소한다. 사용자가 `DamageCalcurator`에 배율을 연결했으며 현재 터치의 게이지 갱신 전에 피해를 계산한다. `MAX` 코드 삭제 후 빈 `RageState_Text`와 이전 직렬화 데이터는 씬에 남아 있다.

- `Assets/Scripts/View/RageClickView.cs`가 분노 게이지(0~1), 현재 피해 배율(1~3), 불꽃 색상 강조를 표시한다. 최대치 직후 자연 감소로 글자가 반복 점멸하는 것을 막기 위해 `MAX` 텍스트 갱신과 코드 참조를 제거했다. `GameScene.unity`의 `ViewManager/RageClickView` 컴포넌트가 `Top_Panel/RageGauge_Panel` 하위 UI를 직렬화 참조로 연결한다. UI는 씬에 미리 배치되어 에디터에서 위치와 크기를 편집할 수 있다. `GameView`의 실행 시 생성·제거 코드는 제거했다.
- 전투 영역 왼쪽의 세로 중앙에 아래에서 위로 차오르는 표시 전용 Slider를 배치하며, `MobileHudScaler`의 안전 영역과 화면 비율 처리를 상속한다. 패널은 88×540, 막대는 36×352이며 왼쪽 가장자리에서 중심까지 68만큼 띄웠다. Slider의 상호작용·내비게이션과 이미지·텍스트의 Raycast Target을 꺼서 공격 입력을 가리지 않는다. 표시값은 `LateUpdate()`에서 읽으며 위치·크기는 코드에서 덮어쓰지 않는다. 분노·피해 계산 로직은 변경하지 않았다.
- 불꽃 이미지는 내장 imagegen으로 생성했고 `Assets/Resources/UI/RageClick/rage_flame.png`에 저장했다. 생성 프롬프트는 같은 폴더의 `rage_flame.prompt.txt`에 보관한다. 최종 UI는 씬에서 스프라이트를 직접 참조하며 실행 시 Resources 로딩은 제거했다.
- 확인: 사용자에게 씬 저장 완료를 확인한 뒤 수정했다. 새 씬 오브젝트 ID 중복 및 새 참조 누락 없음, Unity 프로젝트 참조를 사용하는 C# 컴파일 오류 없음. 다음 확인: Unity 에디터에서 씬 재로드 후 배치·글꼴·레이어 순서와 Play 동작 확인, Device Simulator의 16:9·19.5:9·태블릿 및 안전 영역, 실기기의 크기·가독성·터치 확인. 에디터 화면·Simulator·실기기 시각 검증은 아직 수행하지 않았다.

## 다음 세션 시작 순서

1. `AGENTS.md`와 이 문서를 읽는다.
2. 현재 브랜치와 변경 사항을 확인하고, 기존 사용자 작업을 보존한다.
3. 이어서 할 기능과 직접 관련된 코드·씬만 살펴 문서의 상태를 확인한다.
4. 기능을 마친 뒤 진행 상태, 다음 확인 항목, 검증 여부를 이 문서에 짧게 갱신한다. 세부 기록은 사용자가 요청한 경우에만 `DEVELOPMENT_LOG.md`에 남긴다.
