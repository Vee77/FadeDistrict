using UnityEngine;

namespace FadeDistrict
{
    /// <summary>Clipper buzz (synthesised here, so no licensing), falling hair and haptics. Each switches off on its own.</summary>
    public class Feedback : MonoBehaviour
    {
        public bool Sound { get => Prefs.Sound; set => Prefs.Sound = value; }
        public bool Particles { get => Prefs.HairFall; set => Prefs.HairFall = value; }
        public bool Haptics { get => Prefs.Haptics > 0; set => Prefs.Haptics = value ? 2 : 0; }

        Clippings _clippings;
        AudioSource _source;
        float _nextHaptic, _spawnDebt, _brush;

        ToolSynth _synth;
        int _guard = -1, _lever = -1;
        bool _wasTrimmer;

        public void Init(Clippings clippings)
        {
            _clippings = clippings;
            int rate = Mathf.Max(8000, AudioSettings.outputSampleRate);     // the silent test copy reports none
            _synth = new ToolSynth(rate);
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = true;
#if UNITY_WEBGL
            // the browser cannot make sound as it goes: record one second of a running clipper and loop it
            _synth.Running = true;
            _synth.Load = 0.3f;
            var run = new float[rate];
            _synth.Render(run, 1);                    // the motor spinning up, thrown away
            _synth.Render(run, 1);
            _source.clip = AudioClip.Create("tool", rate, 1, rate, false);
            _source.clip.SetData(run, 0);
            _source.volume = 0f;
#else
            _source.clip = AudioClip.Create("tool", rate, 1, rate, false);
#endif
            _source.Play();
        }

        /// <summary>The brush is moving: 0 still, 1 a quick sweep.</summary>
        public void Brushed(float speed) => _brush = Mathf.Max(_brush, Mathf.Clamp01(speed));

        public void Tick(float removed, int cells, Vector3 where, Vector3 normal, bool running, ClipperSettings s)
        {
            // 'removed' is metres of hair summed over map cells; per second, so slow frames do not read as heavy cuts
            float load = Mathf.Clamp01(removed / (90f * Mathf.Clamp(Time.deltaTime, 1f / 120f, 1f / 20f)));
            _source.mute = !Sound;
#if UNITY_WEBGL
            _source.volume = Mathf.MoveTowards(_source.volume, running ? 0.7f + 0.3f * load : 0f, Time.unscaledDeltaTime * 8f);
#endif
            _synth.Running = running;
            _synth.Trimmer = s.trimmer;
            _synth.Load = load;
            _synth.Coarseness = s.trimmer ? 0f : Mathf.Clamp01(s.LengthMm / 16f);
            _synth.Brush = _brush;
            _brush *= Mathf.Exp(-10f * Time.deltaTime);
            if (_guard >= 0)
            {
                if (_guard != s.guard || _wasTrimmer != s.trimmer) _synth.Snap();      // a comb or a tool changed
                else if (_lever != (int)s.lever) _synth.Click();                        // the lever's notch
            }
            _guard = s.guard; _lever = (int)s.lever; _wasTrimmer = s.trimmer;
            if (removed <= 0f) return;
            if (Particles)
            {
                // more hair off, more pieces; longer hair off, longer pieces
                _spawnDebt += Mathf.Min(removed * 14f, 14f);
                int count = (int)_spawnDebt;
                _spawnDebt -= count;
                float length = Mathf.Clamp(removed / Mathf.Max(cells, 1) * 0.45f, 0.0018f, 0.011f);
                if (count > 0) _clippings.Drop(where, normal, count, length);
            }
            if (Haptics && load > 0.05f && Time.unscaledTime >= _nextHaptic)
            {
                bool heavy = load > 0.6f;
                _nextHaptic = Time.unscaledTime + (heavy ? 0.05f : 0.08f);
                float strength = Prefs.Haptics > 1 ? 1f : 0.55f;
                NativeHaptics.Tick(Mathf.Lerp(0.35f, 1f, load) * strength);
            }
        }

#if !UNITY_WEBGL
        void OnAudioFilterRead(float[] data, int channels) => _synth?.Render(data, channels);
#endif
    }

    static class NativeHaptics
    {
#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void FDImpact(float intensity);
        public static void Tick(float intensity) => FDImpact(intensity);
#else
        public static void Tick(float intensity) { }   // Android haptics come with the Android build
#endif
    }
}
