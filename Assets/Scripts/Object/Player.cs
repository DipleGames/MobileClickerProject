using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class Player : SingleTon<Player>, IMeshModifier
{
    [SerializeField] private Animator _anim;
    [SerializeField] private GameObject _slash;
    public Spirit spirit;

    private static readonly int _attack1Hash = Animator.StringToHash("Player_Attack1");
    private static readonly int _attack2Hash = Animator.StringToHash("Player_Attack2");
    private static readonly int _playerSkillAttackHash = Animator.StringToHash("Player_Skill_Attack");

    private bool _useFirstAttack = true;
    private Image _playerImage; // 원본 슬라이스 여백을 복원할 플레이어 UI 이미지다.

    /// <summary>재련 출력물의 원래 슬라이스가 기존 UI 영역을 채우도록 그림의 정점만 확장한다.</summary>
    public void ModifyMesh(VertexHelper vertices)
    {
        if (_playerImage == null && !TryGetComponent(out _playerImage))
        {
            return;
        }
        var sprite = _playerImage.overrideSprite;
        if (sprite == null || sprite.rect.size != new Vector2(512, 512) ||
            _playerImage.type != Image.Type.Simple || _playerImage.preserveAspect || _playerImage.useSpriteMesh)
        {
            return;
        }

        // Simple 이미지에서는 사용하지 않는 border에 출력기가 좌·하·우·상 여백을 저장한다.
        Vector4 margin = sprite.border;
        float width = sprite.rect.width - margin.x - margin.z;
        float height = sprite.rect.height - margin.y - margin.w;
        if (margin == Vector4.zero || width <= 0f || height <= 0f)
        {
            return;
        }

        Rect area = _playerImage.GetPixelAdjustedRect();
        UIVertex vertex = default;
        for (int i = 0; i < vertices.currentVertCount; i++)
        {
            vertices.PopulateUIVertex(ref vertex, i);
            Vector3 point = vertex.position;
            point.x = area.xMin + ((point.x - area.xMin) * sprite.rect.width - margin.x * area.width) / width;
            point.y = area.yMin + ((point.y - area.yMin) * sprite.rect.height - margin.y * area.height) / height;
            vertex.position = point;
            vertices.SetUIVertex(vertex, i);
        }
    }

    /// <summary>이전 UI 메시 경로에도 동일한 슬라이스 여백 보정을 적용한다.</summary>
    [System.Obsolete("Use ModifyMesh(VertexHelper) instead.")]
    public void ModifyMesh(Mesh mesh)
    {
        using (var vertices = new VertexHelper(mesh))
        {
            ModifyMesh(vertices);
            vertices.FillMesh(mesh);
        }
    }


    /// <summary>
    /// 기본 공격 모션을 재생하고 검기 연출을 실행한다.
    /// </summary>
    public void PlayAttack(RectTransform target, bool isCritical, double damage)
    {
        int attackHash = _useFirstAttack ? _attack1Hash : _attack2Hash;

        _anim.Play(attackHash, 0, 0f);
        LaunchBasicAttackSlash(target, isCritical, damage);

        _useFirstAttack = !_useFirstAttack;
    }

    /// <summary>
    /// 스킬 모션 실행
    /// </summary>
    public void PlaySkillAnimation()
    {
        _anim.Play(_playerSkillAttackHash, 0, 0f);
    }

    /// <summary>
    /// 플레이어의 칼 휘두름 위치에서 몬스터 몸통 방향으로 검기를 날린다.
    /// </summary>
    private void LaunchBasicAttackSlash(RectTransform target, bool isCritical, double damage)
    {
        BasicAttackSlash slash = PoolManager.Instance.Get<BasicAttackSlash>();
        slash.Launch(target, isCritical, damage);
    }
}
