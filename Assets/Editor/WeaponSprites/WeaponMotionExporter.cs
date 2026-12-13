using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using static WeaponSprites.WeaponMotionSet;

namespace WeaponSprites
{
    internal static class WeaponMotionExporter
    {
        /// <summary>기존 파일을 덮어쓰지 않는 별도 출력 폴더를 만든다.</summary>
        private static string CreateFolder(string parent, string name)
        {
            string path = AssetDatabase.GenerateUniqueAssetPath(parent + "/" + name);
            string guid = AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
            if (string.IsNullOrEmpty(guid))
            {
                throw new IOException(path);
            }
            return AssetDatabase.GUIDToAssetPath(guid);
        }

        /// <summary>현재 프레임에 전체 및 무기별 길이 설정을 적용해 새 PNG로 내보낸다.</summary>
        public static void ExportFrame(Frame frame, WeaponMotionSet set, int index)
        {
            var renderer = new WeaponCompositor();
            try
            {
                var folder = CreateFolder("Assets/GameDatas/Player", "WeaponPreview");
                Selection.activeObject = WriteSprite(renderer, frame, set, index, folder + "/Preview.png");
            }
            finally
            {
                renderer.Clear();
            }
        }

        /// <summary>출력 전에 선택한 무기의 원래 인덱스를 저장하고 단계별 합성 프레임을 클립 키에 재사용한다.</summary>
        public static string ExportClips(WeaponMotionSet set, AnimationClip[] clips)
        {
            var inputs = clips.SelectMany(GetKeys).Select(k => (Sprite)k.value).Distinct().ToArray();
            var frames = inputs.Select(sprite => set.Frames.Single(f => f.Source == sprite)).ToArray();
            var selectedIndices = Enumerable.Range(0, set.Weapons.Count)
                .Where(index => set.Weapons[index].Export).ToArray();
            if (selectedIndices.Length == 0 || selectedIndices.Any(index => set.Weapons[index].Sprite == null))
            {
                throw new InvalidOperationException("출력할 무기와 이미지를 선택하세요.");
            }
            if (frames.Any(frame => frame.Adjustments == null || frame.Adjustments.Length <= selectedIndices[^1]))
            {
                throw new InvalidOperationException("선택한 재련 단계의 프레임별 무기 보정값이 누락되었습니다.");
            }
            if (frames.Any(f => f.Body == null && !f.Strokes.Any(s => s.Mode == 1)) &&
                !EditorUtility.DisplayDialog("원본 검 확인", "몸체 교체나 지우기 작업이 없는 프레임이 있어 기존 검이 함께 보일 수 있습니다.", "시안 출력", "취소"))
            {
                return "출력을 취소했습니다.";
            }

            var renderer = new WeaponCompositor();
            string root = CreateFolder("Assets/GameDatas/Player", "WeaponMotions");
            int count = 0;
            try
            {
                foreach (int index in selectedIndices)
                {
                    string suffix = (index * 5).ToString("00");
                    string folder = CreateFolder(root, "Weapon_" + suffix);
                    var sprites = new Dictionary<Sprite, Sprite>();
                    foreach (var frame in frames)
                    {
                        EditorUtility.DisplayProgressBar("재련 무기 합성", frame.Source.name,
                            (float)count / (frames.Length * selectedIndices.Length));
                        sprites[frame.Source] = WriteSprite(renderer, frame, set, index, $"{folder}/Frame_{sprites.Count:00}.png");
                        count++;
                    }
                    foreach (var original in clips)
                    {
                        var keys = GetKeys(original);
                        for (int i = 0; i < keys.Length; i++)
                        {
                            keys[i].value = sprites[(Sprite)keys[i].value];
                        }
                        var copy = Object.Instantiate(original);
                        copy.name = original.name + "_" + suffix;
                        AnimationUtility.SetObjectReferenceCurve(copy, GetBinding(original), keys);
                        AssetDatabase.CreateAsset(copy, $"{folder}/{copy.name}.anim");
                    }
                }
                EditorGUIUtility.PingObject(AssetDatabase.LoadMainAssetAtPath(root));
                return $"{count} PNG · {selectedIndices.Length * clips.Length} 클립  /  {root}";
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                renderer.Clear();
            }
        }

        /// <summary>모든 자세에 Idle 첫 장의 표시 영역과 피벗, PPU를 적용해 UI에서 크기가 다시 변하지 않도록 한다.</summary>
        private static Sprite WriteSprite(WeaponCompositor renderer, Frame frame, WeaponMotionSet set, int index, string path)
        {
            var reference = set.Frames.Find(f => f.Source != null && f.Source.name == "player_swordsman_idle_01_0")?.Source;
            if (reference == null)
            {
                throw new InvalidOperationException("표시 크기의 기준인 Idle 첫 프레임을 찾지 못했습니다.");
            }
            var texture = renderer.Render(frame, set, index, out bool clipped);
            try
            {
                if (clipped)
                {
                    Debug.LogWarning($"무기가 프레임 경계에 닿습니다. {path}", frame.Source);
                }
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = reference.pixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            var rect = reference.rect;
            const int size = WeaponCompositor.CanvasSize;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = (rect.position + reference.pivot) / size;
            settings.spriteBorder = new Vector4(rect.xMin, rect.yMin, size - rect.xMax, size - rect.yMax);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                throw new InvalidDataException(path);
            }
            return sprite;
        }
    }
}
