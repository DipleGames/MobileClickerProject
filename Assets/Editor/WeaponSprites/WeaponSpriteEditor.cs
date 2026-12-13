using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static WeaponSprites.WeaponMotionSet;

namespace WeaponSprites
{
    public sealed class WeaponSpriteEditor : EditorWindow
    {
        private const string DataPath = "Assets/Editor/WeaponSprites/PlayerMotions.asset"; // 에디터 전용 설정 저장소다.
        private const string GripPath = "Docs/RefinementIdle/Idle_00_TwoHands.png"; // 승인된 양손 시안의 로컬 경로다.
        private readonly WeaponCompositor _renderer = new(); // 프리뷰와 출력에서 같은 합성 방식을 사용한다.
        private readonly string[] _names = { "Idle", "Attack1", "Attack2" }; // 원본 클립의 접미사다.
        private AnimationClip[] _clips; // 현재 프로젝트의 기준 모션이다.
        private ObjectReferenceKeyframe[][] _keys; // 원본 타이밍을 보존한 키 목록이다.
        private WeaponMotionSet _set; // 무기와 공유 프레임의 직렬화 데이터다.
        private int _clipIndex; // 선택한 모션이다.
        private int _keyIndex; // 현재 재생 키다.
        private int _weaponIndex; // 미리 볼 무기 번호다.
        private int _tool; // 위치 이동 또는 마스크 편집 모드다.
        private int _radius = 5; // 브러시 반경이다.
        private int _zoom; // 화면 배율 선택값이다.
        private bool _adjust; // 선택 무기만 보정하는지 나타낸다.
        private bool _body = true; // 프리뷰 몸체 표시 여부다.
        private bool _blade = true; // 프리뷰 무기 표시 여부다.
        private bool _hand = true; // 프리뷰 손 표시 여부다.
        private bool _playing; // 프리뷰 재생 상태다.
        private double _started; // 프리뷰 시작 시각이다.
        private Vector2 _scroll; // 확대 화면의 스크롤 위치다.
        private Vector2 _options; // 설정 패널 스크롤 위치다.
        private Vector2 _dragStart; // 드래그 시작 지점이다.
        private Vector2 _initial; // 드래그 직전 위치다.
        private Texture2D _preview; // 마지막으로 합성한 임시 이미지다.
        private bool _dirty = true; // 프리뷰를 다시 렌더링할지 결정한다.
        private bool _clipped; // 무기가 잘릴 수 있는 경계에 닿았는지 나타낸다.
        private string _status; // 최근 출력 또는 오류 메시지다.

        /// <summary>플레이어 무기 편집 창을 연다.</summary>
        [MenuItem("Tools/Weapon Sprite Editor")]
        private static void Open()
        {
            var window = GetWindow<WeaponSpriteEditor>("Weapon Sprite Editor");
            window.minSize = new Vector2(840, 600);
        }

        /// <summary>기존 작업을 불러오고 실행 취소 시 프리뷰를 갱신한다.</summary>
        private void OnEnable()
        {
            Undo.undoRedoPerformed += RefreshPreview;
            wantsMouseMove = true;
            LoadProject();
        }

        /// <summary>창을 닫을 때 프리뷰와 구독을 정리한다.</summary>
        private void OnDisable()
        {
            Undo.undoRedoPerformed -= RefreshPreview;
            _playing = false;
            _renderer.Clear();
            DestroyImmediate(_preview);
        }

        /// <summary>기준 클립의 실제 스프라이트 키와 저장된 모션 설정을 연결한다.</summary>
        private void LoadProject()
        {
            _playing = false;
            _keyIndex = 0;
            _status = null;
            _set = AssetDatabase.LoadAssetAtPath<WeaponMotionSet>(DataPath);
            _clips = _names.Select(name => AssetDatabase.LoadAssetAtPath<AnimationClip>(
                $"Assets/GameDatas/Player/Anim/Player_{name}.anim")).ToArray();
            try
            {
                _keys = _clips.Select(GetKeys).ToArray();
            }
            catch (Exception ex)
            {
                _keys = null;
                _status = "기준 클립을 불러오지 못했습니다. " + ex.Message;
            }
            RefreshPreview();
        }

        /// <summary>최초 실행 시에만 에디터 설정 에셋을 만든다.</summary>
        private void CreateProject()
        {
            if (File.Exists(DataPath))
            {
                throw new IOException("기존 설정을 불러오지 못했습니다. 파일을 확인하세요.");
            }
            var data = CreateInstance<WeaponMotionSet>();
            data.InitializeFrames(_clips);
            AssetDatabase.CreateAsset(data, DataPath);
            _set = data;
        }

