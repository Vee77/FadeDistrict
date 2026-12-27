using UnityEngine;

namespace FadeDistrict
{
    /// <summary>Clipper buzz (synthesised here, so no licensing), falling hair and haptics. Each switches off on its own.</summary>
    public class Feedback : MonoBehaviour
    {
        public bool Sound = true, Particles = true, Haptics = true;

        ParticleSystem _bits;
        AudioSource _source;
        float _nextHaptic, _spawnDebt;

        ToolSynth _synth;
        int _guard = -1, _lever = -1;
        bool _wasTrimmer;

        public void Init(Material clipping)
        {
            int rate = AudioSettings.outputSampleRate;
            _synth = new ToolSynth(rate);
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = true;
            _source.clip = AudioClip.Create("tool", rate, 1, rate, false);
            _source.Play();

            var go = new GameObject("falling hair");
            _bits = go.AddComponent<ParticleSystem>();
            _bits.Stop();
            var main = _bits.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 1.1f;
            main.startSpeed = 0f;
            main.gravityModifier = 0.11f;
            main.maxParticles = 900;
            main.startSize = 0.0005f;
            var emission = _bits.emission;
            emission.enabled = false;
            var shape = _bits.shape;
            shape.enabled = false;
            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = clipping;
            pr.renderMode = ParticleSystemRenderMode.Stretch;
            pr.lengthScale = 3.5f;
            _bits.Play();
        }

        public void Tick(float removed, Vector3 where, Vector3 normal, bool running, ClipperSettings s)
        {
            // 'removed' is metres of hair summed over map cells
            float load = Mathf.Clamp01(removed / 1.5f);
            _source.mute = !Sound;
            _synth.Running = running;
            _synth.Trimmer = s.trimmer;
            _synth.Load = load;
            _synth.Coarseness = s.trimmer ? 0f : Mathf.Clamp01(s.LengthMm / 16f);
            if (_guard >= 0 && (_guard != s.guard || _lever != (int)s.lever || _wasTrimmer != s.trimmer)) _synth.Click();
            _guard = s.guard; _lever = (int)s.lever; _wasTrimmer = s.trimmer;
            if (removed <= 0f) return;
            if (Particles)
            {
                _spawnDebt += Mathf.Min(removed * 14f, 14f);
                while (_spawnDebt >= 1f)
                {
                    _spawnDebt -= 1f;
                    var p = new ParticleSystem.EmitParams
                    {
                        position = where + Random.insideUnitSphere * 0.008f + normal * 0.006f,
                        velocity = normal * Random.Range(0.02f, 0.09f) + Random.insideUnitSphere * 0.04f,
                        startColor = new Color(0.10f, 0.065f, 0.04f),
                        startSize = Random.Range(0.00035f, 0.0006f)
                    };
                    _bits.Emit(p, 1);
                }
            }
            if (Haptics && load > 0.05f && Time.unscaledTime >= _nextHaptic)
            {
                _nextHaptic = Time.unscaledTime + 0.07f;
                NativeHaptics.Tick(Mathf.Lerp(0.3f, 0.8f, load));
            }
        }

        void OnAudioFilterRead(float[] data, int channels) => _synth?.Render(data, channels);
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
