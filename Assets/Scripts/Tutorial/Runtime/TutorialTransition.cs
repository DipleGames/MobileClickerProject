using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>로비의 일회성 입장 정보와 훈련 결과 저장, 명패를 유지하는 씬 전환을 담당한다.</summary>
[Serializable]
internal sealed class TutorialTransition
{
    private const string LobbyScene = "Lobby"; // 단독 실행과 저장 실패 시 복귀할 씬
    private static LocalSaveService _incomingProfile; // 다음 훈련장에 한 번만 넘길 저장 대상
    private static string _incomingScene; // 로비가 지정한 실전 씬
    private LocalSaveService _profile; // 이번 입장에서 선택한 프로필
    private string _nextScene; // 훈련 종료 후 열 씬
    [SerializeField] private CanvasGroup _cover; // 다음 씬의 첫 화면까지 유지하는 입력 덮개
    [SerializeField] private Canvas _canvas; // 명패를 훈련장 배율로 표시할 전환 캔버스

    /// <summary>도메인 재로드 없이 플레이를 다시 시작해도 중단된 입장 정보를 사용하지 않는다.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearEntry()
    {
        _incomingProfile = null;
        _incomingScene = null;
    }

    /// <summary>로비에서 입장한 경우에만 실전 목적지와 프로필을 전달한다.</summary>
    internal static void EnterFromLobby(LocalSaveService profile, string nextScene)
    {
        _incomingProfile = profile;
        _incomingScene = nextScene;
        SceneManager.LoadSceneAsync("TutorialScene");
    }

    /// <summary>입장 정보를 한 번만 소비한다. 단독 실행은 실제 저장 없이 로비로 복귀한다.</summary>
    internal void ConsumeEntry()
    {
        _profile = _incomingProfile;
        _nextScene = _profile == null ? LobbyScene : _incomingScene;
        ClearEntry();
    }

    /// <summary>명패를 먼저 그린 뒤 결과를 저장하고 다음 씬의 첫 화면 위에서 걷어낸다.</summary>
    internal IEnumerator LeaveRoutine(TutorialProgress result, TutorialView view, TutorialCatalog catalog)
    {
        bool completed = result == TutorialProgress.Completed;
        TutorialStepDefinition finish = catalog.GetStep(TutorialStep.Finish);
        string title = _nextScene == LobbyScene ? "로비 복귀" : finish.message;
        view.Show(finish, null, title, completed ? catalog.Completed : "훈련 건너뛰기");
        if (completed)
        {
            AudioManager.Instance?.PlaySoundEffect(SoundEffectId.ArtifactUnlock);
        }
        float duration = completed ? finish.seconds : 0.65f;
        float elapsed = 0f;
        // 첫 프레임을 그리기 전에 저장이나 씬 로딩이 시작되지 않도록 한다.
        while (elapsed < duration * 0.4f)
        {
            view.AnimateFinish(elapsed / duration);
            yield return null;
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
        }
        view.AnimateFinish(1f);
        if (_profile != null && !SaveManager.Instance.TrySaveTutorialResult(_profile, result))
        {
            view.ShowSaveFailure();
            view.SkipButton.onClick.AddListener(ReturnToLobby);
            yield break;
        }

        AsyncOperation loading = SceneManager.LoadSceneAsync(_nextScene);
        loading.allowSceneActivation = false;
        while (elapsed < duration || loading.progress < 0.9f)
        {
            yield return null;
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
        }
        KeepTitleDuringLoad(view.transform);
        yield return null;
        loading.allowSceneActivation = true;
        yield return loading;
        // 새 씬의 Start와 첫 HUD 배치가 끝난 다음 프레임부터 입력 덮개를 걷는다.
        yield return null;
        for (float t = 0f; t < 0.32f; t += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f))
        {
            _cover.alpha = 1f - Mathf.SmoothStep(0f, 1f, t / 0.32f);
            yield return null;
        }
        UnityEngine.Object.Destroy(_cover.gameObject);
    }

    /// <summary>명패가 포함된 안내 프리팹만 전환 캔버스에 옮겨 이전 씬의 해제를 허용한다.</summary>
    private void KeepTitleDuringLoad(Transform guide)
    {
        float scale = guide.GetComponentInParent<Canvas>().scaleFactor;
        _cover.gameObject.SetActive(true);
        _canvas.scaleFactor = scale;
        UnityEngine.Object.DontDestroyOnLoad(_cover.gameObject);
        guide.SetParent(_cover.transform, false);
    }

    /// <summary>결과를 저장하지 못한 경우 계정 선택이 가능한 로비를 다시 연다.</summary>
    private static void ReturnToLobby()
    {
        SceneManager.LoadSceneAsync(LobbyScene);
    }
}