        /// <summary>PNG 캐시를 비우고 현재 자세를 다시 그리도록 요청한다.</summary>
        private void RefreshPreview()
        {
            _renderer.Clear();
            _dirty = true;
            Repaint();
        }

        /// <summary>에디터 시각을 원본 클립의 키 시각에 맞춰 반복 재생한다.</summary>
        private void Update()
        {
            if (!_playing)
            {
                return;
            }
            double time = (EditorApplication.timeSinceStartup - _started) % _clips[_clipIndex].length;
            int next = Array.FindLastIndex(_keys[_clipIndex], key => key.time <= time);
            if (next >= 0 && next != _keyIndex)
            {
                _keyIndex = next;
                _dirty = true;
                Repaint();
            }
        }

        /// <summary>클립 선택, 프레임 편집 및 출력 도구를 배치한다.</summary>
        private void OnGUI()
        {
            if (GUILayout.Button("기준 클립 및 PNG 다시 읽기", EditorStyles.miniButton))
            {
                LoadProject();
            }
            if (!string.IsNullOrEmpty(_status))
            {
                EditorGUILayout.HelpBox(_status, MessageType.Info);
            }
            if (_keys == null)
            {
                return;
            }
            if (_set == null)
            {
                EditorGUILayout.HelpBox("원본 3개 클립과 무기 7종을 참조합니다. 같은 원본 그림은 자세와 마스크를 공유합니다.", MessageType.Info);
                if (GUILayout.Button("플레이어 모션 설정 만들기"))
                {
                    RunAction(CreateProject);
                }
                return;
            }
            DrawTimeline();
            var sprite = (Sprite)_keys[_clipIndex][_keyIndex].value;
            Frame frame = _set.Frames.Find(f => f.Source == sprite);
            if (frame == null)
            {
                EditorGUILayout.HelpBox("설정에 없는 프레임입니다. 원본 클립의 스프라이트를 확인하세요.", MessageType.Error);
                return;
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(325)))
                {
                    _options = EditorGUILayout.BeginScrollView(_options);
                    DrawOptions(frame);
                    EditorGUILayout.EndScrollView();
                }
                using (new EditorGUILayout.VerticalScope())
                {
                    DrawCanvas(frame);
                }
            }
        }

        /// <summary>프레임 이동, 재생 및 무기 전환을 처리한다.</summary>
        private void DrawTimeline()
        {
            int clip = GUILayout.Toolbar(_clipIndex, _names);
            if (_clipIndex != clip)
            {
                _clipIndex = clip;
                _keyIndex = 0;
                _playing = false;
                _dirty = true;
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                int count = _keys[_clipIndex].Length;
                int step = 0;
                if (GUILayout.Button("◀", GUILayout.Width(35)))
                {
                    step = -1;
                }
                GUILayout.Label($"{_keyIndex + 1} / {count}", GUILayout.Width(50));
                if (GUILayout.Button("▶", GUILayout.Width(35)))
                {
                    step = 1;
                }
                if (step != 0)
                {
                    _keyIndex = (_keyIndex + count + step) % count;
                    _playing = false;
                    _dirty = true;
                }
                if (GUILayout.Button(_playing ? "정지" : "재생", GUILayout.Width(60)))
                {
                    _playing = !_playing;
                    _started = EditorApplication.timeSinceStartup - _keys[_clipIndex][_keyIndex].time;
                }
                EditorGUI.BeginChangeCheck();
                _weaponIndex = GUILayout.Toolbar(_weaponIndex, _set.Weapons.Select((w, i) => $"+{i * 5}").ToArray());
                if (EditorGUI.EndChangeCheck())
                {
                    _dirty = true;
                }
            }
        }

        /// <summary>현재 편집 대상으로 공통 자세 또는 선택 무기의 프레임 보정을 반환한다.</summary>
        private WeaponPose GetPose(Frame frame)
        {
            return _adjust ? frame.Adjustments[_weaponIndex] : frame.Motion;
        }

        /// <summary>양손 시안의 복사본과 편집 가능한 손 가림 및 기존 검 제거 마스크를 첫 대기 프레임에 적용한다.</summary>
        private void ApplyGripTemplate(Frame frame)
        {
            if ((frame.Body != null || frame.Strokes.Count > 0) &&
                !EditorUtility.DisplayDialog("양손 시안 적용", "현재 프레임의 몸체와 공통 자세, 마스크를 교체합니다.", "적용", "취소"))
            {
                return;
            }
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/Editor/WeaponSprites/IdleTwoHands.png");
            File.Copy(GripPath, path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var body = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (body == null)
            {
                throw new InvalidDataException(path);
            }
            RecordChange();
            frame.Body = body;
            frame.Strokes.Clear();
            frame.Motion = new WeaponPose { Offset = new Vector2(285, 142) - frame.Source.rect.position, Angle = -14, Scale = 2.25f };
            AddTemplateStroke(frame, 1, 18, 317, 155, 402, 212);
            AddTemplateStroke(frame, 1, 6, 300, 168, 319, 135);
            AddTemplateStroke(frame, 2, 9, 269, 135, 297, 149);
            AddTemplateStroke(frame, 2, 6, 276, 132, 297, 144);
            _status = "양손 시안의 초기 마스크입니다. 확대해서 손과 검 경계를 확인하세요.";
        }

        /// <summary>512 캔버스 기준 마스크 선분을 슬라이스 좌표로 변환한다.</summary>
        private static void AddTemplateStroke(Frame frame, int mode, int radius, int x, int y, int endX, int endY)
        {
            var origin = Vector2Int.RoundToInt(frame.Source.rect.position);
            var stroke = new Stroke { Mode = mode, Radius = radius };
            stroke.Points.Add(new Vector2Int(x, y) - origin);
            stroke.Points.Add(new Vector2Int(endX, endY) - origin);
            frame.Strokes.Add(stroke);
        }

        /// <summary>프레임별 용사 보정과 무기 자세, 레이어, 칼날 길이 및 출력 범위를 편집한다.</summary>
        private void DrawOptions(Frame frame)
        {
            GUILayout.Label(frame.Source.name, EditorStyles.boldLabel);
            if (!_playing && frame.Hand == null && _clipIndex == 0 && _keyIndex == 0 && File.Exists(GripPath) && GUILayout.Button("Idle 01 양손 시안 불러오기"))
            {
                RunAction(() => ApplyGripTemplate(frame));
            }
            EditorGUILayout.HelpBox(frame.Hand != null
                ? "손 레이어는 무기 앞에 표시됩니다. 공통 모션을 조절하면 모든 단계의 무기가 함께 이동합니다."
                : "기존 검을 지우거나 몸체 PNG를 지정하세요. 손 가림은 원본 픽셀을 검 앞에 남깁니다.", MessageType.None);
            _tool = GUILayout.Toolbar(_tool, new[] { "이동", "지우기", "손 가림", "복원" });
            if (_tool != 0)
            {
                _radius = EditorGUILayout.IntSlider("반경 (px)", _radius, 0, 36);
            }
            DrawCharacterOptions(frame);
            _adjust = GUILayout.Toolbar(_adjust ? 1 : 0, new[] { "공통 모션", "이 무기만 보정" }) == 1;
            var pose = GetPose(frame);
            var weapon = _set.Weapons[_weaponIndex];
            using (new EditorGUI.DisabledScope(_playing))
            {
                EditorGUI.BeginChangeCheck();
                Vector2 offset = EditorGUILayout.Vector2Field("위치 (px)", pose.Offset);
                float angle = EditorGUILayout.FloatField("회전 (°)", pose.Angle);
                float scale = EditorGUILayout.FloatField("크기 배율", pose.Scale);
                var body = (Texture2D)EditorGUILayout.ObjectField("몸체 대체", frame.Body, typeof(Texture2D), false);
                var hand = (Texture2D)EditorGUILayout.ObjectField("손 / 검격 전경", frame.Hand, typeof(Texture2D), false);
                EditorGUILayout.Space();
                GUILayout.Label("칼날 길이 · 모든 모션", EditorStyles.boldLabel);
                float length = EditorGUILayout.Slider("전체 배율", _set.BladeLength, 0.5f, 2f);
                float correction = EditorGUILayout.Slider($"+{_weaponIndex * 5} 무기 배율", weapon.BladeLength, 0.5f, 2f);
                float start = EditorGUILayout.Slider(new GUIContent("칼날 시작점", "아이콘 왼쪽 아래에서 오른쪽 위까지의 비율입니다. 손잡이 장식이 늘어나면 값을 높이세요."),
                    weapon.BladeStart, 0f, 1f);
                EditorGUILayout.LabelField("적용 배율", $"{length * correction:0.###}×");
                EditorGUILayout.Space();
                GUILayout.Label($"+{_weaponIndex * 5} 무기 · 모든 프레임", EditorStyles.boldLabel);
                var sprite = (Sprite)EditorGUILayout.ObjectField("무기", weapon.Sprite, typeof(Sprite), false);
                Vector2 grip = EditorGUILayout.Vector2Field("손잡이 기준점 (px)", weapon.Grip);
                if (EditorGUI.EndChangeCheck())
                {
                    RecordChange();
                    pose.Offset = offset;
                    pose.Angle = angle;
                    pose.Scale = Mathf.Clamp(scale, 0.01f, 20f);
                    frame.Body = body;
                    frame.Hand = hand;
                    weapon.Sprite = sprite;
                    weapon.Grip = grip;
                    _set.BladeLength = length;
                    weapon.BladeLength = correction;
                    weapon.BladeStart = start;
                }
            }
            if (GUILayout.Button("설정 저장"))
            {
                AssetDatabase.SaveAssetIfDirty(_set);
                _status = DataPath;
            }
            GUILayout.Space(8);
            GUILayout.Label("일괄 출력에 포함할 단계", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                for (int i = 0; i < _set.Weapons.Count; i++)
                {
                    var item = _set.Weapons[i];
                    bool include = GUILayout.Toggle(item.Export, $"+{i * 5}", "Button");
                    if (item.Export != include)
                    {
                        RecordChange();
                        item.Export = include;
                    }
                }
            }
            using (new EditorGUI.DisabledScope(_playing))
            {
                if (GUILayout.Button("현재 PNG 출력"))
                {
                    RunAction(() =>
                    {
                        if (weapon.Sprite == null)
                        {
                            throw new InvalidOperationException("먼저 무기 이미지를 지정하세요.");
                        }
                        WeaponMotionExporter.ExportFrame(frame, _set, _weaponIndex);
                        _status = "Project 창에서 출력한 PNG를 선택했습니다.";
                    });
                }
                if (GUILayout.Button("현재 모션 일괄 출력"))
                {
                    RunAction(() => _status = WeaponMotionExporter.ExportClips(_set, new[] { _clips[_clipIndex] }));
                }
                if (GUILayout.Button("전체 모션 일괄 출력"))
                {
                    RunAction(() => _status = WeaponMotionExporter.ExportClips(_set, _clips));
                }
            }
        }

        /// <summary>현재 원본 프레임을 공유하는 모든 무기의 크기와 발 위치를 보정하거나 초기화한다.</summary>
        private void DrawCharacterOptions(Frame frame)
        {
            using (new EditorGUI.DisabledScope(_playing))
            {
                GUILayout.Label("용사 보정 · 현재 프레임 전체 무기", EditorStyles.boldLabel);
                float current = frame.GetCharacterTransform().scale;
                EditorGUI.BeginChangeCheck();
                float scale = EditorGUILayout.Slider("발 기준 배율", current, 0.4f, 1.5f);
                int x = EditorGUILayout.IntSlider("좌우 (px)", frame.CharacterOffset.x, -128, 128);
                int y = EditorGUILayout.IntSlider("상하 (px)", frame.CharacterOffset.y, -128, 128);
                if (EditorGUI.EndChangeCheck())
                {
                    RecordChange();
                    if (!Mathf.Approximately(current, scale))
                    {
                        frame.CharacterScale = scale;
                    }
                    frame.CharacterOffset = new Vector2Int(x, y);
                }
                if (GUILayout.Button("이 프레임을 Idle 기준으로 복원"))
                {
                    RecordChange();
                    frame.CharacterScale = 0f;
                    frame.CharacterOffset = Vector2Int.zero;
                }
                EditorGUILayout.Space();
            }
        }

        /// <summary>에디터 작업 오류를 창에 표시하고 나머지 편집 기능은 유지한다.</summary>
        private void RunAction(Action action)
        {
            try
            {
                _status = null;
                action();
            }
            catch (Exception ex)
            {
                _status = ex.Message;
                Debug.LogException(ex);
            }
        }

        /// <summary>편집 전 상태를 Undo에 기록하고 변경된 프레임을 갱신한다.</summary>
        private void RecordChange()
        {
            Undo.RegisterCompleteObjectUndo(_set, "무기 모션 편집");
            EditorUtility.SetDirty(_set);
            _dirty = true;
            Repaint();
        }

        /// <summary>레이어와 확대율을 선택하고 출력과 같은 칼날 길이로 합성본을 표시한다.</summary>
        private void DrawCanvas(Frame frame)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                _body = GUILayout.Toggle(_body, "몸체");
                _blade = GUILayout.Toggle(_blade, "무기");
                _hand = GUILayout.Toggle(_hand, "손");
                if (EditorGUI.EndChangeCheck())
                {
                    _dirty = true;
                }
                _zoom = GUILayout.Toolbar(_zoom, new[] { "1×", "2×", "4×", "8×" });
            }
            if (_dirty)
            {
                DestroyImmediate(_preview);
                _preview = null;
                _dirty = false;
                try
                {
                    _preview = _renderer.Render(frame, _set, _weaponIndex,
                        out _clipped, _body, _blade, _hand);
                }
                catch (Exception ex)
                {
                    _status = ex.Message;
                }
            }
            if (_preview == null)
            {
                return;
            }
            float zoom = 1 << _zoom;
            _scroll = EditorGUILayout.BeginScrollView(_scroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            Rect area = GUILayoutUtility.GetRect(_preview.width * zoom, _preview.height * zoom,
                GUILayout.ExpandWidth(false), GUILayout.ExpandHeight(false));
            EditorGUI.DrawRect(area, new Color(0.19f, 0.22f, 0.28f));
            GUI.DrawTexture(area, _preview);
            HandleCanvasInput(frame, area, zoom);
            EditorGUILayout.EndScrollView();
            GUILayout.Label(_clipped ? "무기가 512×512 경계에 닿습니다. 위치와 크기를 확인하세요." : "512×512 · 드래그로 편집 · 방향키 1px · Ctrl+Z 실행 취소");
            GUILayout.Label("레이어 표시는 미리보기에만 적용됩니다.", EditorStyles.miniLabel);
        }

        /// <summary>용사 보정을 역변환해 원본 기준 무기 이동량과 브러시 선을 저장한다.</summary>
        private void HandleCanvasInput(Frame frame, Rect area, float zoom)
        {
            Event e = Event.current;
            int control = GUIUtility.GetControlID(FocusType.Keyboard);
            if (e.type == EventType.MouseMove && _tool != 0)
            {
                Repaint();
            }
            if (_playing)
            {
                return;
            }
            var pose = GetPose(frame);
            Vector2 point = new Vector2(e.mousePosition.x - area.x, area.yMax - e.mousePosition.y) / zoom;
            var transform = frame.GetCharacterTransform();
            point = (point - transform.translation) / transform.scale - frame.Source.rect.position;
            if (area.Contains(e.mousePosition) && _tool != 0 && e.type == EventType.Repaint)
            {
                Handles.BeginGUI();
                Handles.color = Color.white;
                Handles.DrawWireDisc(e.mousePosition, Vector3.forward, (_radius + 0.5f) * zoom * transform.scale);
                Handles.EndGUI();
            }
            if (e.type == EventType.MouseDown && e.button == 0 && area.Contains(e.mousePosition))
            {
                GUIUtility.hotControl = control;
                GUIUtility.keyboardControl = control;
                EditorGUIUtility.editingTextField = false;
                _initial = pose.Offset;
                _dragStart = point;
                RecordChange();
                if (_tool != 0)
                {
                    frame.Strokes.Add(new Stroke { Mode = _tool, Radius = _radius });
                }
            }
            if (GUIUtility.hotControl == control)
            {
                if (e.type == EventType.MouseUp)
                {
                    GUIUtility.hotControl = 0;
                    e.Use();
                }
                else if (e.type == EventType.MouseDown || e.type == EventType.MouseDrag)
                {
                    if (_tool == 0)
                    {
                        pose.Offset = _initial + (Vector2)Vector2Int.RoundToInt(point - _dragStart);
                    }
                    else if (area.Contains(e.mousePosition))
                    {
                        frame.Strokes.Last().Points.Add(Vector2Int.FloorToInt(point));
                    }
                    _dirty = true;
                    EditorUtility.SetDirty(_set);
                    Repaint();
                    e.Use();
                }
            }
            if (e.type == EventType.KeyDown && !EditorGUIUtility.editingTextField && _tool == 0)
            {
                var delta = e.keyCode switch
                {
                    KeyCode.LeftArrow => Vector2.left,
                    KeyCode.RightArrow => Vector2.right,
                    KeyCode.UpArrow => Vector2.up,
                    KeyCode.DownArrow => Vector2.down,
                    _ => Vector2.zero
                };
                if (delta != Vector2.zero)
                {
                    RecordChange();
                    pose.Offset += delta;
                    e.Use();
                }
            }
        }
    }
}
