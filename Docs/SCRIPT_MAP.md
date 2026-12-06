# 기능별 스크립트 맵

작업할 기능의 진입점을 찾고 호출·이벤트·데이터 연결을 따라가기 위한 문서다. 작업 중 확인한 범위부터 갱신하며, 구현 전에는 관련 코드로 현재 동작을 확인한다. 아래 경로는 이 문서 기준 상대 링크다.

## 유물 상태 알림

마지막 코드 확인: 2026-12-06. `ArtifactProgressTracker`가 진행도를 보관하고 `OnProgressChanged`로 변경된 조건 종류를 알린다. `ArtifactManager`는 조건 맵으로 해당 유물을 검사해 해금·저장·UI 이벤트를 보낸다. `ArtifactView`는 Awake에서 초기화·변경 이벤트를 구독하고 OnDestroy에서 해제하며, 초기화 시 슬롯을 생성하고 변경 시 슬롯 표시를 직접 갱신한다. 팝업 구독과 확률형 치명타 판정은 별도 작업이다.

- 터치: `ClickHandler.OnPointerDown`의 공격 요청 후 기록. 스킬: `SkillManager.UseSkill`의 사용 검사·효과 실행 후 기록.
- 보스 처치: `Monster.IsDie`에서 죽은 몬스터의 보스 여부로 기록한 뒤 `HandleMonsterDied`를 호출한다. 이 호출은 즉시 다음 몬스터 데이터로 교체하므로 이후 데이터를 기준으로 보스 여부를 판단하면 안 된다.
- 광고: `AdManager.TryShowRewardedAd`의 중복 차단된 보상 콜백에서 보상 전달 후 시청 횟수를 기록한다.
- 최고 스테이지: `StageManager.OnChangedStage` 구독. `GameManager.InitializeGame`의 코루틴 첫 실행에서도 현재 스테이지 이벤트가 발생하므로 Tracker 복원 이후 시작 기록이 반영된다.
- 저장: `SaveManager.SaveCurrentProgress`에서 Tracker의 `GetSaveData`와 유물 상태를 수집한다. 매 터치마다 저장하지 않는다. 호출 순서 격리 검사 8개 통과, Unity Play·실기기 검증은 별도다.

### 유물 효과 합산과 스탯 적용

- [ArtifactEffectSummary.cs](../Assets/Scripts/Artifact/ArtifactEffectSummary.cs)는 종류별 추가 효과 합계를 읽기 전용으로 보관한다. 매니저의 `EffectSummary` 또는 `GetEffectBonus`로 조회하며 기본 합계는 0이다. 이전 미구현 `GetTotalEffect`는 `GetEffectBonus`로 교체했다.
- `ArtifactManager.RecalculateEffects`는 초기화·해금 성공·테스트 잠금 때 해금된 유물만 처음부터 합산한다. 수령은 효과를 중복 적용하지 않는다. `ArtifactEffect.value`는 0.1=10% 증가/감소이며 치명타 확률은 10%p 추가를 의미한다. 음수·비정상 수치·알 수 없는 종류는 제외하고 경고한다.
- `AttackManager.SetArtifactMultiplier`, `SpiritManager.SetArtifactMultiplier`, `DropManager.SetArtifactGoldMultiplier`로 별도 유물 배율을 교체한다. 기존 강화·환생·축복 계산과 독립적으로 곱한다. 사용자 요청에 따라 사용하지 않는 무기 배율 설정 메서드는 제거했다.
- `CriticalHit.Execute`와 `ThunderBolt.Execute`는 주문력 기반 스킬 피해에 유물 배율을 한 번 반영한다. 확률형 치명타 효과는 합계만 제공하며 실제 판정은 미구현이다.
- `SkillManager.UseSkill`은 축복 배율과 `max(0, 1 - 유물 쿨타임 감소율)`을 합성해 새 시전에 적용한다. 감소율 100% 이상이면 쿨타임은 0이며, 별도의 밸런스 상한은 설정하지 않았다. 이미 진행 중인 쿨타임은 유지한다.
- `GameManager.LoadGameData`는 복원된 유물 효과를 오프라인 골드 계산에 반영한 뒤 정수로 변환한다. Summary 자체는 저장하지 않으며 재접속 시 해금 상태와 Config로 재계산한다.
- 검증: Unity·SDK 실제 참조의 별도 C# 컴파일, 실제 코드와 일부 메서드 추출을 사용한 격리 검사 26개 통과. Unity Play·실기기·실제 클라우드는 미검증이며 실제 사용자 저장은 변경하지 않았다.

