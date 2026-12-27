using System.Collections;
using System.IO;
using UnityEngine;

namespace FadeDistrict
{
    /// <summary>
    /// The end of the automated test: seats each customer the way the menu does (a scene reload),
    /// photographs him as he walks in and wearing his usual cut, then quits.
    /// </summary>
    public class CustomerTour : MonoBehaviour
    {
        public string folder, report;

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            for (int i = 0; i < Customer.All.Length; i++)
            {
                FadeApp.CustomerIndex = (i + Customer.All.Length - 1) % Customer.All.Length;
                FindFirstObjectByType<FadeApp>().NextCustomer();
                yield return null;
                yield return new WaitForSeconds(0.8f);

                var app = FindFirstObjectByType<FadeApp>();
                var canvas = FindFirstObjectByType<Canvas>();
                canvas.enabled = false;
                app.Life.ForceClosed = 0f;
                yield return Shot(app, $"c{i}_in_front", 30f, 5f, 0.66f);
                yield return Shot(app, $"c{i}_in_side", 100f, 5f, 0.66f);

                int hair = 0;
                foreach (var d in app.Field.Density) if (d > 0.5f) hair++;
                app.Field.ShortenTo(app.Target.Exact, p => true);
                app.Score();
                bool ok = app.Customer == Customer.All[i] && hair > 100000 && app.Report.overall >= 95;
                Line($"{(ok ? "PASS" : "FAIL")}  customer: {app.Customer.name} sits down and can get his usual  {hair} hair cells, score {app.Report.overall}");
                app.CloseReport();
                yield return Shot(app, $"c{i}_cut_front", 30f, 5f, 0.66f);
                yield return Shot(app, $"c{i}_cut_side", 100f, 5f, 0.66f);
                canvas.enabled = true;
                yield return Shot(app, $"c{i}_screen", 60f, 5f, 0.70f);
            }
            FadeApp.CustomerIndex = 0;
            Application.Quit();
        }

        void Line(string text)
        {
            File.AppendAllText(report, text + "\n");
            Debug.Log(text);
        }

        IEnumerator Shot(FadeApp app, string name, float yaw, float pitch, float distance)
        {
            app.Orbit.Snap(yaw, pitch, distance);
            for (int i = 0; i < 8; i++) yield return null;
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
            yield return null;
            yield return null;
        }
    }
}
