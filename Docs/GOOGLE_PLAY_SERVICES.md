# Google Play Games 연동 현황

**Slash Monster · GPGS v2 · 2026-12-04 기준**

> **현재 단계: SDK 파일 설치·Android 심볼 설정 완료 → 콘솔 설정·Editor 의존성 해결 대기**  
> 자동 인증과 랭킹 호출 코드는 작성했습니다. 실제 Android 연동은 아직 확인하지 않았습니다.

## 1. 진행 상태

| 기능 | 코드 상태 | 남은 작업 |
| --- | --- | --- |
| 자동 인증·실패 시 로컬 플레이 | 작성 완료 | SDK 설정·기기 확인 |
| 스테이지 점수 제출 | 기본 코드 완료 | 실제 ID·최고 기록 저장 |
| GPGS 기본 랭킹 화면 | 호출 함수 완료 | 게임 버튼 연결 |
| 로컬 JSON 저장 서비스 분리 | 완료 | 실행 확인 |
| 클라우드 저장·불러오기 | 예정 | 설계·구현 |
| 계정 변경·데이터 충돌 보호 | 예정 | 정책 결정·구현 |

**진행 순서:** 자동 인증 → 스테이지 랭킹 → 클라우드 저장  
**유물과 유물 랭킹:** 추후 구현 대상

## 2. 지금 해야 할 작업

### 먼저: SDK와 자동 인증 연결

- [x] 공식 GPGS Unity 플러그인 v2.3.0 파일 설치 (EDM4U 1.2.182 포함)
- [ ] Unity Editor에서 SDK 임포트·컴파일 및 Android 의존성 해결 확인
- [ ] Play Console에 앱·GPGS 프로젝트·테스트 계정 연결
- [ ] Android 패키지명·서명 인증서에 맞는 자격 증명 설정
- [ ] Unity GPGS Android Setup에 콘솔 리소스 반영
- [x] Android 스크립팅 심볼에 `GOOGLE_PLAY_GAMES` 추가 (`DOTWEEN` 유지)
- [x] GPGS 라이브러리 요구사항에 맞춰 Minimum API Level을 24(Android 7.0)로 변경
- [ ] Android 기기에서 인증 성공·실패·오프라인 실행 확인

### 다음: 스테이지 랭킹 완성

- [x] Play Console에 최고 스테이지 리더보드 생성 (사용자 제공 XML로 확인)
- [x] `GooglePlayManager._stageLeaderboardId`에 실제 ID 반영
- [ ] 게임 내 랭킹 버튼 연결
- [ ] 최고 도달 스테이지 영구 저장·복원
- [ ] 중복 제출 방지·실패 재시도

리더보드는 **큰 정수 값이 상위 기록**이 되도록 설정합니다. 서명 설정과 내부 테스트 배포 후 실제 점수 반영을 확인해야 합니다.

## 3. 폴더 구조

```text
Assets/Scripts/
├── Manager/
│   ├── GooglePlayManager.cs       인증과 랭킹 연결
│   ├── GameManager.cs             게임 초기화·오프라인 보상
│   ├── SaveManager.cs             저장 데이터 수집·저장 요청
│   └── StageManager.cs            스테이지 진행·변경 알림
├── Services/
│   ├── GooglePlay/
│   │   └── LeaderboardService.cs  랭킹 API 호출
│   └── Save/
│       ├── LocalSaveService.cs    로컬 파일 처리
│       └── CloudSaveService.cs    [생성 예정]
└── Data/
    └── SaveData.cs                저장 데이터 구조
```

## 4. 스크립트별 역할

### Google Play 연결

**[GooglePlayManager.cs](../Assets/Scripts/Manager/GooglePlayManager.cs)**

- 씬 로드 전에 자동 생성되고 씬 전환에도 유지됩니다.
- Android 자동 인증을 시작하고 `IsAuthenticated`에 결과를 보관합니다.
- `OnAuthenticationChanged` 이벤트로 인증 결과를 알립니다.
- 게임 초기화 후 스테이지 변경을 구독하고 세션 최고값을 랭킹 서비스에 전달합니다.
- `ShowHighestStageLeaderboard()`로 랭킹 화면 열기를 요청합니다.

