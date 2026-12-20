<div align="center">
  <img src="Assets/GameDatas/UI/Sprites/logo.png" width="340" alt="슬래시 몬스터 · Slash Monster">
  <p><strong>손가락에 불이나도록 터치해보세요! 정령과 함께 제한 시간 안에 보스를 돌파해보세요!</strong></p>
  <p>Android · 2D 방치형 클리커 RPG · Unity 6 · C# · 1인 개발</p>
</div>

[전투와 원정](#전투와-원정) · [계층 보스](#계층-보스) · [프로젝트 아키텍처](#프로젝트-아키텍처) · [스테이지 진행 흐름](#스테이지-진행-흐름) · [개발 도구](#개발-도구)

## 전투와 원정

| 4연속 베기 | 정령의 자동 공격 |
| :---: | :---: |
| <img src="Assets/GameDatas/UI/Sprites/Icon/Menu/Menu_Battle.png" height="56" alt="전투"><br>터치할 때마다 검기를 날리며 네 가지 베기 동작을 차례로 이어갑니다. | <img src="Assets/GameDatas/Spirit/Sprites/Spirit_Attack_02.png" height="56" alt="공격하는 정령"><br>정령은 스스로 투사체를 발사합니다. 골드로 공격력을 높이거나 발사 간격을 줄여 보세요. |
| **스킬 장착** | **시간제한 보스전** |
| <img src="Assets/GameDatas/Skill/Sprites/Skill_Icon/Skill_CriticalHit.png" height="48" alt="급소 강타"> <img src="Assets/GameDatas/Skill/Sprites/Skill_Icon/Skill_ThunderBolt.png" height="48" alt="썬더 볼트"><br>급소 강타와 썬더 볼트 등 스킬을 강화해 원하는 슬롯에 장착하세요. 짧게 누르면 발동하고 길게 누르면 해제됩니다. | <img src="Assets/GameDatas/Monster/Sprites/101/101_Idle_01.png" height="64" alt="지역 보스"><br>5스테이지마다 보스를 쓰러뜨리고 10스테이지마다 새 지역으로 나아가세요. 50의 배수에서는 계층 보스에게 도전합니다. |

### 계층 보스

50스테이지마다 **계층의 입구**가 열립니다. 샌드백을 소환해 초당 피해량(DPS)을 확인하고, 샌드백을 제거해 모은 골드를 받으세요. 장비와 능력을 강화한 뒤 보스에게 도전할 수 있습니다.

| 1계층 · 볼카튼 | 2계층 · 네레이아 | 3계층 · 에르다녹 | 4계층 · 크로노스 | 5계층 · 세레네 |
| :---: | :---: | :---: | :---: | :---: |
| [<img src="Assets/GameDatas/LayerBoss/Sprites/Volkarn/Volkarn.png" width="116" alt="볼카튼 원화">](Assets/GameDatas/LayerBoss/Sprites/Volkarn/Volkarn.png) | [<img src="Assets/GameDatas/LayerBoss/Sprites/Nereia/Nereia.png" width="116" alt="네레이아 원화">](Assets/GameDatas/LayerBoss/Sprites/Nereia/Nereia.png) | [<img src="Assets/GameDatas/LayerBoss/Sprites/Erdanok/Erdanok.png" width="116" alt="에르다녹 원화">](Assets/GameDatas/LayerBoss/Sprites/Erdanok/Erdanok.png) | [<img src="Assets/GameDatas/LayerBoss/Sprites/Chronos/Chronos.png" width="116" alt="크로노스 원화">](Assets/GameDatas/LayerBoss/Sprites/Chronos/Chronos.png) | [<img src="Assets/GameDatas/LayerBoss/Sprites/Selene/Selene.png" width="116" alt="세레네 원화">](Assets/GameDatas/LayerBoss/Sprites/Selene/Selene.png) |
| 50스테이지 | 100스테이지 | 150스테이지 | 200스테이지 | 250스테이지 |

다섯 보스를 쓰러뜨리면 다음 등급의 볼카튼부터 다시 시작합니다. 등급은 **일반 → 분노한 → 타락한 → 각성한 → 전능한** 순서로 오르며, 이후에는 전능한 보스들이 계속 등장합니다.

## 유물과 축복

<p align="center">
  <img src="Assets/GameDatas/Artifact/Sprites/100/Artifact_101.png" width="56" alt="피의 건틀릿">
  <img src="Assets/GameDatas/Artifact/Sprites/200/Artifact_201.png" width="56" alt="영혼의 해골">
  <img src="Assets/GameDatas/Artifact/Sprites/300/Artifact_301.png" width="56" alt="황금성배">
  <img src="Assets/GameDatas/Artifact/Sprites/400/Artifact_402.png" width="56" alt="영겁의 모래시계">
  <img src="Assets/GameDatas/Artifact/Sprites/500/Artifact_501.png" width="56" alt="고대의 룬">
</p>

**유물**은 플레이 기록에 따라 해금됩니다. 예를 들어 보스를 다섯 번 쓰러뜨리면 [**영혼의 해골**](Assets/GameDatas/Artifact/Configs/200/201.asset)을 얻습니다. 다른 유물의 숨겨진 해금 조건도 찾아보세요!

<p align="center">
  <img src="Assets/GameDatas/UI/Sprites/Icon/AdBuff/AdBuff_AttackPower.png" width="44" alt="공격력">
  <img src="Assets/GameDatas/UI/Sprites/Icon/AdBuff/AdBuff_SpiritAttack.png" width="44" alt="정령 공격력">
  <img src="Assets/GameDatas/UI/Sprites/Icon/AdBuff/AdBuff_SpiritAttackSpeed.png" width="44" alt="정령 공격 속도">
  <img src="Assets/GameDatas/UI/Sprites/Icon/AdBuff/AdBuff_SkillCooldown.png" width="44" alt="스킬 재사용 시간">
  <img src="Assets/GameDatas/UI/Sprites/Icon/AdBuff/AdBuff_GoldGain.png" width="44" alt="골드 획득량">
  <img src="Assets/GameDatas/UI/Sprites/Icon/AdBuff/AdBuff_GoldDropRate.png" width="44" alt="골드 드롭 확률">
</p>

**축복 6종**은 보상형 광고를 시청하면 **10분간** 적용됩니다. 보스전에서 스킬을 더 자주 쓰고 싶다면 재사용 시간을 30% 줄여 주는 **마력의 축복**을 선택하세요.

## 무기 재련

<div align="center">
  <img src="Assets/GameDatas/Refinement/Sprites/Weapon_00.png" width="11%" alt="+0">
  <img src="Assets/GameDatas/Refinement/Sprites/Weapon_05.png" width="11%" alt="+5">
  <img src="Assets/GameDatas/Refinement/Sprites/Weapon_10.png" width="11%" alt="+10">
  <img src="Assets/GameDatas/Refinement/Sprites/Weapon_15.png" width="11%" alt="+15">
  <img src="Assets/GameDatas/Refinement/Sprites/Weapon_20.png" width="11%" alt="+20">
  <img src="Assets/GameDatas/Refinement/Sprites/Weapon_25.png" width="11%" alt="+25">
  <img src="Assets/GameDatas/Refinement/Sprites/Weapon_30.png" width="11%" alt="+30">
  <p><strong>+0에서 +30까지 · 일곱 가지 무기 외형</strong></p>
</div>

골드로 재련하면 **성공(+1) · 유지(±0) · 실패(−1)** 중 하나가 결정됩니다. 단계가 높아질수록 공격력 배율은 커지고 성공 확률은 낮아집니다. **5단계마다** 모든 동작에서 검의 모습이 바뀝니다.

## 오프라인 보상

게임을 다시 켜면 자리를 비운 시간과 유물 효과에 따라 골드를 받습니다. 모은 골드로 용사와 정령을 강화하거나 다음 재련에 도전하세요.

---

## 프로젝트 아키텍처

**Unity 6000.0.61f1 · C# · Android**

[Scripts](Assets/Scripts/)에서 기능별 코드를 찾고, [GameDatas](Assets/GameDatas/)에서 그 기능이 읽는 설정과 리소스를 찾습니다. 예를 들어 보스의 등장 순서는 [카탈로그 에셋](Assets/GameDatas/LayerBoss/Configs/LayerBossCatalog.asset)에서 바꾸고, 스테이지 번호로 보스와 등급을 결정하는 규칙은 [LayerBossCatalog.cs](Assets/Scripts/LayerBoss/Config/LayerBossCatalog.cs)에서 수정합니다.

```text
Assets/
├── Scenes/                 로비와 전투 씬
├── Scripts/                기능별 게임 로직과 화면
├── GameDatas/              설정 에셋, 스프라이트, 애니메이션, 프리팹, 사운드
├── Shaders/                피격 효과, 계층의 문, 보스 모션
├── Resources/              실행 중 경로로 불러오는 리소스
├── Editor/                 보스 패턴과 무기 편집 도구
└── BalanceTool/Editor/     전투 및 성장 시뮬레이터
```

### 기능별 코드 찾기

| 기능 | 스크립트 폴더 | 먼저 볼 코드 |
| --- | --- | --- |
| 게임 시작과 복원 | [Lobby](Assets/Scripts/Lobby/) · [Core](Assets/Scripts/Core/) | [LobbyController](Assets/Scripts/Lobby/LobbyController.cs)가 저장본을 준비하고 [GameManager](Assets/Scripts/Core/GameManager.cs)가 성장 상태와 장착 스킬을 복원합니다. |
| 스테이지와 전투 | [Stage](Assets/Scripts/Stage/) · [Combat](Assets/Scripts/Combat/) | [StageManager](Assets/Scripts/Stage/StageManager.cs)가 전투 대상을 정합니다. [용사](Assets/Scripts/Combat/Player.cs)와 [정령](Assets/Scripts/Combat/Spirit.cs)의 공격을 [Monster](Assets/Scripts/Combat/Monster.cs)가 처리합니다. |
| 계층 보스 | [LayerBoss](Assets/Scripts/LayerBoss/) | [LayerBossEncounter](Assets/Scripts/LayerBoss/Runtime/LayerBossEncounter.cs)가 입구부터 승리까지 진행하고 [LayerBossBattle](Assets/Scripts/LayerBoss/Runtime/LayerBossBattle.cs)이 전투 중 패턴과 효과를 관리합니다. |
| 스킬 | [Skill](Assets/Scripts/Skill/) | [SkillManager](Assets/Scripts/Skill/Runtime/SkillManager.cs)는 구매·강화·시전, [SkillLoadout](Assets/Scripts/Skill/Runtime/SkillLoadout.cs)은 장착·복원, [SkillExecutor](Assets/Scripts/Skill/Runtime/SkillExecutor.cs)는 슬롯 입력을 담당합니다. |
| 골드와 강화 | [Economy](Assets/Scripts/Economy/) · [Stat](Assets/Scripts/Stat/) | [ScoreManager](Assets/Scripts/Economy/ScoreManager.cs)가 잔액을 관리하고 [UpgradeManager](Assets/Scripts/Economy/UpgradeManager.cs)가 비용을 차감한 뒤 강화를 적용합니다. |
| 재련과 보너스 | [Refinement](Assets/Scripts/Refinement/) · [Artifact](Assets/Scripts/Artifact/) · [Buff](Assets/Scripts/Buff/) | [무기 재련](Assets/Scripts/Refinement/RefinementManager.cs), [기록으로 해금한 유물](Assets/Scripts/Artifact/ArtifactManager.cs), [시간제 축복](Assets/Scripts/Buff/BuffManager.cs)을 각각 관리합니다. |
| 화면과 사운드 | [HUD](Assets/Scripts/HUD/) · [UI](Assets/Scripts/UI/) · [Audio](Assets/Scripts/Audio/) | [HUDManager](Assets/Scripts/HUD/HUDManager.cs)는 전투 정보를 표시합니다. 공용 팝업·레이아웃은 UI에, 기능 전용 화면은 각 기능의 `Presentation`에 둡니다. [AudioManager](Assets/Scripts/Audio/AudioManager.cs)는 배경음과 효과음을 재생합니다. |
| 저장과 외부 서비스 | [Services](Assets/Scripts/Services/) | [SaveManager](Assets/Scripts/Services/Save/SaveManager.cs)가 로컬·클라우드 저장을 조율합니다. [광고](Assets/Scripts/Services/Ads/)와 [Google Play](Assets/Scripts/Services/GooglePlay/)는 별도 폴더에 있습니다. |
| 공용 코드 | [Common](Assets/Scripts/Common/) · [Interface](Assets/Scripts/Interface/) | 오브젝트 풀과 싱글톤은 Common에, [IMonsterDefense](Assets/Scripts/Interface/IMonsterDefense.cs)처럼 여러 기능이 공유하는 인터페이스는 Interface에 있습니다. |

### 스테이지 진행 흐름

[로비](Assets/Scenes/Lobby.unity)에서 [게임 씬](Assets/Scenes/GameScene.unity)으로 진입할 때도, 적을 쓰러뜨리고 다음 스테이지로 넘어갈 때도 `StageManager.ChangeStage`가 먼저 계층 입구를 열 수 있는지 확인합니다.

```mermaid
flowchart TD
    A["스테이지 진입 또는 저장 복원"] --> B{"50의 배수이고<br/>도전 가능한 보스가 있나?"}
    B -->|아니요| C["일반 전투 · StageDataGenerator"]
    C -->|처치| N["다음 스테이지"]
    B -->|예| G["계층의 입구"]
    G -->|소환| T["샌드백 훈련 · DPS 측정"]
    T -->|제거 및 골드 정산| G
    G -->|도전| F["등장 컷신 → 계층 보스전"]
    F -->|시간 초과| G
    F -->|승리| N
```

- **1~49스테이지**에서는 [StageDataGenerator](Assets/Scripts/Stage/StageDataGenerator.cs)가 [지역 편성](Assets/GameDatas/Stage/Configs/StageConfig.asset)에 따라 적을 정합니다. 일반 몬스터 40전과 지역 보스 9전으로 구성되며, 지역 보스는 5의 배수에서 등장합니다.
- **50스테이지**에서는 입구·훈련·컷신·보스전이 모두 같은 스테이지에 속합니다. 보스전 중 종료하면 50의 입구에서 재개하고, 승리가 확정되면 51을 저장합니다. 100, 150스테이지에서도 같은 규칙을 적용합니다.

### 계층 보스 구조

| [Scripts/LayerBoss](Assets/Scripts/LayerBoss/) | 담당 기능 | 연결되는 코드와 에셋 |
| --- | --- | --- |
| [Config](Assets/Scripts/LayerBoss/Config/) | 보스 순서, 등급, 패턴 정의 | [보스 카탈로그](Assets/GameDatas/LayerBoss/Configs/LayerBossCatalog.asset) · [공용 디버프 목록](Assets/GameDatas/LayerBoss/Configs/CommonPatternSet.asset) |
| [Runtime/Patterns](Assets/Scripts/LayerBoss/Runtime/Patterns/) | 주기별 공용 디버프와 체력별 전용 버프 발동 | [BossPatternController](Assets/Scripts/LayerBoss/Runtime/Patterns/BossPatternController.cs) · [패턴 에셋](Assets/GameDatas/LayerBoss/Patterns/) |
| [Runtime/Effects](Assets/Scripts/LayerBoss/Runtime/Effects/) | 보스 방어·보호막·체력 기록과 아군 디버프 적용 | [BossDefense](Assets/Scripts/LayerBoss/Runtime/Effects/BossDefense.cs) · [PartyDebuffs](Assets/Scripts/LayerBoss/Runtime/Effects/PartyDebuffs.cs) |
| [Runtime/Training](Assets/Scripts/LayerBoss/Runtime/Training/) | 502번 샌드백의 피해 집계와 DPS 계산 | [TrainingDummyDefense](Assets/Scripts/LayerBoss/Runtime/Training/TrainingDummyDefense.cs) · [DamageMeter](Assets/Scripts/LayerBoss/Runtime/Training/DamageMeter.cs) |
| [Presentation](Assets/Scripts/LayerBoss/Presentation/) | 씬에 배치한 UI와 전투 연출 | [입구·훈련](Assets/Scripts/LayerBoss/Presentation/Gate/) · [컷신·전투](Assets/Scripts/LayerBoss/Presentation/Battle/) · [패턴·디버프](Assets/Scripts/LayerBoss/Presentation/Patterns/) |

**보스 원화 찾기**

[Sprites](Assets/GameDatas/LayerBoss/Sprites/), [Anim](Assets/GameDatas/LayerBoss/Anim/), [Patterns](Assets/GameDatas/LayerBoss/Patterns/)에서 같은 보스 영문명을 찾으면 됩니다. 볼카튼의 경우 컷신과 전투가 [Volkarn.png](Assets/GameDatas/LayerBoss/Sprites/Volkarn/Volkarn.png)를 공유합니다. [9002_AC](Assets/GameDatas/LayerBoss/Anim/Volkarn/9002_AC.overrideController)는 원화 위에 대기·피격 효과를 재생합니다.

<details>
<summary><strong>성장 설정과 보상 계산 찾아보기</strong></summary>

- **스킬** · [기본 설정](Assets/GameDatas/Skill/Configs/Definitions/)에는 구매 비용과 재사용 시간 등이 있고, 각 스킬은 [효과 에셋](Assets/GameDatas/Skill/Configs/Effects/)을 참조합니다. 실제 동작은 [공격·저주·정령별 코드](Assets/Scripts/Skill/SkillEffect/)에서 찾을 수 있습니다.
- **재련** · [단계별 확률표](Assets/GameDatas/Refinement/Configs/RefinementTable.tsv)가 성공·유지·실패 확률을 정합니다. [재련 설정](Assets/GameDatas/Refinement/Configs/RefinementConfig.asset)에서 비용과 공격력 배율, 무기 이미지를 조정합니다.
- **복귀 보상** · [OfflineRewardCalculator](Assets/Scripts/Core/OfflineRewardCalculator.cs)가 저장 시각과 복귀 시각의 차이에 유물 효과를 반영합니다. [GameManager](Assets/Scripts/Core/GameManager.cs)가 계산 결과를 잔액에 더해 복원합니다.

</details>

### 개발 도구

| 작업 | 시작 위치 | 관련 자료 |
| --- | --- | --- |
| 성장과 전투 밸런스 계산 | [Tools → Balance Simulator](Assets/BalanceTool/Editor/BalanceWindow.cs) | [BalanceData](Assets/BalanceTool/Editor/BalanceData.cs)가 설정값을 읽습니다. 스테이지·보스·스킬·재련 설정의 경로를 바꾸면 이 파일도 함께 수정합니다. |
| 보스 패턴 편집 | [패턴 에셋](Assets/GameDatas/LayerBoss/Patterns/)의 Inspector | [BossPatternEditor](Assets/Editor/LayerBoss/BossPatternEditor.cs)가 공용 디버프와 전용 버프의 입력 항목을 구분합니다. |
| 무기 외형과 모션 편집 | [Tools → Weapon Sprite Editor](Assets/Editor/WeaponSprites/WeaponSpriteEditor.cs) | [WeaponMotionExporter](Assets/Editor/WeaponSprites/WeaponMotionExporter.cs)가 무기별 스프라이트와 클립을 내보냅니다. [Player](Assets/Scripts/Combat/Player.cs)가 재련 구간에 맞춰 모션을 교체합니다. |

[리소스 스타일 가이드](SharedDocs/RESOURCE_STYLE_GUIDE.md) · [몬스터 제작 가이드](SharedDocs/MONSTER_RESOURCE_GUIDE.md)
