using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ArtifactView : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private ArtifactGallery _gallery; // 접힌 도감과 펼친 도감의 선택 및 목록을 공유한다.
    [SerializeField] private ArtifactUnlockPopup _artifactUnlockPopup; // 아티팩트 해금 시 나타나는 팝업 창이다.
    private ArtifactManager _artifactManager; // 구독 중인 유물 매니저다.
    private readonly Queue<int> _pendingUnlocks = new(); // 팝업을 아직 보여 주지 않은 유물의 해금 순서다.
    private Coroutine _unlockRoutine; // 보스 결과 안내와 이전 팝업이 끝날 때까지 기다리는 표시 작업이다.


    /// <summary>
    /// 유물 초기화와 도감 표시 갱신, 발견 팝업을 구독한다.
    /// </summary>
    private void Awake()
    {
        _artifactManager = ArtifactManager.Instance;

        if (_artifactManager != null)
        {
            _artifactManager.OnArtifactsInitialized += CreateArtifactSlots;
            _artifactManager.OnArtifactChanged += RefreshCollection;
            _artifactManager.OnArtifactUnlocked += QueueArtifactUnlock;
        }
    }

    /// <summary>
    /// 유물 초기화와 도감 표시 갱신, 발견 팝업의 구독을 해제한다.
    /// </summary>
    private void OnDestroy()
    {
        if (_artifactManager != null)
        {
            _artifactManager.OnArtifactsInitialized -= CreateArtifactSlots;
            _artifactManager.OnArtifactChanged -= RefreshCollection;
            _artifactManager.OnArtifactUnlocked -= QueueArtifactUnlock;
        }
    }

    /// <summary>처치와 단계 이동으로 동시에 해금된 유물도 발견 순서대로 알린다.</summary>
    private void QueueArtifactUnlock(int artifactId)
    {
        _pendingUnlocks.Enqueue(artifactId);
        if (_unlockRoutine == null)
        {
            _unlockRoutine = StartCoroutine(ShowPendingUnlocksRoutine());
        }
    }

    /// <summary>던전·보스와 콘텐츠 해금 연출이 끝난 뒤 발견한 유물을 하나씩 보여 준다.</summary>
    private IEnumerator ShowPendingUnlocksRoutine()
    {
        // 처치 집계는 승리 상태 진입보다, 단계 도달 집계는 명패 표시보다 먼저 호출된다.
        yield return null;
        StageManager stage = StageManager.Instance;
        while (_pendingUnlocks.Count > 0)
        {
            bool inBattle = stage != null && (stage.IsInDungeon || stage.IsLayerBoss || stage.IsPresentingBossResult ||
                (!stage.IsAtLayerGate && stage.CurrentMonster.currentMonsterData?.isBoss == true));
            if (inBattle || _artifactUnlockPopup.Overlay.activeSelf || HUDManager.Instance.ContentUnlocks.IsPlaying)
            {
                yield return null;
                continue;
            }

            ShowArtifactUnlockPopup(_pendingUnlocks.Dequeue());
        }
        _unlockRoutine = null;
    }

    /// <summary>해금이 확인된 유물 설정을 발견 팝업에 전달하고 효과음을 재생한다.</summary>
    private void ShowArtifactUnlockPopup(int artifactId)
    {
        if (!_artifactManager.Artifacts.TryGetValue(artifactId, out ArtifactRuntime artifact) || !artifact.IsUnlocked)
        {
            return;
        }

        _artifactUnlockPopup.SetArtifactUnlockPopup(artifact.Config);
        _gallery.FocusArtifact(artifactId);
        _artifactUnlockPopup.Open();
        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.ArtifactUnlock);
    }

    /// <summary>유물 변경 이벤트가 발생할 때 전투에 반영된 합계를 도감으로 전달한다.</summary>
    private void RefreshCollection()
    {
        _gallery.RefreshCollection(_artifactManager.EffectSummary);
    }

    /// <summary>카탈로그 순서대로 도감을 초기화하고 프로필의 첫 선택을 정한다.</summary>
    private void CreateArtifactSlots()
    {
        _gallery.InitializeCollection(_artifactManager.Artifacts.Values);
    }
}
