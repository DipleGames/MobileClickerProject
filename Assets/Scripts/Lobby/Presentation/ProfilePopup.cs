using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>현재 계정의 이름, 최고 스테이지, 재련 단계, 탭 데미지와 전투력을 표시한다.</summary>
public sealed class ProfilePopup : Popup
{
    [SerializeField] private Button _openButton; // 로비 왼쪽 위의 프로필 전체가 열기 버튼이다.
    [SerializeField] private Button _backdrop; // 패널 바깥을 눌러 닫는 버튼이다.
    [SerializeField] private Button _closeButton; // 하단 닫기 버튼이다.
    [SerializeField] private TMP_Text _playerName; // 상단 프로필과 같은 계정명 또는 게스트 표시다.
    [SerializeField] private TMP_Text _highestStage; // 복귀 지점과 유물 기록 중 더 높은 스테이지다.
    [SerializeField] private TMP_Text _refinementLevel; // 현재 재련 단계다.
    [SerializeField] private TMP_Text _tapDamage; // 전투 HUD와 같은 기본 탭 피해다.
    [SerializeField] private TMP_Text _combatPower; // 선택된 저장본의 30초 평균 전투력이다.
    private LobbyProgress _progress; // 팝업을 열 때 축복 만료를 반영할 현재 용사 스탯이다.

    private SaveData _profile; // 로비에서 저장 선택을 마친 최신 진행 데이터다.

    /// <summary>로비 프로필 카드와 상세 창의 닫기 입력을 연결한다.</summary>
    private void OnEnable()
    {
        _openButton.onClick.AddListener(Open);
        _backdrop.onClick.AddListener(Close);
        _closeButton.onClick.AddListener(Close);
        _openButton.interactable = _profile != null;
    }

    /// <summary>로비를 떠날 때 버튼 구독을 해제하고 프로필을 닫는다.</summary>
    private void OnDisable()
    {
        _openButton.onClick.RemoveListener(Open);
        _backdrop.onClick.RemoveListener(Close);
        _closeButton.onClick.RemoveListener(Close);
        if (overlay.activeSelf)
        {
            Close();
        }
    }

    /// <summary>선택한 계정의 진행을 갱신하고 계정 전환 중에는 상세 창을 닫는다.</summary>
    internal void SetProfile(string displayName, SaveData data, LobbyProgress progress)
    {
        _profile = data;
        _progress = progress;
        _openButton.interactable = data != null;
        _playerName.text = data == null ? string.Empty : displayName;
        if (!overlay.activeSelf)
        {
            return;
        }
        if (data == null)
        {
            Close();
            return;
        }
        UpdateDisplay();
    }

    /// <summary>로비 프로필을 누르면 선택된 계정의 기록과 기본 탭 데미지를 보여준다.</summary>
    public override void Open()
    {
        if (_profile == null || overlay.activeSelf)
        {
            return;
        }
        base.Open();
        UpdateDisplay();
    }

    /// <summary>저장본의 전투력과 진행 기록을 표시하고 공격력 축복 만료 시 탭 데미지만 다시 계산한다.</summary>
    private void UpdateDisplay()
    {
        int stage = _profile.GetHighestReachedStage();
        _highestStage.text = stage > 0 ? stage.ToString("N0") : "-";
        _refinementLevel.text = $"+{_profile.refinementLevel}";
        _tapDamage.text = NumberFormatter.Format(_progress.CalculateTapDamage());
        _combatPower.text = NumberFormatter.FormatUpgradeValue(_progress.CombatPower);
        CancelInvoke(nameof(UpdateDisplay));
        double remaining = _progress.AttackBuffSeconds;
        if (remaining > 0 && Application.isPlaying)
        {
            Invoke(nameof(UpdateDisplay), (float)remaining + 0.05f);
        }
    }

    /// <summary>창을 닫으면 이전 프로필의 축복 만료 예약도 해제한다.</summary>
    public override void Close()
    {
        CancelInvoke(nameof(UpdateDisplay));
        base.Close();
    }
}
