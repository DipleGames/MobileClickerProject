using BreakInfinity;
using UnityEngine;
using UnityEngine.UI;

public class BasicAttackSlash : MonoBehaviour, IPoolable
{
    [SerializeField] private Image _image; // 동작별 검기를 표시하는 이미지다.
    [SerializeField] private Sprite[] _blades; // Player_Attack1~4에 대응하는 검기 원화다.
    [SerializeField, Min(0f)] private float _releaseOffset = 0.04f; // 입력 후 검기 표시만 늦추는 시간(초)이다.
    [SerializeField, Range(0f, 1f)] private float _smearStrength = 1f; // 비행 중 검기를 뒤로 늘리는 강도다. 0이면 원래 모양을 유지한다.
    [SerializeField] private float _speed = 3200f; // 기준 전장 너비에서의 검기 이동 속도다.
    [SerializeField] private Vector2 _targetPoint = new Vector2(0.5f, 0.55f); // 목표 UI 내부의 비율 좌표
    [SerializeField] private float _arrivalDistance = 8f; // 도착으로 판정할 거리
    [SerializeField] private float _angleOffset; // 스프라이트 기본 방향 보정 각도
    [SerializeField] private float _targetYOffsetRange = 0.05f; // 목표 높이의 랜덤 범위

    private RectTransform _slashRect; // 검기의 위치, 회전과 크기를 표시한다.
    private RectTransform _parentRect; // 발사 위치와 목표점을 계산하는 부모 좌표계다.
    private Canvas _rootCanvas; // 화면 좌표 변환에 사용할 카메라를 제공한다.
    private Vector3 _baseScale; // 매 발사마다 스미어를 적용할 기준 크기다.
    private Vector2 _startAnchoredPosition; // 프리팹에 설정된 발사 위치다.

    private RectTransform _targetRect; // 비행 중 추적할 공격 대상이다.
    private float _targetYOffset; // 이번 검기의 높이 오프셋이다.
    private Vector2 _launchPosition; // 발사 위치를 목표와 같은 부모 로컬 좌표로 기록한다.
    private Vector2 _flightPosition; // 표시 지연과 독립적으로 이동하는 적중 판정 위치다.
    private float _flightSpeed; // 발사 시 전장 너비에 맞춰 보정한 이번 검기의 이동 속도다.
    private float _flightElapsed; // 이번 검기의 판정이 이동한 시간이다.
    private DamageRequest _request; // 발사할 때 확정한 용사 평타의 피해와 치명타 표시다.
    private int _combatId; // 같은 전투의 일반 몬스터 사이에서만 남은 검기를 이어간다.

    public float RageProgress => 1f - _image.color.g; // 용사 잔상도 발사 시점의 검기와 같은 색상 변화량을 쓴다.

    /// <summary>검기와 부모의 좌표 정보를 저장하고 원래 크기와 발사 위치를 기록한다.</summary>
    private void Awake()
    {
        _slashRect = GetComponent<RectTransform>();
        _baseScale = _slashRect.localScale;
        _parentRect = _slashRect.parent as RectTransform;
        _startAnchoredPosition = _slashRect.anchoredPosition;

        Canvas canvas = GetComponentInParent<Canvas>();
        _rootCanvas = canvas != null ? canvas.rootCanvas : null;
    }

    /// <summary>풀에서 재사용하는 검기의 크기를 복원하고 발사 위치, 비행 속도, 평타 판정과 동작별 원화를 설정한다.</summary>
    public void Launch(RectTransform targetRT, bool isCritical, BigDouble damage, int attackIndex)
    {
        _slashRect.localScale = _baseScale;
        _slashRect.anchoredPosition = _startAnchoredPosition;

        _launchPosition = _slashRect.localPosition;
        _flightPosition = _launchPosition;
        _flightElapsed = 0f;

        _image.enabled = false;
        _image.sprite = _blades[attackIndex];

        _combatId = StageManager.Instance.CombatId;
        _targetRect = targetRT;
        _targetYOffset = Random.Range(-_targetYOffsetRange, _targetYOffsetRange);
        _flightSpeed = CalculateFlightSpeed();
        _request = DamageRequest.CreateHeroAttack(damage, isCritical);
    }

    /// <summary>넓어진 전장에서도 같은 높이의 목표까지 기준 화면과 같은 시간에 도달하도록 속도를 계산한다.</summary>
    private float CalculateFlightSpeed()
    {
        const float referenceWidth = 1080f;
        RectTransform battlefield = (RectTransform)_parentRect.parent;
        float extraWidth = battlefield.rect.width - referenceWidth;
        if (extraWidth <= 0f)
        {
            return _speed;
        }

        // 용사는 왼쪽, 일반 몬스터는 오른쪽, 계층 보스의 공격 기준점은 중앙을 기준으로 배치된다.
        Vector2 flight = GetTargetPosition() - _launchPosition;
        Vector2 referenceFlight = flight;
        referenceFlight.x -= StageManager.Instance.IsLayerBoss ? extraWidth * 0.5f : extraWidth;

        float referenceDistance = referenceFlight.magnitude;
        if (referenceDistance <= _arrivalDistance)
        {
            return _speed;
        }

        return _speed * flight.magnitude / referenceDistance;
    }

