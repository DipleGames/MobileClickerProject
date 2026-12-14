using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static WeaponSprites.WeaponMotionSet;

namespace WeaponSprites
{
    internal sealed class WeaponCompositor
    {
        internal const int CanvasSize = 512; // 미리보기와 PNG 출력이 공유하는 정사각 캔버스 한 변이다.
        private readonly Dictionary<string, Texture2D> _images = new(); // 읽기 가능한 임시 PNG 복사본이다.

        /// <summary>프레임 편집이나 일괄 합성에 사용한 임시 텍스처를 해제한다.</summary>
        public void Clear()
        {
            foreach (var texture in _images.Values)
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
            _images.Clear();
        }

        /// <summary>원본 임포트 설정 변경 없이 PNG 픽셀을 읽는다.</summary>
        private Texture2D ReadImage(UnityEngine.Object asset)
        {
            string path = AssetDatabase.GetAssetPath(asset);
            if (_images.TryGetValue(path, out var texture))
            {
                return texture;
            }
            if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"PNG 에셋을 지정하세요. {path}");
            }
            texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(File.ReadAllBytes(path)))
            {
                UnityEngine.Object.DestroyImmediate(texture);
                throw new InvalidDataException(path);
            }
            _images.Add(path, texture);
            return texture;
        }

        /// <summary>슬라이스 크기의 PNG는 원래 위치에 놓고 정사각 레이어는 전체 캔버스에 맞춘다.</summary>
        private Color32[] ReadLayer(Sprite source, Texture2D layer)
        {
            var image = ReadImage(layer != null ? (UnityEngine.Object)layer : source);
            var rect = source.rect;
            int width = Mathf.RoundToInt(rect.width);
            int height = Mathf.RoundToInt(rect.height);
            var origin = Vector2Int.RoundToInt(rect.position);
            if (origin.x < 0 || origin.y < 0 || origin.x + width > CanvasSize || origin.y + height > CanvasSize)
            {
                throw new InvalidOperationException($"{source.name}의 슬라이스가 {CanvasSize}×{CanvasSize} 영역을 벗어납니다.");
            }
            var pixels = image.GetPixels32();
            bool cropped = image.width == width && image.height == height;
            if (!cropped && image.width != image.height)
            {
                throw new InvalidOperationException($"레이어는 {width}×{height} 또는 원본과 정렬된 정사각 PNG여야 합니다.");
            }
            if (layer != null && !cropped && image.width == CanvasSize)
            {
                return pixels;
            }
            var result = new Color32[CanvasSize * CanvasSize];
            if (cropped)
            {
                for (int y = 0; y < height; y++)
                {
                    Array.Copy(pixels, y * width, result, (origin.y + y) * CanvasSize + origin.x, width);
                }
                return result;
            }
            float scale = image.width / (float)CanvasSize;
            var bounds = layer == null
                ? new RectInt(origin.x, origin.y, width, height)
                : new RectInt(0, 0, CanvasSize, CanvasSize);
            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                int row = (int)((y + 0.5f) * scale) * image.width;
                for (int x = bounds.xMin; x < bounds.xMax; x++)
                {
                    result[y * CanvasSize + x] = pixels[row + (int)((x + 0.5f) * scale)];
                }
            }
            return result;
        }

        /// <summary>슬라이스 기준으로 저장된 브러시 선분을 전체 캔버스의 마스크로 변환한다.</summary>
        private static byte[] BuildMask(Frame frame, int width, int height)
        {
            var mask = new byte[width * height];
            var origin = Vector2Int.RoundToInt(frame.Source.rect.position);
            foreach (var stroke in frame.Strokes)
            {
                int r = stroke.Radius;
                for (int i = 0; i < stroke.Points.Count; i++)
                {
                    Vector2 start = stroke.Points[Math.Max(0, i - 1)];
                    Vector2 end = stroke.Points[i];
                    int steps = Math.Max(1, Mathf.CeilToInt(Vector2.Distance(start, end)));
                    for (int step = 0; step <= steps; step++)
                    {
                        var p = origin + Vector2Int.RoundToInt(Vector2.Lerp(start, end, (float)step / steps));
                        for (int y = Math.Max(0, p.y - r); y <= Math.Min(height - 1, p.y + r); y++)
                        {
                            for (int x = Math.Max(0, p.x - r); x <= Math.Min(width - 1, p.x + r); x++)
                            {
                                if ((x - p.x) * (x - p.x) + (y - p.y) * (y - p.y) <= r * r)
                                {
                                    mask[y * width + x] = (byte)stroke.Mode;
                                }
                            }
                        }
                    }
                }
            }
            return mask;
        }

        /// <summary>직선 알파를 사용하는 PNG의 전경과 배경을 합성한다.</summary>
        private static Color32 Over(Color32 back, Color32 front)
        {
            if (front.a == 0)
            {
                return back;
            }
            if (front.a == 255 || back.a == 0)
            {
                return front;
            }
            Color a = front;
            Color b = back;
            float remainder = b.a * (1f - a.a);
            float alpha = a.a + remainder;
            Color pixel = (a * a.a + b * remainder) / alpha;
            pixel.a = alpha;
            return pixel;
        }

        /// <summary>출력 축의 픽셀 중심을 원본 좌표에 대응시키며 외부 영역은 -1로 표시한다.</summary>
        private static int[] GetSourceCoordinates(float translation, float scale)
        {
            var coordinates = new int[CanvasSize];
            for (int i = 0; i < CanvasSize; i++)
            {
                int source = Mathf.FloorToInt((i + 0.5f - translation) / scale);
                coordinates[i] = source >= 0 && source < CanvasSize ? source : -1;
            }
            return coordinates;
        }

        /// <summary>발 기준 변환을 적용하고 자세별 무기 앞뒤 순서와 손, 검격을 합성한다.</summary>
        public Texture2D Render(Frame frame, WeaponMotionSet set, int index, out bool clipped,
            bool body = true, bool blade = true, bool hand = true)
        {
            const int width = CanvasSize;
            const int height = CanvasSize;
            var source = ReadLayer(frame.Source, frame.Body);
            var foreground = hand && frame.Hand != null ? ReadLayer(frame.Source, frame.Hand) : null;
            var effect = hand && frame.Effect != null ? ReadLayer(frame.Source, frame.Effect) : null;
            var mask = BuildMask(frame, width, height);
            var result = new Color32[source.Length];
            var transform = frame.GetCharacterTransform();
            var columns = GetSourceCoordinates(transform.translation.x, transform.scale);
            var rows = GetSourceCoordinates(transform.translation.y, transform.scale);
            clipped = false;
            for (int y = 0; body && y < height; y++)
            {
                int sy = rows[y];
                if (sy < 0)
                {
                    continue;
                }
                for (int x = 0; x < width; x++)
                {
                    int sx = columns[x];
                    if (sx < 0)
                    {
                        continue;
                    }
                    int src = sy * width + sx;
                    int dest = y * width + x;
                    if (mask[src] != 1 && mask[src] != 2)
                    {
                        result[dest] = source[src];
                    }
                }
            }

            var weapon = set.Weapons[index];
            if (blade && weapon.Sprite != null)
            {
                var rect = weapon.Sprite.rect;
                var texture = ReadImage(weapon.Sprite);
                var pixels = texture.GetPixels32();
                var pose = frame.Motion;
                var correction = frame.Adjustments[index];
                float angle = (pose.Angle + correction.Angle) * Mathf.Deg2Rad;
                float scale = pose.Scale * correction.Scale * transform.scale;
                Vector2 center = frame.Source.rect.position + pose.Offset + correction.Offset;
                center = center * transform.scale + transform.translation;
                float c = Mathf.Cos(angle) / scale;
                float s = Mathf.Sin(angle) / scale;
                float length = set.BladeLength * weapon.BladeLength;
                float stretch = length > 0f ? 1f / length - 1f : 0f;
                Vector2 axis = rect.size.normalized;
                float start = rect.size.magnitude * weapon.BladeStart;
                for (int y = 0; y < height; y++)
                {
                    float dy = y + 0.5f - center.y;
                    for (int x = 0; x < width; x++)
                    {
                        float dx = x + 0.5f - center.x;
                        float u = weapon.Grip.x + dx * c + dy * s;
                        float v = weapon.Grip.y - dx * s + dy * c;
                        if (stretch != 0f)
                        {
                            float distance = u * axis.x + v * axis.y - start;
                            if (distance > 0f)
                            {
                                float shift = distance * stretch;
                                u += axis.x * shift;
                                v += axis.y * shift;
                            }
                        }
                        if (u < 0 || v < 0 || u >= rect.width || v >= rect.height)
                        {
                            continue;
                        }
                        var pixel = pixels[(int)(rect.y + v) * texture.width + (int)(rect.x + u)];
                        int dest = y * width + x;
                        result[dest] = frame.BehindBody ? Over(pixel, result[dest]) : Over(result[dest], pixel);
                        if (pixel.a > 0 && (x == 0 || y == 0 || x == width - 1 || y == height - 1))
                        {
                            clipped = true;
                        }
                    }
                }
            }
            if (hand)
            {
                for (int i = 0; i < result.Length; i++)
                {
                    int sx = columns[i % width];
                    int sy = rows[i / width];
                    if (sx < 0 || sy < 0)
                    {
                        continue;
                    }
                    int src = sy * width + sx;
                    if (mask[src] == 2)
                    {
                        result[i] = Over(result[i], source[src]);
                    }
                    if (foreground != null)
                    {
                        result[i] = Over(result[i], foreground[src]);
                    }
                    if (effect != null)
                    {
                        result[i] = Over(result[i], effect[src]);
                    }
                }
            }
            var output = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            output.SetPixels32(result);
            output.Apply();
            return output;
        }
    }
}