## 골드 드롭·정산·동전 연출

마지막 코드 확인: 2026-12-05. 몬스터 중앙에서 위·옆으로 튀어 오른 뒤 바닥에 착지하는 포물선으로 변경했다. 격리한 에디터 프리뷰에서 실제 트윈을 수동 시킹해 상승·정점·하강 가속·착지를 확인했으며 실제 Play 재생·기기 검증은 별도다.

| 스크립트 | 역할과 주요 진입점 | 연결 관계 |
| --- | --- | --- |
| [ClickHandler.cs](../Assets/Scripts/Core/ClickHandler.cs) | `OnPointerDown`에서 터치 공격과 골드 드롭을 요청한다. | `Player.PlayAttack` → `DropManager.DropGold`. 기본 공격 피해는 검기가 도착할 때 적용된다. |
| [DropManager.cs](../Assets/Scripts/Manager/DropManager.cs) | 드롭 확률·레벨 관리. `DropGold`로 `PendingGold` 누적, `CollectPendingGold`로 누적량 반환 및 초기화. | `OnGoldDropped`로 동전 생성을 알린다. 보유 골드를 직접 변경하지 않는다. |
| [StageManager.cs](../Assets/Scripts/Manager/StageManager.cs) | `HandleMonsterDied`와 `RunBossTimerRoutine`에서 스테이지 이동. `ChangeStage`에서 실제 이동 전 `SettleGold` 호출. | 임시 골드 회수 → `ScoreManager.AddGold` → `OnGoldSettled` 및 획득량 표시 → 스테이지 변경·`OnChangedStage`. |
| [ScoreManager.cs](../Assets/Scripts/Manager/ScoreManager.cs) | 정산된 보유 골드 관리. `AddGold`, `TrySubtractGold`, `ApplyOfflineGoldReward`. | `CurrentScore` 변경 시 HUD·최고 보유량 갱신. 저장은 `SaveManager`가 담당한다. |
| [CoinEffectManager.cs](../Assets/Scripts/Manager/CoinEffectManager.cs) | `HandleGoldDropped`·`HandleGoldSettled`로 드롭·정산 이벤트 및 바닥 동전 목록 관리. `_spawnHeightRatio` 기본 0.5로 현재 몬스터 Rect 내부의 생성 높이를 계산한다. | `OnGoldDropped` → 몬스터 중앙 생성·`_dropPoint` 착지, `OnGoldSettled` → 플레이어 흡수. 표시 상한은 골드 누적량과 별개다. |
| [CoinEffect.cs](../Assets/Scripts/Object/CoinEffect.cs) | `PlayDrop(spawnPosition, groundPosition)`은 생성 위치 위에 정점이 생기도록 초기 상승 속도·중력을 계산한다. 가로는 등속, 세로는 등가속도로 움직인다. 착지 후 `PlayIdleMotion`, 정산 시 `PlayCollection`. | 월드 착지점을 부모 로컬 좌표로 변환한다. 프리팹 기준 좌우 범위 120·상승 높이 80·비행시간 0.65초, 높이·시간은 코인마다 ±15%. `IPoolable` 구현, 재드롭·흡수·풀 반환 시 기존 트윈 종료. |
| [PoolManager.cs](../Assets/Scripts/Manager/PoolManager.cs) | 타입별 풀 등록·조회·반환. `HasPool`, `Get`, `Return`. | [ObjectPool.cs](../Assets/Scripts/Common/ObjectPool.cs) 사용. 동전 프리팹이 연결된 경우에만 동전 풀 등록. |

임시 골드는 몬스터 처치 및 보스 시간 초과에 따른 스테이지 이동 시 모두 정산한다. 정산 전에는 사용할 수 없으며 저장에도 포함하지 않는다. 앱 종료 후 바닥 골드는 사라진다. 사용자 제작 프리팹은 `Assets/GameDatas/Coin/Prefabs/Coin.prefab`이다. 현재 에디터의 착지점은 `HUDCanvas/Bottom_Panel/Monster/CoinDropPoint`, 코인 부모는 `HUDCanvas/Bottom_Panel/CoinParents`이며 Canvas 아래에 유지한다. 2026-12-05 확인 시 씬에는 저장 전 사용자 변경이 있어 씬 저장·재배치를 하지 않았다.

