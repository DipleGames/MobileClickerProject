# 기능별 스크립트 맵

작업할 기능의 진입점을 찾고 호출·이벤트·데이터 연결을 따라가기 위한 문서다. 작업 중 확인한 범위부터 갱신하며, 구현 전에는 관련 코드로 현재 동작을 확인한다. 아래 경로는 이 문서 기준 상대 링크다.

## 골드 드롭·정산·동전 연출

마지막 코드 확인: 2026-12-04. 이 세션에서 확인한 범위다. 실제 DOTween 재생·기기 검증은 별도다.

| 스크립트 | 역할과 주요 진입점 | 연결 관계 |
| --- | --- | --- |
| [ClickHandler.cs](../Assets/Scripts/Core/ClickHandler.cs) | `OnPointerDown`에서 터치 공격과 골드 드롭을 요청한다. | `Player.PlayAttack` → `DropManager.DropGold`. 기본 공격 피해는 검기가 도착할 때 적용된다. |
| [DropManager.cs](../Assets/Scripts/Manager/DropManager.cs) | 드롭 확률·레벨 관리. `DropGold`로 `PendingGold` 누적, `CollectPendingGold`로 누적량 반환 및 초기화. | `OnGoldDropped`로 동전 생성을 알린다. 보유 골드를 직접 변경하지 않는다. |
| [StageManager.cs](../Assets/Scripts/Manager/StageManager.cs) | `HandleMonsterDied`와 `RunBossTimerRoutine`에서 스테이지 이동. `ChangeStage`에서 실제 이동 전 `SettleGold` 호출. | 임시 골드 회수 → `ScoreManager.AddGold` → `OnGoldSettled` 및 획득량 표시 → 스테이지 변경·`OnChangedStage`. |
| [ScoreManager.cs](../Assets/Scripts/Manager/ScoreManager.cs) | 정산된 보유 골드 관리. `AddGold`, `TrySubtractGold`, `ApplyOfflineGoldReward`. | `CurrentScore` 변경 시 HUD·최고 보유량 갱신. 저장은 `SaveManager`가 담당한다. |
| [CoinEffectManager.cs](../Assets/Scripts/Manager/CoinEffectManager.cs) | `HandleGoldDropped`·`HandleGoldSettled`로 드롭·정산 이벤트 처리 및 바닥 동전 목록 관리. | `OnGoldDropped` → 풀에서 동전 표시, `OnGoldSettled` → 플레이어 흡수. 표시 상한은 골드 누적량과 별개다. |
| [CoinEffect.cs](../Assets/Scripts/Object/CoinEffect.cs) | `PlayDrop` 착지 후 `PlayIdleMotion`으로 작게 상하 반복 이동하고 `PlayCollection`으로 플레이어에게 가속 이동·축소한다. | `IPoolable` 구현. 대기 트윈은 재드롭·흡수·풀 반환 시 중단한다. 흡수 완료 시 `PoolManager.Return`으로 반환한다. |
| [PoolManager.cs](../Assets/Scripts/Manager/PoolManager.cs) | 타입별 풀 등록·조회·반환. `HasPool`, `Get`, `Return`. | [ObjectPool.cs](../Assets/Scripts/Common/ObjectPool.cs) 사용. 동전 프리팹이 연결된 경우에만 동전 풀 등록. |

임시 골드는 몬스터 처치 및 보스 시간 초과에 따른 스테이지 이동 시 모두 정산한다. 정산 전에는 사용할 수 없으며 저장에도 포함하지 않는다. 앱 종료 후 바닥 골드는 사라진다. 동전 프리팹은 아직 생성하지 않았으며 씬의 매니저·드롭 위치·흡수 대상·풀 부모 참조는 연결되어 있다.

## 저장·복원 연결

마지막 코드 확인: 2026-12-04. 아래는 이번 골드 작업과 관련해 확인한 진입점이며 전체 저장 시스템의 상세 맵은 아니다.

