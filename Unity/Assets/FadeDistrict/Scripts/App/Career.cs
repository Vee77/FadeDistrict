using UnityEngine;

namespace FadeDistrict
{
    public enum GameMode { Practice, Career, FreeCut }

    /// <summary>A short ladder of clients. Three stars on one opens the next.</summary>
    public static class Career
    {
        public const int PassStars = 3;
        public const int Chapter = 1;          // the only one built so far
        /// <summary>Who sits down (index into Customer.All) and what they ask for (index into FadeStyle.All).</summary>
        public static readonly (int customer, int style)[] Levels =
        {
            (0, FadeStyle.Buzz), (0, 1), (1, 2), (2, 0), (3, 1), (4, 0), (3, 2)
        };

        public static GameMode Mode
        {
            get => (GameMode)PlayerPrefs.GetInt("fd.mode", 0);
            set => PlayerPrefs.SetInt("fd.mode", (int)value);
        }

        public static int Level
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("fd.level", 0), 0, Levels.Length - 1);
            set => PlayerPrefs.SetInt("fd.level", value);
        }

        /// <summary>The furthest level that is open.</summary>
        public static int Open => Mathf.Clamp(PlayerPrefs.GetInt("fd.open", 0), 0, Levels.Length - 1);
        public static int Stars(int level) => PlayerPrefs.GetInt("fd.stars." + level, 0);

        /// <summary>Every client of the chapter served well enough.</summary>
        public static bool ChapterDone
        {
            get
            {
                for (int i = 0; i < Levels.Length; i++)
                    if (Stars(i) < PassStars) return false;
                return true;
            }
        }

        /// <summary>Done, and the closing screen has not been shown yet.</summary>
        public static bool ChapterEndDue => ChapterDone && PlayerPrefs.GetInt("fd.ch1.seen", 0) == 0;
        public static void ChapterEndSeen() { PlayerPrefs.SetInt("fd.ch1.seen", 1); PlayerPrefs.Save(); }

        public static void Record(int level, int stars)
        {
            if (stars > Stars(level)) PlayerPrefs.SetInt("fd.stars." + level, stars);
            if (stars >= PassStars && level + 1 < Levels.Length && level + 1 > Open) PlayerPrefs.SetInt("fd.open", level + 1);
            PlayerPrefs.Save();
        }
    }
}
