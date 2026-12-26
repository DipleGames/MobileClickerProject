using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>씬을 실행하거나 변경하지 않고 정면 초상화와 단계별 전투 클립을 확인한다.</summary>
[CustomEditor(typeof(SpiritAppearanceConfig))]
public sealed class SpiritAppearanceConfigEditor : Editor
{
    private static readonly string[] MotionNames = // SpiritAC의 원본 클립 이름 순서다.
    {
        "Spirit_Idle", "Spirit_Attack", "Spirit_Cast_301", "Spirit_Cast_302",
        "Spirit_Cast_303", "Spirit_Cast_304", "Spirit_Cast_305", "Spirit_Cast_306"
    };

    private static readonly string[] MotionLabels = // 인스펙터에서 선택할 동작이다.
    {
        "대기", "일반 공격", "301 · 정령 난사", "302 · 정령 분열",
        "303 · 정령포", "304 · 정령 공명", "305 · 정령 폭풍", "306 · 정령 강림"
    };

    private int _stage; // 미리 볼 외형 번호다.
    private int _motion; // 미리 볼 동작 번호다.
    private bool _playing = true; // 인스펙터의 반복 재생 여부다.
    private int _frame; // 정지했을 때 표시할 프레임이다.
    private double _startedAt; // 미리보기에서 클립을 재생하기 시작한 시각이다.
    private AnimationClip _clip; // 현재 선택한 전투 클립이다.
    private ObjectReferenceKeyframe[] _keys; // Image의 스프라이트를 변경하는 키들이다.

    /// <summary>미리보기를 재생하는 동안에만 인스펙터를 갱신한다.</summary>
    public override bool RequiresConstantRepaint()
    {
        return _playing && _keys != null && _keys.Length > 1;
    }

    /// <summary>미리보기 단계와 동작을 선택하고 저장된 표시 설정을 편집한다.</summary>
    public override void OnInspectorGUI()
    {
        EditorGUILayout.LabelField("정령 외형 미리보기", EditorStyles.boldLabel);
        _stage = EditorGUILayout.IntSlider("각성 단계", _stage, 0, SpiritAppearanceConfig.LastAppearance);
        _motion = EditorGUILayout.Popup("전투 동작", _motion, MotionLabels);

        SpiritAppearance appearance = ((SpiritAppearanceConfig)target).GetAppearance(_stage);
        AnimationClip clip = GetMotionClip(appearance?.Controller);
        if (clip != _clip || _keys == null)
        {
            LoadSpriteKeys(clip);
        }

        Sprite battle = GetPreviewFrame();
        Rect area = GUILayoutUtility.GetRect(1f, 180f, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(area, new Color(0.07f, 0.07f, 0.12f));
        area.width *= 0.5f;
        DrawSprite(area, appearance?.Portrait, 1f);
        area.x += area.width;
        DrawSprite(area, battle, appearance?.BattleScale ?? 1f);

        if (battle == null)
        {
            EditorGUILayout.HelpBox("전투 클립 또는 스프라이트 키가 비어 있습니다.", MessageType.Warning);
        }
        else
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(_playing ? "정지" : "재생", GUILayout.Width(62)))
                {
                    _playing = !_playing;
                    _startedAt = EditorApplication.timeSinceStartup - _keys[_frame].time;
                }
                EditorGUI.BeginChangeCheck();
                _frame = EditorGUILayout.IntSlider(_frame, 0, _keys.Length - 1);
                if (EditorGUI.EndChangeCheck())
                {
                    _playing = false;
                }
            }
        }

        EditorGUILayout.Space();
        DrawDefaultInspector();
    }

    /// <summary>기본 단계는 원본 클립을, 각성 단계는 해당 상태에 할당한 대체 클립을 조회한다.</summary>
    private AnimationClip GetMotionClip(RuntimeAnimatorController controller)
    {
        if (controller == null)
        {
            return null;
        }

        if (controller is AnimatorOverrideController overrides)
        {
            return overrides[MotionNames[_motion]];
        }

        return Array.Find(controller.animationClips, clip => clip.name == MotionNames[_motion]);
    }

    /// <summary>선택한 모션의 정령 이미지 트랙을 읽고 첫 프레임으로 되돌린다.</summary>
    private void LoadSpriteKeys(AnimationClip clip)
    {
        _clip = clip;
        _startedAt = EditorApplication.timeSinceStartup;
        _frame = 0;
        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve("", typeof(Image), "m_Sprite");
        _keys = clip == null ? Array.Empty<ObjectReferenceKeyframe>()
            : AnimationUtility.GetObjectReferenceCurve(clip, binding) ?? Array.Empty<ObjectReferenceKeyframe>();
    }

    /// <summary>클립에 저장된 키 시각으로 현재 프레임의 스프라이트를 선택한다.</summary>
    private Sprite GetPreviewFrame()
    {
        if (_keys.Length == 0)
        {
            return null;
        }

        if (_playing && _clip.length > 0f)
        {
            double time = (EditorApplication.timeSinceStartup - _startedAt) % _clip.length;
            _frame = 0;
            while (_frame + 1 < _keys.Length && _keys[_frame + 1].time <= time)
            {
                _frame++;
            }
        }
        return _keys[_frame].value as Sprite;
    }

    /// <summary>시트의 해당 셀만 원본 비율과 전투 배율에 맞춰 그린다.</summary>
    private static void DrawSprite(Rect area, Sprite sprite, float scale)
    {
        if (sprite == null)
        {
            return;
        }

        Texture2D texture = sprite.texture;
        Rect rect = sprite.rect;
        Rect uv = new Rect(rect.x / texture.width, rect.y / texture.height, rect.width / texture.width, rect.height / texture.height);
        float ratio = Mathf.Min(area.width, area.height) * scale / (1.2f * Mathf.Max(rect.width, rect.height));
        Rect destination = new Rect(Vector2.zero, rect.size * ratio);
        destination.center = area.center;
        GUI.DrawTextureWithTexCoords(destination, texture, uv);
    }
}
