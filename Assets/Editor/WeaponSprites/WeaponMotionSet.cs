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
            public Vector2 Grip = new Vector2(14, 14); // 무기 왼쪽 아래 기준 손잡이 좌표다.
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
            public Texture2D Effect; // 무기와 손 앞에 놓이는 검격이다.
            public bool BehindBody; // 팔이 뒤로 넘어간 자세에서 무기를 몸체 뒤에 그린다.
            public float CharacterScale = 1f; // 이미 정렬된 용사에 적용할 추가 배율이다.
            public Vector2Int CharacterOffset; // 발을 정렬한 뒤 출력 캔버스에서 이동할 픽셀 수다.
            public WeaponPose Motion = new(); // 모든 무기가 공유하는 기준 자세다.
            public WeaponPose[] Adjustments; // 무기마다 추가로 적용할 보정이다.
            public List<Stroke> Strokes = new(); // 원본을 수정하지 않는 레이어 마스크다.

            /// <summary>SilverRush의 공통 발 위치를 고정하고 프레임별 수동 보정을 적용한다.</summary>
            public (float scale, Vector2 translation) GetCharacterTransform()
            {
                float scale = CharacterScale > 0f ? CharacterScale : 1f;
                return (scale, new Vector2(256, 64) * (1f - scale) + (Vector2)CharacterOffset);
            }
        }

        private const string LayerPath = "Assets/Editor/WeaponSprites/SilverRush"; // 최초 설정용 레이어와 자세의 경로다.

        [Serializable]
        private class PoseList
        {
            public PoseEntry[] Frames; // 원본 스프라이트 이름별 초기값이다.
        }

        [Serializable]
        private class PoseEntry
        {
            public string Name; // 원본 PNG 이름이다.
            public int X; // 왼쪽에서 잰 손 위치다.
            public int Y; // 아래에서 잰 손 위치다.
            public int Angle; // 무기 아이콘의 추가 회전각이다.
            public bool Behind; // 몸체 뒤로 검을 보내는 자세다.
            public bool HasEffect; // 전경 검격이 있는 자세다.
        }

        public List<Frame> Frames = new(); // 중복을 제거한 원본별 편집 데이터다.
        public List<Weapon> Weapons = new(); // 재련 5단계 간격의 무기 목록이다.
        public float BladeLength = 1f; // 모든 무기와 프레임에 적용하는 칼날 길이 배율이다.

        /// <summary>SilverRush 자세 목록에서 손 위치, 레이어와 무기별 편집값을 복원한다.</summary>
        public void InitializeFrames(AnimationClip[] clips)
        {
            var config = AssetDatabase.LoadAssetAtPath<RefinementConfig>("Assets/GameDatas/Refinement/Configs/RefinementConfig.asset");
            if (config == null)
            {
                throw new InvalidOperationException("재련 설정 에셋을 찾지 못했습니다.");
            }

            for (int level = 0; level <= RefinementConfig.MaxLevel; level += 5)
            {
                Weapons.Add(new Weapon { Sprite = config.GetWeaponImage(level) });
            }

            var json = AssetDatabase.LoadAssetAtPath<TextAsset>($"{LayerPath}/Poses.json");
            var poses = JsonUtility.FromJson<PoseList>(json.text).Frames.ToDictionary(pose => pose.Name);
            foreach (var source in clips.SelectMany(GetKeys).Select(key => (Sprite)key.value).Distinct())
            {
                var pose = poses[source.name];
                Frames.Add(new Frame
                {
                    Source = source,
                    Body = LoadLayer(pose.Name, "Body"),
                    Hand = LoadLayer(pose.Name, "Hand"),
                    Effect = pose.HasEffect ? LoadLayer(pose.Name, "FX") : null,
                    BehindBody = pose.Behind,
                    Motion = new WeaponPose { Offset = new Vector2(pose.X, pose.Y), Angle = pose.Angle, Scale = 1.49f },
                    Adjustments = Weapons.Select(w => new WeaponPose()).ToArray()
                });
            }
        }

        /// <summary>프레임에 필요한 레이어를 읽고 누락된 파일의 경로를 알린다.</summary>
        private static Texture2D LoadLayer(string name, string layer)
        {
            string path = $"{LayerPath}/{name}_{layer}.png";
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path) ?? throw new InvalidOperationException(path);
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
