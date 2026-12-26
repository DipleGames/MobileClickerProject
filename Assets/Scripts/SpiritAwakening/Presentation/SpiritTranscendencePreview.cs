using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>성소에서 즉시 교체되는 세 효과와 선택한 슬롯의 증폭을 표시한다.</summary>
public sealed class SpiritTranscendencePreview : MonoBehaviour
{
    [Serializable]
    private sealed class Slot
    {
        [SerializeField] private Button _button; // 슬롯의 펼침과 접기를 전환하는 영역이다.
        [SerializeField] private GameObject _closed; // 접힌 슬롯에만 보이는 기본 프레임이다.
        [SerializeField] private GameObject _highlight; // 증폭 대상 한 곳에만 켜는 테두리다.
        [SerializeField] private RectTransform _header; // 접었을 때 슬롯 전체를 채우는 이름과 아이콘 영역이다.
        [SerializeField] private Image _icon; // 설정에 연결된 효과 아이콘이다.
        [SerializeField] private RectTransform _arrow; // 펼침 여부에 따라 방향이 바뀌는 화살표다.
        [SerializeField] private GameObject _detail; // 선택한 슬롯에서만 보이는 본문과 수치 영역이다.
        [SerializeField] private ScrollRect _scroll; // 설명이 길어질 때 본문만 세로로 이동한다.
        [SerializeField] private TMP_Text _description; // 효과의 실제 발동 조건과 사용 방법이다.
        [SerializeField] private TMP_Text _statLabel; // 증폭되는 피해 종류와 비율의 기준이다.
        [SerializeField] private TMP_Text _name; // 현재 적용 중인 효과 이름이다.
        [SerializeField] private TMP_Text _value; // 현재와 다음 증폭 성공 수치를 함께 표시한다.
        [SerializeField] private TMP_Text _level; // 선택 전에도 보이는 증폭 단계다.

        private Vector2 _position; // 연출 전의 레벨 글자 위치다.
        private Color _color; // 연출 전의 레벨 글자 색상이다.
        private Vector3 _scale; // 연출 전의 레벨 글자 크기다.

        /// <summary>씬에서 지정한 글자 모양을 보존하고 카드 입력을 연결한다.</summary>
        public void Initialize(UnityEngine.Events.UnityAction select)
        {
            _position = _level.rectTransform.anchoredPosition;
            _color = _level.color;
            _scale = _level.rectTransform.localScale;
            _button.onClick.AddListener(select);
        }

        /// <summary>메뉴가 닫히거나 다음 증폭이 시작돼도 레벨 표시를 원래 모습으로 복원한다.</summary>
        public void ResetResult()
        {
            if (_level != null)
            {
                _level.rectTransform.anchoredPosition = _position;
                _level.rectTransform.localScale = _scale;
                _level.color = _color;
            }
        }

        /// <summary>선택한 슬롯만 넓히고 본문이 바뀌거나 다시 펼칠 때 스크롤을 처음으로 돌린다.</summary>
        public void Show(SpiritOptionDisplay slot, int index, int selection, bool available)
        {
            bool equipped = available && slot.Config != null;
            bool selected = equipped && index == selection;
            ArrangeSlot(index, selection);
            _name.text = slot.Name;
            _icon.sprite = equipped ? slot.Config.Icon : null;
            _icon.enabled = _icon.sprite != null;
            _level.text = equipped ? $"Lv.{slot.Level}" : string.Empty;
            _button.interactable = equipped;
            _arrow.gameObject.SetActive(equipped);
            _arrow.localRotation = selected ? Quaternion.Euler(0f, 0f, 180f) : Quaternion.identity;
            _closed.SetActive(!selected);
            _highlight.SetActive(selected);
            if (!selected)
            {
                _detail.SetActive(false);
                return;
            }

            string description = slot.Config.Description;
            if (!_detail.activeSelf || _description.text != description)
            {
                _description.text = description;
                _scroll.StopMovement();
                _scroll.content.anchoredPosition = Vector2.zero;
            }
            _statLabel.text = slot.GetStatLabel();
            _value.text = slot.GetComparison();
            _detail.SetActive(true);
        }

        /// <summary>세 슬롯과 두 간격의 전체 높이를 유지하고 펼친 슬롯 안에만 설명 공간을 확보한다.</summary>
        private void ArrangeSlot(int index, int selection)
        {
            const float gap = 0.041f;
            const float expanded = 0.54f;
            float available = 1f - gap * 2f;
            float folded = selection < 0 ? available / 3f : (available - expanded) / 2f;
            float top = 1f - index * (folded + gap);
            if (selection >= 0 && index > selection)
            {
                top -= expanded - folded;
            }
            bool open = index == selection;
            RectTransform row = (RectTransform)_button.transform;
            row.anchorMin = new Vector2(0f, top - (open ? expanded : folded));
            row.anchorMax = new Vector2(1f, top);
            _header.anchorMin = new Vector2(0f, open ? 0.6f : 0f);
        }

