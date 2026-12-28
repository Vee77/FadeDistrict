using UnityEngine;

namespace FadeDistrict
{
    /// <summary>The player's own choices, kept between customers and between sessions. The automated test never touches them.</summary>
    public static class Prefs
    {
        static int? _sound, _haptics, _fall, _left;

        static int Read(ref int? cache, string key, int fallback) =>
            cache ??= FadeApp.Testing ? fallback : PlayerPrefs.GetInt(key, fallback);

        static void Write(ref int? cache, string key, int value)
        {
            cache = value;
            if (!FadeApp.Testing) PlayerPrefs.SetInt(key, value);
        }

        public static bool Sound { get => Read(ref _sound, "fd.sound", 1) != 0; set => Write(ref _sound, "fd.sound", value ? 1 : 0); }
        /// <summary>0 off, 1 light, 2 strong.</summary>
        public static int Haptics { get => Read(ref _haptics, "fd.haptics", 2); set => Write(ref _haptics, "fd.haptics", value); }
        public static bool HairFall { get => Read(ref _fall, "fd.hairFall", 1) != 0; set => Write(ref _fall, "fd.hairFall", value ? 1 : 0); }
        public static bool LeftHanded { get => Read(ref _left, "fd.left", 0) != 0; set => Write(ref _left, "fd.left", value ? 1 : 0); }
    }
}
