using UnityEngine;
using UnityEngine.UI;

namespace FadeDistrict
{
    /// <summary>The front door of the shop: a panel down the left, the man in the chair to the right of it.</summary>
    public partial class PracticeUI
    {
        RectTransform _home, _page;
        static bool _greeted;

        public bool HomeOpen => _home && _home.gameObject.activeSelf;

        void BuildHome(Transform canvas)
        {
            // covers everything, so nothing underneath can be touched and no hair gets cut by accident
            _home = Block(canvas, new Color(0.05f, 0.045f, 0.042f, 0.45f));
            _home.name = "home";
            Stretch(_home);
            var panel = Block(_home, Coal);
            panel.anchorMin = Vector2.zero; panel.anchorMax = new Vector2(0, 1); panel.pivot = new Vector2(0, 0.5f);
            panel.offsetMin = Vector2.zero; panel.offsetMax = new Vector2(304, 0);
            var edge = Block(panel, Gold);
            edge.anchorMin = new Vector2(1, 0); edge.anchorMax = Vector2.one; edge.pivot = new Vector2(1, 0.5f);
            edge.offsetMin = new Vector2(-2, 0); edge.offsetMax = Vector2.zero;
            _page = Rect("page", panel);
            Place(_page, new Vector2(1, 0.5f), new Vector2(-18, 0), new Vector2(262, 370));
            _home.gameObject.SetActive(false);

            if (!_greeted && !FadeApp.Testing && !_app.HasPendingCut) ShowHome(true);
            _greeted = true;
        }

        public void ShowHome(bool on)
        {
            if (on) { _app.CloseReport(); _app.ShowMistakes = false; ShowMenu(false); ShowLarge(false); HomePage(); }
            _home.gameObject.SetActive(on);
            _safe.gameObject.SetActive(!on);
        }

        RectTransform NewPage(string title, string sub)
        {
            foreach (Transform child in _page) Destroy(child.gameObject);
            var top = new Vector2(0, 1);
            var name = Label(_page, title, 30, Bright, TextAnchor.UpperLeft, 2f, FontStyle.Bold);
            Place(name.rectTransform, top, new Vector2(0, -6), new Vector2(262, 34));
            var under = Label(_page, sub, 11, Gold, TextAnchor.UpperLeft, 2f);
            Place(under.rectTransform, top, new Vector2(0, -42), new Vector2(262, 14));
            return _page;
        }

        /// <summary>One wide button: a big word and a small line saying what it does.</summary>
        void Choice(float y, string title, string detail, System.Action run, bool locked = false, float height = 46, float x = 0, float width = 262, bool lit = false)
        {
            var (fill, label) = Framed(_page, "", new Vector2(0, 1), new Vector2(x, -y), new Vector2(width, height), () => { if (!locked) run(); });
            Destroy(label.gameObject);
            fill.Lit = lit;
            var big = Label(fill.transform, title, 15, lit ? Coal : locked ? Metal : Cream, TextAnchor.UpperLeft, 1.4f, FontStyle.Bold);
            Place(big.rectTransform, new Vector2(0, 1), new Vector2(14, detail == "" ? -(height - 20) / 2f : -8), new Vector2(width - 16, 20));
            if (detail == "") return;
            var small = Label(fill.transform, detail, 10, lit ? Coal : locked ? Metal : Soft, TextAnchor.LowerLeft, 0.8f);
            Place(small.rectTransform, new Vector2(0, 0), new Vector2(14, 7), new Vector2(width - 16, 14));
        }

        void HomePage()
        {
            NewPage("FADE DISTRICT", "BARBER CO.");
            var who = _app.Customer.name;
            Choice(64, "CONTINUE", who + " is still in the chair", () => ShowHome(false), lit: true);
            Choice(114, "CAREER", $"Client {Career.Open + 1} of {Career.Levels.Length} is waiting", CareerPage);
            Choice(164, "PRACTICE", "Pick a cut, the barber talks you through it", PracticePage);
            Choice(214, "FREE CUT", "No rules. Cut whatever you like", () => _app.StartCut(GameMode.FreeCut, _app.CustomerIndex_, -1));
            Choice(264, "SETTINGS", "Sound, haptics, left hand", SettingsPage);
        }

        void CareerPage()
        {
            NewPage("CAREER", $"{Career.PassStars} STARS OPENS THE NEXT CLIENT");
            for (int i = 0; i < Career.Levels.Length; i++)
            {
                int level = i;
                var (customer, style) = Career.Levels[i];
                bool locked = i > Career.Open;
                int stars = Career.Stars(i);
                Choice(62 + i * 38, $"{i + 1}. {Customer.All[customer].name}  ·  {FadeStyle.All[style].name}".ToUpper(), "",
                       () => _app.StartCareer(level), locked, 35, 0, 198);
                var mark = Label(_page, locked ? "LOCKED" : stars == 0 ? "NEW" : new string('★', stars), 11,
                                 locked ? Metal : Bright, TextAnchor.MiddleRight);
                Place(mark.rectTransform, new Vector2(0, 1), new Vector2(198, -(62 + i * 38)), new Vector2(64, 35));
            }
            Choice(332, "BACK", "", HomePage, false, 30, 0, 90);
        }

        void PracticePage()
        {
            NewPage("PRACTICE", "THE BARBER CALLS EVERY STEP");
            int[] order = { FadeStyle.Buzz, 0, 1, 2 };
            for (int i = 0; i < order.Length; i++)
            {
                int style = order[i];
                var request = FadeStyle.All[style].request;
                Choice(64 + i * 50, FadeStyle.All[style].name.ToUpper(), request.Substring(request.IndexOf(',') + 1).Trim(),
                       () => _app.StartCut(GameMode.Practice, _app.CustomerIndex_, style));
            }
            Choice(272, "BACK", "", HomePage, false, 30, 0, 90);
        }

        void SettingsPage()
        {
            NewPage("SETTINGS", "TAP TO SWITCH");
            string On(bool b) => b ? "ON" : "OFF";
            var f = _app.Feedback;
            Choice(64, "SOUND  " + On(f.Sound), "", () => { f.Sound = !f.Sound; SettingsPage(); }, false, 40);
            string[] strength = { "OFF", "LIGHT", "STRONG" };
            Choice(108, "HAPTICS  " + strength[Prefs.Haptics], "", () => { Prefs.Haptics = (Prefs.Haptics + 1) % 3; SettingsPage(); }, false, 40);
            Choice(152, "HAIR FALL  " + On(f.Particles), "", () => { f.Particles = !f.Particles; SettingsPage(); }, false, 40);
            Choice(196, "LEFT HAND  " + On(_app.LeftHanded), "", () => { _app.LeftHanded = !_app.LeftHanded; LayoutSides(); SettingsPage(); }, false, 40);
            Choice(244, "BACK", "", HomePage, false, 30, 0, 90);
        }
    }
}
