using System.Collections.Generic;
using UnityEngine;

namespace FadeDistrict
{
    /// <summary>
    /// The barber's money and name: chapter one, fresh out of school. Game money only. Kept in memory during the
    /// automated test so it never touches a real player's save.
    /// </summary>
    public static class Profile
    {
        public const int StartCash = 250, StartDebt = 8500, LoanPayment = 50, BrushLeast = 2;

        static readonly Dictionary<string, int> _test = new();

        internal static int Get(string key, int fallback) =>
            FadeApp.Testing ? (_test.TryGetValue(key, out var v) ? v : fallback) : PlayerPrefs.GetInt("fd.p1." + key, fallback);

        internal static void Set(string key, int value)
        {
            if (FadeApp.Testing) _test[key] = value;
            else PlayerPrefs.SetInt("fd.p1." + key, value);
        }

        public static int Cash => Get("cash", StartCash);
        public static int Debt => Get("debt", StartDebt);
        public static int Reputation => Get("rep", 0);
        public static int Clients => Get("clients", 0);
        public static int Earned => Get("earned", 0);
        public static int FiveStars => Get("five", 0);

        internal static void Save()
        {
            if (!FadeApp.Testing) PlayerPrefs.Save();
        }

        internal static bool Spend(int amount)
        {
            if (Cash < amount) return false;
            Set("cash", Cash - amount);
            return true;
        }

        // The work day: five paid clients, then the books are closed. Counted by jobs, not by the clock.
        public const int DayLength = 5;
        public static int Day => Get("day", 1);
        public static int TodayCuts => Get("dCuts", 0);
        public static int TodayCharged => Get("dCharged", 0);      // what the clients paid for the cuts
        public static int TodayShare => Get("dPay", 0);            // his half of it
        public static int TodayTips => Get("dTips", 0);
        public static int TodayRep => Get("dRep", 0);
        public static int TodayFiveStars => Get("dFive", 0);
        public static int TodayLoan => Get("dLoan", 0);
        public static int TodayMade => TodayShare + TodayTips;
        public static bool DayOver => TodayCuts >= DayLength;

        public static void NextDay()
        {
            Set("day", Day + 1);
            foreach (var key in new[] { "dCuts", "dCharged", "dPay", "dTips", "dRep", "dFive", "dLoan" }) Set(key, 0);
            Save();
        }

        /// <summary>A client has just sat down: this job has not been paid for yet.</summary>
        public static void OpenJob() => Set("job", 1);

        /// <summary>Half the price of the cut (the shop keeps the rest), a tip for good work, and a name for it.</summary>
        public static bool PayJob(ScoreReport report, FadeStyle style, bool brushed = false)
        {
            if (Get("job", 1) == 0 || report.Stars < Career.PassStars) return false;
            int price = style.buzzMm > 0f ? 24 : 36;
            report.pay = price / 2;
            report.tip2 = (report.Stars >= 5 ? 12 : report.Stars == 4 ? 6 : 0) + Gear.TipBonus;
            // a man brushed off before he stands up tips a quarter more, and never less than two dollars
            report.brush = brushed ? Mathf.Max(BrushLeast, Mathf.RoundToInt(report.tip2 * 0.25f)) : 0;
            report.tip2 += report.brush;
            report.rep = report.Stars >= 5 ? 12 : report.Stars == 4 ? 7 : 4;
            Set("job", 0);
            Set("cash", Cash + report.pay + report.tip2);
            Set("earned", Earned + report.pay + report.tip2);
            Set("rep", Reputation + report.rep);
            Set("clients", Clients + 1);
            if (report.Stars >= 5) Set("five", FiveStars + 1);
            Set("dCuts", TodayCuts + 1);
            Set("dCharged", TodayCharged + price);
            Set("dPay", TodayShare + report.pay);
            Set("dTips", TodayTips + report.tip2);
            Set("dRep", TodayRep + report.rep);
            if (report.Stars >= 5) Set("dFive", TodayFiveStars + 1);
            if (!FadeApp.Testing) PlayerPrefs.Save();
            return true;
        }

        public static bool PayLoan()
        {
            if (Cash < LoanPayment || Debt <= 0) return false;
            int paid = Mathf.Min(LoanPayment, Debt);
            Set("cash", Cash - paid);
            Set("debt", Debt - paid);
            Set("dLoan", TodayLoan + paid);
            if (!FadeApp.Testing) PlayerPrefs.Save();
            return true;
        }

        /// <summary>Lou's list for a new barber.</summary>
        public static (string what, bool done)[] Goals => new[]
        {
            ("Give your first haircut", Clients >= 1),
            ($"Earn $100  ({Mathf.Min(Earned, 100)}/100)", Earned >= 100),
            ("Get a five-star review", FiveStars >= 1),
            ("Make a loan payment", Debt < StartDebt)
        };
    }
}