**[LeaderboardService.cs](../Assets/Scripts/Services/GooglePlay/LeaderboardService.cs)**

- 인증 상태와 리더보드 ID를 검사합니다.
- `SubmitScore()`에서 GPGS 점수 제출 API를 호출합니다.
- `ShowLeaderboard()`에서 GPGS 기본 랭킹 화면을 엽니다.
- 제출 결과 콜백을 제공하지만 현재 매니저는 결과를 처리하지 않습니다.

### 저장 처리

**[SaveManager.cs](../Assets/Scripts/Manager/SaveManager.cs)**

- 게임 매니저들의 상태를 `SaveData`로 모읍니다.
- 로드·저장·복구·삭제를 `LocalSaveService`에 요청합니다.
- 게임 초기화 후 앱이 백그라운드로 가거나 종료될 때 저장합니다.

**[LocalSaveService.cs](../Assets/Scripts/Services/Save/LocalSaveService.cs)**

- `JsonUtility`로 JSON을 읽고 씁니다.
- `.tmp`에 기록·flush한 뒤 본 파일을 교체하고 `.bak`을 보존합니다.
- 본 파일 → 임시 파일 → 백업 순서로 복구 후보를 확인합니다.
- 복구 불가 본 파일은 `.corrupt`로 보존합니다.

**[SaveData.cs](../Assets/Scripts/Data/SaveData.cs)**

- 현재 스테이지·골드·강화 레벨·스킬 성장 및 장착 상태·저장 시각을 보관합니다.
- 최고 도달 스테이지와 계정·동기화 정보는 아직 없습니다.

**CloudSaveService.cs — 생성 예정**

- GPGS Saved Games 읽기·쓰기와 비동기 결과·충돌 처리를 담당할 예정입니다.
- 현재 파일과 클라우드 API 호출은 없습니다.

### 기존 게임 로직

| 스크립트 | 역할 |
| --- | --- |
| [GameManager.cs](../Assets/Scripts/Manager/GameManager.cs) | 저장 데이터 적용·스킬 UI 초기화·오프라인 보상 계산·게임 시작 |
| [StageManager.cs](../Assets/Scripts/Manager/StageManager.cs) | 현재 스테이지 관리·변경 이벤트 발생 |
| [ScoreManager.cs](../Assets/Scripts/Manager/ScoreManager.cs) | 골드 관리·저장 데이터에 오프라인 보상 반영 |

## 5. 현재 실행 흐름

**인증과 랭킹**

```text
GooglePlayManager 자동 생성
  → 자동 인증 시도 + 게임 초기화 대기
  → 인증과 게임 초기화가 모두 완료되면 점수 제출
  → 이후 스테이지 변경 시 세션 최고값 제출
```

**로컬 게임 시작**

```text
GameManager → SaveManager → LocalSaveService
  → 로컬 데이터 로드·적용
  → 오프라인 보상 계산
  → 게임 시작
```

인증 실패 시에도 로컬 게임은 계속 진행합니다. `GOOGLE_PLAY_GAMES` 심볼이 없으면 GPGS API 코드는 컴파일 대상에서 제외됩니다.

## 6. 남은 구현

### 인증·랭킹 보완

- [ ] 수동 재인증과 인증 상태 UI
- [ ] 앱 복귀 시 인증 상태 확인·씬 재진입 시 이벤트 구독 관리
- [ ] 최고 기록 저장 시점·기존 저장 데이터 이전 처리
- [ ] 제출 중 새 기록 대기·실패 재시도·계정 변경 시 대기 기록 처리

> **현재 최고 기록은 세션 동안만 유지됩니다.**  
> `_highestStageToSubmit`은 재실행 시 저장된 현재 스테이지에서 시작합니다. 과거 최고 기록은 현재 데이터만으로 복원할 수 없습니다.

현재는 모든 스테이지 변경 이벤트에서 같은 최고값이 반복 제출될 수 있습니다. 로컬 저장도 스테이지 변경마다 실행되지는 않습니다.

### 클라우드 저장 도입

