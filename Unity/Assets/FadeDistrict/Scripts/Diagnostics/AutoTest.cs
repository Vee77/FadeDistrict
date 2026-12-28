using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace FadeDistrict
{
    /// <summary>
    /// Run a build with "-autotest folder": cuts a mid fade with the same strokes a player would make,
    /// saves screenshots, checks the cutting rules and timings, then quits.
    /// </summary>
    public class AutoTest : MonoBehaviour
    {
        public static bool Running { get; private set; }
        public static bool DrivingInput { get; private set; }
        FadeApp _app;
        string _dir;
        readonly System.Text.StringBuilder _report = new();
        double _cutMs, _worstStrokeMs;
        int _strokes;

        public static void AttachIfRequested(FadeApp app)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-autotest");
            if (i < 0 || i + 1 >= args.Length || Running) return;     // not again after the next customer sits down
            Running = true;
            var t = app.gameObject.AddComponent<AutoTest>();
            t._app = app;
            t._dir = args[i + 1];
        }

        /// <summary>Silent from before the first frame.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Quiet()
        {
            if (FadeApp.Testing) AudioListener.volume = 0f;
        }

        IEnumerator Start()
        {
            Application.runInBackground = true;
            AudioListener.volume = 0f;          // test runs are silent; nobody is listening
            Directory.CreateDirectory(_dir);
            yield return new WaitForSeconds(1.5f);

            yield return Shots("0_start");

            var field = _app.Field;
            var before = (float[])field.Length.Clone();

            // A mid skin fade, worked the way a barber would: longest first, then shorter and lower in small steps.
            var s = _app.Clipper.Settings;
            float eye = _app.Head.eyeY;
            Set(s, 7, Lever.Closed, false); Sides(-0.080f, 0.060f); Top();   // guard 5: take the whole head down
            Set(s, 5, Lever.Closed, false); Sides(-0.080f, 0.052f);          // guard 3
            Set(s, 4, Lever.Closed, false); Sides(-0.080f, 0.042f);          // guard 2
            yield return Shots("1_guard2_line");
            Set(s, 3, Lever.Closed, false); Sides(-0.080f, 0.031f);          // guard 1.5
            Set(s, 2, Lever.Closed, false); Sides(-0.080f, 0.022f);          // guard 1
            Set(s, 0, Lever.Open, false);   Sides(-0.080f, 0.013f);          // no guard, open
            Set(s, 0, Lever.Half, false);   Sides(-0.080f, 0.006f);          // no guard, half
            Set(s, 0, Lever.Closed, false); Sides(-0.080f, -0.002f);         // skin
            yield return Shots("2_unblended");
            _app.SelectTarget(1, false); _app.Score();
            int unblendedBlend = _app.Report.blend;
            Check("score: unblended lines are noticed", unblendedBlend < 85, Line(_app.Report));
            _app.SelectTarget(-1, false);

            // Blend the lines away: rub the blend tool up through the whole fade, twice.
            Set(s, 5, Lever.Closed, true);
            var unblended = (float[])field.Length.Clone();
            Sides(-0.010f, 0.062f);
            Sides(-0.010f, 0.062f);
            int grew = 0;
            for (int i = 0; i < unblended.Length; i++) if (field.Length[i] > unblended[i] + 1e-7f) grew++;
            _app.SelectTarget(1, false); _app.Score();
            Check("blend: the lines are softer and nothing grew", _app.Report.blend >= unblendedBlend + 8 && grew == 0,
                  $"blend {unblendedBlend} -> {_app.Report.blend}, {Line(_app.Report)}");
            _app.SelectTarget(-1, false);
            yield return Shots("3_mid_fade");
            var profile = new System.Text.StringBuilder("back of head, height above eyes mm -> hair mm:");
            for (float h = -0.040f; h <= 0.085f; h += 0.005f)
            {
                if (!_app.HeadCollider.Raycast(new Ray(new Vector3(0f, eye + h, 0.4f), Vector3.back), out var hit, 1f)) continue;
                var uv = ScalpMap.Uv(hit.point) * HairField.Size;
                profile.Append($"  {h * 1000f:0}:{field.Length[(int)uv.y * HairField.Size + (int)uv.x] * 1000f:0.0}");
            }
            _report.AppendLine(profile.ToString());
            _app.ShowLengthMap = true;
            yield return Shots("4_length_map");
            _app.ShowLengthMap = false;
            yield return Targets();
            yield return Sweeping();
            yield return Splash();
            Money();
            Charging();
            yield return Store();
            yield return WorkDay();
            Economy();
            yield return ChapterEnd();
            yield return Tools();
            yield return Eyes();

            // rules
            int longer = 0, changed = 0;
            for (int i = 0; i < before.Length; i++)
            {
                if (field.Length[i] > before[i] + 1e-7f) longer++;
                if (field.Length[i] < before[i] - 1e-7f) changed++;
            }
            Check("no hair got longer", longer == 0, longer + " cells");
            Check("hair was cut", changed > 100000, changed + " cells");

            var snapshot = (float[])field.Length.Clone();
            field.BeginStroke();
            field.Apply(new CutStamp { centre = new Vector3(0, field == null ? 0 : _app.Head.topY, 0), normal = Vector3.up, across = Vector3.right, along = Vector3.forward, halfWidth = 0.03f, halfDepth = 0.03f, length = 0.001f }, out _, out _);
            field.EndStroke();
            Check("test stroke cut something", !Same(snapshot, field.Length), "");
            field.Undo();
            Check("undo restores exactly", Same(snapshot, field.Length), "");

            Set(s, 10, Lever.Open, false); Sides(-0.080f, 0.060f);
            Check("a longer guard cannot regrow hair", Same(snapshot, field.Length), "");

            // frame time with the finished cut, uncapped
            Application.targetFrameRate = -1;
            yield return new WaitForSeconds(0.5f);
            int frames = 0; float time = 0f;
            while (time < 3f) { yield return null; time += Time.unscaledDeltaTime; frames++; _app.Orbit.Yaw += 40f * Time.unscaledDeltaTime; }
            _report.AppendLine($"frame time {time / frames * 1000f:0.00} ms at {Screen.width}x{Screen.height}, {_app.Hair.DrawnStrands} strands drawn, {SystemInfo.graphicsDeviceName}");
            _report.AppendLine($"cutting: {_strokes} strokes, {_cutMs / _strokes:0.00} ms per stroke, worst {_worstStrokeMs:0.0} ms");

            field.ResetHaircut();
            Check("reset restores the start", Same(before, field.Length), "");
            field.Undo();
            Check("reset can be undone", Same(snapshot, field.Length), "");
            field.ResetHaircut();

            yield return Coach();
            yield return Controls();
            yield return LowScore();
            var path = Path.Combine(_dir, "report.txt");
            File.WriteAllText(path, _report.ToString());
            var tour = new GameObject("customer tour").AddComponent<CustomerTour>();
            tour.folder = _dir;
            tour.report = path;
        }

        /// <summary>The step-by-step coach: the line holds, and following every step gives a good fade.</summary>
        IEnumerator Coach()
        {
            var field = _app.Field;
            var clipper = _app.Clipper;
            _app.ShowGuides = true;
            _app.SelectTarget(1);
            var coach = _app.Coach;
            yield return Shot("30_coach_start", 90f, 4f, 0.70f);
            _app.CoachGo(3);
            yield return Shot("31_coach_line", 90f, 4f, 0.70f);

            float eye = _app.Head.eyeY;
            clipper.Limited = true; clipper.Ceiling = eye + coach.Current.height; clipper.Above = coach.Current.above;
            var before = (float[])field.Length.Clone();
            field.BeginStroke();
            var stamp = new CutStamp { centre = new Vector3(0, eye + coach.Current.height, 0.05f), normal = Vector3.forward, across = Vector3.right, along = Vector3.up, halfWidth = 0.05f, halfDepth = 0.05f, length = 0.001f, limited = true, ceiling = clipper.Ceiling, above = 0.001f };
            for (float x = -0.08f; x <= 0.08f; x += 0.02f)
                foreach (var dir in new[] { Vector3.right, Vector3.left, Vector3.back, Vector3.forward })
                {
                    stamp.centre = new Vector3(0, eye + coach.Current.height, 0) + dir * 0.08f + Vector3.up * x * 0.3f;
                    stamp.normal = dir; stamp.across = Vector3.Cross(dir, Vector3.up).normalized;
                    field.Apply(stamp, out _, out _);
                }
            field.EndStroke();
            int above = 0, below = 0;
            for (int i = 0; i < before.Length; i++)
            {
                if (field.Length[i] >= before[i]) continue;
                if (field.Position(i).y > clipper.Ceiling + 0.0045f) above++; else below++;
            }
            Check("coach: in practice the clipper cannot cut above the line", above == 0 && below > 100, $"above {above} below {below}");
            field.Undo();

            // on a paying job nothing holds the clipper back, and going too short is called out
            var mode = Career.Mode;
            Career.Mode = GameMode.Career;
            _app.SelectTarget(1);
            _app.CoachGo(3);
            yield return null;
            Check("career: nothing stops the clipper at the line", !clipper.Limited, $"limited {clipper.Limited}");
            int slips = _app.Slips;
            field.BeginStroke();
            var gouge = new CutStamp { centre = new Vector3(0.08f, eye + 0.07f, 0f), normal = Vector3.right, across = Vector3.forward, along = Vector3.up, halfWidth = 0.03f, halfDepth = 0.03f, length = 0.0005f };
            field.Apply(gouge, out _, out _);
            field.EndStroke();
            yield return new WaitForSecondsRealtime(0.6f);
            Check("career: taking off too much is called out", _app.Slips > slips, $"ruined {_app.Ruined}");
            yield return Shot("32_too_short", 90f, 4f, 0.70f);
            field.Undo();
            Career.Mode = mode;

            _app.SelectTarget(1);
            coach = _app.Coach;
            for (int step = 0; step < coach.Steps.Count; step++)
            {
                _app.CoachGo(step);
                var now = coach.Current;
                var wanted = new float[field.Length.Length];
                for (int i = 0; i < wanted.Length; i++)
                {
                    float over = now.Everywhere ? 0f : Mathf.Clamp01((field.Position(i).y - eye - now.height + 0.004f) / 0.008f);
                    wanted[i] = over >= 1f ? 1f : Mathf.Lerp(now.length, now.above, Mathf.SmoothStep(0f, 1f, over));
                }
                field.ShortenTo(wanted, p => true);
                coach.Measure();
                Check($"coach: step {step + 1} counts as done when cut", coach.Progress >= 1f, $"{coach.Progress:P0}");
            }
            _app.Score();
            Check("coach: following every step scores well on the mid fade", _app.Report.overall >= 70, Line(_app.Report));
            _app.CloseReport();
            yield return Shot("32_coach_result", 90f, 4f, 0.70f);
            _app.SelectTarget(FadeStyle.Buzz);
            coach = _app.Coach;
            Check("coach: the buzz cut is one easy step", coach.Steps.Count == 1 && !coach.Finished, $"{coach.Steps.Count}");
            yield return Shot("33_buzz_start", 40f, 8f, 0.70f);
            var buzzed = new float[field.Length.Length];
            for (int i = 0; i < buzzed.Length; i++) buzzed[i] = 0.006f;
            field.ShortenTo(buzzed, p => true);
            float waited = 0f;
            while (!coach.Finished && waited < 3f) { waited += Time.unscaledDeltaTime; yield return null; }
            Check("coach: the finished step is called out", coach.Finished && !string.IsNullOrEmpty(_app.LastDone), _app.LastDone);
            yield return Shot("34_buzz_done", 40f, 8f, 0.70f);
            _app.Score();
            Check("coach: a finished buzz scores well", _app.Report.overall >= 80, Line(_app.Report));
            _app.CloseReport();
            _app.ShowGuides = false;
            _app.SelectTarget(1);

            _app.Ui.ShowHome(true);
            Check("home: it opens", _app.Ui.HomeOpen, "");
            yield return Shot("35_home", 40f, 8f, 0.70f);
            _app.Ui.ShowCareer();
            yield return Shot("39_career", 40f, 8f, 0.70f);
            _app.Ui.ShowHome(false);
        }

        IEnumerator Shot(string name, float yaw, float pitch, float distance)
        {
            _app.Orbit.Snap(yaw, pitch, distance);
            for (int i = 0; i < 6; i++) yield return null;
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(_dir, name + ".png"));
            yield return null;
            yield return null;
        }

        string Line(ScoreReport r) => $"overall {r.overall} accuracy {r.accuracy} blend {r.blend} symmetry {r.symmetry} long {r.longShare:P0} short {r.shortShare:P0} \"{r.tip}\"";

        /// <summary>Targets, scoring and the trimmer. Starts from the fade just cut and leaves it as it found it.</summary>
        IEnumerator Targets()
        {
            var field = _app.Field;
            var cut = (float[])field.Length.Clone();

            _app.SelectTarget(1, false);               // judge the fade just cut against the mid fade card
            _app.ShowGuides = true;
            _app.Score();
            var scripted = _app.Report;
            Check("score: the scripted mid fade rates well on the mid fade card", scripted.overall >= 65, Line(scripted));
            yield return Shot("6_score", 90f, 4f, 0.70f);
            _app.ShowMistakes = true;
            yield return Shot("7_mistakes", 90f, 4f, 0.70f);
            _app.ShowMistakes = false;
            foreach (var button in FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Exclude))
                if (button.GetComponentInChildren<UnityEngine.UI.Text>()?.text == "BEFORE & AFTER") button.onClick.Invoke();
            Check("before and after: pictures are taken", _app.Preview.Comparing, "");
            yield return new WaitForSeconds(0.6f);
            Check("before and after: finished", !_app.Preview.Comparing && _app.Preview.Now[0] != null, "");
            yield return Shot("23_before_after", 90f, 4f, 0.70f);
            foreach (var button in FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Exclude))
                if (button.GetComponentInChildren<UnityEngine.UI.Text>()?.text == "DONE") button.onClick.Invoke();
            _app.CloseReport();

            _app.SelectTarget(2, false);
            _app.Score();
            Check("score: the same cut rates lower against the high fade", _app.Report.overall < scripted.overall - 10, Line(_app.Report));

            _app.SelectTarget(1);                      // fresh head
            _app.Score();
            Check("score: an uncut head rates badly", _app.Report.overall < 40, Line(_app.Report));
            _app.CloseReport();
            var nothing = new float[field.Length.Length];
            for (int style = 0; style < FadeStyle.All.Length; style++)
            {
                _app.SelectTarget(style);
                field.ShortenTo(nothing, p => true);
                _app.Score();
                Check($"score: shaving it all off fails the {FadeStyle.All[style].name}", _app.Report.overall <= 25, Line(_app.Report));
            }
            _app.SelectTarget(1);
            yield return Shot("8_guides", 90f, 4f, 0.70f);

            // open the large reference view the way a player does, by tapping a card picture
            UnityEngine.UI.RawImage picture = null;
            foreach (var image in FindObjectsByType<UnityEngine.UI.RawImage>(FindObjectsInactive.Exclude))
                if (image.texture == _app.Preview.Cards[1]) picture = image;
            if (picture != null) picture.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Check("reference card: tapping a picture opens the large view", picture != null && _app.Preview.ShowLarge, "");
            yield return Shot("11_reference_large", 90f, 4f, 0.70f);
            foreach (var button in FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Exclude))
                if (button.GetComponentInChildren<UnityEngine.UI.Text>()?.text == "CLOSE") button.onClick.Invoke();
            Check("reference card: close puts it away", !_app.Preview.ShowLarge, "");

            // the menu, then the whole screen mirrored for a left-handed player
            System.Action<string> tap = word =>
            {
                foreach (var button in FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Exclude))
                    if (button.GetComponentInChildren<UnityEngine.UI.Text>()?.text == word) { button.onClick.Invoke(); return; }
            };
            tap("MENU");
            yield return Shot("13_menu", 90f, 4f, 0.70f);
            tap("LEFT HAND");
            Check("menu: left hand switches sides", _app.LeftHanded, "");
            tap("MENU");
            yield return Shot("14_left_handed", -90f, 4f, 0.70f);
            tap("MENU"); tap("LEFT HAND"); tap("MENU");
            Check("menu: switches back", !_app.LeftHanded, "");

            var file = Path.Combine(_dir, "chair.bin");
            var back = new float[field.Length.Length];
            field.ShortenTo(_app.Target.Exact, p => true);
            var kept = (float[])field.Length.Clone();
            ChairSave.Write(2, 1, field.Length, file);
            bool read = ChairSave.Read(out var man, out var card, back, file);
            field.ResetHaircut();
            if (read) field.Restore(back);
            Check("save: the haircut and customer come back", read && man == 2 && card == 1 && Same(kept, field.Length), $"{new FileInfo(file).Length / 1024} KB");
            File.WriteAllText(file, "junk");
            Check("save: a broken file is ignored", !ChairSave.Read(out man, out card, back, file), "");
            field.ShortenTo(_app.Target.Exact, p => true);
            var canvas = FindFirstObjectByType<Canvas>();
            canvas.enabled = false;                    // a clean frame for interface design work
            yield return Shot("12_clean", 68f, 4f, 0.66f);
            canvas.enabled = true;
            _app.Score();
            Check("score: the exact target rates near perfect", _app.Report.overall >= 95, Line(_app.Report));
            yield return Shot("9_exact_target", 90f, 4f, 0.70f);

            _app.ResetHaircut();
            field.ShortenTo(_app.Target.Exact, p => p.x > 0f);
            _app.Score();
            Check("score: one side only loses symmetry", _app.Report.symmetry < 60, Line(_app.Report));

            // trimmer: a straight line across the forehead
            _app.SelectTarget(-1);
            _app.ShowGuides = false;
            var s = _app.Clipper.Settings;
            Set(s, 2, Lever.Closed, false); Top();      // short on top first, so the line can be seen
            s.trimmer = true;
            float line = _app.Head.eyeY + 0.071f;
            Stroke(x => new Ray(new Vector3(x, line, -0.4f), Vector3.forward), -0.048f, 0.048f);
            int trimmed = 0, tall = 0;
            for (int i = 0; i < field.Length.Length; i++)
            {
                if (field.Density[i] <= 0f || field.Length[i] > 0.00021f) continue;
                trimmed++;
                if (Mathf.Abs(field.Position(i).y - line) > 0.012f) tall++;
            }
            Check("trimmer: cuts a narrow line to the skin", trimmed > 300 && tall == 0, $"{trimmed} cells, {tall} stray");
            yield return Shot("10_lineup", 0f, 6f, 0.50f);
            s.trimmer = false;

            _app.ResetHaircut();
            field.ShortenTo(cut, p => true);
        }

        /// <summary>Close pictures of the eyes open and shut.</summary>
        IEnumerator Eyes()
        {
            var canvas = FindFirstObjectByType<Canvas>();
            canvas.enabled = false;
            foreach (var (name, closed, yaw) in new[] { ("18_eyes_open", 0f, 0f), ("19_eyes_half", 0.5f, 0f), ("20_eyes_shut", 1f, 0f), ("21_eyes_side", 0f, 55f), ("22_shut_side", 1f, 55f) })
            {
                _app.Life.ForceClosed = closed;
                _app.Orbit.Snap(yaw, 3f, 0.27f);
                _app.Orbit.FocusOn(_app.Head.eyeY);
                yield return new WaitForSeconds(0.4f);
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(_dir, name + ".png"));
                yield return null;
                yield return null;
            }
            _app.Life.ForceClosed = -1f;
            _app.Orbit.FocusOn(null);
            canvas.enabled = true;
        }

        /// <summary>Pictures of the tools on the head, and a recording of what they sound like.</summary>
        void Money()
        {
            int cash = Profile.Cash, debt = Profile.Debt;
            var good = new ScoreReport { overall = 95 };
            Profile.OpenJob();
            bool paid = Profile.PayJob(good, FadeStyle.All[1]);
            bool again = Profile.PayJob(good, FadeStyle.All[1]);
            Check("money: a good job pays once", paid && !again && Profile.Cash == cash + 30, $"cash {cash} to {Profile.Cash}");
            Check("money: a loan payment moves cash to debt", Profile.PayLoan() && Profile.Debt == debt - 50 && Profile.Cash == cash - 20,
                  $"debt {Profile.Debt}, cash {Profile.Cash}");
        }

