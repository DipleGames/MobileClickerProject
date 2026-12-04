# 메서드 작명 규칙

프로젝트 스크립트의 메서드를 추가하거나 이름을 검토·변경할 때 적용한다. 공통 코드 규칙은 [AGENTS.md](../AGENTS.md)를 따른다.

## 기본 원칙

- `PascalCase`로 쓰며 동사와 대상으로 실제 행동을 표현한다. `SetInfo`, `SetGame`, `ProcessData`처럼 무엇을 하는지 모호한 이름은 피한다.
- 클래스 이름으로 대상이 명확하면 `LocalSaveService.Load`, `CloudSaveChoiceView.Show`, `ObjectPool.Get`처럼 짧게 표현할 수 있다. 모든 메서드에 클래스 이름이나 동일한 접미사를 반복해서 붙이지 않는다.
- 이름 변경은 동작 변경과 구분한다. 이름을 맞추기 위해 반환형·접근 범위·데이터 구조·이벤트 순서를 임의로 바꾸지 않는다.

## 용도별 동사

| 용도 | 이름 형식 | 프로젝트 예시 |
| --- | --- | --- |
| 값 조회·반환 | `Get` + 대상 | `GetSkillSaveData`, `GetEquippedSkillIds` |
| 상태·보유·가능 여부 확인 | `Is`, `Are`, `Has`, `Can` + 조건 | `IsSameAccount`, `AreEqual`, `HasSaveData`, `CanUnlock` |
| 성공 여부를 반환하는 시도 | `Try` + 행동, 성공 여부는 `bool`로 반환 | `TrySubtractGold`, `TryUpgrade` |
| 값 지정 | `Set` + 대상 | `SetDropLevel`, `SetSpiritUpgradeLevels` |
| 계산 후 결과 반환 | `Calculate` + 대상 | `CalculateDamage` |
| 데이터·효과 적용 | `Apply` + 대상 | `ApplySaveData`, `ApplyDamage` |
| 초기화 | `Initialize` + 대상 | `InitializeGame`, `InitializeMonster` |
| 표시·숨김·표시 갱신 | `Show`, `Hide`, `Update` + 대상 | `ShowSkillSelectionPanel`, `Hide`, `UpdateGoldUI` |
| 연출·소리 재생·중단 | `Play`, `Stop` + 대상 | `PlaySkillAnimation`, `PlayCollection`, `StopIdleMotion` |
| 이벤트 수신 처리 | `Handle` + 발생한 일 | `HandleGoldDropped`, `HandleAttackUpgradeButtonClicked` |
| 작업 요청·알림 | `Request`, `Notify` + 대상 | `RequestManualAuthentication`, `RequestSave`, `Notify` |
| 코루틴 흐름 | 행동 + 대상 + `Routine` | `RunBossTimerRoutine`, `PrepareSaveDataRoutine` |

- 정산·등장·장착·발사처럼 게임에서 의미가 분명한 행동은 `SettleGold`, `SpawnMonster`, `UnequipSkill`, `Launch` 등 구체적인 동사를 사용한다.
- 버튼 연결이라고 모든 메서드가 이벤트 처리 전용인 것은 아니다. 클릭을 해석하는 메서드는 `Handle…Clicked`, 표시·요청 같은 독립 동작은 `Show…`, `Request…` 등 실제 역할로 표현한다.
- `Try`는 반환 규약을 나타낸다. 조건에 따라 동작하지 않는 `void` 메서드에는 성공 여부를 반환하는 것처럼 `Try`를 붙이지 않는다.
- 널리 쓰는 `UI`, `HP` 등의 약어는 문맥이 명확하면 유지할 수 있다. 새 이름에서는 불필요한 `Btn`, `Prob`, `Datas` 등을 피하고 `Button`, `Probability`, `Data`로 의미를 드러낸다. 단어로 읽는 `Id`의 복수형은 `Ids`로 쓴다.

## 비동기·외부 규약

- 호출자가 완료를 기다릴 수 있는 `Task`, `Task<T>` 등의 메서드에는 `Async` 접미사를 쓴다. 콜백으로 결과를 받는 요청은 `RequestLoad`, `RequestSave`처럼 표현하고, 코루틴은 `Routine`을 사용한다.
- Unity 메시지(`Awake`, `OnEnable`, `OnGUI` 등), 인터페이스 구현(`OnPointerDown`, `OnSpawnFromPool` 등), 오버라이드와 외부 SDK가 정한 이름은 해당 규약을 유지한다. 직접 작성한 일반 이벤트 수신 메서드는 `Handle…`을 사용한다.
- 이벤트 이름·직렬화 필드·저장 데이터 키는 메서드 작명 변경에 포함하지 않는다. 변경이 필요하면 별도로 호환성을 검토한다.

## 이름 변경 시 확인

- 선언뿐 아니라 일반 호출, 메서드 그룹, `nameof`, 이벤트 구독·해제를 함께 바꾼다. 같은 이름의 SDK 메서드나 다른 타입의 메서드를 단순 문자열 치환으로 변경하지 않는다.
- 씬·프리팹의 UnityEvent, 애니메이션 이벤트, 문자열 기반 호출·리플렉션 참조를 확인하고 필요한 참조를 함께 갱신한다. 씬·프리팹 수정은 [Unity 작업 가이드](UNITY_WORK_GUIDE.md)를 따른다.
- 변경한 메서드의 XML 설명을 현재 역할에 맞추고 [기능별 스크립트 맵](SCRIPT_MAP.md)을 갱신한다.
- 컴파일과 참조 검사를 수행하고, 실제 Unity 입력·애니메이션 이벤트 등 실행 검증을 하지 못한 범위는 결과에 명시한다.
