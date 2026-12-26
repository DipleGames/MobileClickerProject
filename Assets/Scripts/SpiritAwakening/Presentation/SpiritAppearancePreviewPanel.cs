using UnityEngine;
using UnityEngine.UI;

/// <summary>개발 중 각성 패널에서 전투 정령의 외형만 바꿔 본다.</summary>
public sealed class SpiritAppearancePreviewPanel : MonoBehaviour
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    [SerializeField] private GameObject _placeholder; // 미리보기를 닫으면 복원할 실제 성장 화면이다.
    [SerializeField] private GameObject _preview; // 단계별 미리보기 버튼을 배치한 영역이다.
    [SerializeField] private SpiritAppearanceConfig _config; // 단계별 전투 모습과 크기를 제공한다.
    [SerializeField] private SpiritAppearanceView _spirit; // 현재 전투 씬의 정령이다.
    [SerializeField] private Button[] _stageButtons; // 기본 외형 버튼과 1~10단계 버튼 순서다.

    /// <summary>실제 성장 화면을 기본으로 유지하고 개발용 미리보기 버튼만 연결한다.</summary>
    private void Awake()
    {
        for (int i = 0; i < _stageButtons.Length; i++)
        {
            int stage = i;
            _stageButtons[i].onClick.AddListener(() => PreviewAppearance(stage));
        }
    }

    /// <summary>플레이 중 인스펙터에서만 실사용 화면과 개발용 외형 선택 화면을 전환한다.</summary>
    [ContextMenu("외형 미리보기 전환")]
    private void TogglePreview()
    {
        if (!Application.isPlaying || !isActiveAndEnabled)
        {
            return;
        }

        if (_preview.activeSelf)
        {
            ClosePreview();
            return;
        }

        _placeholder.SetActive(false);
        _preview.SetActive(true);
        PreviewAppearance(GameManager.Instance.Awakening.CurrentGrade);
    }

    /// <summary>탭을 떠나면 임시로 선택한 외형이 전투에 남지 않게 한다.</summary>
    private void OnDisable()
    {
        if (_preview.activeSelf)
        {
            ClosePreview();
        }
    }

    /// <summary>각성 화면으로 돌아가며 저장된 실제 단계의 전투 외형을 복원한다.</summary>
    private void ClosePreview()
    {
        _preview.SetActive(false);
        _placeholder.SetActive(true);
        if (GameManager.Instance != null)
        {
            GameManager.Instance.Awakening.ApplyCurrentAppearance();
        }
    }

    /// <summary>선택한 외형을 적용하고 해당 버튼만 선택 상태의 스프라이트로 표시한다.</summary>
    private void PreviewAppearance(int stage)
    {
        SpiritAppearance appearance = _config.GetAppearance(stage);
        if (appearance == null || appearance.Controller == null)
        {
            return;
        }

        _spirit.ApplyAppearance(appearance);
        for (int i = 0; i < _stageButtons.Length; i++)
        {
            _stageButtons[i].interactable = i != stage;
        }
    }
#endif
}
