using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>도감에서 보유 효과 합계를 보여 주고 선택한 능력치로 목록을 좁힌다.</summary>
public sealed class ArtifactEffectPanel : MonoBehaviour
{
    [Serializable]
    private struct Row
    {
        public ArtifactEffectType type; // 도감에서 찾을 효과 종류다.
        public Button button; // 해당 효과의 유물 목록을 연다.
        public TMP_Text label; // 도감과 같은 능력치 이름을 사용한다.
        public TMP_Text value; // 현재 보유한 유물의 합계만 표시한다.
    }

    [SerializeField] private Button _close; // 원래 보던 도감 위치로 돌아간다.
    [SerializeField] private Row[] _rows; // 전투, 스킬, 성장 순서로 배치한 행이다.

    /// <summary>도감 초기화 시 각 행과 닫기 동작을 한 번만 연결한다.</summary>
    internal void Initialize(Action<ArtifactEffectType> select)
    {
        _close.onClick.AddListener(Hide);
        foreach (Row row in _rows)
        {
            ArtifactEffectType type = row.type;
            row.label.text = ArtifactText.GetEffectName(type);
            row.button.onClick.AddListener(() => select(type));
        }
    }

    /// <summary>도감의 확장 상태와 무관하게 같은 높이와 하단 위치를 유지한다.</summary>
    internal void SetOffset(float lift, float height)
    {
        RectTransform area = (RectTransform)transform;
        area.anchorMin = new Vector2(0f, -lift);
        area.anchorMax = new Vector2(1f, 1f + height - lift);
    }

    /// <summary>전투에 사용 중인 합계의 표시 단위를 도감과 맞춘다.</summary>
    internal void UpdateValues(ArtifactEffectSummary summary)
    {
        foreach (Row row in _rows)
        {
            row.value.text = ArtifactText.FormatBonus(row.type, summary.GetBonus(row.type));
        }
    }

    /// <summary>도감의 선택과 스크롤은 그대로 두고 합계 화면만 닫는다.</summary>
    internal void Hide()
    {
        gameObject.SetActive(false);
    }
}
