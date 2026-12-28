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
            Choice(first + step, "CAREER", Career.ChapterDone ? $"Chapter 1 complete  ·  ${Profile.Cash:N0}" : $"Client {Career.Open + 1} of {Career.Levels.Length} is waiting  ·  ${Profile.Cash:N0}", CareerPage, height: 42);
            Choice(first + step * 2, "PRACTICE", "Pick a cut, the barber talks you through it", PracticePage, height: 42);
            Choice(first + step * 3, "FREE CUT", "No rules. Cut whatever you like", () => _app.StartCut(GameMode.FreeCut, _app.CustomerIndex_, -1), height: 42);
            Choice(first + step * 4, "STORE", $"Gear  ·  ${Profile.Cash:N0}", StorePage, height: 42, width: 129);
            Choice(first + step * 4, "SETTINGS", FadeApp.Demo ? "Sound and hair" : "Sound, haptics", SettingsPage, height: 42, x: 133, width: 129);
        }

        /// <summary>The career dashboard: what he has, what he owes, who is next and what Lou wants done.</summary>
        void CareerPage()
        {
            const float wide = 740, goalsX = 470;
            var page = EmptyPage(0f, 0.55f);
            _shop.texture = _app.careerArt;            // where it starts: the run-down shop
            Place(page, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(wide, 376));
            Heading(page, Profile.DayOver ? $"CAREER  ·  DAY {Profile.Day} DONE" : $"CAREER  ·  DAY {Profile.Day}  ·  {Profile.TodayCuts}/{Profile.DayLength}", 20, Bright, new Vector2(0.5f, 1), 0, 28)
                .rectTransform.sizeDelta = new Vector2(500, 28);

            Stat(0, "CASH", $"${Profile.Cash:N0}", Cream);
            Stat(1, "SCHOOL DEBT", $"${Profile.Debt:N0}", new Color(1f, 0.45f, 0.42f));
            Stat(2, "REPUTATION", FadeApp.Demo ? Profile.Reputation.ToString() : $"★ {Profile.Reputation}", Bright);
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
                var mark = Label(page, locked ? "LOCKED" : stars == 0 ? "NEW" : FadeApp.Demo ? $"{stars} OF 5" : new string('★', stars), 11,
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
                var line = Label(card, (goals[i].done ? Done : ToDo) + goals[i].what, 11,
                                 goals[i].done ? Theme.Good : Cream, TextAnchor.MiddleLeft, 0.6f);
                Place(line.rectTransform, new Vector2(0, 1), new Vector2(16, -42 - i * 28), new Vector2(240, 24));
            }

            var mine = Gear.Using(Gear.Kind.Station);
            if (mine.slot > 0)
            {
                var photo = Picture(card, _app.stationArt[mine.slot - 1]);
                photo.raycastTarget = false;
                Place(photo.rectTransform, new Vector2(1, 1), new Vector2(-10, -8), new Vector2(50, 62));
            }

            bool can = Profile.Cash >= Profile.LoanPayment && Profile.Debt > 0;
            Choice(260, $"PAY ${Profile.LoanPayment} ON THE LOAN", "", () => { Profile.PayLoan(); CareerPage(); }, !can, 36, goalsX, wide - goalsX);
            Choice(302, "EQUIPMENT STORE", "", StorePage, false, 36, goalsX, wide - goalsX);
            Choice(340, "BACK", "", HomePage, false, 32, 0, 100);
            if (Career.ChapterDone) Choice(340, "CHAPTER 1 COMPLETE", "", ShowChapterEnd, false, 32, 110, 180, lit: true);
        }

        public void ShowChapterEnd()
        {
            CloseSplash();
            ShowHome(true);
            ChapterPage();
        }

        /// <summary>The end of what is built: how he did, and what is coming.</summary>
        void ChapterPage()
        {
            Career.ChapterEndSeen();
            const float wide = 620;
            var page = EmptyPage(0f, 0.7f);
            _shop.texture = _app.careerArt;
            Place(page, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(wide, 376));
            var top = new Vector2(0.5f, 1);
            void Head(string words, int size, Color color, float y, float height) =>
                Heading(page, words, size, color, top, y, height).rectTransform.sizeDelta = new Vector2(wide, height);
            Head("CHAPTER 1 COMPLETE", 30, Bright, -2, 34);
            Head("FRESH OUT OF SCHOOL", 12, Cream, -40, 16);
            int stars = 0;
            for (int i = 0; i < Career.Levels.Length; i++) stars += Career.Stars(i);
            Head($"{stars} of {Career.Levels.Length * 5} stars   ·   reputation {Profile.Reputation}   ·   ${Profile.Cash:N0} in your pocket", 12, Soft, -68, 18);

            var card = Panel(page);
            Place(card, new Vector2(0, 1), new Vector2(0, -98), new Vector2(wide, 190));
            string[] coming =
            {
                "<color=#F4D488>COMING IN FUTURE UPDATES</color>",
                "Chapter 2: The Hustle. Rent your own chair.",
                "Chapter 3: Your Own Keys. Open your first shop.",
                "Then a crew, a name in the city, and the district.",
                "More haircuts, more clients, more gear."
            };
            for (int i = 0; i < coming.Length; i++)
            {
                var line = Label(card, coming[i], i == 0 ? 14 : 13, Cream, TextAnchor.MiddleCenter, 0.6f, i == 0 ? FontStyle.Bold : FontStyle.Normal);
                Place(line.rectTransform, top, new Vector2(0, -14 - i * 33), new Vector2(wide - 24, 26));
            }

            Choice(308, "KEEP CUTTING", "", CareerPage, false, 44, 70, 230, lit: true);
            Choice(308, "MAIN MENU", "", HomePage, false, 44, 320, 230);
        }

        public void ShowDayReport()
        {
            CloseSplash();
            ShowHome(true);
            DayPage();
        }

        /// <summary>The books at the end of a work day. Only money that really moved is listed.</summary>
        void DayPage()
        {
            const float wide = 740, card = 240;
            var page = EmptyPage(0f, 0.65f);
            _shop.texture = _app.careerArt;
            Place(page, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(wide, 376));
            var top = new Vector2(0.5f, 1);
            Heading(page, "END OF DAY REPORT", 26, Bright, top, 0, 30).rectTransform.sizeDelta = new Vector2(500, 30);
            Heading(page, $"DAY {Profile.Day}  ·  CHAPTER 1: FRESH OUT OF SCHOOL", 10, Cream, top, -32, 14).rectTransform.sizeDelta = new Vector2(500, 14);

            var earned = Book(0, "TODAY'S EARNINGS");
            Entry(earned, 0, "Haircuts", $"{Profile.TodayCuts} / {Profile.DayLength}", Cream);
            Entry(earned, 1, "Clients paid", $"${Profile.TodayCharged}", Cream);
            Entry(earned, 2, "The shop keeps", $"-${Profile.TodayCharged - Profile.TodayShare}", new Color(1f, 0.45f, 0.42f));
            Entry(earned, 3, "Your tips", $"+${Profile.TodayTips}", Theme.Good);
            Total(earned, "YOU MADE", $"${Profile.TodayMade}", Theme.Good);

            var money = Book(1, "YOUR MONEY");
            Entry(money, 0, "Reputation today", $"+{Profile.TodayRep}", Bright);
            Entry(money, 1, "Five-star cuts today", Profile.TodayFiveStars.ToString(), Bright);
            Entry(money, 2, "Paid on the loan", $"${Profile.TodayLoan}", Cream);
            Entry(money, 3, "School debt left", $"${Profile.Debt:N0}", new Color(1f, 0.45f, 0.42f));
            Total(money, "CASH", $"${Profile.Cash:N0}", Cream);

            var list = Book(2, "LOU'S LIST");
            var goals = Profile.Goals;
            for (int i = 0; i < goals.Length; i++)
            {
                var line = Label(list, (goals[i].done ? Done : ToDo) + goals[i].what, 10,
                                 goals[i].done ? Theme.Good : Cream, TextAnchor.MiddleLeft, 0.4f);
                Place(line.rectTransform, new Vector2(0, 1), new Vector2(14, -38 - i * 28), new Vector2(card - 20, 24));
            }

            var lou = Panel(page);
            Place(lou, new Vector2(0, 1), new Vector2(0, -236), new Vector2(wide, 52));
            string says = Profile.TodayFiveStars >= 3 ? "Sharp work today. People are going to start asking for you by name."
                        : Profile.TodayLoan > 0 ? "Good. Chip at that debt while the money's still in your pocket."
                        : "You got through the day. Clean up those blends and the tips will follow.";
            var words = Label(lou, $"\"{says}\"\n<color=#F4D488>- LOU</color>", 12, Cream, TextAnchor.MiddleCenter, 0.4f);
            Stretch(words.rectTransform);

            bool can = Profile.Cash >= Profile.LoanPayment && Profile.Debt > 0;
            Choice(304, $"PAY ${Profile.LoanPayment} ON THE LOAN", "", () => { Profile.PayLoan(); DayPage(); }, !can, 40, 0, card);
            Choice(304, "CAREER BOARD", "", CareerPage, false, 40, card + 10, card);
            Choice(304, "NEXT DAY", "", () => { Profile.NextDay(); CareerOnward(); }, false, 40, (card + 10) * 2, card, lit: true);
        }

        RectTransform Book(int column, string title)
        {
            var box = Panel(_page);
            Place(box, new Vector2(0, 1), new Vector2(column * 250, -54), new Vector2(240, 174));
            var head = Label(box, title, 12, Bright, TextAnchor.MiddleLeft, 1.4f, FontStyle.Bold);
            Place(head.rectTransform, new Vector2(0, 1), new Vector2(14, -10), new Vector2(214, 18));
            return box;
        }

        void Entry(RectTransform box, int row, string what, string value, Color color)
        {
            var name = Label(box, what, 11, Soft, TextAnchor.MiddleLeft, 0.4f);
            Place(name.rectTransform, new Vector2(0, 1), new Vector2(14, -36 - row * 23), new Vector2(150, 20));
            var amount = Label(box, value, 12, color, TextAnchor.MiddleRight, 0.4f, FontStyle.Bold);
            Place(amount.rectTransform, new Vector2(1, 1), new Vector2(-14, -36 - row * 23), new Vector2(90, 20));
        }

        void Total(RectTransform box, string what, string value, Color color)
        {
            var rule = Block(box, Rule);
            Place(rule, new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(212, 1.5f));
            var name = Label(box, what, 13, Cream, TextAnchor.MiddleLeft, 1.2f, FontStyle.Bold);
            Place(name.rectTransform, new Vector2(0, 0), new Vector2(14, 10), new Vector2(130, 26));
            var amount = Label(box, value, 20, color, TextAnchor.MiddleRight, 0.4f, FontStyle.Bold);
            Place(amount.rectTransform, new Vector2(1, 0), new Vector2(-14, 10), new Vector2(110, 26));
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

        Gear.Kind _shelf = Gear.Kind.Clipper;

        public void ShowShelf(Gear.Kind kind)
        {
            _shelf = kind;
            ShowStore();
        }

        public void ShowStore()
        {
            ShowHome(true);
            StorePage();
        }

        /// <summary>Three pieces on a shelf; tap the button under one to buy it or to take it off the peg.</summary>
        void StorePage()
        {
            const float wide = 702;
            bool row = _shelf == Gear.Kind.Clipper;      // six clippers share the shelf, three of anything else
            float card = row ? 112 : 224, gap = row ? 6 : 15, artHeight = row ? 112 : 96;
            var page = EmptyPage(0f, 0.6f);
            _shop.texture = _app.storeArt;
            Place(page, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(wide, 376));
            Heading(page, "EQUIPMENT STORE", 24, Bright, new Vector2(0.5f, 1), 0, 28);
            Heading(page, $"CASH  ${Profile.Cash:N0}     TIP BONUS  +${Gear.TipBonus}", 11, Cream, new Vector2(0.5f, 1), -30, 16);

            string[] tabs = { "CLIPPERS", "TRIMMERS", "CAPES", "STATIONS" };
            for (int i = 0; i < tabs.Length; i++)
            {
                var kind = (Gear.Kind)i;
                Choice(56, tabs[i], "", () => { _shelf = kind; StorePage(); }, false, 34, 33 + i * 162, 150, _shelf == kind);
            }

            if (_shelf == Gear.Kind.Cape) Grid(_app.capeArt, 0, 7, 96, 116);
            else if (_shelf == Gear.Kind.Station) Grid(_app.stationArt, 1, 6, 112, 116);
            int slot = 0, shown = 0;
            foreach (var gear in Gear.All)
                if (gear.kind == _shelf && !Hidden(gear)) shown++;
            float start = (wide - shown * card - (shown - 1) * gap) / 2f;
            if (_shelf == Gear.Kind.Clipper || _shelf == Gear.Kind.Trimmer)
            foreach (var gear in Gear.All)
            {
                if (gear.kind != _shelf || Hidden(gear)) continue;
                var item = gear;
                var box = Panel(page);
                Place(box, new Vector2(0, 1), new Vector2(start + slot * (card + gap), -98), new Vector2(card, 234));
                var top = new Vector2(0.5f, 1);

                if (item.kind == Gear.Kind.Clipper)
                {
                    var photo = Picture(box, _app.clipperArt[item.slot]);
                    Place(photo.rectTransform, top, new Vector2(0, -6), new Vector2(artHeight * 236f / 516f, artHeight));
                }
                else
                {
                    var art = Rect("art", box);
                    Place(art, top, new Vector2(0, -14), new Vector2(card - 30, artHeight));
                    Draw(art, item);
                }
                var name = Label(box, item.name.ToUpper(), row ? 11 : 15, Bright, TextAnchor.MiddleCenter, row ? 0.4f : 1f, FontStyle.Bold);
                Place(name.rectTransform, top, new Vector2(0, -122), new Vector2(card - 4, 18));
                var perk = Label(box, row ? item.perk.Replace("  ·  ", "\n") : item.perk, row ? 9 : 10, Soft, TextAnchor.MiddleCenter, row ? 0f : 0.4f);
                Place(perk.rectTransform, top, new Vector2(0, -140), new Vector2(card - 6, 26));
                var cost = Label(box, item.price == 0 ? "" : item.Owned ? "OWNED" : $"${item.price}", 16, Cream, TextAnchor.MiddleCenter, 0.6f, FontStyle.Bold);
                Place(cost.rectTransform, top, new Vector2(0, -170), new Vector2(card - 6, 20));

                bool affordable = item.Owned || item.Sold && Profile.Cash >= item.price;
                var (plate, label) = Framed(box, item.InUse ? "IN USE" : item.Owned ? "EQUIP" : !item.Sold ? $"CH. {item.chapter}" : affordable ? "BUY" : "NEED CASH",
                                            top, new Vector2(0, -196), new Vector2(row ? card - 12 : card - 40, 30),
                                            () => { if (item.Take()) { _app.ApplyGear(); StorePage(); } });
                plate.Lit = !item.InUse && affordable;
                label.color = plate.Lit ? Coal : item.InUse ? Theme.Good : Metal;
                slot++;
            }

            Choice(340, "BACK", "", HomePage, false, 32, 0, 100);
        }

        // the browser's font has no tick or circle
        static string Done => FadeApp.Demo ? "DONE  " : "✓  ";
        static string ToDo => FadeApp.Demo ? "-  " : "○  ";

        static bool Hidden(Gear item) => !item.Sold && !item.Owned;

        /// <summary>Two rows of small cards, for the long shelves. The button carries the price.</summary>
        void Grid(Texture2D[] pictures, int first, int across, float card, float height)
        {
            var top = new Vector2(0.5f, 1);
            foreach (var gear in Gear.All)
            {
                if (gear.kind != _shelf || gear.slot < first || Hidden(gear)) continue;
                var item = gear;
                int at = item.slot - first;
                float left = (702 - across * (card + 4) + 4) / 2f;
                var box = Panel(_page);
                Place(box, new Vector2(0, 1), new Vector2(left + at % across * (card + 4), -96 - at / across * (height + 4)), new Vector2(card, height));
                var photo = Picture(box, pictures[at]);
                photo.raycastTarget = false;
                var shape = pictures[at];
                Place(photo.rectTransform, top, new Vector2(0, -4), new Vector2(62f * shape.width / shape.height, 62));
                var name = Label(box, item.name.ToUpper(), 8, Bright, TextAnchor.MiddleCenter, 0f, FontStyle.Bold);
                Place(name.rectTransform, top, new Vector2(0, -67), new Vector2(card, 10));
                var perk = Label(box, item.perk, 8, Soft, TextAnchor.MiddleCenter);
                Place(perk.rectTransform, top, new Vector2(0, -77), new Vector2(card, 10));
                bool affordable = item.Owned || item.Sold && Profile.Cash >= item.price;
                var (plate, label) = Framed(box, item.InUse ? "IN USE" : item.Owned ? "EQUIP" : !item.Sold ? $"CH. {item.chapter}" : $"${item.price:N0}",
                                            top, new Vector2(0, -90), new Vector2(card - 12, 22),
                                            () => { if (item.Take()) { _app.ApplyGear(); StorePage(); } });
                plate.Lit = !item.InUse && affordable;
                label.color = plate.Lit ? Coal : item.InUse ? Theme.Good : Metal;
            }
        }

        /// <summary>A flat drawing of the piece in its own colours.</summary>
        void Draw(RectTransform area, Gear gear)
        {
            var centre = new Vector2(0.5f, 0.5f);
            RectTransform Part(float x, float y, float w, float h, Color color)
            {
                var r = Block(area, color);
                r.GetComponent<Image>().raycastTarget = false;
                Place(r, centre, new Vector2(x, y), new Vector2(w, h));
                return r;
            }
            var chrome = new Color(0.72f, 0.73f, 0.76f);
            bool clipper = gear.kind == Gear.Kind.Clipper;
            float bodyWidth = clipper ? 40 : 26;
            float blade = clipper ? 44 : 52;
            for (int i = 0; i < 9; i++) Part(-blade / 2 + 3 + i * (blade - 6) / 8f, 42, 3, 9, chrome);
            Part(0, 35, blade, 7, chrome);
            Part(0, -6, bodyWidth + 8, 74, new Color(0.35f, 0.33f, 0.30f));       // a rim, so black gear reads on black
            Part(0, -6, bodyWidth + 4, 70, gear.body);
            Part(0, 8, bodyWidth * 0.62f, 34, gear.accent);
            Part(0, -32, bodyWidth + 4, 6, gear.accent);
            if (clipper) Part(bodyWidth / 2 + 6, 10, 6, 26, chrome);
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
            if (!FadeApp.Demo)                                   // a browser cannot buzz the phone
            Choice(108, "HAPTICS  " + strength[Prefs.Haptics], "", () => { Prefs.Haptics = (Prefs.Haptics + 1) % 3; SettingsPage(); }, false, 40);
            Choice(152, "HAIR FALL  " + On(f.Particles), "", () => { f.Particles = !f.Particles; SettingsPage(); }, false, 40);
            Choice(196, "LEFT HAND  " + On(_app.LeftHanded), "", () => { _app.LeftHanded = !_app.LeftHanded; LayoutSides(); SettingsPage(); }, false, 40);
            Choice(244, "BACK", "", HomePage, false, 30, 0, 90);
        }
    }
}
