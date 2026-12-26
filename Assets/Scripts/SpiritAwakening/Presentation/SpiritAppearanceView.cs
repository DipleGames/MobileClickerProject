using UnityEngine;

/// <summary>전달받은 정령 외형을 기존 전투 애니메이터와 화면 크기에 반영한다.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Animator), typeof(RectTransform))]
public sealed class SpiritAppearanceView : MonoBehaviour
{
    [SerializeField] private Animator _animator; // 정령의 대기·공격·시전 상태를 재생하는 기존 애니메이터다.

    private Vector2? _baseSize; // 처음 적용하기 직전의 크기를 보관해 배율이 중첩되지 않게 한다.

    /// <summary>선택한 단계의 모션만 연결하고 이전 외형을 정리하되 자식 투사체의 배율과 발사 원점은 유지한다.</summary>
    public void ApplyAppearance(SpiritAppearance appearance)
    {
        RuntimeAnimatorController controller = appearance?.Controller;
        if (controller == null || _animator == null)
        {
            return;
        }

        RectTransform visual = (RectTransform)transform;
        _baseSize ??= visual.sizeDelta;
        visual.sizeDelta = _baseSize.Value * appearance.BattleScale;
        if (_animator.runtimeAnimatorController != controller)
        {
            _animator.runtimeAnimatorController = controller;
            if (Application.isPlaying && GameManager.Instance != null && GameManager.Instance.IsGameInitialized)
            {
                GameManager.Instance.RequestAssetCleanup();
            }
        }
    }
}