#if UNITY_EDITOR || UNITY_STANDALONE
        void Charging()
        {
            var clock = new System.DateTime(2027, 1, 10, 12, 0, 0, System.DateTimeKind.Utc);
            var config = new MonetizationConfig { Enforce = true };
            var store = new MemoryStore();
            var shop = new MockPurchases();
            var ads = new MockAds();
            var m = new Monetization(config, store, shop, ads, () => clock);

            for (int i = 0; i < 5; i++) m.CountCut("job" + i);
            m.CountCut("job4");
            Check("free: five cuts a day, none counted twice", !m.CanStartCut && m.Allowance.Used == 5, $"used {m.Allowance.Used}");

            ads.WatchToEnd = false;
            m.WatchForCuts(_ => { });
            bool nothing = m.Allowance.Remaining == 0 && m.Allowance.AdsLeft == 3;
            ads.WatchToEnd = true;
            m.WatchForCuts(_ => { });
            Check("free: only a finished ad gives two cuts", nothing && m.Allowance.Remaining == 2, $"left {m.Allowance.Remaining}");
            Check("free: a repeated ad callback gets nothing", !m.Allowance.Reward("view2"), "");

            int job = 100;
            while (m.Allowance.Remaining > 0 || m.CanWatchForCuts)
                if (m.Allowance.Remaining > 0) m.CountCut("job" + job++);
                else m.WatchForCuts(_ => { });
            Check("free: eleven cuts is the most in a day", m.Allowance.Used == 11 && !m.CanStartCut, $"used {m.Allowance.Used}");

            var again = new Monetization(config, store, shop, ads, () => clock);
            Check("free: restarting does not refill", !again.CanStartCut, "");
            clock = clock.AddDays(-2);
            Check("free: winding the clock back does not refill", !again.CanStartCut, "");
            clock = clock.AddDays(3);
            Check("free: the next day does", again.CanStartCut && again.Allowance.Remaining == 5, $"left {again.Allowance.Remaining}");

            Check("free: chapters 3 to 6 are locked", again.CanOpenChapter(2) && !again.CanOpenChapter(3), "");
            var result = PurchaseResult.Bought;
            shop.Next = PurchaseResult.Cancelled; again.Buy(config.FullGame, r => result = r);
            bool cancelled = result == PurchaseResult.Cancelled && !again.Owned.FullGame;
            shop.Next = PurchaseResult.Pending; again.Buy(config.FullGame, r => result = r);
            Check("shop: cancelled and pending buy nothing", cancelled && !again.Owned.FullGame, "");
            shop.Next = PurchaseResult.Bought; again.Buy(config.FullGame, r => result = r);
            for (int i = 0; i < 20; i++) again.CountCut("paid" + i);
            Check("full game: every chapter, no limit, no ads",
                  again.CanStartCut && again.CanOpenChapter(6) && !again.ShowInterstitialIfDue(() => { }) && again.Allowance.Used == 0, "");
            again.Buy(config.FullGame, r => result = r);
            Check("shop: cannot be bought twice", result == PurchaseResult.AlreadyOwned, $"{result}");
            again.Owned.Revoke(config.FullGame);
            bool gone = !again.Owned.FullGame;
            again.Restore(_ => { });
            Check("shop: a refund locks it and restore brings it back", gone && again.Owned.FullGame, "");
            Check("today: nothing is limited or locked in the game", new Monetization(new MonetizationConfig(), new MemoryStore()).CanOpenChapter(6)
                  && !new MonetizationConfig().Enforce, "");
        }
