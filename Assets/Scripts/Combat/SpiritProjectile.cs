using BreakInfinity;
using UnityEngine;
using UnityEngine.UI;

public class SpiritProjectile : MonoBehaviour, IPoolable
{
    [SerializeField, Min(1f)] private float _speed = 1800f; // 정령 부모 좌표계에서의 이동 속도다.
    [SerializeField, Min(0f)] private float _arrivalDistance = 4f; // 목표에 도착했다고 판정하는 거리다.

    private RectTransform _rect; // 투사체의 UI 위치와 회전을 조절한다.
    private RectTransform _parentRect; // 발사 위치와 목표를 표현하는 정령의 좌표계다.
    private Monster _target; // 발사 시점의 공격 대상이다.
    private MonsterData _targetData; // 같은 몬스터 오브젝트가 재사용될 때 대상을 구분한다.
    private DamageRequest _request; // 발사할 때 확정한 정령 탄의 출처와 피해 정보다.
    private Image _image; // 발사 중에만 각성 공격의 탄 이미지를 덮어쓴다.
    private Vector2 _baseSize; // 풀에 반환할 때 복원하는 평타 크기다.
    private ISpiritProjectileVisual _visual; // 피해 출처와 독립적인 탄 이미지와 적중 연출이다.
    private Vector2 _origin; // 발사한 순간의 부모 기준 위치다.
    private float _arc; // 궤적 중간에서 벗어날 높이다.
    private float _flightTime; // 발사 거리로 계산한 마력탄의 비행 시간이다.
    private float _launchTime; // 프레임 간격에 무관하게 탄도를 계산할 시각이다.

    /// <summary>
    /// 투사체를 재사용할 때 필요한 평타 이미지와 크기, 좌표계를 저장한다.
    /// </summary>
    private void Awake()
    {
        _rect = GetComponent<RectTransform>();
        _parentRect = transform.parent as RectTransform;
        _image = GetComponent<Image>();
        _baseSize = _rect.sizeDelta;
    }

    /// <summary>
    /// 발사 당시의 정령 평타 수와 선택한 연출을 탄환에 보관한다.
    /// </summary>
    public void Launch(Monster target, bool isCritical, BigDouble damage, in SpiritBasicShot shot)
    {
        InitializeProjectile(target, DamageRequest.CreateSpiritProjectile(damage, isCritical, shot.Weight));
        if (shot.Visual != null)
        {
            ConfigureFlight(target, shot.Visual, null, 0f);
        }
    }

    /// <summary>정령 투사체의 출발 위치를 복원하고 발사 당시 대상과 피해 요청을 저장한다.</summary>
    private void InitializeProjectile(Monster target, in DamageRequest request)
    {
        _target = target;
        _targetData = target.currentMonsterData;
        _request = request;
        _rect.anchoredPosition = Vector2.zero;
        _rect.localRotation = Quaternion.identity;
    }

    /// <summary>방출·분열·공명·강림은 원점과 궤적만 달리하고 마력 회복에서 제외한다.</summary>
    public void LaunchMana(Monster target, BigDouble damage, ISpiritProjectileVisual visual,
        float arc = 90f, Vector3? origin = null)
    {
        InitializeProjectile(target, DamageRequest.CreateManaRelease(damage));
        if (visual != null)
        {
            ConfigureFlight(target, visual, origin, arc);
        }
    }

    /// <summary>정령 기준 대형의 각 발사 위치에서 출발해 지정한 궤적으로 목표까지 이동한다.</summary>
    public void LaunchAbility(Monster target, BigDouble damage, ISpiritProjectileVisual visual, float arc, Vector2 offset)
    {
        InitializeProjectile(target, DamageRequest.CreateSpiritAbility(damage));
        ConfigureFlight(target, visual, _parentRect.TransformPoint(offset), arc);
    }

    /// <summary>각성 공격의 모양, 발사 위치, 비행 시간과 첫 프레임 방향을 정한다.</summary>
    private void ConfigureFlight(Monster target, ISpiritProjectileVisual visual, Vector3? origin, float arc)
    {
        _visual = visual;
        if (origin.HasValue)
        {
            _rect.position = origin.Value;
        }
        if (visual.Projectile != null)
        {
            _image.overrideSprite = visual.Projectile;
            _rect.sizeDelta = new Vector2(visual.ProjectileWidth, visual.ProjectileWidth * 0.5f);
        }

        RectTransform body = (RectTransform)target.transform;
        Vector2 destination = _parentRect.InverseTransformPoint(body.TransformPoint(body.rect.center));
        _origin = _rect.localPosition;
        _arc = arc;
        _flightTime = Mathf.Max(0.14f, Vector2.Distance(_origin, destination) / _speed);
        _launchTime = Time.time;
        UpdateManaFlight(destination, 0f);
    }

    /// <summary>현재 적을 향하는 포물선 위에 마력탄을 놓고 접선 방향으로 회전시킨다.</summary>
    private void UpdateManaFlight(Vector2 destination, float t)
    {
        Vector2 tangent = destination - _origin;
        tangent.y += 4f * _arc * (1f - 2f * t);
        _rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg);
        _rect.localPosition = Vector2.Lerp(_origin, destination, t) + Vector2.up * (4f * _arc * t * (1f - t));
    }

    /// <summary>대상 교체 시 취소하고 도착 시 탄의 적중 연출과 발사 시점에 저장한 피해 요청을 전달한다.</summary>
    private void Update()
    {
        if (_target == null || !_target.IsCurrentTarget(_targetData) || _parentRect == null)
        {
            PoolManager.Instance.Return(this);
            return;
        }

        RectTransform targetRect = _target.transform as RectTransform;
        if (targetRect == null)
        {
            PoolManager.Instance.Return(this);
            return;
        }

        Vector3 targetWorld = targetRect.TransformPoint(targetRect.rect.center);
        Vector2 destination = _parentRect.InverseTransformPoint(targetWorld);
        if (_visual != null)
        {
            float t = Mathf.Clamp01((Time.time - _launchTime) / _flightTime);
            UpdateManaFlight(destination, t);
            if (t < 1f)
            {
                return;
            }
            _visual.PlayImpact(_target, targetWorld);
        }
        else if (!MoveBasicProjectile(destination))
        {
            return;
        }

        _target.ApplyDamage(_request);
        PoolManager.Instance.Return(this);
    }

    /// <summary>평타를 기존 속도로 직진시키고 도착 범위에 들어왔는지 반환한다.</summary>
    private bool MoveBasicProjectile(Vector2 destination)
    {
        Vector2 current = _rect.localPosition;
        Vector2 direction = destination - current;
        if (direction.sqrMagnitude > 0.001f)
        {
            _rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }

        Vector2 next = Vector2.MoveTowards(current, destination, _speed * Time.deltaTime);
        _rect.localPosition = new Vector3(next.x, next.y, _rect.localPosition.z);
        return (destination - next).sqrMagnitude <= _arrivalDistance * _arrivalDistance;
    }

    /// <summary>
    /// 풀에서 꺼낸 투사체를 활성화한다.
    /// </summary>
    public void OnSpawnFromPool()
    {
        gameObject.SetActive(true);
    }

    /// <summary>각성 공격의 탄을 반환할 때 평타의 모양과 크기를 복구하고 대상 참조를 정리한다.</summary>
    public void OnReturnToPool()
    {
        gameObject.SetActive(false);
        if (_visual != null)
        {
            _visual = null;
            _image.overrideSprite = null;
            _rect.sizeDelta = _baseSize;
        }
        _target = null;
        _targetData = null;
    }
}
