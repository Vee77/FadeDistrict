using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace FadeDistrict
{
    /// <summary>
    /// The practice screen, "Station" style: dark tool metal at the edges, the guards on a comb rail, the head left clear.
    /// Tools sit by the cutting thumb, plain text actions opposite.
    /// </summary>
    public class PracticeUI : MonoBehaviour
    {
        static readonly Color Coal = Hex(0x171514), Cream = Hex(0xEDE4D3), Copper = Hex(0xB0714A), Burnt = Hex(0xC4561F);
        static readonly Color Metal = Hex(0x6E6A66), Soft = Hex(0xB9B0A2), Rule = Hex(0x35302D);
        static readonly Color Plate = new(0.09f, 0.082f, 0.078f, 0.95f), Clear = new(0, 0, 0, 0);

        static Color Hex(int v) => new(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f);

        FadeApp _app;
        Font _font;
        RectTransform _safe, _tools, _refs, _actions, _menu, _rail, _lever, _large, _results, _compare, _stats;
        RawImage[] _shots;
        ClippedPlate _toolPlate;
        CanvasGroup _leverGroup;
        Text _length, _jobName, _jobDetail, _statsText, _resultTitle, _resultBody;
        readonly List<Action> _refresh = new();
        float _statTimer, _worst, _sum;
        int _frames;

        public void Init(FadeApp app)
        {
            _app = app;
            // a condensed face that ships with the operating system, until a licensed font is chosen
            _font = Font.CreateDynamicFontFromOSFont(new[] { "Bahnschrift", "DIN Condensed", "Arial Narrow", "Arial" }, 32);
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

            var brand = Label(_safe, "FADE DISTRICT", 19, Cream, TextAnchor.UpperLeft, 3.5f, FontStyle.Bold);
            Place(brand.rectTransform, new Vector2(0, 1), new Vector2(16, -10), new Vector2(230, 22));
            var sub = Label(_safe, "BARBER CO.", 8, Copper, TextAnchor.UpperLeft, 3.8f);
            Place(sub.rectTransform, new Vector2(0, 1), new Vector2(16, -35), new Vector2(160, 10));

            BuildJob();
            BuildRail();
            BuildTools();
            BuildActions();
            BuildCard();
            BuildResults();
            BuildCompare();

            _stats = Block(_safe, Plate);
            Place(_stats, new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(330, 42));
            _statsText = Label(_stats, "", 10, Cream, TextAnchor.MiddleCenter);
            Stretch(_statsText.rectTransform);
            _stats.gameObject.SetActive(false);

            LayoutSides();
        }

        /// <summary>What the customer asked for. Tapping it brings in the next one.</summary>
        void BuildJob()
        {
            var job = Block(_safe, Clear);
            Place(job, new Vector2(1, 1), new Vector2(-16, -8), new Vector2(250, 56));
            Tap(job, NextTarget);
            var chair = Label(job, "CHAIR 1  ·  " + _app.Customer.name.ToUpper(), 11, Cream, TextAnchor.UpperRight, 1.6f);
            Place(chair.rectTransform, new Vector2(1, 1), new Vector2(0, -3), new Vector2(250, 13));
            _jobName = Label(job, "", 17, Copper, TextAnchor.UpperRight, 1.8f, FontStyle.Bold);
            Place(_jobName.rectTransform, new Vector2(1, 1), new Vector2(0, -18), new Vector2(250, 20));
            _jobDetail = Label(job, "", 10, Cream, TextAnchor.UpperRight, 1.4f);
            Place(_jobDetail.rectTransform, new Vector2(1, 1), new Vector2(0, -40), new Vector2(250, 13));
        }

        void BuildRail()
        {
            var s = _app.Clipper.Settings;
            _rail = Block(_safe, Plate);
            var line = Block(_rail, Metal);
            line.anchorMin = new Vector2(0, 1); line.anchorMax = Vector2.one; line.pivot = new Vector2(0.5f, 1);
            line.offsetMin = new Vector2(0, -1); line.offsetMax = Vector2.zero;

            int n = ClipperSettings.GuardNames.Length;
            for (int i = 0; i < n; i++)
            {
                int index = i;
                var cell = Block(_rail, Clear);
                cell.anchorMin = new Vector2(i / (float)n, 0); cell.anchorMax = new Vector2((i + 1f) / n, 1);
                cell.offsetMin = cell.offsetMax = Vector2.zero;
                var teeth = Rect("teeth", cell).gameObject.AddComponent<CombTeeth>();
                teeth.raycastTarget = false;
                var tr = teeth.rectTransform;
                tr.anchorMin = new Vector2(0, 1); tr.anchorMax = Vector2.one; tr.pivot = new Vector2(0.5f, 1);
                var label = Label(cell, ClipperSettings.GuardNames[i], 17, Cream, TextAnchor.MiddleCenter);
                Stretch(label.rectTransform);
                label.rectTransform.offsetMax = new Vector2(0, -8);
                Tap(cell, () => { s.guard = index; s.trimmer = false; });
                _refresh.Add(() =>
                {
                    bool on = !s.trimmer && s.guard == index;
                    label.color = on ? Burnt : Cream;
                    label.fontSize = on ? 22 : 17;
                    label.fontStyle = on ? FontStyle.Bold : FontStyle.Normal;
                    teeth.color = on ? Burnt : Metal;
                    tr.offsetMin = new Vector2(6, on ? -14 : -10); tr.offsetMax = new Vector2(-6, -1);
                });
            }

            _length = Label(_safe, "", 27, Cream, TextAnchor.LowerLeft, 0f, FontStyle.Bold);

            _lever = Block(_safe, Metal);
            _leverGroup = _lever.gameObject.AddComponent<CanvasGroup>();
            var levers = new[] { ("OPEN", Lever.Open), ("HALF", Lever.Half), ("CLOSED", Lever.Closed) };
            for (int i = 0; i < 3; i++)
            {
                var (name, value) = levers[i];
                var segment = Block(_lever, Coal);
                Place(segment, new Vector2(0, 0.5f), new Vector2(1 + i * 60, 0), new Vector2(60, 30));
                var label = Label(segment, name, 10, Cream, TextAnchor.MiddleCenter, 1.4f);
                Stretch(label.rectTransform);
                var image = segment.GetComponent<Image>();
                Tap(segment, () => s.lever = value);
                _refresh.Add(() =>
                {
                    bool on = s.lever == value;
                    image.color = on ? Cream : Coal;
                    label.color = on ? Coal : Cream;
                });
            }
        }

        void BuildTools()
        {
            var s = _app.Clipper.Settings;
            _toolPlate = Rect("tools", _safe).gameObject.AddComponent<ClippedPlate>();
            _toolPlate.color = Plate;
            _toolPlate.edge = Copper;
            _tools = _toolPlate.rectTransform;

            Tool(0, "CLIPPER", Strokes.Clipper, () => s.trimmer = false, () => !s.trimmer);
            Tool(1, "TRIMMER", Strokes.Trimmer, () => s.trimmer = true, () => s.trimmer);
            Tool(2, "SCOOP", Strokes.Scoop, () => s.scoop = !s.scoop, () => s.scoop && !s.trimmer);
            Tool(3, "PRECISE", Strokes.Precise, () => s.precision = !s.precision, () => s.precision);
        }

        void Tool(int slot, string name, Vector2[][] icon, Action run, Func<bool> on)
        {
            var cell = Block(_tools, Clear);
            Place(cell, new Vector2(0.5f, 1), new Vector2(0, -12 - slot * 52), new Vector2(60, 52));
            var glyph = Rect("icon", cell).gameObject.AddComponent<Strokes>();
            glyph.paths = icon;
            glyph.raycastTarget = false;
            Place(glyph.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(24, 24));
            var label = Label(cell, name, 8, Soft, TextAnchor.LowerCenter, 1.2f);
            Place(label.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(60, 10));
            if (slot < 3)
            {
                var divider = Block(cell, Rule);
                Place(divider, new Vector2(0.5f, 0), Vector2.zero, new Vector2(52, 1));
            }
            var fill = cell.GetComponent<Image>();
            Tap(cell, run);
            _refresh.Add(() =>
            {
                bool active = on();
                fill.color = active ? Copper : Clear;
                label.color = active ? Coal : Soft;
                glyph.color = active ? Coal : Soft;
            });
        }

        void BuildActions()
        {
            _actions = Rect("actions", _safe);
            TextRow(_actions, 0, 74, "UNDO", () => _app.Field.Undo());
            TextRow(_actions, 1, 74, "GUIDES", () => _app.ShowGuides = !_app.ShowGuides, () => _app.ShowGuides);
            TextRow(_actions, 2, 74, "TURN", () => _app.Controls.RotateOnly = !_app.Controls.RotateOnly, () => _app.Controls.RotateOnly);
            TextRow(_actions, 3, 74, "SCORE", () => _app.Score());
            TextRow(_actions, 4, 74, "MENU", () => ShowMenu(!_menu.gameObject.activeSelf), () => _menu.gameObject.activeSelf);

            _menu = Block(_safe, Coal);
            var edge = Block(_menu, Copper);
            edge.anchorMin = Vector2.zero; edge.anchorMax = new Vector2(0, 1); edge.pivot = new Vector2(0, 0.5f);
            edge.offsetMin = Vector2.zero; edge.offsetMax = new Vector2(2, 0);
            int row = 0;
            void Item(string name, Action run, Func<bool> on = null) => TextRow(_menu, row++, 114, name, run, on);
            Item("NEXT CUT", () => { NextTarget(); ShowMenu(false); });
            Item("NEXT CUSTOMER", () => _app.NextCustomer());
            Item("RESET", () => { _app.ResetHaircut(); ShowMenu(false); });
            Item("LENGTH MAP", () => { _app.ShowLengthMap = !_app.ShowLengthMap; _app.ShowMistakes = false; }, () => _app.ShowLengthMap);
            Item("SOUND", () => _app.Feedback.Sound = !_app.Feedback.Sound, () => _app.Feedback.Sound);
            Item("HAIR FALL", () => _app.Feedback.Particles = !_app.Feedback.Particles, () => _app.Feedback.Particles);
            Item("HAPTICS", () => _app.Feedback.Haptics = !_app.Feedback.Haptics, () => _app.Feedback.Haptics);
            Item("LEFT HAND", () => { _app.LeftHanded = !_app.LeftHanded; LayoutSides(); }, () => _app.LeftHanded);
            Item("STATS", () => _stats.gameObject.SetActive(!_stats.gameObject.activeSelf), () => _stats.gameObject.activeSelf);
            _menu.gameObject.SetActive(false);
        }

        void ShowMenu(bool on) => _menu.gameObject.SetActive(on);

        /// <summary>A plain word that does something; a copper rule under it shows it is on.</summary>
        void TextRow(RectTransform column, int row, float width, string name, Action run, Func<bool> on = null)
        {
            var cell = Block(column, Clear);
            Place(cell, new Vector2(0, 1), new Vector2(column == _menu ? 8 : 0, -row * 30 - (column == _menu ? 4 : 0)), new Vector2(width, 30));
            var label = Label(cell, name, 11, Soft, TextAnchor.MiddleLeft, 1.8f);
            Stretch(label.rectTransform);
            var rule = Block(cell, Copper);
            Place(rule, new Vector2(0, 0), new Vector2(0, 6), new Vector2(Mathf.Min(width, name.Length * 7.6f), 2));
            rule.GetComponent<Image>().raycastTarget = false;
            rule.gameObject.SetActive(false);
            Tap(cell, run);
            if (on != null)
                _refresh.Add(() =>
                {
                    bool active = on();
                    label.color = active ? Cream : Soft;
                    rule.gameObject.SetActive(active);
                });
        }

        /// <summary>The reference pictures of the asked-for cut; tap one for a large view that spins.</summary>
        void BuildCard()
        {
            _refs = Rect("references", _safe);
            for (int i = 0; i < 3; i++)
            {
                var picture = Picture(_refs, _app.Preview.Cards[i]);
                Place(picture.rectTransform, new Vector2(0, 1), new Vector2(3, -i * 53), new Vector2(58, 50));
                var mark = Block(_refs, Copper);
                Place(mark, new Vector2(0, 1), new Vector2(0, -i * 53), new Vector2(3, 50));
                float yaw = i == 0 ? 35f : i == 1 ? 90f : 180f;
                picture.gameObject.AddComponent<Button>().onClick.AddListener(() =>
                {
                    _app.Preview.LargeYaw = yaw;
                    ShowLarge(true);
                });
            }

            _large = Block(_safe, Coal);
            Place(_large, new Vector2(0.5f, 0.5f), new Vector2(0, 26), new Vector2(316, 300));
            var view = Picture(_large, _app.Preview.Large);
            Place(view.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(300, 262));
            view.gameObject.AddComponent<DragSpin>().Init(_app.Preview);
            var hint = Label(_large, "DRAG TO SPIN", 9, Metal, TextAnchor.MiddleLeft, 1.4f);
            Place(hint.rectTransform, new Vector2(0, 0), new Vector2(10, 4), new Vector2(140, 22));
            Framed(_large, "CLOSE", new Vector2(1, 0), new Vector2(-8, 4), new Vector2(72, 24), () => ShowLarge(false));
            _large.gameObject.SetActive(false);
        }

        void BuildResults()
        {
            var top = new Vector2(0.5f, 1);
            _results = Block(_safe, Plate);
            // off to one side, so the head stays visible behind the verdict
            Place(_results, new Vector2(0.5f, 0.5f), new Vector2(210, 22), new Vector2(196, 304));
            var edge = Block(_results, Copper);
            Place(edge, top, Vector2.zero, new Vector2(196, 2));
            _resultTitle = Label(_results, "", 26, Copper, TextAnchor.MiddleCenter, 1f, FontStyle.Bold);
            Place(_resultTitle.rectTransform, top, new Vector2(0, -8), new Vector2(180, 30));
            _resultBody = Label(_results, "", 11, Cream, TextAnchor.UpperCenter);
            _resultBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            _resultBody.lineSpacing = 1.2f;
            Place(_resultBody.rectTransform, top, new Vector2(0, -42), new Vector2(176, 150));
            var mistakes = Framed(_results, "SHOW MISTAKES", top, new Vector2(0, -196), new Vector2(160, 30),
                                  () => { _app.ShowMistakes = !_app.ShowMistakes; _app.ShowLengthMap = false; });
            _refresh.Add(() =>
            {
                mistakes.fill.color = _app.ShowMistakes ? Cream : Coal;
                mistakes.label.color = _app.ShowMistakes ? Coal : Cream;
            });
            Framed(_results, "BEFORE & AFTER", top, new Vector2(0, -232), new Vector2(160, 30), ShowCompare);
            Framed(_results, "KEEP CUTTING", top, new Vector2(0, -268), new Vector2(160, 30), () => { _app.CloseReport(); _app.ShowMistakes = false; });
            _results.gameObject.SetActive(false);
        }

        void BuildCompare()
        {
            var top = new Vector2(0.5f, 1);
            _compare = Block(_safe, Coal);
            Place(_compare, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(520, 382));
            var was = Label(_compare, "WALKED IN", 12, Soft, TextAnchor.MiddleCenter, 2f);
            Place(was.rectTransform, top, new Vector2(-126, -8), new Vector2(240, 16));
            var now = Label(_compare, "WALKING OUT", 12, Copper, TextAnchor.MiddleCenter, 2f, FontStyle.Bold);
            Place(now.rectTransform, top, new Vector2(126, -8), new Vector2(240, 16));
            _shots = new RawImage[4];
            for (int i = 0; i < 4; i++)
            {
                _shots[i] = Picture(_compare, null);
                Place(_shots[i].rectTransform, top, new Vector2(i < 2 ? -126 : 126, -28 - (i % 2) * 162), new Vector2(182, 157));
            }
            Framed(_compare, "DONE", new Vector2(0.5f, 0), new Vector2(0, 5), new Vector2(120, 24), () => _compare.gameObject.SetActive(false));
            _compare.gameObject.SetActive(false);
        }

        void ShowCompare()
        {
            _app.TakeBeforeAndAfter();
            var p = _app.Preview;
            _shots[0].texture = p.Then[0]; _shots[1].texture = p.Then[1];
            _shots[2].texture = p.Now[0]; _shots[3].texture = p.Now[1];
            _compare.gameObject.SetActive(true);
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

        /// <summary>Swaps everything that belongs to a hand when the player changes sides.</summary>
        void LayoutSides()
        {
            bool left = _app.LeftHanded;
            float tool = left ? 0f : 1f, other = 1f - tool;
            float Toward(float side, float x) => side > 0.5f ? -x : x;

            Place(_tools, new Vector2(tool, 1), new Vector2(0, -68), new Vector2(60, 232));
            _toolPlate.Mirrored = left;
            Place(_refs, new Vector2(other, 1), new Vector2(Toward(other, 14), -60), new Vector2(61, 156));
            Place(_actions, new Vector2(other, 0), new Vector2(Toward(other, 16), 10), new Vector2(74, 150));
            Place(_menu, new Vector2(other, 0), new Vector2(Toward(other, 92), 62), new Vector2(128, 278));

            _rail.anchorMin = Vector2.zero; _rail.anchorMax = new Vector2(1, 0); _rail.pivot = new Vector2(0.5f, 0);
            _rail.offsetMin = new Vector2(left ? 74 : 170, 0);
            _rail.offsetMax = new Vector2(left ? -170 : -74, 56);
            Place(_length.rectTransform, new Vector2(other, 0), new Vector2(Toward(other, 170), 60), new Vector2(110, 30));
            _length.alignment = left ? TextAnchor.LowerRight : TextAnchor.LowerLeft;
            Place(_lever, new Vector2(tool, 0), new Vector2(Toward(tool, 74), 62), new Vector2(182, 32));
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
            _length.text = $"{(s.trimmer ? 0.2f : s.LengthMm):0.0#} <size=11><color=#B0714A>MM</color></size>";
            _leverGroup.alpha = s.trimmer ? 0.35f : 1f;

            var target = _app.Target;
            if (target == null) { _jobName.text = "FREE PRACTICE"; _jobDetail.text = "TAP TO SEAT A CUSTOMER"; }
            else
            {
                // "Mid skin fade, clean blend. Guard 5 on top." -> the cut, then the rest
                var request = target.Style.request;
                int comma = request.IndexOf(',');
                _jobName.text = request.Substring(0, comma).ToUpper();
                _jobDetail.text = request.Substring(comma + 1).Trim().TrimEnd('.').ToUpper();
            }
            _refs.gameObject.SetActive(target != null);
            if (target == null) ShowLarge(false);

            var report = _app.Report;
            _results.gameObject.SetActive(report != null);
            if (report == null) return;
            _resultTitle.text = $"{report.overall} / 100";
            _resultBody.text = $"{report.Stars} OF 5 STARS\nLENGTH  {report.accuracy}\nBLEND  {report.blend}\n"
                             + $"SYMMETRY  {report.symmetry}\nTIME  {(int)report.seconds / 60}:{(int)report.seconds % 60:00}\n{report.tip}\n\n\"{_app.Customer.Reaction(report.overall)}\"";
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

        /// <summary>A square-cornered slab. A clear one is still a touch target.</summary>
        static RectTransform Block(Transform parent, Color color)
        {
            var r = Rect("block", parent);
            r.gameObject.AddComponent<Image>().color = color;
            return r;
        }

        Text Label(Transform parent, string text, int size, Color color, TextAnchor anchor, float tracking = 0f, FontStyle style = FontStyle.Normal)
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
            if (tracking > 0f) r.gameObject.AddComponent<Tracking>().spacing = tracking;
            return t;
        }

        void Tap(RectTransform r, Action run)
        {
            var button = r.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => { run(); Refresh(); });
        }

        (Image fill, Text label) Framed(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size, Action run)
        {
            var frame = Block(parent, Metal);
            Place(frame, anchor, offset, size);
            var inner = Block(frame, Coal);
            Stretch(inner);
            inner.offsetMin = Vector2.one;
            inner.offsetMax = -Vector2.one;
            var label = Label(inner, name, 11, Cream, TextAnchor.MiddleCenter, 1.6f);
            Stretch(label.rectTransform);
            Tap(frame, run);
            return (inner.GetComponent<Image>(), label);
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
