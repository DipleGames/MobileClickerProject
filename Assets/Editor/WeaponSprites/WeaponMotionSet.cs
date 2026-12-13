using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace WeaponSprites
{
    public sealed class WeaponMotionSet : ScriptableObject
    {
        [Serializable]
        public class WeaponPose
        {
            public Vector2 Offset; // 원본 스프라이트 왼쪽 아래 기준 손 위치 또는 보정량이다.
            public float Angle; // 원본 무기 방향에 더할 반시계 방향 각도다.
            public float Scale = 1f; // 원본 무기 픽셀에 적용할 배율이다.
        }

        [Serializable]
        public class Weapon
        {
            public Sprite Sprite; // 손잡이를 포함한 무기 스프라이트다.
            public Vector2 Grip = new Vector2(16, 15); // 무기 왼쪽 아래 기준 손잡이 좌표다.
            public float BladeLength = 1f; // 전체 칼날 길이에 곱하는 이 무기의 보정 배율이다.
            public float BladeStart = 0.39f; // 아이콘 대각선에서 칼날이 시작되는 지점의 비율이다.
            public bool Export = true; // 일괄 출력에 포함할지 결정한다.
        }

        [Serializable]
        public class Stroke
        {
            public int Mode; // 1은 제거, 2는 원본을 무기 앞에 표시, 3은 원상복구다.
            public int Radius; // 마스크 브러시의 픽셀 반경이다.
            public List<Vector2Int> Points = new(); // 드래그로 지나간 좌표다.
        }

        [Serializable]
        public class Frame
        {
            public Sprite Source; // 반복과 역재생이 공유하는 원본 키다.
            public Texture2D Body; // 선택적으로 사용할 무기 없는 몸체 PNG다.
            public Texture2D Hand; // 손이나 검격을 담은 투명 전경 PNG다.
            public float CharacterScale; // 0이면 원본 자세별 기본 배율을 사용한다.
            public Vector2Int CharacterOffset; // 발을 정렬한 뒤 출력 캔버스에서 이동할 픽셀 수다.
            public WeaponPose Motion = new(); // 모든 무기가 공유하는 기준 자세다.
            public WeaponPose[] Adjustments; // 무기마다 추가로 적용할 보정이다.
            public List<Stroke> Strokes = new(); // 원본을 수정하지 않는 레이어 마스크다.

            /// <summary>원본 양발 중앙과 머리부터 발까지의 높이로 정한 Idle 기준 배율을 반환한다.</summary>
            private (Vector2 feet, float scale) GetCharacterPreset()
            {
                return Source.name switch
                {
                    "player_swordsman_attack_02_0" => (new Vector2(269, 64), 1.05f),
                    "Attack_05_0" => (new Vector2(257, 54), 0.685f),
                    "Attack_06_0" => (new Vector2(247, 54), 0.69f),
                    "Attack_07_0" => (new Vector2(226, 66), 0.73f),
                    "Attack_14_0" => (new Vector2(260, 54), 0.70f),
                    _ => (new Vector2(256, 64), 1f)
                };
            }

            /// <summary>발 위치를 Idle에 맞추고 수동 보정을 더한 캔버스 변환을 반환한다.</summary>
            public (float scale, Vector2 translation) GetCharacterTransform()
            {
                var preset = GetCharacterPreset();
                float scale = CharacterScale > 0f ? CharacterScale : preset.scale;
                Vector2 target = new Vector2(256, 64) + (Vector2)CharacterOffset;
                return (scale, target - preset.feet * scale);
            }
        }

        public List<Frame> Frames = new(); // 중복을 제거한 원본별 편집 데이터다.
        public List<Weapon> Weapons = new(); // 재련 5단계 간격의 무기 목록이다.
        public float BladeLength = 1f; // 모든 무기와 프레임에 적용하는 칼날 길이 배율이다.

        /// <summary>기존 플레이어 모션과 재련 이미지 참조를 가져와 최초 편집값을 준비한다.</summary>
        public void InitializeFrames(AnimationClip[] clips)
        {
            var config = AssetDatabase.LoadAssetAtPath<RefinementConfig>("Assets/GameDatas/Refinement/RefinementConfig.asset");
            if (config == null)
            {
                throw new InvalidOperationException("재련 설정 에셋을 찾지 못했습니다.");
            }

            for (int level = 0; level <= RefinementConfig.MaxLevel; level += 5)
            {
                Weapons.Add(new Weapon { Sprite = config.GetWeaponImage(level) });
            }

            foreach (var clip in clips)
            {
                var keys = GetKeys(clip);
                for (int i = 0; i < keys.Length; i++)
                {
                    var source = (Sprite)keys[i].value;
                    if (Frames.Exists(f => f.Source == source))
                    {
                        continue;
                    }
                    Frames.Add(new Frame
                    {
                        Source = source,
                        Motion = GetInitialPose(source, clip.name, i),
                        Adjustments = Weapons.Select(w => new WeaponPose()).ToArray()
                    });
                }
            }
        }

        /// <summary>원본 512 캔버스에서 추정한 손 위치를 슬라이스 좌표로 변환한다.</summary>
        private static WeaponPose GetInitialPose(Sprite source, string clip, int index)
        {
            var point = new Vector3(281, 135, -15);
            if (clip == "Player_Attack1")
            {
                point = index switch
                {
                    0 => new Vector3(286, 257, 105),
                    1 => new Vector3(343, 201, -4),
                    2 => new Vector3(298, 161, -74),
                    3 => new Vector3(270, 146, -80),
                    _ => new Vector3(225, 151, -171)
                };
            }
            return new WeaponPose { Offset = (Vector2)point - source.rect.position, Angle = point.z, Scale = 2f };
        }

        /// <summary>플레이어 루트 Image의 스프라이트 바인딩을 찾는다.</summary>
        public static EditorCurveBinding GetBinding(AnimationClip clip)
        {
            return AnimationUtility.GetObjectReferenceCurveBindings(clip)
                .Single(b => b.type == typeof(Image) && b.path == "" && b.propertyName == "m_Sprite");
        }

        /// <summary>반복 프레임과 원본 키 시각을 유지한 채 스프라이트 키를 읽는다.</summary>
        public static ObjectReferenceKeyframe[] GetKeys(AnimationClip clip)
        {
            var keys = AnimationUtility.GetObjectReferenceCurve(clip, GetBinding(clip));
            if (keys.Length == 0 || keys.Any(k => !(k.value is Sprite)))
            {
                throw new InvalidOperationException($"{clip.name}의 스프라이트 키를 확인하세요.");
            }
            return keys;
        }
    }
}
