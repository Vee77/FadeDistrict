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

        Image _wash;
        RawImage _shop;

        void BuildHome(Transform canvas)
        {
            // covers everything, so nothing underneath can be touched and no hair gets cut by accident
            _home = Block(canvas, Theme.Black);
            _home.name = "home";
            Stretch(_home);

            var shop = _shop = Picture(_home, _app.titleArt);
            var fit = shop.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = (float)_app.titleArt.width / _app.titleArt.height;

            var wash = Block(_home, Clear);             // dims the shop behind the busier pages
            Stretch(wash);
            _wash = wash.GetComponent<Image>();
            _wash.raycastTarget = false;

            _page = Rect("page", _home);
            _home.gameObject.SetActive(false);

            if (!_greeted && !FadeApp.Testing && !_app.HasPendingCut) ShowHome(true);
            _greeted = true;
        }

        public void ShowCareer()
        {
            ShowHome(true);
            CareerPage();
        }

        public void ShowHome(bool on)
        {
            if (on) { _app.CloseReport(); _app.ShowMistakes = false; ShowMenu(false); ShowLarge(false); HomePage(); }
            _home.gameObject.SetActive(on);
            _safe.gameObject.SetActive(!on);
        }

        RectTransform NewPage(string title, string sub)
        {
            var page = EmptyPage(0f, 0.6f);
            var top = new Vector2(0.5f, 1);
            Heading(page, title, 28, Bright, top, -4, 32);
            Heading(page, sub, 11, Cream, top, -40, 14);
            return page;
        }

        RectTransform EmptyPage(float drop, float dim)
        {
            foreach (Transform child in _page) Destroy(child.gameObject);
            Place(_page, new Vector2(0.5f, 0.5f), new Vector2(16, drop), new Vector2(262, 370));
            _wash.color = new Color(0, 0, 0, dim);
            _shop.texture = _app.titleArt;
            return _page;
        }

        Text Heading(Transform parent, string words, int size, Color color, Vector2 anchor, float y, float height)
        {
            var text = Label(parent, words, size, color, TextAnchor.MiddleCenter, 2f, FontStyle.Bold);
            Place(text.rectTransform, anchor, new Vector2(0, y), new Vector2(300, height));
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.85f);
            shadow.effectDistance = new Vector2(1.5f, -2f);
            return text;
        }

        /// <summary>One wide button: a big word and a small line saying what it does.</summary>
        void Choice(float y, string title, string detail, System.Action run, bool locked = false, float height = 46, float x = 0, float width = 262, bool lit = false)
        {
            var (fill, label) = Framed(_page, "", new Vector2(0, 1), new Vector2(x, -y), new Vector2(width, height), () => { if (!locked) run(); });
            Destroy(label.gameObject);
            fill.Lit = lit;
            var big = Label(fill.transform, title, 15, lit ? Coal : locked ? Metal : Cream, TextAnchor.UpperLeft, 1.4f, FontStyle.Bold);
            Place(big.rectTransform, new Vector2(0, 1), new Vector2(14, -8), new Vector2(width - 16, 20));
            if (detail == "")
            {
                // one line: centred in its button, and a size down where the row is narrow
                Stretch(big.rectTransform);
                big.rectTransform.offsetMin = new Vector2(14, 0);
                big.alignment = TextAnchor.MiddleLeft;
                if (width < 262) big.fontSize = 13;
                return;
            }
            var small = Label(fill.transform, detail, 10, lit ? Coal : locked ? Metal : Soft, TextAnchor.LowerLeft, 0.8f);
            Place(small.rectTransform, new Vector2(0, 0), new Vector2(14, 7), new Vector2(width - 16, 14));
        }

        void HomePage()
        {
            var page = EmptyPage(-18f, 0.12f);
            var top = new Vector2(0.5f, 1);

            var crown = Rect("crown", page).gameObject.AddComponent<Crown>();
            crown.color = Bright;
            crown.raycastTarget = false;
            Place(crown.rectTransform, top, new Vector2(0, -12), new Vector2(44, 22));
            Heading(page, "FADE DISTRICT", 38, Cream, top, -34, 42);
            var stripe = Block(page, Theme.Red);
            Place(stripe, top, new Vector2(0, -76), new Vector2(230, 3));
            Heading(page, "BARBER CAREER SIMULATOR", 10, Bright, top, -81, 14);

            var who = _app.Customer.name;
            const float first = 102, step = 46;
            Choice(first, "CONTINUE", who + " is still in the chair", () => ShowHome(false), height: 42, lit: true);
            Choice(first + step, "CAREER", $"Client {Career.Open + 1} of {Career.Levels.Length} is waiting  ·  ${Profile.Cash:N0}", CareerPage, height: 42);
            Choice(first + step * 2, "PRACTICE", "Pick a cut, the barber talks you through it", PracticePage, height: 42);
            Choice(first + step * 3, "FREE CUT", "No rules. Cut whatever you like", () => _app.StartCut(GameMode.FreeCut, _app.CustomerIndex_, -1), height: 42);
            Choice(first + step * 4, "SETTINGS", "Sound, haptics, left hand", SettingsPage, height: 42);
        }

        /// <summary>The career dashboard: what he has, what he owes, who is next and what Lou wants done.</summary>
        void CareerPage()
        {
            const float wide = 740, goalsX = 470;
            var page = EmptyPage(0f, 0.55f);
            _shop.texture = _app.careerArt;            // where it starts: the run-down shop
            Place(page, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(wide, 376));
            Heading(page, "CAREER", 24, Bright, new Vector2(0.5f, 1), 0, 28);

            Stat(0, "CASH", $"${Profile.Cash:N0}", Cream);
            Stat(1, "SCHOOL DEBT", $"${Profile.Debt:N0}", new Color(1f, 0.45f, 0.42f));
            Stat(2, "REPUTATION", $"★ {Profile.Reputation}", Bright);
            Stat(3, "CLIENTS CUT", Profile.Clients.ToString(), Cream);

            for (int i = 0; i < Career.Levels.Length; i++)
            {
                int level = i;
                var (customer, style) = Career.Levels[i];
                bool locked = i > Career.Open;
                int stars = Career.Stars(i);
                float y = 78 + i * 37;
                Choice(y, $"{i + 1}. {Customer.All[customer].name}  ·  {FadeStyle.All[style].name}".ToUpper(), "",
                       () => _app.StartCareer(level), locked, 34, 0, 290, lit: !locked && stars < Career.PassStars);
                var mark = Label(page, locked ? "LOCKED" : stars == 0 ? "NEW" : new string('★', stars), 11,
                                 locked ? Metal : Bright, TextAnchor.MiddleLeft);
                Place(mark.rectTransform, new Vector2(0, 1), new Vector2(298, -y), new Vector2(80, 34));
            }

            var card = Panel(page);
            Place(card, new Vector2(0, 1), new Vector2(goalsX, -78), new Vector2(wide - goalsX, 172));
            var head = Label(card, "LOU'S LIST", 14, Bright, TextAnchor.MiddleLeft, 1.6f, FontStyle.Bold);
            Place(head.rectTransform, new Vector2(0, 1), new Vector2(16, -10), new Vector2(230, 20));
            var goals = Profile.Goals;
            for (int i = 0; i < goals.Length; i++)
            {
                var line = Label(card, (goals[i].done ? "✓  " : "○  ") + goals[i].what, 11,
                                 goals[i].done ? Theme.Good : Cream, TextAnchor.MiddleLeft, 0.6f);
                Place(line.rectTransform, new Vector2(0, 1), new Vector2(16, -42 - i * 28), new Vector2(240, 24));
            }

            bool can = Profile.Cash >= Profile.LoanPayment && Profile.Debt > 0;
            Choice(260, $"PAY ${Profile.LoanPayment} ON THE LOAN", "", () => { Profile.PayLoan(); CareerPage(); }, !can, 36, goalsX, wide - goalsX);
            var how = Label(page, $"{Career.PassStars} stars opens the next client.\nYou keep half of each cut, plus tips.", 10, Soft, TextAnchor.UpperLeft, 0.6f);
            Place(how.rectTransform, new Vector2(0, 1), new Vector2(goalsX + 4, -302), new Vector2(wide - goalsX, 32));
            Choice(340, "BACK", "", HomePage, false, 32, 0, 100);
        }

        void Stat(int slot, string name, string value, Color color)
        {
            var box = Panel(_page);
            Place(box, new Vector2(0, 1), new Vector2(slot * 186, -32), new Vector2(182, 40));
            var small = Label(box, name, 8, Soft, TextAnchor.MiddleCenter, 1.4f, FontStyle.Bold);
            Place(small.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(170, 10));
            var big = Label(box, value, 17, color, TextAnchor.MiddleCenter, 0.6f, FontStyle.Bold);
            Place(big.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(170, 21));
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
