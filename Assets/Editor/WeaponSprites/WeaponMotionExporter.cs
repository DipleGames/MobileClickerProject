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
        /// <summary>기존 출력 폴더를 재사용하고 없는 폴더만 만든다.</summary>
        private static string GetOrCreateFolder(string parent, string name)
        {
            string path = parent + "/" + name;
            if (AssetDatabase.IsValidFolder(path))
            {
                return path;
            }
            string guid = AssetDatabase.CreateFolder(parent, name);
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
                string preview = AssetDatabase.GenerateUniqueAssetPath("Assets/GameDatas/Player/WeaponPreview");
                var folder = GetOrCreateFolder("Assets/GameDatas/Player", Path.GetFileName(preview));
                Selection.activeObject = WriteSprite(renderer, frame, set, index, folder + "/Preview.png");
            }
            finally
            {
                renderer.Clear();
            }
        }

        /// <summary>선택한 재련 단계별로 원본 모션 폴더와 프레임 이름을 유지해 PNG와 클립을 갱신한다.</summary>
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
            const string root = "Assets/GameDatas/Player/Sprites";
            int count = 0;
            try
            {
                // 기준 클립이 참조하는 0강 PNG는 다른 단계의 합성이 끝난 뒤 갱신한다.
                foreach (int index in selectedIndices.OrderBy(i => i == 0))
                {
                    string suffix = (index * 5).ToString("00");
                    string folder = GetOrCreateFolder(root, "Weapon_" + suffix);
                    string clipFolder = GetOrCreateFolder("Assets/GameDatas/Player/Anim", "Weapon_" + suffix);
                    var sprites = new Dictionary<string, Sprite>();
                    foreach (var frame in frames)
                    {
                        string name = frame.Source.name;
                        string motion = name.Substring(0, name.LastIndexOf('_'));
                        string motionFolder = GetOrCreateFolder(folder, motion);
                        EditorUtility.DisplayProgressBar("재련 무기 합성", name,
                            (float)count / (frames.Length * selectedIndices.Length));
                        sprites[name] = WriteSprite(renderer, frame, set, index, $"{motionFolder}/{name}.png");
                        count++;
                    }
                    foreach (var original in clips)
                    {
                        var keys = GetKeys(original);
                        for (int i = 0; i < keys.Length; i++)
                        {
                            keys[i].value = sprites[keys[i].value.name];
                        }
                        var copy = Object.Instantiate(original);
                        copy.name = original.name + "_" + suffix;
                        AnimationUtility.SetObjectReferenceCurve(copy, GetBinding(original), keys);
                        SaveClip(copy, $"{clipFolder}/{copy.name}.anim");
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

        /// <summary>새 클립을 만들거나 기존 클립의 참조를 유지하며 내용을 교체한다.</summary>
        private static void SaveClip(AnimationClip copy, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(copy, path);
                return;
            }
            EditorUtility.CopySerialized(copy, existing);
            Object.DestroyImmediate(copy);
            EditorUtility.SetDirty(existing);
            AssetDatabase.SaveAssetIfDirty(existing);
        }

        /// <summary>기존 PNG의 임포트 설정을 보존하고 새 PNG에는 원본 피벗과 PPU를 적용한다.</summary>
        private static Sprite WriteSprite(WeaponCompositor renderer, Frame frame, WeaponMotionSet set, int index, string path)
        {
            var reference = frame.Source;
            bool existing = AssetImporter.GetAtPath(path) is TextureImporter;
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
            if (existing)
            {
                return AssetDatabase.LoadAssetAtPath<Sprite>(path) ?? throw new InvalidDataException(path);
            }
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
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = reference.pivot / reference.rect.size;
            settings.spriteBorder = reference.border;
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