## 저장·복원 연결

마지막 코드 확인: 2026-12-06. 세부 동기화 정책과 SDK 한계는 [저장 시스템 가이드](SAVE_SYSTEM_GUIDE.md)에 유지한다.

| 스크립트 | 역할과 주요 진입점 | 연결 관계 |
| --- | --- | --- |
| [SaveManager.cs](../Assets/Scripts/Manager/SaveManager.cs) | `StartTrackingProgress`, `SaveCurrentProgress`, `SaveSnapshot`: 프레임 종료 병합·현재 상태 수집·동일 진행 생략·JSON/해시 공유. 종료/일시정지는 시각 기록. | `SaveDataChanges` → 로컬 `SaveJson` → 클라우드 `RequestSnapshot`. `TryPrepareUpload`가 SDK 호출 전 요청 의도 기록. |
| [SaveDataChanges.cs](../Assets/Scripts/Services/Save/SaveDataChanges.cs) | `Notify`: 공통 진행 변경 및 개발용 횟수. | 일반 터치/골드 획득에 신규 호출 없음. 기존 강화·버프·유물·장착·스테이지 호출 유지. |
| [SaveData.cs](../Assets/Scripts/Data/Datas/SaveData.cs) | 스테이지·골드·성장·스킬·버프·유물·진행도. | 기존 필드 유지. 임시 골드, SaveRevision, SaveId 없음. |
| [SaveDataComparison.cs](../Assets/Scripts/Services/Save/SaveDataComparison.cs) | `TryRead`/`IsValid`, `GetContentHash`, `CanAdvance`, `LogDifferences`. | ID 순서 정규화·시각 제외 SHA256. 순서가 중요한 장착 배열은 그대로 비교. 형식 2. |
| [LocalSaveService.cs](../Assets/Scripts/Services/Save/LocalSaveService.cs) | `TryLoad`로 검증/복구/부재 구분, `SaveJson`, `Archive`, `ArchiveCloudSnapshot`, Checkpoint 읽기·쓰기. | 복구 전 기준 무효화, 계정별 `.history`와 `.corrupt` 보존. `DeleteSave`는 `.sync`도 제거. |
| [CloudSaveCheckpoint.cs](../Assets/Scripts/Services/Save/CloudSaveCheckpoint.cs) | 관측 기준 해시·형식·미확인 업로드 해시. | 접수 성공은 비교 기준을 갱신하지 않음. 구형/손상 기준은 자동 선택 근거에서 제외. |
| [CloudSaveService.cs](../Assets/Scripts/Services/Save/CloudSaveService.cs) | `RequestLoad`, `RequestSnapshot`, `Tick`, `RetryPending`: 네이티브 쓰기 1개·최신 대기 1개·5초 병합·제한 재시도. | `PrepareUpload` 보호 기록 후 `ICloudSaveClient.Write`. 30초 초과 시 네이티브 완료 전 잠금 유지·로비 재확인. |
| [GooglePlayCloudSaveClient.cs](../Assets/Scripts/Services/Save/GooglePlayCloudSaveClient.cs) | `Read`, `Write`: 수동 충돌과 Open/읽기/원문 비교/Commit. | 비동기 내부 예외·중복 완료 차단. 무효화 후 완료는 서비스 잠금 해제에 전달. |
| [LobbyCloudSaveFlow.cs](../Assets/Scripts/Lobby/LobbyCloudSaveFlow.cs) | `PrepareSaveDataRoutine`, `TryPrepareBackup`: 세 해시와 안전 조건으로 자동 선택 또는 팝업. | 조회 성공은 서버 최신 보장이 아님. 실제 내용 동일한 SDK 충돌만 최근 시각으로 해결. |
| [SaveProfileService.cs](../Assets/Scripts/Services/Save/SaveProfileService.cs) | `Open`, `ClaimLegacy`: 계정별 경로·공용 백업 소유권 유지. | 다른 계정의 백업 자동 복원 금지. |
| [SaveDiagnostics.cs](../Assets/Scripts/Services/Save/SaveDiagnostics.cs) | 횟수·소요 시간·Profiler 동기 구간·개발용 로그. | SaveManager Context Menu로 초기화/출력. 릴리스 로그 인수 생성 생략. |
| [GameManager.cs](../Assets/Scripts/Manager/GameManager.cs) | `InitializeGame`, `LoadGameData`, `ApplySaveData`: 복원·오프라인 보상 후 감시 시작. | 게임 동작 수정 없음. Unity 수명 주기/실제 기기 검증은 후속 확인. |