    /// <summary>발사 시 정한 속도로 판정을 이동하고 남은 거리에 따라 적중 또는 표시를 처리한다.</summary>
    private void Update()
    {
        if (_combatId != StageManager.Instance.CombatId)
        {
            PoolManager.Instance.Return(this);
            return;
        }

        if (_targetRect == null || _slashRect == null || _parentRect == null || _rootCanvas == null)
        {
            return;
        }

        Vector2 targetPosition = GetTargetPosition();
        _flightPosition = Vector2.MoveTowards(_flightPosition, targetPosition, _flightSpeed * Time.deltaTime);
        Vector2 remaining = targetPosition - _flightPosition;
        if (remaining.sqrMagnitude <= _arrivalDistance * _arrivalDistance)
        {
            ApplyHit();
            return;
        }

        UpdateSlashVisual(targetPosition, remaining.magnitude / _flightSpeed);
    }

    /// <summary>발사 시 선택한 타격 높이를 반영해 현재 목표점을 검기 부모의 로컬 좌표로 구한다.</summary>
    private Vector2 GetTargetPosition()
    {
        Rect bounds = _targetRect.rect;
        float x = Mathf.Lerp(bounds.xMin, bounds.xMax, _targetPoint.x);
        float y = Mathf.Lerp(bounds.yMin, bounds.yMax, _targetPoint.y + _targetYOffset);
        Vector3 targetWorld = _targetRect.TransformPoint(new Vector3(x, y, 0f));

        Camera eventCamera = _rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _rootCanvas.worldCamera;
        Vector2 targetScreen = RectTransformUtility.WorldToScreenPoint(eventCamera, targetWorld);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_parentRect, targetScreen, eventCamera, out Vector2 targetPosition);
        return targetPosition;
    }

    /// <summary>판정 위치에서 피해를 적용하고 검기 색으로 적중 효과를 재생한 뒤 검기를 풀에 반환한다.</summary>
    private void ApplyHit()
    {
        SetSlashPosition(_flightPosition);
        BasicAttackImpact impact = PoolManager.Instance.Get<BasicAttackImpact>();
        StageManager.Instance.CurrentMonster.ApplyDamage(_request);
        impact.PlayImpact(_slashRect.position, _image.color);
        PoolManager.Instance.Return(this);
    }

    /// <summary>표시 지연이 끝나면 검기를 켜고 남은 비행 시간에 맞춰 화면에 표시할 진행률을 계산한다.</summary>
    private void UpdateSlashVisual(Vector2 targetPosition, float remainingTime)
    {
        _flightElapsed += Time.deltaTime;

        // 가까운 적에게도 비행 시간의 절반 이상은 검기가 보이도록 한다.
        float flightDuration = _flightElapsed + remainingTime;
        float releaseDelay = Mathf.Min(_releaseOffset, flightDuration * 0.5f);
        float visibleElapsed = _flightElapsed - releaseDelay;
        if (visibleElapsed <= 0f)
        {
            return;
        }

        _image.enabled = true;

        // 표시가 늦게 시작해도 피해 판정과 동시에 도착한다.
        float visibleDuration = visibleElapsed + remainingTime;
        float progress = visibleElapsed / visibleDuration;
        ApplySlashTransform(targetPosition, progress);
    }

    /// <summary>목표 방향으로 검기를 이동하고 회전시키며 비행 중간에 가장 길게 늘린다.</summary>
    private void ApplySlashTransform(Vector2 targetPosition, float progress)
    {
        Vector2 position = Vector2.Lerp(_launchPosition, targetPosition, progress);
        Vector2 direction = targetPosition - _launchPosition;

        // 검기 앞쪽을 고정하기 위해 가로로 늘어난 길이의 절반만큼 중심을 뒤로 옮긴다.
        float smear = _smearStrength * Mathf.Sin(progress * Mathf.PI);
        float stretch = 0.6f * smear;
        _slashRect.localScale = Vector3.Scale(_baseScale, new Vector3(1f + stretch, 1f - 0.15f * smear, 1f));
        float centerOffset = _slashRect.rect.xMax * _baseScale.x * stretch;
        SetSlashPosition(position - direction.normalized * centerOffset);

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        _slashRect.localRotation = Quaternion.Euler(0f, 0f, angle + _angleOffset);
    }

    /// <summary>검기의 로컬 깊이를 유지하고 평면 위치만 갱신한다.</summary>
    private void SetSlashPosition(Vector2 position)
    {
        _slashRect.localPosition = new Vector3(position.x, position.y, _slashRect.localPosition.z);
    }

    /// <summary>풀에서 꺼낸 검기를 활성화한다.</summary>
    public void OnSpawnFromPool()
    {
        gameObject.SetActive(true);
    }

    /// <summary>목표를 초기화하고 풀에 반환할 검기를 비활성화한다.</summary>
    public void OnReturnToPool()
    {
        _targetRect = null;
        gameObject.SetActive(false);
    }
}
