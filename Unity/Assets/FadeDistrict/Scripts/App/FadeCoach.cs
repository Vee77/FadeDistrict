using System.Collections.Generic;
using UnityEngine;

namespace FadeDistrict
{
    /// <summary>
    /// Walks the player through a fade one guard at a time: where the line is, which guard, and how much is left.
    /// While a step is on, the clipper cannot cut above its line, so the finger does not have to be exact.
    /// </summary>
    public class FadeCoach
    {
        public struct Step
        {
            public string name;
            public string say, done;         // what the barber calls before the step, and after it
            public int guard;
            public Lever lever;
            public float height;            // metres above eye level; the cut stays below it (infinity: the whole head)
            public float length, above;     // metres: this step's cut, and the longer cut it blends into
            public bool Everywhere => float.IsPositiveInfinity(height);
        }

        const float DoneShare = 0.90f, TopDoneShare = 0.85f;
        const float Slack = 0.0018f;        // the sides of a guard leave this much extra

        public readonly List<Step> Steps = new();
        public int Index { get; private set; }
        public float Progress { get; private set; }
        public bool Finished { get; private set; }
        public Step Current => Steps[Index];

        readonly HairField _field;
        readonly float _eyeY;
        readonly List<int> _cells = new();

        public FadeCoach(FadeStyle style, HairField field, float eyeY)
        {
            _field = field;
            _eyeY = eyeY;
            float Line(float t) => Mathf.Lerp(style.skinLine, style.weightLine, t);
            const float All = float.PositiveInfinity;
            if (style.buzzMm > 0f)
                Add("GUARD 2 ALL OVER", "Easy one. Run the 2 everywhere, against the grain", "Clean buzz. He's happy",
                    4, Lever.Closed, All, style.buzzMm);
            else
            {
                Add("5 ON TOP", "Start him off: 5 all over", "5's on, nice and even", 7, Lever.Closed, All, 16f);
                Add("BRING IN THE 3", "Take the sides up to the line with a 3", "Weight line is set", 5, Lever.Closed, style.weightLine + 0.010f, 10f);
                Add("FADE IT WITH A 2", "Drop a 2 just under the 3", "3 into 2, smooth", 4, Lever.Closed, Line(0.97f), 6f);
                Add("1½ BELOW THAT", "Half a step down, knock out the shadow", "Looking tight", 3, Lever.Closed, Line(0.80f), 4.5f);
                Add("NOW THE 1", "Slide the 1 in under the 1½", "That's a fade coming in", 2, Lever.Closed, Line(0.645f), 3f);
                Add("NO GUARD, OPEN", "Guard off, lever open, tighten it up", "Crisp", 0, Lever.Open, Line(0.476f), 2f);
                Add("LEVER HALF", "Close it halfway, stay low", "Butter. One more", 0, Lever.Half, Line(0.31f), 1.25f);
                Add("BALD THE BOTTOM", "Lever closed, take it to the skin", "Skin fade. Fresh", 0, Lever.Closed, Line(0.12f), 0.5f);
            }
            Go(0);
        }

        void Add(string name, string say, string done, int guard, Lever lever, float height, float mm)
        {
            float above = Steps.Count == 0 ? mm * 0.001f : Steps[Steps.Count - 1].length;
            Steps.Add(new Step { name = name, say = say, done = done, guard = guard, lever = lever, height = height, length = mm * 0.001f, above = above });
        }

        public void Go(int index)
        {
            Index = Mathf.Clamp(index, 0, Steps.Count - 1);
            Finished = false;
            var step = Current;
            _cells.Clear();
            // every seventh cell is plenty to tell how far along the step is
            for (int i = 0; i < _field.Length.Length; i += 7)
            {
                if (_field.Density[i] < 0.5f) continue;
                var p = _field.Position(i);
                float h = p.y - _eyeY;
                if (h < -0.060f || (p.z < -0.060f && h < 0.045f)) continue;      // face side and under the ears: not asked for
                if (!step.Everywhere && h > step.height - 0.004f) continue;
                _cells.Add(i);
            }
            Measure();
        }

        public void Measure()
        {
            int done = 0;
            float wanted = Current.length + Slack;
            foreach (var i in _cells)
                if (_field.Length[i] <= wanted) done++;
            float share = _cells.Count == 0 ? 1f : done / (float)_cells.Count;
            Progress = Mathf.Clamp01(share / (Current.Everywhere ? TopDoneShare : DoneShare));
        }

        /// <summary>Moves on when the step is done. True when it just did.</summary>
        public bool Advance()
        {
            if (Finished || Progress < 1f) return false;
            if (Index == Steps.Count - 1) { Finished = true; return true; }
            Go(Index + 1);
            return true;
        }
    }
}
