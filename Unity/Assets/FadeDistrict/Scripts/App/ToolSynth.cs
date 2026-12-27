using System;

namespace FadeDistrict
{
    /// <summary>
    /// The sound of the tools, computed sample by sample so there is nothing to license.
    /// Clipper: a magnetic motor buzzing at twice mains frequency with blade chatter.
    /// Trimmer: a smaller, higher rotary motor. Hair being cut adds a dry crackle, and the pitch sags under load.
    /// </summary>
    public class ToolSynth
    {
        // set from the game thread
        public volatile bool Running, Trimmer;
        public volatile float Load;          // 0 free running, 1 ploughing through thick hair
        public volatile float Coarseness;    // 0 stubble, 1 long hair: long hair crunches lower
        volatile int _clicks;

        readonly double _rate;
        double _motor, _whine, _click = -1;
        float _spin, _load, _grain, _trim;
        uint _seed = 2463534242u;
        int _clicksHeard;
        Band _body, _blade, _hair, _snap;

        public ToolSynth(int sampleRate) => _rate = sampleRate;

        /// <summary>A lever notch or a comb snapping on.</summary>
        public void Click() => _clicks++;

        float Noise()
        {
            _seed ^= _seed << 13; _seed ^= _seed >> 17; _seed ^= _seed << 5;
            return (_seed & 0xffff) / 32768f - 1f;
        }

        public void Render(float[] data, int channels)
        {
            if (_clicks != _clicksHeard) { _clicksHeard = _clicks; _click = 0; }
            _body.Tune(520, 2.2, _rate);
            _blade.Tune(Trimmer ? 5200 : 3100, 3.0, _rate);
            _hair.Tune(4600 - 2200 * Coarseness, 1.4, _rate);
            _snap.Tune(2300, 6.0, _rate);

            for (int i = 0; i < data.Length; i += channels)
            {
                // the motor takes a moment to spin up and runs down a little slower
                _spin += ((Running ? 1f : 0f) - _spin) * (Running ? 0.0016f : 0.0007f);
                _load += (Load - _load) * 0.0018f;
                _trim += ((Trimmer ? 1f : 0f) - _trim) * 0.002f;

                double pitch = (1.0 - (1.0 - _spin) * 0.35) * (1.0 - 0.07 * _load);
                _motor = (_motor + (120.0 + 86.0 * _trim) * pitch / _rate) % 1.0;
                _whine = (_whine + (1180.0 + 700.0 * _trim) * pitch / _rate) % 1.0;
                double x = _motor * 2.0 * Math.PI;

                float buzz = (float)(Math.Sin(x) * 0.50 + Math.Sin(2 * x + 0.7) * 0.32 + Math.Sin(3 * x + 2.1) * 0.20
                                     + Math.Sin(5 * x) * 0.13 + Math.Sin(7 * x + 1.3) * 0.09 + Math.Sin(11 * x) * 0.05);
                // the blade knocks twice a cycle
                float knock = (float)Math.Pow(Math.Abs(Math.Sin(x)), 14.0);
                float white = Noise();
                float chatter = _blade.Run(white) * (0.25f + knock);
                float whine = (float)Math.Sin(_whine * 2.0 * Math.PI);

                float clipper = buzz * 0.34f + _body.Run(buzz) * 0.20f + chatter * 0.55f + whine * 0.012f;
                float trimmer = buzz * 0.20f + _body.Run(buzz) * 0.05f + chatter * 0.45f + whine * 0.07f;
                float motor = clipper + (trimmer - clipper) * _trim;

                // hair: many tiny separate snips, more of them the more is being cut
                if (_load > 0.01f && (Noise() + 1f) * 0.5f < _load * 2600f / (float)_rate) _grain = 0.5f + 0.5f * Math.Abs(Noise());
                _grain *= 0.985f;
                float crackle = _hair.Run(white * (_grain + _load * 0.10f));

                float snap = 0f;
                if (_click >= 0)
                {
                    snap = _snap.Run(white) * (float)Math.Exp(-_click * 220.0);
                    _click += 1.0 / _rate;
                    if (_click > 0.05) _click = -1;
                }

                float s = motor * 0.20f * _spin + crackle * 0.85f * _spin + snap * 0.9f;
                s = (float)Math.Tanh(s);                 // never clips
                for (int c = 0; c < channels; c++) data[i + c] = s;
            }
        }

        /// <summary>A resonant band-pass filter.</summary>
        struct Band
        {
            double _b0, _a1, _a2, _x1, _x2, _y1, _y2;

            public void Tune(double frequency, double q, double rate)
            {
                double w = 2.0 * Math.PI * frequency / rate, alpha = Math.Sin(w) / (2.0 * q), a0 = 1.0 + alpha;
                _b0 = alpha / a0;
                _a1 = -2.0 * Math.Cos(w) / a0;
                _a2 = (1.0 - alpha) / a0;
            }

            public float Run(float x)
            {
                double y = _b0 * (x - _x2) - _a1 * _y1 - _a2 * _y2;
                _x2 = _x1; _x1 = x;
                _y2 = _y1; _y1 = y;
                return (float)y;
            }
        }
    }
}
