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

마지막 코드 확인: 2026-12-06. 이벤트 저장 및 Revision 이력 구조로 정리했다. 정책은 [저장 시스템 가이드](SAVE_SYSTEM_GUIDE.md)에 유지한다.

| 스크립트 | 진입점과 책임 |
| --- | --- |
| `Manager/SaveManager.cs` | `SaveSnapshot`: 내용 변경 시에만 Revision 증가 → 로컬 저장 → 동일 JSON 클라우드 전달. `LoadLocalSaveData`에서 기존 Revision/해시/JSON/이력 수집. 프레임 종료 요청 병합 유지. |
| `Data/Datas/SaveData.cs` | 기존 게임 필드와 `saveRevision`, `saveAncestors`를 같은 JSON에 보관. 구형 저장은 Revision 0. |
| `Services/Save/SaveDataComparison.cs` | `Serialize`는 읽기 쉬운 들여쓰기 JSON을 생성한다. `GetContentHash`는 게임 내용만 계산. `GetHistoryKey`, `ChooseSave`가 Revision과 정확한 조상 해시로 선후 관계 판단. `CanAdvance` 제거. |
| `Services/Save/CloudSaveService.cs` | `RequestSnapshot`, `UploadNext`, `RetryPending`: 하나의 실행과 최신 대기본. 성공 시 즉시 다음 전송, 실패 시 다음 이벤트까지 보존. 타이머·자동 재시도·Tick 제거. |
| `Services/Save/LocalSaveService.cs` | `TryLoad`, `SaveJson`, `Archive`, `ArchiveCloudSnapshot`: 검증·복구·파일 보호. Checkpoint 읽기/쓰기 제거. |
| `Lobby/LobbyCloudSaveFlow.cs` | `PrepareSaveDataRoutine`, `HandleServerConflict`가 공통 `ChooseSave` 사용. 접근 실패 시 유효한 로컬 사용. 선택 확정 뒤 게임 진입. |
| `Services/Save/GooglePlayCloudSaveClient.cs` | `Read`, `Write`: 비동기 수동 충돌·원문 비교·SDK 예외 경계 유지. 서버 반영 완료로 해석하지 않음. |
| `Services/Save/SaveProfileService.cs` | 계정별 경로와 기존 공용 저장 소유권 유지. |
| `Services/Save/SaveFileStorage.cs` | 임시 파일·백업·Flush(true)·교체 유지. |

`CloudSaveCheckpoint` 제거. `SaveDataChanges`와 기존 콘텐츠 이벤트는 유지한다. 이번 작업에서는 테스트·컴파일·실행 검증을 수행하지 않았다.

## 전투·성장·스킬·화면 연결

공통 동작 행(2026-12-07): `Assets/Scripts/UI/ActionRows/ActionRowUI.cs`가 아이콘·이름/레벨·보조 문구·버튼 문구/비용/활성 상태와 공통 색상을 표시한다. `Assets/GameDatas/UI/Prefabs/ActionRow.prefab`이 공통 배치이며 `Skill_Btn.prefab`은 구매 담당과 `SkillRowReferences.UI`를 추가한 변형이다. 플레이어 강화 3개와 정령 강화 2개는 씬의 공통 프리팹 인스턴스로 사전 배치하고 기존 클릭 이벤트를 우측 버튼에 옮겼다. `MenuView`의 기존 갱신 메서드는 ActionRowUI에 표시 데이터를 전달한다. `SkillView`는 런타임 생성 행의 같은 표시 API를 사용한다. 유물과 스킬 슬롯 6개는 이 공통 행 적용 대상이 아니다. 에디터 컴파일 오류 없음; Play·강화/구매·MAX·화면 및 기기 확인은 미수행이다.

초기 슬롯 조회 수정(2026-12-07): 사용자 이동 후 중앙 View 경로는 `Assets/Scripts/View/SkillView.cs`, 슬롯 UI 묶음은 `Assets/Scripts/UI/SkillSlotUI.cs`, 사용 담당은 `Assets/Scripts/Skill/SkillExecutor.cs`다. `UpdatePurchaseUI`에서 Config가 없는 슬롯은 건너뛰도록 수정했다. 목록 생성은 장착 복원보다 먼저 실행된다. 실행 검증은 미수행이다.

