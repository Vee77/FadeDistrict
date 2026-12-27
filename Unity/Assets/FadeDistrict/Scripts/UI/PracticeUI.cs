using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace FadeDistrict
{
    /// <summary>The practice screen: guard chips along the bottom, tool controls by the cutting thumb, actions opposite.</summary>
    public class PracticeUI : MonoBehaviour
    {
        static readonly Color Panel = new(0.075f, 0.068f, 0.062f, 0.90f);
        static readonly Color Chip = new(0.16f, 0.145f, 0.132f, 0.96f);
        static readonly Color Brass = new(0.82f, 0.62f, 0.34f, 1f);
        static readonly Color Ink = new(0.93f, 0.90f, 0.85f, 1f);
        static readonly Color Dim = new(0.62f, 0.58f, 0.53f, 1f);

        FadeApp _app;
        Font _font;
        Sprite _round;
        RectTransform _safe, _toolColumn, _actionColumn, _settings, _card, _large, _results, _stats;
        Text _readout, _request, _statsText, _cardName, _resultTitle, _resultBody;
        readonly List<Action> _refresh = new();
        float _statTimer, _worst, _sum;
        int _frames;

        public void Init(FadeApp app)
        {
            _app = app;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _round = RoundSprite(48, 16);
            Build();
            Refresh();
        }

        void Build()
        {
            var events = new GameObject("events");
            events.AddComponent<EventSystem>();
            events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var canvasGo = new GameObject("ui", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(844, 390);   // iPhone points, landscape
            scaler.matchWidthOrHeight = 1f;

            _safe = Rect("safe", canvasGo.transform);
            ApplySafeArea();

            var s = _app.Clipper.Settings;
            var top = new Vector2(0.5f, 1);

            // title, tool readout and what the customer asked for
            var title = Label(_safe, "FADE DISTRICT", 15, Ink, TextAnchor.UpperCenter, FontStyle.Bold);
            Place(title.rectTransform, top, new Vector2(0, -8), new Vector2(300, 20));
            _readout = Label(_safe, "", 11, Brass, TextAnchor.UpperCenter);
            Place(_readout.rectTransform, top, new Vector2(0, -27), new Vector2(420, 16));
            _request = Label(_safe, "", 10, Ink, TextAnchor.UpperCenter, FontStyle.Italic);
            Place(_request.rectTransform, top, new Vector2(0, -41), new Vector2(420, 14));

            // guard chips
            var guards = Box(_safe, Panel);
            int n = ClipperSettings.GuardNames.Length;
            Place(guards, new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(n * 40 + 58, 50));
            var gl = Label(guards, "GUARD", 9, Dim, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(gl.rectTransform, new Vector2(0, 0.5f), new Vector2(6, 0), new Vector2(42, 20));
            for (int i = 0; i < n; i++)
            {
                int index = i;
                Button(guards, ClipperSettings.GuardNames[i], new Vector2(0, 0.5f), new Vector2(50 + i * 40, 0), new Vector2(38, 44),
                       () => { s.guard = index; s.trimmer = false; }, () => !s.trimmer && s.guard == index, 15);
            }

            // tool column: lever, scoop, precision, trimmer
            _toolColumn = Box(_safe, Panel);
            var ll = Label(_toolColumn, "LEVER", 9, Dim, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(ll.rectTransform, top, new Vector2(0, -4), new Vector2(80, 16));
            var levers = new[] { ("Open", Lever.Open), ("Half", Lever.Half), ("Closed", Lever.Closed) };
            for (int i = 0; i < 3; i++)
            {
                var (name, value) = levers[i];
                Button(_toolColumn, name, top, new Vector2(0, -22 - i * 34), new Vector2(76, 32),
                       () => s.lever = value, () => s.lever == value);
            }
            Button(_toolColumn, "Scoop", top, new Vector2(0, -134), new Vector2(76, 36), () => s.scoop = !s.scoop, () => s.scoop);
            Button(_toolColumn, "Precision", top, new Vector2(0, -174), new Vector2(76, 36), () => s.precision = !s.precision, () => s.precision);
            Button(_toolColumn, "Trimmer", top, new Vector2(0, -214), new Vector2(76, 36), () => s.trimmer = !s.trimmer, () => s.trimmer);

            // actions
            _actionColumn = Box(_safe, Panel);
            int row = 0;
            void Action(RectTransform column, string name, System.Action run, Func<bool> on = null)
            {
                Button(column, name, top, new Vector2(0, -6 - row++ * 32), new Vector2(76, 30), run, on);
            }
            Action(_actionColumn, "Undo", () => _app.Field.Undo());
            Action(_actionColumn, "Reset", () => _app.ResetHaircut());
            Action(_actionColumn, "Turn only", () => _app.Controls.RotateOnly = !_app.Controls.RotateOnly, () => _app.Controls.RotateOnly);
            Action(_actionColumn, "Length map", () => { _app.ShowLengthMap = !_app.ShowLengthMap; _app.ShowMistakes = false; }, () => _app.ShowLengthMap);
            Action(_actionColumn, "Target", NextTarget, () => _app.Target != null);
            Action(_actionColumn, "Guides", () => _app.ShowGuides = !_app.ShowGuides, () => _app.ShowGuides);
            Action(_actionColumn, "Score", () => _app.Score());
            Action(_actionColumn, "Settings", () => _settings.gameObject.SetActive(!_settings.gameObject.activeSelf), () => _settings.gameObject.activeSelf);

            _settings = Box(_safe, Panel);
            row = 0;
            Action(_settings, "Left hand", () => { _app.LeftHanded = !_app.LeftHanded; LayoutColumns(); }, () => _app.LeftHanded);
            Action(_settings, "Sound", () => _app.Feedback.Sound = !_app.Feedback.Sound, () => _app.Feedback.Sound);
            Action(_settings, "Hair fall", () => _app.Feedback.Particles = !_app.Feedback.Particles, () => _app.Feedback.Particles);
            Action(_settings, "Haptics", () => _app.Feedback.Haptics = !_app.Feedback.Haptics, () => _app.Feedback.Haptics);
            Action(_settings, "Stats", () => _stats.gameObject.SetActive(!_stats.gameObject.activeSelf), () => _stats.gameObject.activeSelf);
            _settings.gameObject.SetActive(false);

            BuildCard();
            BuildResults();

            // performance overlay
            _stats = Box(_safe, Panel);
            Place(_stats, top, new Vector2(0, -58), new Vector2(330, 42));
            _statsText = Label(_stats, "", 10, Ink, TextAnchor.MiddleCenter);
            Stretch(_statsText.rectTransform);
            _stats.gameObject.SetActive(false);

            LayoutColumns();
        }

        /// <summary>The reference pictures of the asked-for cut; tap one for a large view that spins.</summary>
        void BuildCard()
        {
            var top = new Vector2(0.5f, 1);
            _card = Box(_safe, Panel);
            _cardName = Label(_card, "", 10, Brass, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(_cardName.rectTransform, top, new Vector2(0, -3), new Vector2(90, 16));
            for (int i = 0; i < 3; i++)
            {
                var picture = Picture(_card, _app.Preview.Cards[i]);
                Place(picture.rectTransform, top, new Vector2(0, -21 - i * 76), new Vector2(86, 74));
                float yaw = i == 0 ? 35f : i == 1 ? 90f : 180f;
                picture.gameObject.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(() =>
                {
                    _app.Preview.LargeYaw = yaw;
                    ShowLarge(true);
                });
            }

            _large = Box(_safe, Panel);
            Place(_large, new Vector2(0.5f, 0.5f), new Vector2(0, -4), new Vector2(336, 320));
            var view = Picture(_large, _app.Preview.Large);
            Place(view.rectTransform, top, new Vector2(0, -8), new Vector2(320, 280));
            view.gameObject.AddComponent<DragSpin>().Init(_app.Preview);
            var hint = Label(_large, "drag to spin", 9, Dim, TextAnchor.MiddleLeft);
            Place(hint.rectTransform, new Vector2(0, 0), new Vector2(12, 8), new Vector2(120, 20));
            Button(_large, "Close", new Vector2(1, 0), new Vector2(-8, 4), new Vector2(76, 26), () => ShowLarge(false));
            _large.gameObject.SetActive(false);
        }

        void BuildResults()
        {
            var top = new Vector2(0.5f, 1);
            _results = Box(_safe, Panel);
            // off to one side, so the head stays visible behind the verdict
            Place(_results, new Vector2(0.5f, 0.5f), new Vector2(210, 6), new Vector2(196, 250));
            _resultTitle = Label(_results, "", 20, Brass, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(_resultTitle.rectTransform, top, new Vector2(0, -10), new Vector2(180, 28));
            _resultBody = Label(_results, "", 11, Ink, TextAnchor.UpperCenter);
            _resultBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            _resultBody.lineSpacing = 1.25f;
            Place(_resultBody.rectTransform, top, new Vector2(0, -44), new Vector2(176, 126));
            Button(_results, "Show mistakes", top, new Vector2(0, -176), new Vector2(160, 30),
                   () => { _app.ShowMistakes = !_app.ShowMistakes; _app.ShowLengthMap = false; }, () => _app.ShowMistakes);
            Button(_results, "Keep cutting", top, new Vector2(0, -212), new Vector2(160, 30), () => { _app.CloseReport(); _app.ShowMistakes = false; });
            _results.gameObject.SetActive(false);
        }

        void NextTarget()
        {
            int next = _app.TargetIndex + 1;
            _app.SelectTarget(next >= FadeStyle.All.Length ? -1 : next);
            ShowLarge(false);
        }

        void ShowLarge(bool on)
        {
            _app.Preview.ShowLarge = on;
            _large.gameObject.SetActive(on);
        }

        void LayoutColumns()
        {
            float tool = _app.LeftHanded ? 0f : 1f, other = 1f - tool;
            float Inset(float side, float x) => side > 0.5f ? -x : x;
            Place(_toolColumn, new Vector2(tool, 0.5f), new Vector2(Inset(tool, 10), 14), new Vector2(86, 256));
            Place(_actionColumn, new Vector2(other, 0.5f), new Vector2(Inset(other, 10), 14), new Vector2(86, 266));
            Place(_settings, new Vector2(other, 0.5f), new Vector2(Inset(other, 102), -12), new Vector2(86, 170));
            Place(_card, new Vector2(other, 0.5f), new Vector2(Inset(other, 102), 14), new Vector2(94, 252));
        }

        void ApplySafeArea()
        {
            var safe = Screen.safeArea;
            _safe.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            _safe.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            _safe.offsetMin = _safe.offsetMax = Vector2.zero;
        }

        void Refresh()
        {
            foreach (var r in _refresh) r();
            var s = _app.Clipper.Settings;
            string guard = s.guard == 0 ? "No guard" : "Guard " + ClipperSettings.GuardNames[s.guard];
            _readout.text = s.trimmer ? "T-blade trimmer  ·  to the skin" + (s.precision ? "  ·  precision" : "")
                          : $"{guard}  ·  lever {s.lever.ToString().ToLower()}  ·  {s.LengthMm:0.0#} mm"
                            + (s.scoop ? "  ·  scoop" : "") + (s.precision ? "  ·  precision" : "");

            var target = _app.Target;
            _request.text = target == null ? "Free practice" : $"Customer: “{target.Style.request}”";
            _cardName.text = target?.Style.name.ToUpper() ?? "";
            _card.gameObject.SetActive(target != null && !_settings.gameObject.activeSelf);
            if (target == null) ShowLarge(false);

            var report = _app.Report;
            _results.gameObject.SetActive(report != null);
            if (report == null) return;
            _resultTitle.text = $"{report.overall} / 100";
            _resultBody.text = $"{report.Stars} of 5 stars\nLength accuracy  {report.accuracy}\nBlend  {report.blend}\n"
                             + $"Symmetry  {report.symmetry}\nTime  {(int)report.seconds / 60}:{(int)report.seconds % 60:00}\n{report.tip}";
        }

        void Update()
        {
            Refresh();
            float ms = Time.unscaledDeltaTime * 1000f;
            _sum += ms;
            _frames++;
            _worst = Mathf.Max(_worst, ms);
            _statTimer += Time.unscaledDeltaTime;
            if (_statTimer < 0.5f) return;
            float avg = _sum / _frames;
            _statsText.text = $"{1000f / avg:0} fps   {avg:0.0} ms avg   {_worst:0.0} ms worst   cut {_app.LastStampMs:0.0} ms\n"
                            + $"{_app.Hair.DrawnStrands:N0} of {_app.Hair.StrandCount:N0} strands   "
                            + $"{_app.Hair.DrawnStrands * HairRenderer.Segments * 2:N0} hair tris   {Screen.width}×{Screen.height}";
            _statTimer = _sum = _worst = 0f;
            _frames = 0;
        }

        // ---- small builders ----

        static RectTransform Rect(string name, Transform parent)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            return r;
        }

        static void Place(RectTransform r, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            r.anchorMin = r.anchorMax = r.pivot = anchor;
            r.anchoredPosition = offset;
            r.sizeDelta = size;
        }

        static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        RawImage Picture(Transform parent, Texture texture)
        {
            var image = Rect("picture", parent).gameObject.AddComponent<RawImage>();
            image.texture = texture;
            return image;
        }

        RectTransform Box(Transform parent, Color color)
        {
            var r = Rect("box", parent);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = _round;
            img.type = Image.Type.Sliced;
            img.color = color;
            return r;
        }

        Text Label(Transform parent, string text, int size, Color color, TextAnchor anchor, FontStyle style = FontStyle.Normal)
        {
            var r = Rect("label", parent);
            var t = r.gameObject.AddComponent<Text>();
            t.font = _font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.fontStyle = style;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        void Button(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size, System.Action run,
                    Func<bool> on = null, int fontSize = 12)
        {
            var r = Box(parent, Chip);
            Place(r, anchor, offset, size);
            var button = r.gameObject.AddComponent<UnityEngine.UI.Button>();
            var label = Label(r, name, fontSize, Ink, TextAnchor.MiddleCenter);
            Stretch(label.rectTransform);
            var image = r.GetComponent<Image>();
            var colors = button.colors;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            button.colors = colors;
            button.onClick.AddListener(() => { run(); Refresh(); });
            if (on != null)
                _refresh.Add(() =>
                {
                    bool active = on();
                    image.color = active ? Brass : Chip;
                    label.color = active ? new Color(0.09f, 0.07f, 0.05f) : Ink;
                });
        }

        static Sprite RoundSprite(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(radius - (x + 0.5f), x + 0.5f - (size - radius), 0f);
                float dy = Mathf.Max(radius - (y + 0.5f), y + 0.5f - (size - radius), 0f);
                float a = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new UnityEngine.Rect(0, 0, size, size), Vector2.one * 0.5f, 100f * size / 48f * 1.6f, 0,
                                 SpriteMeshType.FullRect, Vector4.one * radius);
        }
    }

    /// <summary>Dragging across the large reference view walks around it.</summary>
    public class DragSpin : MonoBehaviour, IDragHandler
    {
        TargetPreview _preview;
        public void Init(TargetPreview preview) => _preview = preview;
        public void OnDrag(PointerEventData e) => _preview.LargeYaw += e.delta.x * 300f / Mathf.Max(Screen.height, 1);
    }
}