#else
        void Charging() { }      // the pretend shop is not in a phone build
#endif

        /// <summary>A poor cut on a paying client must offer him again, not leave the player stuck.</summary>
        IEnumerator LowScore()
        {
            if (Profile.DayOver) Profile.NextDay();
            PlayerPrefs.DeleteKey("fd.stars.0");
            _app.StartCareer(0);
            for (int i = 0; i < 600 && (_app.Report != null || Career.Mode != GameMode.Career); i++) yield return null;
            for (int i = 0; i < 30; i++) yield return null;
            _app.ResetHaircut();
            _app.Score();                        // not a single hair cut
            yield return null;
            yield return null;
            Check("career: a poor cut is marked as failed", _app.Report != null && _app.Ui.Failed, _app.Report != null ? Line(_app.Report) : "no report");
            yield return Shot("46_try_again", 40f, 8f, 0.70f);
            _app.Ui.TryAgain();
            for (int i = 0; i < 6; i++) yield return null;
            Check("career: try again seats him fresh", _app.Report == null && Career.Mode == GameMode.Career && Career.Level == 0 && !_app.Ui.HomeOpen, "");
        }

        IEnumerator WorkDay()
        {
            Profile.NextDay();
            int day = Profile.Day, cash = Profile.Cash;
            for (int i = 0; i < Profile.DayLength; i++)
            {
                Profile.OpenJob();
                Profile.PayJob(new ScoreReport { overall = i < 3 ? 95 : 70 }, FadeStyle.All[1]);
            }
            Check("day: five paid cuts end it, and the books add up",
                  Profile.DayOver && Profile.TodayMade == Profile.Cash - cash && Profile.TodayCharged == 5 * 36 && Profile.TodayFiveStars == 3,
                  $"made {Profile.TodayMade}, cash up {Profile.Cash - cash}, charged {Profile.TodayCharged}");
            _app.Ui.ShowHome(false);
            _app.StartCareer(0);                 // must show the report instead of seating anyone
            Check("day: the report comes before the next client", _app.Ui.HomeOpen, $"day {Profile.Day}");
            yield return Shot("44_day_report", 40f, 8f, 0.70f);
            Profile.NextDay();
            Check("day: the next one starts empty", !Profile.DayOver && Profile.Day == day + 1 && Profile.TodayMade == 0, $"day {Profile.Day}");
            _app.Ui.ShowHome(false);
        }

        IEnumerator ChapterEnd()
        {
            PlayerPrefs.DeleteKey("fd.ch1.seen");
            var had = new int[Career.Levels.Length];
            for (int i = 0; i < had.Length; i++) { had[i] = Career.Stars(i); PlayerPrefs.SetInt("fd.stars." + i, i < had.Length - 1 ? 4 : 0); }
            bool early = Career.ChapterDone;
            PlayerPrefs.SetInt("fd.stars." + (had.Length - 1), 3);
            Check("chapter: done only when every client is served", !early && Career.ChapterEndDue, "");
            _app.Ui.ShowChapterEnd();
            yield return Shot("45_chapter_complete", 40f, 8f, 0.70f);
            Check("chapter: the closing screen comes up once", Career.ChapterDone && !Career.ChapterEndDue, "");
            for (int i = 0; i < had.Length; i++) PlayerPrefs.SetInt("fd.stars." + i, had[i]);
            PlayerPrefs.DeleteKey("fd.ch1.seen");
            _app.Ui.ShowHome(false);
        }

        void Economy()
        {
            var good = new ScoreReport { overall = 82 };
            var brushed = new ScoreReport { overall = 82 };
            Profile.OpenJob(); Profile.PayJob(good, FadeStyle.All[1]);
            Profile.OpenJob(); Profile.PayJob(brushed, FadeStyle.All[1], true);
            Check("brush: a brushed-off client tips more", brushed.brush >= Profile.BrushLeast && brushed.tip2 == good.tip2 + brushed.brush,
                  $"tip {good.tip2} against {brushed.tip2}");
            Check("money: later chapters' gear is not on sale yet", !System.Array.Find(Gear.All, g => g.chapter > Career.Chapter).Sold, "");

            // a steady four-star barber who brushes: buy chapter one, cheapest first, and pay $500 off the loan
            var wanted = new System.Collections.Generic.List<Gear>(Gear.All);
            wanted.RemoveAll(g => g.price == 0 || g.chapter > 1);
            wanted.Sort((a, b) => a.price.CompareTo(b.price));
            var tips = new System.Collections.Generic.Dictionary<Gear.Kind, int>();
            int cash = Profile.StartCash, loan = 500, days = 0, next = 0, first = 0, last = 0, longest = 0;
            while ((next < wanted.Count || loan > 0) && days < 200)
            {
                days++;
                int tip = 6;
                foreach (var t in tips.Values) tip += t;
                cash += Profile.DayLength * (18 + tip + Mathf.Max(Profile.BrushLeast, Mathf.RoundToInt(tip * 0.25f)));
                while (next < wanted.Count && cash >= wanted[next].price)
                {
                    var g = wanted[next++];
                    cash -= g.price;
                    tips[g.kind] = Mathf.Max(g.tip, tips.TryGetValue(g.kind, out var had) ? had : 0);
                    if (first == 0) first = days;
                    longest = Mathf.Max(longest, days - last);
                    last = days;
                }
                if (next >= wanted.Count) { int pay = Mathf.Min(cash, loan); cash -= pay; loan -= pay; }
            }
            Check("money: something new on day one, then never more than 5 days apart", first == 1 && longest <= 5, $"first day {first}, longest wait {longest}");
            Check("money: chapter one takes about three work weeks", days >= 14 && days <= 30, $"{days} days, {days * Profile.DayLength} haircuts");
        }

        IEnumerator Store()
        {
            var cape = System.Array.Find(Gear.All, g => g.kind == Gear.Kind.Cape && g.slot == 1);
            int cash = Profile.Cash, tip = Gear.TipBonus;
            bool bought = cape.Take();
            _app.ApplyGear();
            Check("store: buying costs cash and goes into use", bought && cape.InUse && Profile.Cash == cash - cape.price && Gear.TipBonus == tip + 1,
                  $"cash {cash} to {Profile.Cash}");
            Check("store: nothing is sold on credit", !Gear.All[5].Take(), $"cash {Profile.Cash}");
            _app.Ui.ShowStore();
            yield return Shot("40_store", 40f, 8f, 0.70f);
            _app.Ui.ShowShelf(Gear.Kind.Cape);
            yield return Shot("41_capes", 40f, 8f, 0.70f);
            _app.Ui.ShowShelf(Gear.Kind.Station);
            yield return Shot("42_stations", 40f, 8f, 0.70f);
            _app.Ui.ShowHome(false);
            var serape = System.Array.Find(Gear.All, g => g.kind == Gear.Kind.Cape && g.slot == 7);
            Profile.Set("own." + serape.kind + serape.slot, 1);
            serape.Take();
            _app.ApplyGear();
            yield return Shot("43_serape_on", 30f, 8f, 0.95f);
            _app.Ui.ShowHome(false);
        }

        IEnumerator Splash()
        {
            _app.SelectTarget(1, false);
            _app.Score();
            Profile.OpenJob();
            Profile.PayJob(_app.Report, FadeStyle.All[1]);
            _app.Ui.ShowSplash(_app.Report);
            yield return new WaitForSeconds(0.6f);
            Check("splash: mission completed comes up", _app.Ui.SplashOpen, $"score {_app.Report.overall}");
            yield return Shot("38_mission_complete", 90f, 4f, 0.70f);
            _app.Ui.CloseSplash();
            _app.SelectTarget(-1, false);
        }

        /// <summary>Cut hair lands on the cape and face, the brush takes it away, and it never changes the haircut.</summary>
        IEnumerator Sweeping()
        {
            var clippings = _app.Clippings;
            clippings.Clear();
            var eye = _app.Head.eyeY;
            foreach (var x in new[] { -0.12f, -0.07f, 0.07f, 0.12f })
                clippings.Drop(new Vector3(x, eye + 0.05f, 0.02f), Vector3.right * Mathf.Sign(x), 250, 0.008f);
            for (int i = 0; i < 200; i++) clippings.Step(0.02f);
            int lying = clippings.Lying;
            Check("clippings: cut hair comes to rest", lying > 600, $"{lying} of 1000");
            var hair = (float[])_app.Field.Length.Clone();
            _app.Brushing = true;
            yield return null;
            yield return Shot("36_clippings", 40f, 30f, 0.80f);
            var cape = _app.CapeCollider;
            for (float x = -0.30f; x <= 0.30f; x += 0.025f)
            for (float z = -0.22f; z <= 0.24f; z += 0.025f)
                if (cape.Raycast(new Ray(new Vector3(x, eye, z), Vector3.down), out var hit, 1f)) _app.Sweep(hit.point, hit.normal);
            Check("brush: sweeps the cape", clippings.Lying < lying / 5, $"{lying} -> {clippings.Lying}");
            Check("brush: never cuts", Same(hair, _app.Field.Length), "");
            if (cape.Raycast(new Ray(new Vector3(-0.12f, eye, -0.04f), Vector3.down), out var spot, 1f))
            {
                _app.BrushAt = spot.point;
                _app.BrushNormal = spot.normal;
                _app.ForceCursor = true;
                yield return Shot("37_brush", 50f, 30f, 0.80f);
                _app.ForceCursor = false;
            }
            _app.Brushing = false;
            clippings.Clear();
        }

        IEnumerator Tools()
        {
            var s = _app.Clipper.Settings;
            var canvas = FindFirstObjectByType<Canvas>();
            canvas.enabled = false;
            var from = new Vector3(-0.4f, _app.Head.eyeY + 0.035f, 0.02f);
            _app.HeadCollider.Raycast(new Ray(from, Vector3.right), out var hit, 1f);
            _app.ForceCursor = true;
            foreach (var (name, guard, trimmer, yaw, distance) in new[]
                     { ("15_clipper", 0, false, 62f, 0.36f), ("16_guard", 6, false, 62f, 0.36f), ("17_trimmer", 0, true, 62f, 0.30f) })
            {
                s.guard = guard;
                s.trimmer = trimmer;
                _app.Clipper.Hover(hit.point, hit.normal);
                yield return Shot(name, yaw, 6f, distance);
            }
            _app.ForceCursor = false;
            s.trimmer = false;
            s.guard = 4;
            canvas.enabled = true;

            // one second each: clipper idling, cutting, trimmer idling, cutting; then three lever clicks
            const int rate = 48000;
            var synth = new ToolSynth(rate);
            var all = new System.Collections.Generic.List<float>();
            var block = new float[rate / 20];
            float peak = 0f;
            var loud = new float[5];
            for (int part = 0; part < 5; part++)
                for (int i = 0; i < 20; i++)
                {
                    synth.Running = part < 4 && i < 18;
                    synth.Trimmer = part >= 2;
                    synth.Load = part % 2 == 1 ? 0.35f + 0.35f * Mathf.Abs(Mathf.Sin(i * 0.9f)) : 0f;
                    synth.Coarseness = 0.4f;
                    if (part == 4 && i % 6 == 1) synth.Click();
                    synth.Render(block, 1);
                    foreach (var v in block) { peak = Mathf.Max(peak, Mathf.Abs(v)); loud[part] += v * v / rate; all.Add(v); }
                }
            for (int i = 0; i < 5; i++) loud[i] = Mathf.Sqrt(loud[i]);
            WriteWav(Path.Combine(_dir, "tool_sounds.wav"), all, rate);
            Check("sound: tools are audible and never clip", peak < 0.99f && loud[0] > 0.02f && loud[2] > 0.01f && loud[1] > loud[0],
                  $"peak {peak:0.00}, loudness {loud[0]:0.000} {loud[1]:0.000} {loud[2]:0.000} {loud[3]:0.000} {loud[4]:0.000}");
        }

        static void WriteWav(string path, System.Collections.Generic.List<float> samples, int rate)
        {
            using var w = new BinaryWriter(File.Create(path));
            w.Write("RIFF".ToCharArray()); w.Write(36 + samples.Count * 2); w.Write("WAVEfmt ".ToCharArray());
            w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write("data".ToCharArray()); w.Write(samples.Count * 2);
            foreach (var v in samples) w.Write((short)Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * 32767f));
        }

        // ---- the real controls, driven by simulated fingers and mouse ----

        Touchscreen _screen;

        void Finger(int id, TouchPhase phase, Vector2 at) =>
            InputSystem.QueueStateEvent(_screen, new TouchState { touchId = id, phase = phase, position = at });

        IEnumerator Swipe(Vector2 from, Vector2 to)
        {
            Finger(1, TouchPhase.Began, from);
            yield return null;
            for (int i = 1; i <= 12; i++) { Finger(1, TouchPhase.Moved, Vector2.Lerp(from, to, i / 12f)); yield return null; }
            Finger(1, TouchPhase.Ended, to);
            yield return null;
            yield return null;
        }

        /// <summary>Where the finger must be for the blade to sit on a screen point.</summary>
        Vector2 FingerFor(Vector2 blade)
        {
            return blade;
        }

        IEnumerator Controls()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _screen = InputSystem.AddDevice<Touchscreen>();
            var mouse = InputSystem.AddDevice<Mouse>();
            DrivingInput = true;
            Application.targetFrameRate = 60;
            _app.Clipper.Settings.blend = false;
            _app.Clipper.Settings.guard = 4;
            _app.Orbit.Snap(90f, 4f, 0.70f);
            yield return null;
            yield return null;

            var cam = _app.Orbit.Camera;
            Vector2 low = cam.WorldToScreenPoint(new Vector3(0f, _app.Head.eyeY + 0.045f, 0.03f));
            Vector2 high = cam.WorldToScreenPoint(new Vector3(0f, _app.Head.eyeY + 0.085f, 0.03f));
            Vector2 empty = new(Screen.width * 0.22f, Screen.height * 0.55f);
            var start = (float[])_app.Field.Length.Clone();

            yield return Swipe(FingerFor(low), FingerFor(high));
            Check("touch: finger on the head cuts", !Same(start, _app.Field.Length), "");
            _app.Field.ResetHaircut();

            float yaw = _app.Orbit.Yaw;
            yield return Swipe(empty, empty + new Vector2(200f, 0f));
            Check("touch: finger off the head turns without cutting", Same(start, _app.Field.Length) && Mathf.Abs(_app.Orbit.Yaw - yaw) > 10f, "");
            _app.Orbit.Snap(90f, 4f, 0.70f);
            yield return null;

            // two fingers, the second landing a frame after the first one touched the head
            float distance = _app.Orbit.Distance;
            Vector2 a = FingerFor(low), b = a + new Vector2(160f, 40f);
            Finger(1, TouchPhase.Began, a);
            yield return null;
            Finger(2, TouchPhase.Began, b);
            yield return null;
            for (int i = 1; i <= 10; i++)
            {
                Finger(1, TouchPhase.Moved, a - new Vector2(i * 8f, 0f));
                Finger(2, TouchPhase.Moved, b + new Vector2(i * 8f, 0f));
                yield return null;
            }
            Finger(2, TouchPhase.Ended, b + new Vector2(80f, 0f));
            yield return null;
            for (int i = 1; i <= 6; i++) { Finger(1, TouchPhase.Moved, a + new Vector2(0f, i * 15f)); yield return null; }
            Finger(1, TouchPhase.Ended, a + new Vector2(0f, 90f));
            yield return null;
            yield return null;
            Check("touch: pinch zooms", _app.Orbit.Distance < distance - 0.02f, $"{distance:0.00} -> {_app.Orbit.Distance:0.00}");
            Check("touch: pinch and the leftover finger never cut", Same(start, _app.Field.Length), "");
            _app.Orbit.Snap(90f, 4f, 0.70f);
            yield return null;

            Text chip = null;
            foreach (var t in FindObjectsByType<Text>(FindObjectsInactive.Exclude)) if (t.text == "8") chip = t;
            Vector2 at = chip.transform.position;
            yield return Swipe(at, at);
            Check("touch: tapping a guard chip selects it", _app.Clipper.Settings.guard == 10, $"guard index {_app.Clipper.Settings.guard}");
            Check("touch: tapping the interface does not cut", Same(start, _app.Field.Length), "");
            _app.Clipper.Settings.guard = 4;

            InputSystem.RemoveDevice(_screen);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = low });
            yield return null;
            for (int i = 0; i <= 12; i++)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { position = Vector2.Lerp(low, high, i / 12f) }.WithButton(MouseButton.Left));
                yield return null;
            }
            InputSystem.QueueStateEvent(mouse, new MouseState { position = high });
            yield return null;
            yield return null;
            Check("mouse: left drag on the head cuts", !Same(start, _app.Field.Length), "");
            _app.Orbit.Snap(90f, 4f, 0.70f);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = low });
            yield return null;
            yield return null;
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(_dir, "5_after_controls.png"));
            yield return null;
            yield return null;
            DrivingInput = false;
        }

        static bool Same(float[] a, float[] b)
        {
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        void Check(string name, bool ok, string detail) => _report.AppendLine($"{(ok ? "PASS" : "FAIL")}  {name}  {detail}");

        static void Set(ClipperSettings s, int guard, Lever lever, bool blend) { s.guard = guard; s.lever = lever; s.blend = blend; }

        /// <summary>Upward strokes all round the sides and back, between two heights above eye level.</summary>
        void Sides(float fromHeight, float toHeight)
        {
            for (float angle = 62f; angle <= 298f; angle += 6f)
            {
                var dir = Quaternion.Euler(0f, -angle, 0f) * Vector3.back;
                Stroke(h =>
                {
                    var target = new Vector3(0f, _app.Head.eyeY + h, 0f);
                    return new Ray(target + dir * 0.4f, -dir);
                }, fromHeight, toHeight);
            }
        }

        void Top()
        {
            for (float x = -0.06f; x <= 0.061f; x += 0.024f)
            {
                float px = x;
                Stroke(z => new Ray(new Vector3(px, 0.4f, z), Vector3.down), -0.085f, 0.07f);
            }
        }

        void Stroke(Func<float, Ray> ray, float from, float to)
        {
            var watch = Stopwatch.StartNew();
            var skin = _app.Head.Skin;
            bool pressed = false;
            int steps = Mathf.CeilToInt(Mathf.Abs(to - from) / 0.004f);
            for (int i = 0; i <= steps; i++)
            {
                if (!_app.HeadCollider.Raycast(ray(Mathf.Lerp(from, to, i / (float)steps)), out var hit, 1f)) continue;
                int t = hit.triangleIndex * 3;
                var b = hit.barycentricCoordinate;
                var n = (skin.normals[skin.triangles[t]] * b.x + skin.normals[skin.triangles[t + 1]] * b.y + skin.normals[skin.triangles[t + 2]] * b.z).normalized;
                if (!pressed) { _app.Clipper.Press(hit.point, n); pressed = true; }
                else _app.Clipper.Drag(hit.point, n);
            }
            _app.Clipper.Lift();
            double ms = watch.Elapsed.TotalMilliseconds;
            _cutMs += ms;
            _worstStrokeMs = Math.Max(_worstStrokeMs, ms);
            _strokes++;
        }

        IEnumerator Shots(string name)
        {
            foreach (var (view, yaw, pitch, distance) in new[] { ("left", 90f, 4f, 0.70f), ("back", 180f, 8f, 0.70f), ("front34", 35f, 8f, 0.70f), ("close", 118f, 2f, 0.42f) })
            {
                _app.Orbit.Snap(yaw, pitch, distance);
                yield return null;
                yield return null;
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(_dir, $"{name}_{view}.png"));
                yield return null;
                yield return null;
            }
        }
    }
}