| 스크립트 | 역할과 주요 진입점 | 연결 관계 |
| --- | --- | --- |
| [SaveManager.cs](../Assets/Scripts/Manager/SaveManager.cs) | `StartTrackingProgress`로 스테이지 변경 구독. `SaveCurrentProgress`로 저장 데이터 수집, `LoadLocalSaveData`로 로컬 데이터 반환. | 실제 스테이지 변경 → `SaveDataChanges.Notify` → 프레임 종료 후 저장. `currentScore`에는 정산된 `ScoreManager.CurrentScore`만 수집. 로컬·클라우드 서비스에 전달한다. |
| [SaveDataChanges.cs](../Assets/Scripts/Services/Save/SaveDataChanges.cs) | `Notify`로 공통 진행 변경 이벤트를 보낸다. | `SaveManager`가 구독해 같은 프레임의 저장 요청을 합친다. |
| [SaveData.cs](../Assets/Scripts/Data/SaveData.cs) | 스테이지·골드·강화·스킬 등 저장 데이터 구조. | 임시 골드 필드는 없다. |
| [GameManager.cs](../Assets/Scripts/Manager/GameManager.cs) | `InitializeGame`에서 `LoadGameData`·`ApplySaveData`로 저장 상태 적용. 초기화 후 저장 감시 시작. | `StageManager.ChangeStage`로 스테이지 초기화, `ScoreManager.CurrentScore`로 보유 골드 적용. |
| [CloudSaveService.cs](../Assets/Scripts/Services/Save/CloudSaveService.cs) | `RequestLoad`·`RequestSave`로 콜백 기반 클라우드 요청. | 계정 확인·업로드 대기·시간 초과 관리. `ICloudSaveClient.Read`·`Write` 계약을 사용한다. |

## 전투·성장·스킬·화면 연결

마지막 코드 확인: 2026-12-04. 메서드 작명 검토 중 확인한 주요 역할과 호출 연결이다. 씬 입력·실제 전투·UI 재생 검증은 별도다.