        /// <summary>성공 시 새 레벨을 밝게 키우고 실패 시 같은 레벨을 짧게 흔든 후 원래 모습으로 되돌린다.</summary>
        public IEnumerator PlayResult(bool success)
        {
            RectTransform label = _level.rectTransform;
            _level.color = success ? new Color32(129, 255, 213, 255) : new Color32(255, 131, 112, 255);
            float duration = success ? 0.42f : 0.3f;
            for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
            {
                float t = time / duration;
                if (success)
                {
                    label.localScale = _scale * (1f + 0.26f * Mathf.Sin(Mathf.PI * t));
                }
                else
                {
                    label.anchoredPosition = _position + Vector2.right * (7f * Mathf.Sin(6f * Mathf.PI * t) * (1f - t));
                }
                yield return null;
            }
            ResetResult();
        }
    }

    [SerializeField] private TMP_Text _title; // 각성 화면과 공유하는 상단 제목이다.
    [SerializeField] private GameObject _growthCount; // 초월 화면에서 가릴 먹이 수량이다.
    [SerializeField] private Slot[] _slots; // 첫 보조 효과, 고유 능력, 두 번째 보조 효과 순서다.
    [SerializeField] private RectTransform _ring; // 각성과 초월이 공유하는 실제 정령과 성장 고리다.
    [SerializeField] private RectTransform _ringTarget; // 초월에서만 사용할 정령의 중심과 높이다.
    [SerializeField] private TMP_Text _comparison; // 저장 실패 시에만 표시하는 오류 문구다.
    private Vector2 _ringMin; // 각성 화면의 원래 하단 앵커다.
    private Vector2 _ringMax; // 각성 화면의 원래 상단 앵커다.
    [SerializeField] private Button _change; // 최초 뽑기와 전체 다시 뽑기를 담당한다.
    [SerializeField] private Button _accept; // 직접 선택한 슬롯의 증폭만 담당한다.
    [SerializeField] private GameObject _rollLabel; // 다시 뽑기 문구와 정수 비용이다.
    [SerializeField] private GameObject _changeLabel; // 첫 뽑기의 무료 표시다.
    [SerializeField] private TMP_Text _rollCost; // 다시 뽑기의 정수 비용이다.
    [SerializeField] private TMP_Text _amplifyCost; // 선택 슬롯 한 번의 증폭 비용이다.
    [SerializeField] private TMP_Text _amplifyAction; // 시도 전에 항상 보이는 성공률이다.
    [SerializeField] private AudioClip _rollSound; // 첫 뽑기와 다시 뽑기의 조합 교체음이다.
    [SerializeField] private AudioClip _amplifySuccessSound; // 선택 슬롯의 단계가 오를 때 재생한다.
    [SerializeField] private AudioClip _amplifyFailSound; // 확률 판정으로 단계가 유지될 때 재생한다.

    private SpiritAwakeningManager _awakening; // 현재 프로필의 초월 진행과 저장을 담당한다.
    private int _selected = -1; // 직접 선택하기 전까지 증폭을 잠근다.
    private string _growthTitle; // 초월 화면을 닫을 때 복원할 각성 제목이다.
    private Slot _animating; // 새 증폭이나 화면 종료 시 원복할 슬롯이다.
    private float _nextActionTime; // 한 번의 연속 입력으로 정수가 중복 소모되는 것을 막는다.

    /// <summary>다시 뽑기와 증폭 버튼, 슬롯 선택을 한 번만 연결한다.</summary>
    private void Awake()
    {
        _growthTitle = _title.text;
        _amplifyAction.text = $"증폭 {SpiritTranscendenceRules.SuccessPercent}%";
        _change.onClick.AddListener(RollOptions);
        _accept.onClick.AddListener(AmplifySlot);
        for (int i = 0; i < _slots.Length; i++)
        {
            int index = i;
            _slots[i].Initialize(() => SelectSlot(index));
        }
    }

    /// <summary>정수 수량이 바뀌어도 선택한 위치는 유지한다.</summary>
    public void Bind(SpiritAwakeningManager awakening)
    {
        _awakening = awakening;
        if (isActiveAndEnabled)
        {
            RefreshPreview();
        }
    }

