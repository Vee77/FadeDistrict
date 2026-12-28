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
    public partial class PracticeUI : MonoBehaviour
    {
        static readonly Color Coal = Theme.Black, Cream = Theme.Cream, Gold = Theme.Gold, Bright = Theme.GoldLight;
        static readonly Color Metal = Theme.Chrome, Soft = Theme.Soft, Rule = Theme.Seam;
        static readonly Color Plate = new(0.065f, 0.055f, 0.05f, 0.95f), Clear = new(0, 0, 0, 0);

        FadeApp _app;
        Font _font;
        RectTransform _coach, _coachBar, _tag;
        Text _coachTitle, _coachHint, _tagText, _pop;
        AudioSource _chime;
        int _slips;
        float _slipUntil;
        float _flash;
        int _advances;
        RectTransform _job, _safe, _tools, _refs, _actions, _menu, _rail, _lever, _large, _results, _compare, _stats;
        RawImage[] _shots;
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
            var sub = Label(_safe, "BARBER CO.", 8, Gold, TextAnchor.UpperLeft, 3.8f);
            Place(sub.rectTransform, new Vector2(0, 1), new Vector2(16, -35), new Vector2(160, 10));

            BuildJob();
            BuildCoach();
            BuildRail();
            BuildTools();
            BuildActions();
            BuildCard();
            BuildResults();
            BuildCompare();
            BuildMeter();

            _stats = Block(_safe, Plate);
            Place(_stats, new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(330, 42));
            _statsText = Label(_stats, "", 10, Cream, TextAnchor.MiddleCenter);
            Stretch(_statsText.rectTransform);
            _stats.gameObject.SetActive(false);

            LayoutSides();
            BuildSplash(canvasGo.transform);
            BuildHome(canvasGo.transform);
        }

        /// <summary>What the customer asked for. Tapping it brings in the next one.</summary>
        void BuildJob()
        {
            var job = _job = Block(_safe, Clear);
            Place(job, new Vector2(1, 1), new Vector2(-16, -8), new Vector2(250, 56));
            Tap(job, NextTarget);
            var chair = Label(job, "CHAIR 1  ·  " + _app.Customer.name.ToUpper(), 11, Cream, TextAnchor.UpperRight, 1.6f);
            Place(chair.rectTransform, new Vector2(1, 1), new Vector2(0, -3), new Vector2(250, 13));
            _jobName = Label(job, "", 17, Gold, TextAnchor.UpperRight, 1.8f, FontStyle.Bold);
            Place(_jobName.rectTransform, new Vector2(1, 1), new Vector2(0, -18), new Vector2(250, 20));
            _jobDetail = Label(job, "", 10, Cream, TextAnchor.UpperRight, 1.4f);
            Place(_jobDetail.rectTransform, new Vector2(1, 1), new Vector2(0, -40), new Vector2(250, 13));
        }

        /// <summary>Top centre: which step, which guard, how far along. A tag on the head names the line.</summary>
        void BuildCoach()
        {
            var top = new Vector2(0.5f, 1);
            _coach = Panel(_safe);
            Place(_coach, top, new Vector2(0, -6), new Vector2(330, 48));
            _coachTitle = Label(_coach, "", 17, Cream, TextAnchor.MiddleCenter, 0.6f, FontStyle.Bold);
            Place(_coachTitle.rectTransform, top, new Vector2(0, -4), new Vector2(250, 22));
            _coachHint = Label(_coach, "", FadeApp.Demo ? 8 : 10, Soft, TextAnchor.MiddleCenter, FadeApp.Demo ? 0.3f : 0.6f);     // wider font in the browser
            Place(_coachHint.rectTransform, top, new Vector2(0, -26), new Vector2(250, 14));
            var track = Block(_coach, Rule);
            Place(track, new Vector2(0, 0), Vector2.zero, new Vector2(330, 4));
            _coachBar = Block(track, Theme.Red);
            _coachBar.anchorMin = Vector2.zero; _coachBar.anchorMax = new Vector2(0, 1); _coachBar.pivot = new Vector2(0, 0.5f);
            _coachBar.offsetMin = _coachBar.offsetMax = Vector2.zero;
            Arrow(new Vector2(0, 0.5f), 6, -1, () => _app.CoachGo(_app.Coach.Index - 1));
            Arrow(new Vector2(1, 0.5f), -6, 1, CoachNext);

            // the barber calls out each finished step in big letters, with a little two-note chime
            _pop = Label(_safe, "", 30, Cream, TextAnchor.MiddleCenter, 1f, FontStyle.Bold);
            Place(_pop.rectTransform, top, new Vector2(0, -62), new Vector2(500, 40));
            _pop.gameObject.AddComponent<Outline>().effectDistance = new Vector2(1.5f, -1.5f);
            _pop.gameObject.SetActive(false);
            _chime = gameObject.AddComponent<AudioSource>();
            _chime.playOnAwake = false;
            _chime.clip = Chime();

            _tag = Block(_safe, new Color(1f, 0.90f, 0.20f, 0.96f));
            _tag.anchorMin = _tag.anchorMax = new Vector2(0.5f, 0.5f);
            _tag.pivot = new Vector2(0f, 0.5f);
            _tag.sizeDelta = new Vector2(96, 22);
            _tag.GetComponent<Image>().raycastTarget = false;
            _tagText = Label(_tag, "", 11, Coal, TextAnchor.MiddleCenter, 0f, FontStyle.Bold);
            Stretch(_tagText.rectTransform);
        }

        /// <summary>A step button on the coach's bar, with a drawn chevron rather than a typed "&lt;".</summary>
        void Arrow(Vector2 side, float x, float way, System.Action run)
        {
            var (fill, label) = Framed(_coach, "", side, new Vector2(x, 2), new Vector2(34, 34), run);
            Destroy(label.gameObject);
            var icon = Rect("chevron", fill.transform).gameObject.AddComponent<Strokes>();
            icon.paths = new[] { new[] { new Vector2(12f - 4f * way, 4f), new Vector2(12f + 5f * way, 12f), new Vector2(12f - 4f * way, 20f) } };
            icon.weight = 3.2f;
            icon.color = Bright;
            icon.raycastTarget = false;
            Place(icon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20, 20));
        }

        static AudioClip Chime()
        {
            const int rate = 44100;
            var data = new float[rate * 2 / 5];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate, since = t < 0.11f ? t : t - 0.11f;
                data[i] = Mathf.Sin(2f * Mathf.PI * (t < 0.11f ? 880f : 1320f) * t) * Mathf.Exp(-since * 11f) * Mathf.Min(1f, since * 300f) * 0.25f;
            }
            var clip = AudioClip.Create("step done", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void CoachNext()
        {
            var coach = _app.Coach;
            if (!coach.Finished) { _app.CoachGo(coach.Index + 1); return; }
            if (_app.TargetIndex == FadeStyle.Buzz && Career.Mode == GameMode.Practice) _app.SelectTarget(1);   // straight on to the first fade
            else _app.Score();
        }

        void RefreshCoach()
        {
            bool on = _app.Coaching && _app.Report == null;
            _coach.gameObject.SetActive(on);
            _pop.gameObject.SetActive(on && Time.unscaledTime < _flash);
            _tag.gameObject.SetActive(false);
            if (!on) return;
            var coach = _app.Coach;
            var step = coach.Current;
            if (_advances != _app.CoachAdvances)
            {
                _advances = _app.CoachAdvances;
                _flash = Time.unscaledTime + 1.8f;
                if (_app.Feedback.Sound) _chime.Play();
            }
            if (_slips != _app.Slips)
            {
                _slips = _app.Slips;
                _slipUntil = Time.unscaledTime + 1.8f;
            }
            bool slip = Time.unscaledTime < _slipUntil;
            if (slip)
            {
                _pop.gameObject.SetActive(true);
                _pop.text = "TOO SHORT!";
                _pop.rectTransform.localScale = Vector3.one;
                _pop.color = new Color(0.95f, 0.22f, 0.18f, Mathf.Clamp01((_slipUntil - Time.unscaledTime) * 3f));
            }
            bool flash = Time.unscaledTime < _flash;
            _coachTitle.text = coach.Finished ? (step.Everywhere ? "CLEAN BUZZ" : "FADE DONE") : $"{coach.Index + 1}/{coach.Steps.Count}  {step.name}";
            _coachTitle.color = flash ? Theme.Red : Cream;
            _coachHint.text = !coach.Finished ? step.say
                            : _app.TargetIndex == FadeStyle.Buzz && Career.Mode == GameMode.Practice ? "Tap the arrow for your first fade"
                            : Career.Mode == GameMode.Career && !_app.BrushedHim ? "Brush him off for a bigger tip, then tap the arrow" : "Tap the arrow to see your score";
            if (flash && !slip)
            {
                // drops in a size up, then settles
                float since = 1.8f - (_flash - Time.unscaledTime);
                _pop.text = _app.LastDone;
                _pop.rectTransform.localScale = Vector3.one * (1f + 0.35f * Mathf.Clamp01(1f - since * 5f));
                _pop.color = new Color(1f, 0.90f, 0.20f, Mathf.Clamp01((_flash - Time.unscaledTime) * 3f));
            }
            _coachBar.sizeDelta = new Vector2(330f * (coach.Finished ? 1f : coach.Progress), 0f);
            if (coach.Finished || step.Everywhere) return;

            // hang the tag on the line, on whichever edge of the head is to the right of the screen
            var camera = _app.Orbit.Camera;
            var right = Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized;
            var centre = new Vector3(0f, _app.Head.eyeY + step.height, 0.01f);
            if (!_app.HeadCollider.Raycast(new Ray(centre + right * 0.4f, -right), out var hit, 1f)) return;
            var screen = camera.WorldToScreenPoint(hit.point);
            if (screen.z <= 0f || !RectTransformUtility.ScreenPointToLocalPointInRectangle(_safe, screen, null, out var local)) return;
            _tag.gameObject.SetActive(true);
            _tag.anchoredPosition = local + new Vector2(14f, 0f) - _safe.rect.center;
            _tagText.text = step.guard == 0 ? "0 " + step.lever.ToString().ToUpper() + " LINE" : "GUARD " + ClipperSettings.GuardNames[step.guard] + " LINE";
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
                var chosen = Rect("chosen", cell).gameObject.AddComponent<MetalFrame>();
                chosen.raycastTarget = false;
                Stretch(chosen.rectTransform);
                chosen.rectTransform.offsetMin = new Vector2(2, 3);
                chosen.rectTransform.offsetMax = new Vector2(-2, -3);
                var teeth = Rect("teeth", cell).gameObject.AddComponent<CombTeeth>();
                teeth.raycastTarget = false;
                Place(teeth.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -9), new Vector2(22, 17));
                var label = Label(cell, ClipperSettings.GuardNames[i], 16, Cream, TextAnchor.LowerCenter, 0f, FontStyle.Bold);
                Stretch(label.rectTransform);
                label.rectTransform.offsetMin = new Vector2(0, 7);
                Tap(cell, () => { s.guard = index; s.trimmer = false; _app.Brushing = false; });
                _refresh.Add(() =>
                {
                    bool on = !s.trimmer && s.guard == index;
                    chosen.enabled = on;
                    label.color = on ? Bright : Cream;
                    teeth.color = on ? Bright : Metal;
                });
            }

            _length = Label(_safe, "", 27, Cream, TextAnchor.LowerLeft, 0f, FontStyle.Bold);

            _lever = Rect("lever", _safe);
            _leverGroup = _lever.gameObject.AddComponent<CanvasGroup>();
            var levers = new[] { ("OPEN", Lever.Open), ("HALF", Lever.Half), ("CLOSED", Lever.Closed) };
            for (int i = 0; i < 3; i++)
            {
                var (name, value) = levers[i];
                var (plate, label) = Framed(_lever, name, new Vector2(0, 0.5f), new Vector2(i * 61, 0), new Vector2(60, 30),
                                            () => { s.lever = value; _app.Brushing = false; });
                _refresh.Add(() =>
                {
                    bool on = s.lever == value;
                    plate.Lit = on;
                    label.color = on ? Coal : Cream;
                });
            }
        }

        void BuildTools()
        {
            var s = _app.Clipper.Settings;
            _tools = Rect("tools", _safe);

            Tool(0, "CLIPPER", Strokes.Clipper, () => { s.trimmer = false; _app.Brushing = false; }, () => !s.trimmer && !_app.Brushing);
            Tool(1, "TRIMMER", Strokes.Trimmer, () => { s.trimmer = true; _app.Brushing = false; }, () => s.trimmer && !_app.Brushing);
            Tool(2, "BLEND", Strokes.Scoop, () => { s.blend = !s.blend; if (s.blend) { s.trimmer = false; _app.Brushing = false; } }, () => s.blend && !s.trimmer);
            Tool(3, "PRECISE", Strokes.Precise, () => s.precision = !s.precision, () => s.precision);
            Tool(4, "BRUSH", Strokes.Brush, () => _app.Brushing = !_app.Brushing, () => _app.Brushing);
        }

        void Tool(int slot, string name, Vector2[][] icon, Action run, Func<bool> on)
        {
            var (plate, label) = Framed(_tools, name, new Vector2(0.5f, 1), new Vector2(0, -slot * 51), new Vector2(60, 48), run);
            var glyph = Rect("icon", plate.transform).gameObject.AddComponent<Strokes>();
            glyph.paths = icon;
            glyph.raycastTarget = false;
            Place(glyph.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -7), new Vector2(23, 23));
            label.fontSize = 8;
            label.alignment = TextAnchor.LowerCenter;
            label.rectTransform.offsetMin = new Vector2(0, 7);
            _refresh.Add(() =>
            {
                bool active = on();
                plate.Lit = active;
                label.color = active ? Coal : Cream;
                glyph.color = active ? Coal : Bright;
            });
        }

        void BuildActions()
        {
            _actions = Rect("actions", _safe);
            Action(0, "UNDO", () => _app.Field.Undo());
            Action(1, "GUIDES", () => _app.ToggleGuides(), () => _app.ShowGuides);
            Action(2, "TURN", () => _app.Controls.RotateOnly = !_app.Controls.RotateOnly, () => _app.Controls.RotateOnly);
            Action(3, "MENU", () => ShowMenu(!_menu.gameObject.activeSelf), () => _menu.gameObject.activeSelf);
            var finish = Framed(_actions, FadeApp.Demo ? "FINISH" : "✓ FINISH", new Vector2(0, 1), new Vector2(0, -116), new Vector2(84, 36), () => _app.Score());
            finish.fill.Lit = true;
            finish.label.color = Coal;
            finish.label.fontSize = 12;

            _menu = Panel(_safe);
            int row = 0;
            void Item(string name, Action run, Func<bool> on = null) => TextRow(_menu, row++, 114, name, run, on);
            Item("HOME", () => ShowHome(true));
            Item("NEXT CUT", () => { ShowMenu(false); if (Career.Mode == GameMode.Career) CareerOnward(); else NextTarget(); });
            Item("NEXT CUSTOMER", () => { ShowMenu(false); if (Career.Mode == GameMode.Career) CareerOnward(); else _app.NextCustomer(); });
            Item("RESET", () => { _app.ResetHaircut(); ShowMenu(false); });
            Item("LENGTH MAP", () => { _app.ShowLengthMap = !_app.ShowLengthMap; _app.ShowMistakes = false; }, () => _app.ShowLengthMap);
            Item("SOUND", () => _app.Feedback.Sound = !_app.Feedback.Sound, () => _app.Feedback.Sound);
            Item("HAIR FALL", () => _app.Feedback.Particles = !_app.Feedback.Particles, () => _app.Feedback.Particles);
            Item("HAPTICS", () => _app.Feedback.Haptics = !_app.Feedback.Haptics, () => _app.Feedback.Haptics);
            Item("LEFT HAND", () => { _app.LeftHanded = !_app.LeftHanded; LayoutSides(); }, () => _app.LeftHanded);
            Item("STATS", () => _stats.gameObject.SetActive(!_stats.gameObject.activeSelf), () => _stats.gameObject.activeSelf);
            _menu.gameObject.SetActive(false);
        }

        void Action(int row, string name, Action run, Func<bool> on = null)
        {
            var (plate, label) = Framed(_actions, name, new Vector2(0, 1), new Vector2(0, -row * 29), new Vector2(84, 27), run);
            label.fontSize = 10;
            if (on == null) return;
            _refresh.Add(() =>
            {
                bool active = on();
                plate.Lit = active;
                label.color = active ? Coal : Cream;
            });
        }

        void ShowMenu(bool on) => _menu.gameObject.SetActive(on);

        /// <summary>A plain word that does something; a copper rule under it shows it is on.</summary>
        void TextRow(RectTransform column, int row, float width, string name, Action run, Func<bool> on = null)
        {
            var cell = Block(column, Clear);
            Place(cell, new Vector2(0, 1), new Vector2(column == _menu ? 8 : 0, -row * 30 - (column == _menu ? 4 : 0)), new Vector2(width, 30));
            var label = Label(cell, name, 11, Soft, TextAnchor.MiddleLeft, 1.8f);
            Stretch(label.rectTransform);
            var rule = Block(cell, Gold);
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
                var mark = Block(_refs, Gold);
                Place(mark, new Vector2(0, 1), new Vector2(0, -i * 53), new Vector2(3, 50));
                float yaw = i == 0 ? 35f : i == 1 ? 90f : 180f;
                picture.gameObject.AddComponent<Button>().onClick.AddListener(() =>
                {
                    _app.Preview.LargeYaw = yaw;
                    ShowLarge(true);
                });
            }

            _large = Panel(_safe);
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
            _results = Panel(_safe);
            // off to one side, so the head stays visible behind the verdict
            Place(_results, new Vector2(0.5f, 0.5f), new Vector2(286, 0), new Vector2(200, 356));
            _resultTitle = Label(_results, "", 26, Gold, TextAnchor.MiddleCenter, 1f, FontStyle.Bold);
            Place(_resultTitle.rectTransform, top, new Vector2(0, -8), new Vector2(180, 30));
            _resultBody = Label(_results, "", 11, Cream, TextAnchor.UpperCenter);
            _resultBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            _resultBody.lineSpacing = 1.2f;
            Place(_resultBody.rectTransform, top, new Vector2(0, -42), new Vector2(176, 150));
            var mistakes = Framed(_results, "SHOW MISTAKES", top, new Vector2(0, -196), new Vector2(160, 30),
                                  () => { _app.ShowMistakes = !_app.ShowMistakes; _app.ShowLengthMap = false; });
            _refresh.Add(() =>
            {
                mistakes.fill.Lit = _app.ShowMistakes;
                mistakes.label.color = _app.ShowMistakes ? Coal : Cream;
            });
            Framed(_results, "BEFORE & AFTER", top, new Vector2(0, -232), new Vector2(160, 30), ShowCompare);
            Framed(_results, "KEEP CUTTING", top, new Vector2(0, -268), new Vector2(160, 30), () => { _app.CloseReport(); _app.ShowMistakes = false; });
            var onward = Framed(_results, "HOME", top, new Vector2(0, -304), new Vector2(160, 30), () =>
            {
                if (NextClientOpen || ChapterEndPending || Profile.DayOver && Career.Mode == GameMode.Career) CareerOnward();
                else if (Failed) TryAgain();
                else ShowHome(true);
            });
            _refresh.Add(() =>
            {
                bool report = Profile.DayOver && Career.Mode == GameMode.Career;
                bool chapter = ChapterEndPending, onward2 = report || chapter || NextClientOpen, go = onward2 || Failed;
                onward.label.text = report ? "DAY REPORT" : chapter ? "FINISH CHAPTER" : NextClientOpen ? "NEXT CLIENT" : Failed ? "TRY AGAIN" : "HOME";
                onward.fill.Lit = go;
                onward.label.color = go ? Coal : Cream;
            });
            _results.gameObject.SetActive(false);
        }

        void BuildCompare()
        {
            var top = new Vector2(0.5f, 1);
            _compare = Panel(_safe);
            Place(_compare, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(520, 382));
            var was = Label(_compare, "WALKED IN", 12, Soft, TextAnchor.MiddleCenter, 2f);
            Place(was.rectTransform, top, new Vector2(-126, -8), new Vector2(240, 16));
            var now = Label(_compare, "WALKING OUT", 12, Gold, TextAnchor.MiddleCenter, 2f, FontStyle.Bold);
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

        /// <summary>The client after this one has been earned, by this cut or an earlier one.</summary>
        static bool NextClientOpen => Career.Mode == GameMode.Career && Career.Level < Career.Open;

        /// <summary>A paying client who did not get three stars: the next one stays locked until he does.</summary>
        internal bool Failed => Career.Mode == GameMode.Career && _app.Report != null && _app.Report.Stars < Career.PassStars;

        /// <summary>The same client again, hair as he walked in.</summary>
        internal void TryAgain()
        {
            _app.ShowMistakes = false;
            _app.StartCareer(Career.Level);
            _app.ResetHaircut();
        }

        /// <summary>Straight to the next client; if he is still locked, show the list that says why.</summary>
        void CareerOnward()
        {
            if (Profile.DayOver) { ShowDayReport(); return; }
            if (ChapterEndPending) { ShowChapterEnd(); return; }
            if (NextClientOpen) { _app.StartCareer(Career.Level + 1); return; }
            ShowCareer();
        }

        static bool ChapterEndPending => Career.Mode == GameMode.Career && Career.ChapterEndDue;

        void NextTarget()
        {
            if (Career.Mode == GameMode.Career) return;      // the client has asked for this one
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

            Place(_tools, new Vector2(tool, 1), new Vector2(Toward(tool, 6), -68), new Vector2(60, 252));
            Place(_meter, new Vector2(tool, 1), new Vector2(Toward(tool, 76), -68), new Vector2(96, 140));
            Place(_refs, new Vector2(other, 1), new Vector2(Toward(other, 14), -60), new Vector2(61, 156));
            Place(_actions, new Vector2(other, 0), new Vector2(Toward(other, 12), 8), new Vector2(84, 152));
            Place(_menu, new Vector2(other, 0), new Vector2(Toward(other, 102), 46), new Vector2(128, 308));

            _rail.anchorMin = Vector2.zero; _rail.anchorMax = new Vector2(1, 0); _rail.pivot = new Vector2(0.5f, 0);
            _rail.offsetMin = new Vector2(left ? 74 : 180, 0);
            _rail.offsetMax = new Vector2(left ? -180 : -74, 56);
            Place(_length.rectTransform, new Vector2(other, 0), new Vector2(Toward(other, 180), 60), new Vector2(110, 30));
            _length.alignment = left ? TextAnchor.LowerRight : TextAnchor.LowerLeft;
            Place(_lever, new Vector2(tool, 0), new Vector2(Toward(tool, 74), 62), new Vector2(182, 32));
        }

        Rect _area;

        void ApplySafeArea()
        {
            var safe = _area = Screen.safeArea;
            _safe.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            _safe.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            _safe.offsetMin = _safe.offsetMax = Vector2.zero;
        }

        void Refresh()
        {
            foreach (var r in _refresh) r();
            var s = _app.Clipper.Settings;
            _length.text = $"{(s.trimmer ? 0.2f : s.LengthMm):0.0#} <size=11><color=#D2A44C>MM</color></size>";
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
            // the score card has that side of the screen to itself
            bool cutting = report == null;
            _job.gameObject.SetActive(cutting);
            _tools.gameObject.SetActive(cutting);
            _rail.gameObject.SetActive(cutting);
            _lever.gameObject.SetActive(cutting);
            _length.gameObject.SetActive(cutting);
            _results.gameObject.SetActive(report != null);
            if (report == null) return;
            _resultTitle.text = $"{report.overall} / 100";
            _resultBody.text = $"{report.Stars} OF 5 STARS{(Failed && !NextClientOpen ? $"  ·  NEED {Career.PassStars}" : "")}\nLENGTH  {report.accuracy}\nBLEND  {report.blend}\n"
                             + $"SYMMETRY  {report.symmetry}\nTIME  {(int)report.seconds / 60}:{(int)report.seconds % 60:00}\n{report.tip}\n\n\"{_app.Customer.Reaction(report.overall)}\"";
        }

        void Update()
        {
            if (Screen.safeArea != _area) ApplySafeArea();      // turned to the other landscape, notch on the other side
            Refresh();
            RefreshCoach();
            RunSplash();
            RunMeter();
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
            t.alignByGeometry = FadeApp.Demo;          // the browser's font sits high otherwise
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

        /// <summary>A card with a gold rim. It swallows touches, so nothing gets cut through it.</summary>
        static RectTransform Panel(Transform parent)
        {
            var r = Rect("panel", parent);
            var plate = r.gameObject.AddComponent<MetalFrame>();
            plate.rim = 2f;
            plate.cut = 12f;
            return r;
        }

        (MetalFrame fill, Text label) Framed(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size, Action run)
        {
            var frame = Rect("button", parent);
            var plate = frame.gameObject.AddComponent<MetalFrame>();
            Place(frame, anchor, offset, size);
            var label = Label(frame, name, 11, Cream, TextAnchor.MiddleCenter, 1.6f, FontStyle.Bold);
            Stretch(label.rectTransform);
            Tap(frame, run);
            frame.gameObject.AddComponent<Press>();
            return (plate, label);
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