| 기능 | 담당 스크립트와 진입점 | 연결 관계 |
| --- | --- | --- |
| 플레이어 공격 연출 | [Player.cs](../Assets/Scripts/Object/Player.cs): `PlayAttack`, `LaunchBasicAttackSlash`, `PlaySkillAnimation` | [BasicAttackSlash.cs](../Assets/Scripts/Object/BasicAttackSlash.cs)의 `Launch`로 검기 발사. 도착 시 `Monster.ApplyDamage`와 [BasicAttackImpact.cs](../Assets/Scripts/Object/BasicAttackImpact.cs)의 `PlayImpact` 실행. |
| 몬스터 상태 | [Monster.cs](../Assets/Scripts/Object/Monster.cs): `InitializeMonster`, `ApplyDamage` | 사망 시 `StageManager.HandleMonsterDied`. 생존 시 피격 반응·체력 UI 갱신. |
| 정령 공격 | [Spirit.cs](../Assets/Scripts/Object/Spirit.cs): `HandleStageChanged`, `Update` | 스테이지 이벤트로 대상 설정. [SpiritProjectile.cs](../Assets/Scripts/Object/SpiritProjectile.cs)의 `Launch` 후 도착 시 피해 적용. |
| 연타 분노 | [RageClickManager.cs](../Assets/Scripts/Manager/RageClickManager.cs): `HandleAttackClicked` | `ClickHandler`가 터치 시 호출하고 게이지·피해 배율을 제공한다. |
| 강화 구매 | [UpgradeManager.cs](../Assets/Scripts/Manager/UpgradeManager.cs): `HandleAttackUpgradeButtonClicked`, `HandleAbilityUpgradeButtonClicked`, `HandleDropUpgradeButtonClicked`, `TryUpgrade` | 골드 차감 → 강화 적용 → 저장 변경 알림. 씬의 버튼 참조도 해당 핸들러에 연결한다. |
| 정령 강화 | [SpiritManager.cs](../Assets/Scripts/Manager/SpiritManager.cs): `SetSpiritUpgradeLevels`, `UpgradeSpiritAttackPower`, `UpgradeSpiritAttackInterval` | 저장 레벨 복원 및 `UpgradeManager.TryUpgrade`를 통한 정령 강화. |
| 스킬 런타임 | [SkillManager.cs](../Assets/Scripts/Manager/SkillManager.cs): `InitializeSkills`, `UseSkill`, `TryUnlockSkill`, `GetSkillSaveData` | 스킬 실행 → 효과 적용·플레이어 연출·효과음. 해금 시 골드 차감 및 저장 알림. |
| 스킬 관리 패널 | [SkillManagement.cs](../Assets/Scripts/Manager/SkillManagement.cs): `HandleManagementButtonClicked`, `UpdateManagementModeUI`, `ShowSkillSelectionPanel`, `RebuildSkillSelectionButtons` | 관리 모드 표시 변경 및 장착 가능한 스킬 선택 버튼 구성. `RestoreEquippedSkills`로 복원, `GetEquippedSkillIds`로 저장용 ID 수집. |
| 스킬 버튼 | [SkillBtn.cs](../Assets/Scripts/Object/SkillBtn.cs): `HandleSkillButtonClicked`; [EquipSkillBtn.cs](../Assets/Scripts/Object/EquipSkillBtn.cs): `SetSkillAndSlot`, `HandleEquipButtonClicked` | 스킬 해금 요청 또는 지정한 슬롯에 스킬 장착. |
| 스킬 슬롯 | [SkillExecutor.cs](../Assets/Scripts/Object/SkillExecutor.cs): `HandleSkillSlotClicked`, `UnequipSkill` | 일반 모드에서는 스킬 사용, 관리 모드에서는 장착 해제. 변경 후 저장 알림. |
| 메뉴·골드 표시 | [MenuUIContainer.cs](../Assets/Scripts/UI/MenuUIContainer.cs): `HandleMenuButtonClicked`; [MenuView.cs](../Assets/Scripts/View/MenuView.cs): `CreateSkillButtons`; [HUDManager.cs](../Assets/Scripts/Manager/HUDManager.cs): `UpdateGoldUI` | 메뉴 인덱스 전달·스킬 목록 버튼 생성·보유 골드 표시. |
| 오디오 | [AudioManager.cs](../Assets/Scripts/Manager/AudioManager.cs): `PlaySoundEffect`, `PlayBackgroundMusic` | 효과음 1회 재생 및 배경 음악 시작. |
| 로비 입력 | [LobbyView.cs](../Assets/Scripts/View/LobbyView.cs): `RequestStartGame`, `RequestPrivacyPolicy`; [LobbyController.cs](../Assets/Scripts/Lobby/LobbyController.cs): `StartGameAfterSavePreparationRoutine` | 화면 요청 이벤트 → 컨트롤러 처리 → 저장 준비 후 게임 씬 진입. |
| 로비 저장 준비 | [LobbyCloudSaveFlow.cs](../Assets/Scripts/Lobby/LobbyCloudSaveFlow.cs): `PrepareSaveDataRoutine`, `HandleCloudReadCompleted`, `HandleServerConflict`, `CompletePreparation` | 클라우드·계정 백업 비교 및 복원 선택. 백업 사용 시 `ContinueWithBackupRoutine`. |
| 저장 선택·보상 팝업 | [CloudSaveChoiceView.cs](../Assets/Scripts/View/CloudSaveChoiceView.cs): `HandleFirstOptionClicked`, `HandleSecondOptionClicked`, `CompleteChoice`; [OfflineRewardPopup.cs](../Assets/Scripts/View/OfflineRewardPopup.cs): `Show`, `Hide` | 선택 결과 콜백 전달 및 오프라인 보상 안내 표시. |
| 수동 인증 | [GooglePlayManager.cs](../Assets/Scripts/Manager/GooglePlayManager.cs): `RequestManualAuthentication` | 외부 SDK의 `ManuallyAuthenticate`를 호출하고 인증 결과 이벤트 전달. |

추가 세부 흐름은 해당 작업에서 실제 연결을 확인할 때 확장한다. 전체 시스템의 위치 요약은 [프로젝트 현재 상태](PROJECT_CONTEXT.md)를 참고한다.