중앙 스킬 표시(2026-12-07): `ViewManager/SkillView`의 `Assets/Scripts/Skill/SkillView.cs` 하나가 목록과 사용 슬롯 UI를 관리한다. `SkillSlotUI.cs` 배열에 슬롯 01~06의 컨트롤러·버튼·이미지·쿨타임 참조를 묶는다. 목록 프리팹의 `SkillRowReferences.cs`는 UI 참조만 보관한다. 중앙 View가 목록을 생성해 `SkillBtn.SetSkill`로 데이터를 연결하고 버튼 입력을 연결한다. `SkillManager.OnSkillPurchased`, `SkillExecutor.OnEquipmentChanged`를 구독해 표시를 갱신하며 LateUpdate에서 슬롯별 쿨타임을 읽는다. `SkillBtn`은 구매 요청, `SkillExecutor`는 장착·사용·해제만 담당한다. `MenuView.CreateSkillButtons`는 `ViewManager.skillView`로 위임한다. 기존 슬롯별 View는 제거했다. 씬·프리팹 연결 저장, 에디터 컴파일 오류 없음; Play·화면·기기 확인은 미수행이다.

스킬 구매(2026-12-07): `SkillManager.TryPurchaseSkill`은 미습득 스킬의 `SkillConfig.purchaseSettings`에서 골드 비용을 확인·차감하고 `SkillData.isUnlocked`를 설정한 뒤 저장 변경을 알린다. 스테이지 조건은 없다. 내부 테스트의 기존 클라우드 습득·장착 데이터를 읽기 위해 저장 키를 `isOwned`에서 기존 `isUnlocked`로 복원했다. SkillRuntime·SkillBtn·SkillManagement·SkillView·SaveDataComparison도 같은 필드를 사용한다. 중간 isOwned 저장의 별도 변환은 없다. 강화 수식은 후속 작업이며 이번 복원 후 실행 검증은 미수행이다.

스킬 적중 이펙트(2026-12-07): `SkillEffect`의 선택적 `ImpactClip`, 크기·위치·지연·속도 설정을 `SkillEffectPlayer.Play`가 사용한다. 기본 클립을 재생한 뒤 지연 코루틴으로 같은 풀의 별도 `SkillEffectPlayer`에서 적중 클립을 재생한다. 풀 반환 시 대기 중 요청을 취소한다. 썬더 볼트에 PixelFX `lightning/zap-hit`을 연결했으며 피해 적용 시점은 변경하지 않았다. Unity 실행·풀 수명 주기 검증은 미수행이다.

효과음 연결(2026-12-07): `AudioManager`가 `Resources/Audio/SoundEffectCatalog`에서 종류별 클립을 읽고 `PlaySoundEffect(SoundEffectId)`로 재생한다. 기본 공격 적중은 실시간 기준 최소 0.08초 간격이며 Inspector의 AudioManager에서 조절한다. 기존 `AudioClip` 재생과 스킬별 `skill_SFX`는 유지하고, 스킬별 클립이 없을 때 카탈로그의 시전음을 사용한다. 검기 도착, 사망 시 기존 몬스터의 보스 여부, 실제 골드 정산, 스킬 시전·피해, 보스 진입·시간 만료, 유물 팝업, 축복 적용, 오프라인 팝업에 연결했다. 초기 복원과 같은 스테이지 재호출에는 보스 등장음을 재생하지 않는다. Unity 컴파일·Play·청취·기기 확인은 미수행이다.

마지막 코드 확인: 2026-12-04. 메서드 작명 검토 중 확인한 주요 역할과 호출 연결이다. 씬 입력·실제 전투·UI 재생 검증은 별도다.

