using UnityEngine;
using UnityEngine.UI;

namespace FadeDistrict
{
    /// <summary>How the cut is going while it is being cut: an accuracy ring and what is right so far.</summary>
    public partial class PracticeUI
    {
        RectTransform _meter;
        Ring _ring;
        Text _meterPercent;
        readonly Text[] _ticks = new Text[3];
        float _judgeAt;

        void BuildMeter()
        {
            var top = new Vector2(0.5f, 1);
            _meter = Panel(_safe);
            var title = Label(_meter, "ACCURACY", 9, Bright, TextAnchor.MiddleCenter, 1.2f, FontStyle.Bold);
            Place(title.rectTransform, top, new Vector2(0, -6), new Vector2(96, 12));
            _ring = Rect("ring", _meter).gameObject.AddComponent<Ring>();
            _ring.raycastTarget = false;
            Place(_ring.rectTransform, top, new Vector2(0, -22), new Vector2(62, 62));
            _meterPercent = Label(_ring.transform, "", 17, Cream, TextAnchor.MiddleCenter, 0f, FontStyle.Bold);
            Stretch(_meterPercent.rectTransform);
            for (int i = 0; i < _ticks.Length; i++)
            {
                _ticks[i] = Label(_meter, "", 9, Soft, TextAnchor.MiddleLeft, 1f, FontStyle.Bold);
                Place(_ticks[i].rectTransform, new Vector2(0, 1), new Vector2(14, -90 - i * 15), new Vector2(80, 14));
            }
        }

        void RunMeter()
        {
            bool on = _app.Target != null && _app.Report == null;
            _meter.gameObject.SetActive(on);
            // judged a couple of times a second, and only between strokes, so it never stutters the clipper
            if (!on || _app.Clipper.IsDown || Time.unscaledTime < _judgeAt) return;
            _judgeAt = Time.unscaledTime + 0.6f;
            var now = _app.Glance();
            _ring.Value = now.overall / 100f;
            _ring.color = now.overall >= 90 ? Theme.Good : now.overall >= 62 ? Theme.Gold : Theme.Red;
            _meterPercent.text = now.overall + "%";
            Tick(0, "LENGTH", now.accuracy >= 80);
            Tick(1, "BLEND", now.blend >= 75);
            Tick(2, "EVEN", now.symmetry >= 80);
        }

        void Tick(int row, string what, bool done)
        {
            _ticks[row].text = (done ? "✓  " : "○  ") + what;
            _ticks[row].color = done ? Theme.Good : Soft;
        }
    }
}
