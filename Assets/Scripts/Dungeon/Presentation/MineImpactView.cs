using UnityEngine;

/// <summary>광맥의 균열과 파손 단계를 표시하고 타격마다 픽셀 파편을 순환해 사용한다.</summary>
public sealed class MineImpactView : MonoBehaviour
{
    [SerializeField] private RectTransform[] _pieces; // 광맥 위에 미리 배치한 결정 파편과 반짝임이다.

    // MineVein.cginc에서 같은 순서의 숫자로 단면과 균열을 구분한다.
    private enum DamageStage
    {
        Intact,
        Cracked,
        Chipped,
        Split,
        Core,
        Rubble
    }

    private const string _keyword = "MINE_VEIN"; // 광맥에만 적용하는 피격 셰이더 변형이다.
    private static readonly int _stageId = Shader.PropertyToID("_VeinStage"); // 현재 파손 단계의 셰이더 식별자다.
    private Material _material; // 현재 전투 대상의 전용 피격 머티리얼이다.
    private DamageStage _stage; // 마지막 타격까지 반영한 파손 단계다.

    public bool HasCracks => _stage != DamageStage.Intact;
    public bool IsSplit => _stage >= DamageStage.Split;

    private struct Shard
    {
        public Vector2 Origin; // 이번 타격에서 조각이 떨어져 나온 지점이다.
        public Vector2 Velocity; // 타격 직후의 수평 및 수직 속도다.
        public float Spin; // 초당 회전 각도다.
        public float Size; // 조각별로 다른 초기 표시 배율이다.
        public float Age; // 날아오르기 시작한 후 경과 시간이다.
        public float Lifetime; // 바닥에 닿기 전에 사라질 때까지의 시간이다.
    }

    private readonly System.Random _random = new(); // 전투와 드롭의 난수 흐름을 건드리지 않는 연출용 난수다.
    private Shard[] _shards; // 화면 조각과 같은 순서의 비행 정보다.
    private int _cursor; // 다음에 재사용할 조각의 위치다.
    private float _lastBurst; // 빠른 연타에서도 매번 파편을 내되 타격당 개수만 줄인다.

    /// <summary>광산을 처음 열 때만 비행 정보를 준비한다.</summary>
    private void Awake()
    {
        _shards = new Shard[_pieces.Length];
    }

    /// <summary>광맥을 열 때만 공용 피격 머티리얼에 광산용 단면과 균열을 켠다.</summary>
    public void Begin(Material material)
    {
        gameObject.SetActive(true);
        _stage = DamageStage.Intact;
        _lastBurst = float.NegativeInfinity;
        if (material != null && material.HasProperty(_stageId))
        {
            _material = material;
            _material.SetFloat(_stageId, 0f);
            _material.EnableKeyword(_keyword);
        }
    }

    /// <summary>광맥 중앙이 갈라지고 좌우와 꼭대기가 순서대로 떨어져 마지막에 잔해만 남는다.</summary>
    private static DamageStage GetDamageStage(int percent)
    {
        return percent switch
        {
            >= 100 => DamageStage.Rubble,
            >= 90 => DamageStage.Core,
            >= 70 => DamageStage.Split,
            >= 45 => DamageStage.Chipped,
            >= 20 => DamageStage.Cracked,
            _ => DamageStage.Intact
        };
    }

    /// <summary>모든 피해로 단면을 갱신하고 직격 또는 최종 파괴 시에만 파편을 방출한다.</summary>
    public void UpdateDamageStage(int percent, bool isDirectHit)
    {
        DamageStage stage = GetDamageStage(percent);
        bool changed = stage != _stage;
        if (changed)
        {
            _stage = stage;
            if (_material != null)
            {
                _material.SetFloat(_stageId, (float)stage);
            }
        }

        if (!isDirectHit && !(changed && stage == DamageStage.Rubble))
        {
            return;
        }

        PlayImpact(stage, changed);
    }

