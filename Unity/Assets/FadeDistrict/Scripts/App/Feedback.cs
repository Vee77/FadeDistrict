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

        // shared with the audio thread
        volatile float _volume, _load;
        double _phase;
        float _smoothVolume, _smoothLoad, _noise;
        uint _seed = 1;
        int _rate = 48000;

        public void Init(Material clipping)
        {
            _rate = AudioSettings.outputSampleRate;
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = true;
            _source.clip = AudioClip.Create("buzz", _rate, 1, _rate, false);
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

        public void Tick(float removed, Vector3 where, Vector3 normal, bool running)
        {
            // 'removed' is metres of hair summed over map cells
            float load = Mathf.Clamp01(removed / 1.5f);
            _volume = Sound && running ? 1f : 0f;
            _load = load;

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

        void OnAudioFilterRead(float[] data, int channels)
        {
            float volume = _volume, load = _load;
            for (int i = 0; i < data.Length; i += channels)
            {
                _smoothVolume += (volume - _smoothVolume) * 0.0012f;
                _smoothLoad += (load - _smoothLoad) * 0.0016f;
                // a clipper motor drops a little in pitch as it bites into hair
                _phase += (118.0 - 9.0 * _smoothLoad) / _rate;
                if (_phase >= 1.0) _phase -= 1.0;
                float x = (float)(_phase * 2.0 * System.Math.PI);
                float motor = Mathf.Sin(x) * 0.45f + Mathf.Sin(2 * x + 0.6f) * 0.30f + Mathf.Sin(5 * x) * 0.14f + Mathf.Sin(9 * x + 1.1f) * 0.08f;

                _seed ^= _seed << 13; _seed ^= _seed >> 17; _seed ^= _seed << 5;
                float white = (_seed & 0xffff) / 32768f - 1f;
                _noise += (white - _noise) * 0.45f;
                float crunch = (white - _noise) * _smoothLoad * (0.55f + 0.45f * Mathf.Sin(2 * x));

                float s = (motor * 0.11f + crunch * 0.20f) * _smoothVolume;
                for (int c = 0; c < channels; c++) data[i + c] = s;
            }
        }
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
