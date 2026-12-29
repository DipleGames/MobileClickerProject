using BreakInfinity;
using TMPro;
using UnityEngine;

public class DamageText : MonoBehaviour, IPoolable
{
    [SerializeField] private TextMeshProUGUI _text; // 피해 숫자와 위아래 색을 표시한다.
    [SerializeField] private CanvasGroup _group; // 메시를 다시 만들지 않고 숫자 전체를 페이드한다.

    private RectTransform _rect; // 풀에서 재사용하는 숫자의 이동 기준이다.
    private Vector2 _start; // 이번 타격의 시작 위치다.
    private Vector2 _travel; // 체력바 아래로 제한한 이동량이다.
    private float _duration; // 숫자가 표시되는 전체 시간이다.
    private float _elapsed; // 일시정지를 제외한 표시 경과 시간이다.
    private float _scale; // 등장 강조 후 돌아올 크기다.
    private float _punch; // 강조할 숫자의 순간 확대 비율이다.
    private const float PunchSeconds = 0.15f; // 등장 후 원래 크기로 돌아오기까지 걸리는 시간이다.

    /// <summary>피해 종류별 색과 이동 경로를 정하고 대상에 맞춰 표시 높이를 조정한다.</summary>
    public void SetText(BigDouble amount, Vector3 healthBarBottom, DamageType damageType,
        int slot = 0, bool isCurse = false, float offsetY = 0f)
    {
        if (_rect == null)
        {
            _rect = _text.rectTransform;
            _text.OnPreRenderText += ApplySlant;
        }

        float side = (slot & 1) == 0 ? -1f : 1f;
        float offset = (slot & 2) == 0 ? 0f : 24f;
        switch (damageType)
        {
            case DamageType.CriticalAttack:
                SetStyle(new Color32(255, 247, 138, 255), new Color32(255, 94, 9, 255), 1.42f, 0.62f, 0.25f);
                break;
            case DamageType.SpiritAttack:
                SetStyle(new Color32(246, 229, 255, 255), new Color32(171, 110, 255, 255), 0.88f, 0.55f);
                break;
            case DamageType.SpiritCriticalAttack:
                SetStyle(new Color32(215, 255, 232, 255), new Color32(76, 239, 155, 255), 1.08f, 0.59f, 0.14f);
                break;
            case DamageType.Skill when isCurse:
                SetStyle(new Color32(223, 249, 255, 255), new Color32(124, 190, 255, 255), 0.94f, 0.55f);
                break;
            case DamageType.Skill:
                SetStyle(new Color32(229, 255, 255, 255), new Color32(89, 148, 255, 255), 1.47f, 0.92f, 0.34f);
                break;
            default:
                SetStyle(new Color32(255, 255, 255, 255), new Color32(232, 200, 161, 255), 1f, 0.49f);
                break;
        }

        // 평타는 좌우를 번갈아 쓰고, 정령과 저주 추가 피해는 양쪽 아래에 나눠 띄운다.
        switch (damageType)
        {
            case DamageType.SpiritAttack:
            case DamageType.SpiritCriticalAttack:
                _start = new Vector2(-202f + side * 30f, 78f + offset);
                _travel = new Vector2(-38f, 98f);
                break;
            case DamageType.Skill when isCurse:
                _start = new Vector2(157f + side * 30f, 80f + offset);
                _travel = new Vector2(25f, 98f);
                break;
            case DamageType.Skill:
                _start = new Vector2(side * 76f, 302f + offset);
                _travel = new Vector2(side * 44f, 76f);
                break;
            default:
                _start = new Vector2(side * 116f, 166f + offset);
                _travel = new Vector2(side * 52f, 148f);
                break;
        }

        RectTransform parent = (RectTransform)_rect.parent;
        float ceiling = parent.InverseTransformPoint(healthBarBottom).y - parent.rect.center.y
            - _rect.rect.height * _scale * 0.6f - 16f;
        _start.y = Mathf.Min(_start.y + offsetY, ceiling - 45f);
        _travel.y = Mathf.Min(_travel.y, ceiling - _start.y);
        _elapsed = 0f;
        _group.alpha = 1f;
        _rect.anchoredPosition = _start;
        _rect.localScale = Vector3.one * (_punch > 0f ? _scale * 0.72f : _scale);
        _text.text = NumberFormatter.Format(amount);
    }

    /// <summary>공유 머티리얼을 유지하고 TMP 정점 색과 이번 표시의 크기, 시간을 지정한다.</summary>
    private void SetStyle(Color32 top, Color32 bottom, float scale, float duration, float punch = 0f)
    {
        _text.colorGradient = new VertexGradient(top, top, bottom, bottom);
        _scale = scale;
        _duration = duration;
        _punch = punch;
    }

    /// <summary>치명타와 공격 스킬의 메시가 생성될 때만 정점에 약한 기울기를 준다.</summary>
    private void ApplySlant(TMP_TextInfo info)
    {
        if (_punch <= 0f)
        {
            return;
        }

        for (int i = 0; i < info.materialCount; i++)
        {
            TMP_MeshInfo mesh = info.meshInfo[i];
            for (int j = 0; j < mesh.vertexCount; j++)
            {
                mesh.vertices[j].x += mesh.vertices[j].y * 0.17f;
            }
        }
    }

    /// <summary>전투 시간에 따라 표시를 진행하고 끝난 숫자를 풀에 한 번 반환한다.</summary>
    private void Update()
    {
        if (Time.deltaTime > 0f && !AdvanceAnimation(Time.deltaTime))
        {
            PoolManager.Instance.Return(this);
        }
    }

    /// <summary>처음에만 크기를 강조하고 이동 후반에 페이드한다. 표시 시간이 남았으면 true를 반환한다.</summary>
    private bool AdvanceAnimation(float deltaTime)
    {
        float previous = _elapsed;
        _elapsed += deltaTime;
        if (_elapsed >= _duration)
        {
            return false;
        }

        float progress = _elapsed / _duration;
        _rect.anchoredPosition = _start + _travel * (progress * (2f - progress));
        if (_punch > 0f && previous < PunchSeconds)
        {
            float t = Mathf.Clamp01(_elapsed / PunchSeconds);
            float size = t < 0.3f
                ? Mathf.Lerp(0.72f, 1f + _punch, t / 0.3f)
                : 1f + _punch * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.3f) / 0.7f));
            _rect.localScale = Vector3.one * (_scale * size);
        }
        if (progress > 0.54f)
        {
            _group.alpha = 1f - Mathf.SmoothStep(0f, 1f, (progress - 0.54f) / 0.46f);
        }
        return true;
    }

    public void OnSpawnFromPool()
    {
        gameObject.SetActive(true);
    }

    public void OnReturnToPool()
    {
        gameObject.SetActive(false);
    }
}