- [ ] Play Console Saved Games 활성화·`CloudSaveService` 구현
- [ ] 저장 버전·계정 소유자·동기화 기준 정의 및 기존 JSON 이전
- [ ] 계정별 로컬 데이터 보존·다른 계정으로 자동 업로드 방지
- [ ] 최초 연결 시 기존 로컬 진행을 계정에 연결하는 정책 결정
- [ ] 로컬·클라우드 데이터 검증·충돌 해결 절차
- [ ] 응답 제한 시간·늦게 도착한 응답 적용 방지
- [ ] 비동기 저장 중복 방지·최신 요청 대기 처리

**클라우드 도입 후 초기화 순서**

```text
최종 저장 데이터 확정 → 게임 상태 적용 → 오프라인 보상 계산 → 게임 시작
```

저장 시각이나 최고 스테이지만으로 전체 데이터를 덮어쓰지 않도록 설계해야 합니다. 로컬 저장 성공과 클라우드 쓰기 성공을 구분하고, 앱 종료 시 네트워크 저장 완료에만 의존하지 않아야 합니다.

## 7. 랭킹 버튼 연결

### 콘솔 설정 후 필요한 정보

사용자가 제공한 XML에서 앱 ID `179841273465`, 패키지명 `com.diplegames.slashmonster`, 최고 스테이지 리더보드 ID `CgkI-ZyA-50FEAIQAQ`를 확인했습니다. Android 패키지명과 코드의 리더보드 ID를 반영했습니다.

Unity Editor에서는 Android 대상 전환 후 `Window > Google Play Games > Setup > Android setup...`에 콘솔 리소스를 반영하고, `Assets > External Dependency Manager > Android Resolver > Force Resolve`로 의존성을 확인합니다. 메뉴를 사용할 수 있는지는 SDK 임포트·컴파일 이후 확인해야 합니다.

앱 ID와 인증용 리소스는 Unity Android Setup에서 XML을 붙여 넣고 Setup을 실행해야 반영됩니다. 현재 생성된 AndroidManifest의 앱 ID와 PlayGamesSettings의 앱 ID는 비어 있으므로, 이 단계 전에는 인증 설정이 완료된 상태가 아닙니다. XML을 붙여 넣을 때 메시지에 표시된 태그 앞뒤의 역슬래시(`\`)는 제거해야 합니다.

### UI 연결

UI 스크립트에서 다음 함수를 호출합니다.

```csharp
GooglePlayManager.Instance.ShowHighestStageLeaderboard();
```

매니저는 런타임에 생성되므로 씬의 Inspector에서 직접 참조할 수 없습니다.

## 8. 검증 목록

사용자 빌드 로그에서 `play-services-games-v2:22.1.0`의 최소 API 24 요구와 프로젝트 API 23 설정이 충돌해 Manifest 병합이 실패한 것을 확인했습니다. 프로젝트 최소 API를 24로 수정했으며, 수정 후 재빌드는 아직 확인하지 않았습니다. Android 6.0(API 23)은 지원 범위에서 제외됩니다. Java deprecated API 메시지는 이 빌드 실패의 직접 원인이 아닙니다.

**확인한 내용:** 코드 역할과 호출 흐름  
**미검증:** Unity 컴파일·Editor Play·Device Simulator·Android 실기기 실행

- [ ] 인증 성공·취소·실패·오프라인 플레이 후 재접속
- [ ] 점수 제출·랭킹 표시·제출 실패·연속 요청
- [ ] 보스 실패·재실행 후 최고 기록 유지
- [ ] 첫 실행·기존 데이터·손상 파일·백업 복구
- [ ] 계정 변경 시 이전 계정 데이터·점수 유입 방지
- [ ] 클라우드 도입 후 두 기기 충돌·저장 중 종료·보상 중복 방지

## 공식 참고 문서

- [GPGS Unity 플러그인](https://github.com/playgameservices/play-games-plugin-for-unity/releases)
- [인증 설정](https://developer.android.com/games/pgs/unity/unity-start) · [리더보드](https://developer.android.com/games/pgs/unity/leaderboards)
- [Saved Games](https://developer.android.com/games/pgs/unity/saved-games) · [Play Console](https://developer.android.com/games/pgs/console/setup)