    /// <summary>정령을 왼쪽에 배치하고 장착한 효과를 모두 접은 상태로 표시한다.</summary>
    private void OnEnable()
    {
        _ringMin = _ring.anchorMin;
        _ringMax = _ring.anchorMax;
        _ring.anchorMin = _ringTarget.anchorMin;
        _ring.anchorMax = _ringTarget.anchorMax;
        _title.text = "정령 초월";
        _growthCount.SetActive(false);
        _selected = -1;
        RefreshPreview();
    }

    /// <summary>레벨 연출을 종료하고 각성 화면의 정령 위치, 제목과 먹이 수량을 복원한다.</summary>
    private void OnDisable()
    {
        StopResult();
        if (_ring != null)
        {
            _ring.anchorMin = _ringMin;
            _ring.anchorMax = _ringMax;
        }
        if (_title != null)
        {
            _title.text = _growthTitle;
        }
        if (_growthCount != null)
        {
            _growthCount.SetActive(true);
        }
    }

    /// <summary>새 조합이 저장되면 뽑기 소리를 재생하고 이전 선택을 비운 채 표시한다.</summary>
    private void RollOptions()
    {
        if (Time.unscaledTime < _nextActionTime)
        {
            return;
        }
        if (!_awakening.TryRollOptions())
        {
            _comparison.text = GetError();
            return;
        }
        _nextActionTime = Time.unscaledTime + 0.35f;
        AudioManager.Instance?.PlaySoundEffect(_rollSound);
        StopResult();
        _selected = -1;
        RefreshPreview();
    }

    /// <summary>선택 슬롯의 증폭 결과가 저장되면 성공 또는 실패에 맞는 효과음과 레벨 연출을 재생한다.</summary>
    private void AmplifySlot()
    {
        if (_selected < 0 || Time.unscaledTime < _nextActionTime)
        {
            return;
        }
        if (!_awakening.TryAmplifySlot(_selected, out bool success))
        {
            _comparison.text = GetError();
            return;
        }
        _nextActionTime = Time.unscaledTime + 0.25f;
        AudioManager.Instance?.PlaySoundEffect(success ? _amplifySuccessSound : _amplifyFailSound);
        StopResult();
        _animating = _slots[_selected];
        StartCoroutine(_animating.PlayResult(success));
    }

    /// <summary>다음 결과와 겹치지 않도록 이 화면의 레벨 연출을 중단한다.</summary>
    private void StopResult()
    {
        if (_animating != null)
        {
            StopAllCoroutines();
            _animating.ResetResult();
            _animating = null;
        }
    }

    /// <summary>누른 슬롯의 설명과 증폭 대상을 함께 바꾸고 같은 슬롯을 다시 누르면 접는다.</summary>
    private void SelectSlot(int index)
    {
        StopResult();
        _selected = _selected == index ? -1 : index;
        RefreshPreview();
    }

    /// <summary>장착 효과와 보유량을 갱신하고 선택한 위치만 실제 수치로 다음 증폭을 미리 보여 준다.</summary>
    private void RefreshPreview()
    {
        if (_awakening?.Catalog == null)
        {
            return;
        }
        _comparison.text = string.Empty;
        SpiritTranscendenceData state = _awakening.Transcendence;
        bool equipped = _awakening.Catalog.HasOptions(state.equipped);
        if (!equipped)
        {
            _selected = -1;
        }
        for (int i = 0; i < _slots.Length; i++)
        {
            var slot = new SpiritOptionDisplay(state, _awakening.Catalog, i);
            _slots[i].Show(slot, i, _selected, equipped);
        }

        int owned = _awakening.EssenceCount;
        int rollCost = _awakening.RollCost;
        const int cost = SpiritTranscendenceRules.AmplifyCost;
        _rollLabel.SetActive(rollCost > 0);
        _changeLabel.SetActive(rollCost == 0);
        _rollCost.text = FormatCost(rollCost, owned);
        _amplifyCost.text = FormatCost(cost, owned);
        int level = state.GetLevel(_selected);
        _change.interactable = owned >= rollCost;
        _accept.interactable = equipped && level >= 0 && level < int.MaxValue && owned >= cost;
    }

    /// <summary>저장 실패를 확률 실패와 구분해 필요한 경우에만 원인을 알린다.</summary>
    private static string GetError()
    {
        return SaveManager.Instance.CloudSaveService.RequiresLobby ? "로비에서 저장본을 선택하세요" : "저장 실패 · 정수 소모 없음";
    }

    /// <summary>정수가 부족한 동작의 가격만 붉게 표시한다.</summary>
    private static string FormatCost(int cost, int owned)
    {
        return owned < cost ? $"<color=#FF897B>{cost}</color>" : cost.ToString();
    }
}
