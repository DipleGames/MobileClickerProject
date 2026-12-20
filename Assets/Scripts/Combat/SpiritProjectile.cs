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
    private BigDouble _damage; // 발사 시점에 계산한 피해량이다.
    private bool _isCritical;
    private Image _image; // 기존 평타 이미지에 스킬 탄 스프라이트를 일시적으로 덮어쓴다.
    private Vector2 _baseSize; // 풀에 반환할 때 복원하는 평타 크기다.
    private SpiritSkillEffect _skill; // 발사한 스킬의 적중 연출이다.
    private Vector2 _origin; // 발사한 순간의 부모 기준 위치다.
    private float _arc; // 궤적 중간에서 벗어날 높이다.
    private float _flightTime; // 발사 거리로 계산한 스킬 탄의 비행 시간이다.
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
    /// 발사 위치를 정령으로 초기화하고 현재 대상과 피해량을 기록한다.
    /// </summary>
    public void Launch(Monster target, bool isCritical, BigDouble damage)
    {
        _target = target;
        _targetData = target.currentMonsterData;
        _damage = damage;
        _isCritical = isCritical;
        _rect.anchoredPosition = Vector2.zero;
        _rect.localRotation = Quaternion.identity;
    }

    /// <summary>스킬별 탄의 모양과 출발점, 비행 시간을 정하고 첫 프레임부터 목표를 향하게 한다.</summary>
    public void LaunchSkill(Monster target, BigDouble damage, SpiritSkillEffect skill, Vector3? origin, float arc)
    {
        Launch(target, false, damage);
        _skill = skill;
        if (origin.HasValue)
        {
            _rect.position = origin.Value;
        }
        if (skill.Projectile != null)
        {
            _image.overrideSprite = skill.Projectile;
            _rect.sizeDelta = new Vector2(skill.ProjectileWidth, skill.ProjectileWidth * 0.5f);
        }

        RectTransform body = (RectTransform)target.transform;
        Vector2 destination = _parentRect.InverseTransformPoint(body.TransformPoint(body.rect.center));
        _origin = _rect.localPosition;
        _arc = arc;
        _flightTime = Mathf.Max(0.14f, Vector2.Distance(_origin, destination) / _speed);
        _launchTime = Time.time;
        UpdateSkillFlight(destination, 0f);
    }

    /// <summary>현재 적을 따라가는 포물선 위에 탄을 놓고 접선 방향으로 회전시킨다.</summary>
    private void UpdateSkillFlight(Vector2 destination, float t)
    {
        Vector2 tangent = destination - _origin;
        tangent.y += 4f * _arc * (1f - 2f * t);
        _rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg);
        _rect.localPosition = Vector2.Lerp(_origin, destination, t) + Vector2.up * (4f * _arc * t * (1f - t));
    }

    /// <summary>대상이 바뀌면 취소하고 도착 시 정령 평타와 스킬 탄을 구분해 피해를 적용한다.</summary>
    private void Update()
    {
        if (_target == null || _target.IsDie || _target.currentMonsterData != _targetData || _parentRect == null)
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
        if (_skill != null)
        {
            float t = Mathf.Clamp01((Time.time - _launchTime) / _flightTime);
            UpdateSkillFlight(destination, t);
            if (t < 1f)
            {
                return;
            }
            SkillEffectPlayer.PlayImpact(_skill, _target, targetWorld);
        }
        else if (!MoveBasicProjectile(destination))
        {
            return;
        }

        DamageType type = _isCritical ? DamageType.SpiritCriticalAttack : DamageType.SpiritAttack;
        DamageSource source = _skill == null ? DamageSource.SpiritBasic : DamageSource.SpiritSkill;
        _target.ApplyDamage(_damage, type, source: source);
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

    /// <summary>스킬 탄을 반환할 때 평타의 모양과 크기를 복구하고 대상 참조를 정리한다.</summary>
    public void OnReturnToPool()
    {
        gameObject.SetActive(false);
        if (_skill != null)
        {
            _skill = null;
            _image.overrideSprite = null;
            _rect.sizeDelta = _baseSize;
        }
        _target = null;
        _targetData = null;
    }
}