    /// <summary>연타 중에는 파편 수를 줄이고 단면 변화와 최종 파괴에는 큰 파편을 추가한다.</summary>
    private void PlayImpact(DamageStage stage, bool changed)
    {
        bool rapid = Time.time - _lastBurst < 0.09f;
        _lastBurst = Time.time;
        int groups = stage == DamageStage.Rubble ? 5 : changed ? 4 : rapid ? 1 : 2;
        Vector2 origin = GetImpactOrigin(stage, changed);
        for (int i = 0; i < groups; i++)
        {
            Vector2 point = origin;
            if (changed && i > 0)
            {
                point += new Vector2(_random.Next(-64, 65), _random.Next(-38, 39));
            }

            LaunchShard(point, -1, changed);
            LaunchShard(point, 1, changed);
            LaunchShard(point, 0, changed);
        }
    }

    /// <summary>깨지는 돌출부를 우선하고 이후에는 남은 광맥 높이에 맞춰 타격점을 내린다.</summary>
    private Vector2 GetImpactOrigin(DamageStage stage, bool changed)
    {
        if (changed)
        {
            return stage switch
            {
                DamageStage.Chipped => new Vector2(-144f, -24f),
                DamageStage.Split => new Vector2(117f, 34f),
                DamageStage.Core => new Vector2(10f, 40f),
                DamageStage.Rubble => new Vector2(0f, -83f),
                _ => Vector2.zero
            };
        }

        int upper = stage == DamageStage.Core ? -32 : stage == DamageStage.Split ? 36 : 88;
        return new Vector2(_random.Next(-68, 69), _random.Next(-104, upper));
    }

    /// <summary>결정은 좌우로 날리고 작은 빛은 위로 솟게 하며 기존 조각을 순환해 재사용한다.</summary>
    private void LaunchShard(Vector2 point, int direction, bool breaking)
    {
        int index = _cursor;
        _cursor = (_cursor + 1) % _pieces.Length;
        bool spark = direction == 0;
        float speed = spark ? _random.Next(-450, 451) : direction * _random.Next(650, 1140);
        float lift = spark ? _random.Next(820, 1250) : _random.Next(340, 1080);
        float size = _random.Next(105, 166) * 0.01f * (breaking ? 1.45f : 1f);
        _shards[index] = new Shard
        {
            Origin = point,
            Velocity = new Vector2(speed, lift),
            Spin = direction * _random.Next(330, 720),
            Size = size,
            Lifetime = _random.Next(25, 37) * 0.01f + (breaking ? 0.1f : 0f)
        };

        RectTransform piece = _pieces[index];
        piece.anchoredPosition = point;
        piece.localScale = Vector3.one * size;
        piece.localRotation = Quaternion.identity;
        piece.gameObject.SetActive(true);
    }

    /// <summary>파편을 포물선으로 날리며 픽셀 모서리가 선명하도록 회전 각도를 단계별로 바꾼다.</summary>
    private void Update()
    {
        if (Time.deltaTime <= 0f)
        {
            return;
        }

        for (int i = 0; i < _shards.Length; i++)
        {
            ref Shard shard = ref _shards[i];
            if (shard.Lifetime <= 0f)
            {
                continue;
            }

            RectTransform piece = _pieces[i];
            shard.Age += Time.deltaTime;
            float t = shard.Age;
            if (t >= shard.Lifetime)
            {
                piece.gameObject.SetActive(false);
                shard = default;
                continue;
            }

            piece.anchoredPosition = shard.Origin + shard.Velocity * t + Vector2.down * (2850f * t * t);
            piece.localRotation = Quaternion.Euler(0f, 0f, Mathf.Round(shard.Spin * t / 45f) * 45f);
            piece.localScale = Vector3.one * shard.Size * Mathf.Clamp01((1f - t / shard.Lifetime) * 2f);
        }
    }

    /// <summary>복귀 전에 광맥 전용 셰이더를 끄고 남은 파편과 비행 상태를 비운다.</summary>
    private void OnDisable()
    {
        if (_material != null)
        {
            _material.DisableKeyword(_keyword);
            _material.SetFloat(_stageId, 0f);
            _material = null;
        }

        _cursor = 0;
        for (int i = 0; i < _pieces.Length; i++)
        {
            _pieces[i].gameObject.SetActive(false);
            _shards[i] = default;
        }
    }
}