격리 검사 진입점: `Tools/SaveSyncVerification/SaveSyncVerification.csproj`. .NET 10에서 실제 서비스·로비 코드를 대체 Unity/SDK와 컴파일하며 사용자 저장을 사용하지 않는다.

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
| 로비 상태 배치 (2026-12-05) | `Assets/Scenes/Lobby.unity`의 `SafeArea/GooglePlayAuthenticationStatus` | StatusText·CloudSaveStatusText·ManualGooglePlayLoginButton을 패널 안에 정렬. 기존 LobbyView 참조와 로그인 표시 로직 유지. 별도 광고 개인정보 설정 버튼은 사용자 연결 상태 유지. |
| 로비 로그인 성공 표시 (2026-12-06) | `LobbyView.SetSignedInPresentation`, `LobbyController.UpdateAuthenticationUI`·`HandleCloudSaveStatusChanged`; `Lobby.unity`의 `SignedInPanel` | 인증 성공 시 녹색 패널·실제 계정명 표시 및 수동 로그인 숨김. `GooglePlayManager.GetAuthenticatedDisplayName`으로 SDK 표시 이름 조회. `CloudSaveService.IsCloudSaveEnabled`가 업로드 허용·계정 일치·재시도 대기 여부를 확인해 ON 표시를 결정하며 확인 전·실패 안내를 유지한다. 에디터 상태 전환 및 두 세로 해상도 렌더 확인, 실기기 미검증. |
| 로비 저장 준비 | [LobbyCloudSaveFlow.cs](../Assets/Scripts/Lobby/LobbyCloudSaveFlow.cs): `PrepareSaveDataRoutine`, `HandleCloudReadCompleted`, `HandleServerConflict`, `CompletePreparation` | 클라우드·계정 백업 비교 및 복원 선택. 백업 사용 시 `ContinueWithBackupRoutine`. |
| 저장 선택·보상 팝업 | [CloudSaveChoiceView.cs](../Assets/Scripts/View/CloudSaveChoiceView.cs): `HandleFirstOptionClicked`, `HandleSecondOptionClicked`, `CompleteChoice`; [OfflineRewardPopup.cs](../Assets/Scripts/View/OfflineRewardPopup.cs): `Show`, `Hide` | 선택 결과 콜백 전달 및 오프라인 보상 안내 표시. |
| 수동 인증 | [GooglePlayManager.cs](../Assets/Scripts/Manager/GooglePlayManager.cs): `RequestManualAuthentication` | 외부 SDK의 `ManuallyAuthenticate`를 호출하고 인증 결과 이벤트 전달. |

## 광고·축복

- 광고 만료·예외 복구(2026-12-05): AdMobService.TryShowRewardedAd가 CanShowAd 및 로드 후 1시간 경과를 검사하고 재생 불가 캐시를 폐기·재로드한다. Load 호출 예외 시 Failed 및 _loadVersion 무효화, Show 호출 예외 시 Failed 및 실패 요청 콜백 무효화. AdManager.TryShowRewardedAd는 finally에서 거절·예외 요청 잠금을 해제한다. 기존 보상 1회 전달·UMP 게이트·닫힘 후 다음 광고 준비는 유지한다. 실제 SDK 참조 컴파일 및 격리 검사 33개 통과, 네이티브 실기기는 미검증.


- UMP 연결·복구(2026-12-05): `Services/Ads/AdConsentService.cs`가 앱 단위 Update → 필요한 동의 폼 → CanRequestAds → SDK 초기화를 관리한다. ConsentState는 확인/폼/완료, SdkState는 미시작/진행/성공/실패를 구분한다. 실패 시 기존 동의를 평가한다. 동의 실패로 요청이 막힌 경우만 사용자 요청으로 Update를 재시도하며, 정상 완료 후에는 반복하지 않는다. SDK 실패 재시도는 최초 포함 3회·5초 간격·명시적 요청으로 제한한다. 성공/진행 중 재초기화와 자동 반복은 없다. 콜백은 최초 UMP 요청 전에 준비한 MobileAdsEventExecutor에 전달하므로 SynchronizationContext에 의존하지 않는다.
- `LobbyController`는 동의 상태를 구독하고 `LobbyView._adPrivacyOptionsButton`에 필요할 때만 설정 진입점을 표시한다. 이 별도 버튼은 Inspector 연결 필요. 기존 정책 링크·저장 준비·로그인 흐름은 유지한다.
- `AdMobService`는 동의 상태를 구독하고 SDK 준비 이후에만 로드한다. 설정 변경 중 캐시를 폐기하고 `_loadVersion`으로 이전 로드 콜백을 무효화한다. CheckingConsent/ProcessingConsentForm/Initializing은 준비 중, ConsentRequired는 요청 제한, InitializationFailed는 SDK 실패, 기존 Failed는 광고 로드 실패다. `AdManager.RequestReload` → `AdMobService.RequestRetry`가 실패 종류에 맞춰 복구한다. BuffView는 0.1초 타이머에서 재시도 대기 종료만 비교해 버튼을 갱신한다. IAdService·MockAdService·보상 계약은 유지한다.

