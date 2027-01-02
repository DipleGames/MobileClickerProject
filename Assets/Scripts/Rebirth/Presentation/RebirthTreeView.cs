using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>네 가지 각인 노드와 선택한 각인의 비용, 효과를 표시한다.</summary>
[Serializable]
internal sealed class RebirthTreeView
{
    [Serializable]
    private sealed class Node
    {
        public Imprint type; // 저장할 각인 종류다.
        public Button button; // 해당 각인 설명을 선택한다.
        public TMP_Text label; // 가지 끝의 영구 강화 레벨이다.
        public GameObject highlight; // 현재 선택한 가지의 테두리다.
        public string title; // 상세 정보에 표시할 각인 이름이다.
        public string stat; // 추가 레벨을 적용할 스탯 이름이다.
    }

    [SerializeField] private Node[] _nodes; // 검, 치명, 마력, 정령의 가지다.
    [SerializeField] private Button _soul; // 영혼의 각인 설명으로 돌아간다.
    [SerializeField] private TMP_Text _summary; // 환생 횟수와 남은 분배 포인트다.
    [SerializeField] private TMP_Text _soulLevel; // 중앙의 영혼 각인 레벨이다.
    [SerializeField] private TMP_Text _detailTitle; // 선택한 각인의 이름과 레벨이다.
    [SerializeField] private TMP_Text _description; // 해당 각인을 올렸을 때의 효과다.
    [SerializeField] private TMP_Text _value; // 영혼석 경험치나 영구 레벨 전후 비교다.
    [SerializeField] private Button _upgrade; // 선택한 개별 각인을 한 단계 올린다.
    [SerializeField] private TMP_Text _price; // 다음 한 단계의 포인트 비용이다.
    private Node _selected; // 선택한 가지가 없으면 영혼의 각인을 표시한다.
    private RebirthService _service; // 현재 전투에서 확정된 각인과 투자 요청을 담당한다.

    /// <summary>프리팹 안의 노드 선택과 구매 버튼을 최초 한 번 연결한다.</summary>
    internal void Bind(RebirthService service)
    {
        _service = service;
        foreach (Node node in _nodes)
        {
            node.button.onClick.AddListener(() => SelectNode(node));
        }
        _soul.onClick.AddListener(ShowSoul);
        _upgrade.onClick.AddListener(HandleUpgradeClicked);
    }

    /// <summary>저장이 가능할 때 현재 분배 포인트로 강화할 수 있는 각인이 있는지 확인한다.</summary>
    internal bool CanUpgradeAnyImprint(RebirthProgress progress)
    {
        long points = progress.Points;
        if (points == 0 || _service.SaveBlockMessage != null)
        {
            return false;
        }

        foreach (Node node in _nodes)
        {
            if (points >= progress.GetCost(node.type))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>중앙 각인에서 현재 최종 피해와 다음 레벨에 필요한 영혼석을 보여 준다.</summary>
    internal void ShowSoul()
    {
        SelectNode(null);
    }

    /// <summary>저장 상태가 바뀌어도 현재 보고 있는 각인을 유지해 표시와 강화 가능 여부를 갱신한다.</summary>
    internal void RefreshSelection()
    {
        SelectNode(_selected);
    }

    /// <summary>포인트와 각인 레벨을 갱신하고 선택한 각인의 효과와 비용 또는 저장 제한 사유를 표시한다.</summary>
    private void SelectNode(Node selected)
    {
        _selected = selected;
        RebirthProgress progress = _service.Progress;
        _summary.text = $"환생  <color=#FFCD70>{progress.count}회</color>       " +
            $"분배 포인트  <color=#82F5FF>{progress.Points}</color>";
        _soulLevel.text = $"Lv.{progress.Level}";

        foreach (Node node in _nodes)
        {
            int level = progress.GetLevel(node.type);
            node.label.text = level == 0 ? "미획득" : $"Lv.{level}";
            node.highlight.SetActive(node == selected);
        }

        // 중앙 각인은 영혼석으로 자동 성장하므로 포인트를 직접 쓸 수 없다.
        if (selected == null)
        {
            _detailTitle.text = $"영혼의 각인   Lv.{progress.Level}";
            _description.text = $"용사 · 스킬 · 정령 최종 데미지 +{progress.BonusPercent:#,0.##}%  (직전 생 최고 {progress.bestStage}층)";
            _value.text = $"영혼석   {progress.Stones:N0} / {progress.RequiredStones:N0}";
            _price.text = "각인 선택";
            _upgrade.interactable = false;
            return;
        }

        // 개별 각인은 첫 투자부터 영구 레벨을 부여한다.
        int currentLevel = progress.GetLevel(selected.type);
        string levelText = currentLevel == 0 ? "미획득" : $"Lv.{currentLevel}";
        _detailTitle.text = $"{selected.title}   {levelText}";
        _description.text = _service.SaveBlockMessage ?? $"{selected.stat} 강화 레벨을 영구적으로 더한다.";
        _value.text = $"추가 레벨   +{currentLevel}   →   <color=#77FFDC>+{currentLevel + 1}</color>";

        int cost = progress.GetCost(selected.type);
        _price.text = $"강화   {cost} 포인트";
        _upgrade.interactable = progress.Points >= cost && _service.SaveBlockMessage == null;
    }

    /// <summary>투자가 막히면 저장 상태를 안내하고 성공하면 선택한 가지의 단계를 갱신한다.</summary>
    private void HandleUpgradeClicked()
    {
        if (_selected == null)
        {
            return;
        }

        if (!_service.TryUpgrade(_selected.type))
        {
            _description.text = _service.SaveBlockMessage ?? "저장하지 못했습니다. 기존 포인트가 유지됩니다.";
            return;
        }

        RefreshSelection();
        AudioManager.Instance.PlaySoundEffect(SoundEffectId.SkillEquip);
    }
}
