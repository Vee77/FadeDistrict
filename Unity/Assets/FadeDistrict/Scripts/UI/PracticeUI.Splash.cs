using UnityEngine;
using UnityEngine.UI;

namespace FadeDistrict
{
    /// <summary>
    /// "Mission completed": the painted barber-shop picture, with the real result laid over the places the
    /// picture leaves for it. Shown when a career client's job is passed.
    /// </summary>
    public partial class PracticeUI
    {
        const float ArtWidth = 1672f, ArtHeight = 941f;
        static readonly Color Ink = Theme.Black;

        RectTransform _splash, _art;
        CanvasGroup _splashFade;
        Text _splashJob, _splashScore, _splashParts, _continue;
        FilledStar[] _splashStars;
        ScoreReport _splashed;          // the result already celebrated, so it is not shown twice
        float _splashTime;

        public bool SplashOpen => _splash && _splash.gameObject.activeSelf;

        void BuildSplash(Transform canvas)
        {
            _splash = Block(canvas, Color.black);      // covers everything, so no hair gets cut underneath
            _splash.name = "splash";
            Stretch(_splash);
            _splashFade = _splash.gameObject.AddComponent<CanvasGroup>();

            // a dim, soft copy of the picture fills the sides of wider screens
            var sides = Picture(_splash, _app.missionSides);
            sides.raycastTarget = false;
            Stretch(sides.rectTransform);

            var art = Picture(_splash, _app.missionArt);
            _art = art.rectTransform;
            _art.anchorMin = new Vector2(0.5f, 0); _art.anchorMax = new Vector2(0.5f, 1);
            _art.offsetMin = _art.offsetMax = Vector2.zero;
            var fit = art.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
            fit.aspectRatio = ArtWidth / ArtHeight;

            // the stars earned, out of five
            var starPlate = Slot(668, 478, 1004, 570, Ink);
            _splashStars = new FilledStar[5];
            for (int i = 0; i < 5; i++)
            {
                var star = Rect("star", starPlate).gameObject.AddComponent<FilledStar>();
                star.raycastTarget = false;
                var r = star.rectTransform;
                r.anchorMin = new Vector2(i / 5f, 0); r.anchorMax = new Vector2((i + 1) / 5f, 1);
                r.offsetMin = new Vector2(1, 2); r.offsetMax = new Vector2(-1, -2);
                _splashStars[i] = star;
            }

            var panel = Framed(Slot(490, 596, 1184, 760, Gold), Ink, 1.5f);
            _splashJob = Line(panel, 0.66f, 0.97f, 11, Gold, 1.6f);
            _splashScore = Line(panel, 0.28f, 0.68f, 22, Cream, 1f);
            _splashParts = Line(panel, 0.04f, 0.30f, 9, Soft, 1.2f);

            var onward = Slot(610, 776, 1062, 880, Gold);
            _continue = Line(onward, 0f, 1f, 18, Ink, 2.5f);
            Tap(onward, () => { CloseSplash(); if (Profile.DayOver || NextClientOpen || ChapterEndPending) CareerOnward(); else ShowHome(true); });

            var view = Framed(Slot(1096, 796, 1300, 864, Gold), Ink, 1.5f);
            Line(view, 0f, 1f, 10, Cream, 1.6f).text = "VIEW CUT";
            Tap(view, CloseSplash);                     // back to the score panel: mistakes, before and after

            _splash.gameObject.SetActive(false);
        }

        /// <summary>A slab placed by its corners in the picture's own pixels.</summary>
        RectTransform Slot(float left, float top, float right, float bottom, Color color)
        {
            var r = Block(_art, color);
            r.anchorMin = new Vector2(left / ArtWidth, 1f - bottom / ArtHeight);
            r.anchorMax = new Vector2(right / ArtWidth, 1f - top / ArtHeight);
            r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        static RectTransform Framed(RectTransform outer, Color inside, float edge)
        {
            var inner = Block(outer, inside);
            Stretch(inner);
            inner.offsetMin = Vector2.one * edge;
            inner.offsetMax = -Vector2.one * edge;
            return inner;
        }

        Text Line(RectTransform parent, float from, float to, int size, Color color, float tracking)
        {
            var t = Label(parent, "", size, color, TextAnchor.MiddleCenter, tracking, FontStyle.Bold);
            var r = t.rectTransform;
            r.anchorMin = new Vector2(0, from); r.anchorMax = new Vector2(1, to);
            r.offsetMin = r.offsetMax = Vector2.zero;
            return t;
        }

        public void ShowSplash(ScoreReport report)
        {
            _splashed = report;
            _splashJob.text = $"{_app.Customer.name.ToUpper()}  ·  {(_app.Target == null ? "" : _app.Target.Style.name.ToUpper())}";
            _splashScore.text = $"{report.overall} / 100";
            _splashParts.text = report.pay > 0
                ? $"<color=#6FCB5A>+${report.pay} CUT   +${report.tip2} TIP</color>{(report.brush > 0 ? $" (${report.brush} BRUSH)" : "")}    <color=#F4D488>+{report.rep} REP</color>"
                : $"LENGTH {report.accuracy}    BLEND {report.blend}    SYMMETRY {report.symmetry}";
            _continue.text = Profile.DayOver ? "END THE DAY" : ChapterEndPending ? "FINISH CHAPTER" : NextClientOpen ? "NEXT CLIENT" : "CONTINUE";
            for (int i = 0; i < _splashStars.Length; i++) _splashStars[i].color = i < report.Stars ? Gold : new Color(0.24f, 0.21f, 0.19f);
            ShowMenu(false);
            ShowLarge(false);
            _splash.gameObject.SetActive(true);
            _splashTime = Time.unscaledTime;
            _splashFade.alpha = 0f;
            if (_app.Feedback.Sound) _chime.Play();
        }

        public void CloseSplash() => _splash.gameObject.SetActive(false);

        /// <summary>Brings the splash up once for a passed career job, and settles it into place.</summary>
        void RunSplash()
        {
            var report = _app.Report;
            if (report != null && report != _splashed && Career.Mode == GameMode.Career && report.Stars >= Career.PassStars
                && Career.Levels[Career.Level] == (FadeApp.CustomerIndex, _app.TargetIndex))
                ShowSplash(report);
            if (!SplashOpen) return;
            float t = Mathf.Clamp01((Time.unscaledTime - _splashTime) / 0.35f);
            _splashFade.alpha = t;
            _art.localScale = Vector3.one * (1f + 0.06f * (1f - t) * (1f - t));
        }
    }
}