마지막 코드 확인: 2026-12-05. 모의 광고 Play 모드·임시 로컬 파일 저장 및 BuffView 이벤트/코루틴 수명 주기를 확인했다. 실제 AdMob·Android·클라우드는 미검증이다.

| 경로 | 역할과 진입점 | 연결 관계 |
| --- | --- | --- |
| [AdManager.cs](../Assets/Scripts/Manager/AdManager.cs) | `TryShowRewardedAd`, `RequestReload`. 상태·중복 요청·보상 콜백 1회 전달. | 에디터는 Mock, 기기는 AdMob. 서비스가 보상 획득을 알려야 호출자 보상을 실행한다. |
| [IAdService.cs](../Assets/Scripts/Services/Ads/IAdService.cs), [AdState.cs](../Assets/Scripts/Services/Ads/AdState.cs) | 초기화·로드·표시·해제 계약과 광고 상태. | `AdManager`는 SDK를 직접 호출하지 않는다. |
| [AdMobService.cs](../Assets/Scripts/Services/Ads/AdMobService.cs) | SDK 초기화·`RewardedAd.Load`·`Show`·`Destroy`. | SDK 콜백을 메인 스레드에 전달하고 종료 후 다음 광고 로드. |
| [MockAdService.cs](../Assets/Scripts/Services/Ads/MockAdService.cs) | 1초 모의 시청과 성공/미획득 선택. | `AdManager`의 에디터 테스트 옵션으로 설정한다. |
| [BuffManager.cs](../Assets/Scripts/Manager/BuffManager.cs) | `InitializeBuffs`, `TryActivateBuff`, `GetMultiplier`, `GetBuffSaveData`. | Attack·Spirit·Drop 배율 갱신, 적용·만료 후 저장 알림. |
| [BuffConfig.cs](../Assets/Scripts/Buff/BuffConfig.cs), [BuffType.cs](../Assets/Scripts/Buff/BuffType.cs) | 축복 종류·이름·효과·배율·10분 지속시간 설정. | 에셋은 `Assets/GameDatas/Buff/Configs/`. |
| [BuffRuntime.cs](../Assets/Scripts/Buff/BuffRuntime.cs), [BuffData.cs](../Assets/Scripts/Buff/BuffData.cs) | 실시간 상태와 UTC 만료 시각 저장. | `GameManager.ApplySaveData` 복원 → `SaveManager.SaveCurrentProgress` 수집. |
| [BuffView.cs](../Assets/Scripts/View/BuffView.cs) | `HandleAdButtonClicked`, `UpdateBuffUI`, `UpdateRemainingTimeRoutine`. 버튼은 버프·광고 이벤트로 즉시 갱신하고 시간은 패널 표시 중 0.1초마다 확인한다. | `OnEnable` 구독·즉시 표시·코루틴 시작, `OnDisable` 구독 해제·중단. 행별 표시 초를 캐시해 변경 시에만 문자열 생성·대입. 광고 보상 → `BuffManager.TryActivateBuff`. |
| [SkillRuntime.cs](../Assets/Scripts/SkillRuntime.cs) | `TryUse(cooldownMultiplier)`에서 새 쿨타임에 축복 배율 적용. | `SkillManager.UseSkill`이 쿨타임 배율 전달. 기존 버프 스킬 `AttackPowerIncrease`는 코드·에셋·씬 목록에서 제거했다. |

추가 세부 흐름은 해당 작업에서 실제 연결을 확인할 때 확장한다. 전체 시스템의 위치 요약은 [프로젝트 현재 상태](PROJECT_CONTEXT.md)를 참고한다.
