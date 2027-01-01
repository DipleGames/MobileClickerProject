<div align="center">
  <img src="Assets/GameDatas/UI/Sprites/Lobby/logo.png" width="340" alt="슬래시 몬스터 · Slash Monster">
  <p><strong>검기로 길을 열고, 정령과 함께 50번째 스테이지의 계층 보스에 도전하세요.</strong></p>
  <p>Android · 2D 픽셀 아트 클리커 RPG · Unity 6 · C# · 1인 개발</p>
</div>

| 전투 | 정수 광산 | 정령 초월 |
| :---: | :---: | :---: |
| [![스테이지 43에서 정령과 함께 싸우는 용사](SharedDocs/Screenshots/Stage.png)](SharedDocs/Screenshots/Stage.png) | [![정수 광산의 광맥과 30초 제한 시간](SharedDocs/Screenshots/Vein.png)](SharedDocs/Screenshots/Vein.png) | [![은빛 추격을 장착한 정령의 초월 슬롯](SharedDocs/Screenshots/Transcendence.png)](SharedDocs/Screenshots/Transcendence.png) |

Unity 에디터에서 촬영용 프로필로 캡처한 게임 화면입니다. 이미지를 누르면 원본을 볼 수 있습니다.

[전투와 성장](#전투와-성장) · [정령 각성과 초월](#정령-각성과-초월) · [계층 보스](#계층-보스) · [환생과 영혼의 각인](#환생과-영혼의-각인) · [프로젝트 구조](#프로젝트-구조) · [개발 도구](#개발-도구)

## 전투와 성장

화면을 탭하면 용사가 네 가지 베기 동작을 번갈아 사용합니다. 빠르게 연타하면 분노가 차오르고, 정령은 독립적으로 투사체를 발사합니다. 일반 전투에서는 용사의 기본 공격이 적중할 때 골드 드롭을 판정합니다.

| 스킬 장착 | 무기 재련 |
| :---: | :---: |
| [<img src="SharedDocs/Screenshots/Skills.png" width="230" alt="공격과 저주 탭, 급소 강타의 효과와 강화 비용">](SharedDocs/Screenshots/Skills.png) | [<img src="SharedDocs/Screenshots/Refinement.png" width="230" alt="무기 재련의 성공·유지·실패 확률과 목표 단계">](SharedDocs/Screenshots/Refinement.png) |
| 공격과 저주 스킬 12종 중 최대 6개를 장착합니다. 슬롯을 짧게 누르면 시전하고 길게 누르면 해제합니다. | 골드로 재련에 도전하고 목표 단계까지 자동으로 진행할 수 있습니다. 결과에 따라 한 단계 오르거나 유지되거나 한 단계 내려갑니다. |

<div align="center">
  <img src="Assets/GameDatas/Refinement/Sprites/Weapons/Weapon_00.png" width="11%" alt="+0">
  <img src="Assets/GameDatas/Refinement/Sprites/Weapons/Weapon_05.png" width="11%" alt="+5">
  <img src="Assets/GameDatas/Refinement/Sprites/Weapons/Weapon_10.png" width="11%" alt="+10">
  <img src="Assets/GameDatas/Refinement/Sprites/Weapons/Weapon_15.png" width="11%" alt="+15">
  <img src="Assets/GameDatas/Refinement/Sprites/Weapons/Weapon_20.png" width="11%" alt="+20">
  <img src="Assets/GameDatas/Refinement/Sprites/Weapons/Weapon_25.png" width="11%" alt="+25">
  <img src="Assets/GameDatas/Refinement/Sprites/Weapons/Weapon_30.png" width="11%" alt="+30">
  <p>+0부터 +30까지 5단계마다 모든 공격 모션에 새 검의 외형이 적용됩니다.</p>
</div>

- **유물과 축복** · 플레이 중 발견한 유물은 영구 효과를 부여합니다. 보상형 광고로 공격력, 정령 공격 속도, 골드 획득량 등을 높이는 축복 6종을 이용할 수 있습니다.
- **복귀 골드** · 최대 12시간까지 누적됩니다. 시각을 확인할 수 없을 때도 일반 전투를 진행할 수 있고, 미정산 구간은 다음에 시각이 확인된 로비에서 정산합니다.
- **공용 메뉴** · 로비와 전투 일시정지 창에서 랭킹, 출석, 우편함, 공지사항을 열 수 있습니다. 스피커 버튼으로 배경음과 효과음을 한 번에 끄고 켭니다.

## 정령 각성과 초월

하루 한 번 광산에서 얻는 **정령의 정수**는 각성 전에는 먹이로, 10단계부터는 초월 조합을 바꾸거나 강화하는 데 사용합니다.

| 단계 | 플레이 방식 |
| --- | --- |
| 정수 광산 | 한국 시간 자정에 입장 횟수가 초기화됩니다. 30초 동안 광맥의 체력을 10% 깎을 때마다 정수 1개를 얻고, 완전히 깨면 총 10개를 받습니다. |
| 각성 0 → 10 | 정령을 한 번 누르면 정수를 하나씩 계속 먹고, 다시 누르면 멈춥니다. 단계별 필요량을 채우면 반드시 진화하며, 도중에 먼저 진화할 수도 있습니다. |
| 마력 발동 | 각성에 따라 마력 방출, 정령 평타를 강화하는 마력 주입, 폭주와 강림이 차례로 열립니다. |
| 초월 조합 | 첫 뽑기는 무료입니다. 이후 정수 5개로 세 슬롯을 함께 다시 뽑으면 새 조합이 즉시 적용됩니다. |
| 개별 증폭 | 선택한 슬롯에 정수 10개를 사용합니다. 성공률은 30%이며 실패해도 단계는 유지됩니다. 다시 뽑아도 슬롯별 증폭 단계는 남습니다. |

첫 번째 슬롯은 평타 계열 5종, 두 번째는 고유 능력 10종, 세 번째는 마력 계열 5종 중에서 결정됩니다. 예를 들어 **은빛 추격**은 정령이 같은 적에게 평타를 세 번 적중시키면 관통탄을 발사합니다. 적의 남은 체력이 적을수록 관통탄의 피해가 커집니다.

## 계층 보스

일반 구간에서는 5스테이지마다 지역 보스가 등장합니다. 50의 배수에서는 계층 입구가 열립니다. 샌드백으로 실제 초당 피해량을 확인하고, 샌드백을 제거해 훈련 중 모은 골드를 정산한 뒤 계층 보스에게 도전할 수 있습니다.

| 1계층 · 볼카튼 | 2계층 · 네레이아 | 3계층 · 에르다녹 | 4계층 · 크로노스 | 5계층 · 세레네 |
| :---: | :---: | :---: | :---: | :---: |
| [<img src="Assets/GameDatas/LayerBoss/Sprites/Volkarn/Volkarn.png" width="116" alt="볼카튼 원화">](Assets/GameDatas/LayerBoss/Sprites/Volkarn/Volkarn.png) | [<img src="Assets/GameDatas/LayerBoss/Sprites/Nereia/Nereia.png" width="116" alt="네레이아 원화">](Assets/GameDatas/LayerBoss/Sprites/Nereia/Nereia.png) | [<img src="Assets/GameDatas/LayerBoss/Sprites/Erdanok/Erdanok.png" width="116" alt="에르다녹 원화">](Assets/GameDatas/LayerBoss/Sprites/Erdanok/Erdanok.png) | [<img src="Assets/GameDatas/LayerBoss/Sprites/Chronos/Chronos.png" width="116" alt="크로노스 원화">](Assets/GameDatas/LayerBoss/Sprites/Chronos/Chronos.png) | [<img src="Assets/GameDatas/LayerBoss/Sprites/Selene/Selene.png" width="116" alt="세레네 원화">](Assets/GameDatas/LayerBoss/Sprites/Selene/Selene.png) |
| 50스테이지 | 100스테이지 | 150스테이지 | 200스테이지 | 250스테이지 |

다섯 보스를 쓰러뜨리면 다음 등급의 볼카튼부터 다시 시작합니다. 등급은 **일반 → 분노한 → 타락한 → 각성한 → 전능한** 순서로 오르며, 이후에는 전능한 보스들이 계속 등장합니다.

## 환생과 영혼의 각인

100층 계층 입구에서 용사는 네레이아에게 도전하거나, 환생으로 힘을 키워 다시 돌아올 수 있습니다. 첫 환생은 100층부터 가능합니다. 이후에는 매 회차 1계층 보스 볼카튼을 쓰러뜨리고 51층에 진입하면 다시 환생할 수 있습니다. 보스전과 던전에서는 환생할 수 없습니다.

환생할 때 받는 영혼석은 이번 회차의 최고 도달 층과 그 층이 속한 계층에 비례합니다. 105층 보스에게 패배해 101층으로 돌아와도 영혼석은 105층 기준으로 받습니다. 영혼석이 쌓이면 **영혼의 각인** 레벨이 오릅니다. 각인 레벨이 높을수록, 실제로 환생한 최고층이 높을수록 용사·스킬·정령의 최종 데미지가 함께 증가합니다.

[기본 설정](Assets/Resources/RebirthBalance.asset)에서 100층은 2계층이므로 첫 환생으로 영혼석 200개를 얻습니다. 영혼의 각인은 Lv.2가 되고, 다음 회차는 **최종 데미지 3배와 분배 포인트 2점**으로 시작합니다.

분배 포인트는 용사 공격력, 주문력, 치명타 피해, 정령 공격력에 투자합니다. 각인으로 얻은 레벨은 다음 회차에도 남습니다. 예를 들어 공격력에 2레벨을 더한 용사는 **Lv.1 + 2**의 위력으로 시작하면서 첫 강화에는 Lv.1에 해당하는 골드만 지불합니다.

| 환생 시 초기화 | 다음 회차에도 유지 |
| --- | --- |
| 보유 골드, 용사와 정령의 일반 강화, 스킬 강화 레벨 | 스킬 해금과 장착 상태, 유물, 재련, 정령 각성·초월, 영혼의 각인과 개별 투자 |

## 프로젝트 구조

**Unity 6000.0.61f1 · C# · Android**

[로비](Assets/Scenes/Lobby.unity)에서 저장본을 선택한 뒤 [게임 씬](Assets/Scenes/GameScene.unity)으로 진입합니다. 일반 전투와 계층 입구, 정수 광산은 게임 씬을 공유합니다.

```mermaid
flowchart LR
    A["스테이지 진입"] --> B{"50의 배수인가?"}
    B -->|아니요| C["일반 구간"]
    B -->|예| G["계층 입구"]
    G -->|소환| T["샌드백 훈련"]
    T -->|골드 정산| G
    G -->|도전| F["계층 보스"]
    F -->|시간 초과| G
    F -->|승리| N["다음 스테이지"]
    C -->|처치| N
    N --> A
```

### 구현 살펴보기

| 기능 | 진입점과 동작 |
| --- | --- |
| 환생과 층 기록 | [RebirthService](Assets/Scripts/Rebirth/RebirthService.cs)가 영혼석 지급과 회차 초기화를 한 번에 저장합니다. [StageManager](Assets/Scripts/Stage/StageManager.cs)는 랭킹과 유물에 쓰는 역대 최고층을 유지하고, 골드 드롭과 복귀 보상의 기준인 이번 회차 최고층을 1층으로 되돌립니다. |
| 전투력 | [CombatPowerCalculator](Assets/Scripts/Core/CombatPowerCalculator.cs)가 30초간 초당 6회 탭을 가정하고 용사와 [정령의 예상 DPS](Assets/Scripts/Core/SpiritPowerSimulation.cs)를 합산합니다. [초월 능력](Assets/Scripts/SpiritAwakening/Simulation/SpiritTranscendenceSimulation.cs)도 계산하고 일시적인 축복은 제외합니다. |
| 정수 광산 | [StageManager](Assets/Scripts/Stage/StageManager.cs)가 전투 대상을 광맥으로 바꾸고 기존 스킬 쿨타임을 보관합니다. [EssenceMineEncounter](Assets/Scripts/Dungeon/Runtime/EssenceMineEncounter.cs)가 채굴률과 종료 시점을 관리하고, 복귀할 때 이전 쿨타임을 복원합니다. |
| 던전 정산 | [DungeonEncounter](Assets/Scripts/Dungeon/Runtime/DungeonEncounter.cs)가 종료 시 입장 기록과 보상을 한 저장본에 반영합니다. [DungeonEntryLedger](Assets/Scripts/Dungeon/Runtime/DungeonEntryLedger.cs)는 입장 시점의 한국 날짜로 횟수를 계산합니다. 완료 전에 앱이 종료되면 보상과 차감이 모두 발생하지 않습니다. |
| 각성과 초월 | [SpiritAwakeningManager](Assets/Scripts/SpiritAwakening/Runtime/SpiritAwakeningManager.cs)가 정수 소모와 성장 상태를 관리합니다. [성장 판정](Assets/Scripts/SpiritAwakening/Runtime/SpiritGrowthCalculator.cs)과 [뽑기·증폭 규칙](Assets/Scripts/SpiritAwakening/Runtime/SpiritTranscendenceRules.cs)은 분리했습니다. |
| 스킬과 계층 보스 | [SkillLoadout](Assets/Scripts/Skill/Runtime/SkillLoadout.cs)이 장착 상태를 복원하고 [SkillExecutor](Assets/Scripts/Skill/Runtime/SkillExecutor.cs)가 입력을 처리합니다. [LayerBossEncounter](Assets/Scripts/LayerBoss/Runtime/LayerBossEncounter.cs)는 입구부터 승리까지 진행하며 [패턴 컨트롤러](Assets/Scripts/LayerBoss/Runtime/Patterns/BossPatternController.cs)가 전투 효과를 발동합니다. |
| 저장과 복귀 | [SaveManager](Assets/Scripts/Services/Save/SaveManager.cs)가 로컬 저장과 클라우드 동기화를 조율합니다. [GameTimeService](Assets/Scripts/Services/GameTimeService.cs)의 시각을 기준으로 [복귀 보상](Assets/Scripts/Core/OfflineRewardCalculator.cs)을 계산하고 [로비에서 지급](Assets/Scripts/Lobby/OfflineRewardClaim.cs)합니다. |

### 초월 능력을 조합하는 방법

[SpiritAbilityConfig](Assets/Scripts/SpiritAwakening/Config/Transcendence/SpiritAbilityConfig.cs)는 ScriptableObject에 발동 조건과 공격 방식을 조합합니다. [은빛 추격 설정](Assets/GameDatas/Spirit/Configs/Transcendence/Abilities/SilverChase.asset)을 열면 다음 흐름을 따라갈 수 있습니다.

1. [HitCountTrigger](Assets/Scripts/SpiritAwakening/Features/Transcendence/Triggers/HitCountTrigger.cs)가 같은 대상에게 적중한 정령 평타를 셉니다.
2. [PiercingShotAction](Assets/Scripts/SpiritAwakening/Features/Transcendence/Actions/PiercingShotAction.cs)이 적이 잃은 체력 비율에 따라 관통탄 위력을 결정합니다.
3. [SpiritAbilityRuntime](Assets/Scripts/SpiritAwakening/Features/Transcendence/SpiritAbilityRuntime.cs)이 장착한 능력의 이벤트 구독과 지연 공격을 관리합니다.

### 몬스터 리소스 로딩

[몬스터 편성 10개](Assets/GameDatas/Stage/Addressables/StageMonsters/)를 앱에 포함된 로컬 Addressables 번들에서 읽습니다. [StageAssetCache](Assets/Scripts/Stage/Loading/StageAssetCache.cs)가 현재 5스테이지 구간을 유지하면서 다음 편성을 미리 요청합니다. 전투 대상 교체 후 이전 편성의 핸들을 반환하며, 훈련에 다른 편성이 필요할 때만 별도로 유지합니다.

[게임 로직](Assets/Scripts/)과 [설정·리소스](Assets/GameDatas/)는 기능별로 구분합니다. [공용 UI](Assets/GameDatas/UI/Prefabs/Common/)는 로비와 게임 씬에서 함께 사용합니다. 제작 원본과 이전 시안은 Unity 임포트 대상에서 분리해 [Archive](Archive/)에 보관합니다.

### 개발 도구

| 작업 | 시작 위치 | 관련 자료 |
| --- | --- | --- |
| 성장 수치 편집 | [Balance Editor](Assets/Editor/Balance/BalanceEditorWindow.cs) | 용사·정령 강화, 스킬, 몬스터 체력, 골드, 환생 등 여러 콘텐츠의 설정을 한곳에 모았습니다. [미리보기](Assets/Editor/Balance/BalancePreview.cs)는 게임의 계산식으로 원본과 변경안의 성장 곡선을 비교합니다. |
| 성장과 전투 밸런스 계산 | [Tools → Balance Simulator](Assets/BalanceTool/Editor/BalanceWindow.cs) | [BalanceData](Assets/BalanceTool/Editor/BalanceData.cs)가 [정령 기본 능력치](Assets/GameDatas/Spirit/Configs/Stats/)를 포함해 설정 에셋을 읽는 경로를 관리합니다. |
| 보스 패턴 편집 | [패턴 에셋](Assets/GameDatas/LayerBoss/Patterns/)의 Inspector | [BossPatternEditor](Assets/Editor/LayerBoss/BossPatternEditor.cs)가 공용 디버프와 전용 버프의 입력 항목을 구분합니다. |
| 무기 외형과 모션 편집 | [Tools → Weapon Sprite Editor](Assets/Editor/WeaponSprites/WeaponSpriteEditor.cs) | [WeaponMotionExporter](Assets/Editor/WeaponSprites/WeaponMotionExporter.cs)가 무기별 스프라이트와 클립을 내보냅니다. [Player](Assets/Scripts/Combat/Player.cs)가 재련 구간에 맞춰 모션을 교체합니다. |

#### 성장 밸런스 편집기

Unity에서 캡처한 밸런스 편집기 화면입니다. 두 화면의 변경안은 비교를 위한 예시이며, 실제 게임에는 적용하지 않았습니다.

**핵심 배율** · [용사 공격력](Assets/GameDatas/Player/Configs/AttackConfig.asset)의 강화당 증가율을 4.4%에서 4.6%로 높이면 Lv.100 공격력이 약 7,101에서 8,583으로 오릅니다. 한 번의 강화에서 생기는 0.2%p 차이가 99회 누적되면 약 20.9%의 격차가 됩니다.

[![밸런스 편집기 핵심 배율 탭에서 용사 공격력의 현재 성장 곡선과 변경안을 비교하는 화면](SharedDocs/Screenshots/BalanceEditor.png)](SharedDocs/Screenshots/BalanceEditor.png)

**환생과 각인** · 100층에서 처음 환생할 때 영혼석 배율을 1배에서 1.25배로 높이면 보상이 200개에서 250개로 늘어납니다. 이때 영혼의 각인이 Lv.3에 도달해 최종 데미지는 3배에서 4배로, 분배 포인트는 2점에서 3점으로 증가합니다.

[![밸런스 편집기 환생·각인 탭에서 100층 첫 환생 보상과 각인 투자 비용을 미리 보는 화면](SharedDocs/Screenshots/BalanceRebirth.png)](SharedDocs/Screenshots/BalanceRebirth.png)

[BalanceBook](Assets/Editor/Balance/BalanceBook.cs)은 설정 에셋마다 편집용 복사본을 하나씩 관리합니다. 핵심 배율과 개별 콘텐츠 화면은 같은 변경안을 공유하며, 확정한 항목만 원본에 기록합니다.

[리소스 스타일 가이드](SharedDocs/RESOURCE_STYLE_GUIDE.md) · [몬스터 제작 가이드](SharedDocs/MONSTER_RESOURCE_GUIDE.md)