| 기능 | 담당 스크립트와 진입점 | 연결 관계 |
| --- | --- | --- |
| 플레이어 공격 연출 | [Player.cs](../Assets/Scripts/Object/Player.cs): `PlayAttack`, `LaunchBasicAttackSlash`, `PlaySkillAnimation` | [BasicAttackSlash.cs](../Assets/Scripts/Object/BasicAttackSlash.cs)의 `Launch`로 검기 발사. 도착 시 `Monster.ApplyDamage`와 [BasicAttackImpact.cs](../Assets/Scripts/Object/BasicAttackImpact.cs)의 `PlayImpact` 실행. |
| 몬스터 상태 | [Monster.cs](../Assets/Scripts/Object/Monster.cs): `InitializeMonster`, `ApplyDamage` | 사망 시 `StageManager.HandleMonsterDied`. 생존 시 피격 반응·체력 UI 갱신. |
| 정령 공격 | [Spirit.cs](../Assets/Scripts/Object/Spirit.cs): `HandleStageChanged`, `Update` | 스테이지 이벤트로 대상 설정. [SpiritProjectile.cs](../Assets/Scripts/Object/SpiritProjectile.cs)의 `Launch` 후 도착 시 피해 적용. |
| 연타 분노 | [RageClickManager.cs](../Assets/Scripts/Manager/RageClickManager.cs): `HandleAttackClicked` | `ClickHandler`가 터치 시 호출하고 게이지·피해 배율을 제공한다. |
| 강화 구매 | [UpgradeManager.cs](../Assets/Scripts/Manager/UpgradeManager.cs): `HandleAttackUpgradeButtonClicked`, `HandleAbilityUpgradeButtonClicked`, `HandleDropUpgradeButtonClicked`, `TryUpgrade` | 골드 차감 → 강화 적용 → 저장 변경 알림. 씬의 버튼 참조도 해당 핸들러에 연결한다. |
| 정령 강화 | [SpiritManager.cs](../Assets/Scripts/Manager/SpiritManager.cs): `SetSpiritUpgradeLevels`, `UpgradeSpiritAttackPower`, `UpgradeSpiritAttackInterval` | 저장 레벨 복원 및 `UpgradeManager.TryUpgrade`를 통한 정령 강화. |
| 스킬 런타임 | [SkillManager.cs](../Assets/Scripts/Manager/SkillManager.cs): `InitializeSkills`, `UseSkill`, `TryPurchaseSkill`, `GetSkillSaveData` | 스킬 실행 → 효과 적용·플레이어 연출·효과음. 구매 시 골드 차감 및 저장 알림. |
| 스킬 관리 패널 | [SkillManagement.cs](../Assets/Scripts/Manager/SkillManagement.cs): `HandleManagementButtonClicked`, `UpdateManagementModeUI`, `ShowSkillSelectionPanel`, `RebuildSkillSelectionButtons` | 관리 모드 표시 변경 및 장착 가능한 스킬 선택 버튼 구성. `RestoreEquippedSkills`로 복원, `GetEquippedSkillIds`로 저장용 ID 수집. |
| 스킬 버튼 | [SkillBtn.cs](../Assets/Scripts/Object/SkillBtn.cs): `HandleSkillButtonClicked`; [EquipSkillBtn.cs](../Assets/Scripts/Object/EquipSkillBtn.cs): `SetSkillAndSlot`, `HandleEquipButtonClicked` | 스킬 구매 요청 또는 지정한 슬롯에 스킬 장착. |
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

축복 공통 행(2026-12-07): `BuffView.BuffRow`는 config와 `ActionRowUI` 참조를 가진다. 씬의 6개 행은 `ActionRow.prefab` 인스턴스이며 Awake에서 공통 버튼에 광고 요청을 연결한다. SetHeader는 레벨 없이 이름, SetDetail은 효과/지속시간, SetAction은 광고 상태와 AD/남은 시간을 표시한다. 시간 코루틴은 표시 초 변경 때만 SetSecondaryText를 호출한다. 광고 요청·보상·저장 경로는 유지한다. 에디터 컴파일 오류 없음, Play·광고·기기 확인은 미수행이다.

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
