using System;
using System.Collections.Generic;
using UnityEngine;

namespace FadeDistrict
{
    // Free-to-play rules, kept apart from the haircut. See docs/FADE_DISTRICT_MONETIZATION.md.
    // Nothing here is wired into the game yet, and Enforce is off.

    public class MonetizationConfig
    {
        public bool Enforce = false;                 // no limit or lock applies until the owner says so
        public int FreeCutsPerDay = 5, CutsPerAd = 2, AdsPerDay = 3;
        public int LastFreeChapter = 2;
        public int CutsBetweenInterstitials = 3, SecondsBetweenInterstitials = 240;
        public int ClockSlackSeconds = 600;          // a small clock correction is not cheating
        public string FullGame = "com.fadedistrict.barber.fullgame";
        public string Deluxe = "com.fadedistrict.barber.deluxe";
    }

    /// <summary>Where the day's count and the purchases are remembered.</summary>
    public interface IStore
    {
        string Read(string key);
        void Write(string key, string value);
    }

    public class PrefsStore : IStore
    {
        public string Read(string key) => PlayerPrefs.GetString("fd.m1." + key, "");
        public void Write(string key, string value) { PlayerPrefs.SetString("fd.m1." + key, value); PlayerPrefs.Save(); }
    }

    public class MemoryStore : IStore
    {
        readonly Dictionary<string, string> _kept = new();
        public string Read(string key) => _kept.TryGetValue(key, out var v) ? v : "";
        public void Write(string key, string value) => _kept[key] = value;
    }

    /// <summary>Real-world days, not the game's calendar. A new career does not touch this.</summary>
    public class DailyAllowance
    {
        [Serializable]
        class State
        {
            public int day, used, adsDone, granted;
            public long lastSeen;                    // latest UTC time ever seen, in ticks
            public List<string> cuts = new(), ads = new();
        }

        readonly MonetizationConfig _config;
        readonly IStore _store;
        readonly Func<DateTime> _now;                // UTC
        readonly Func<DateTime, DateTime> _local;
        State _state;

        public DailyAllowance(MonetizationConfig config, IStore store, Func<DateTime> utcNow = null, Func<DateTime, DateTime> toLocal = null)
        {
            _config = config;
            _store = store;
            _now = utcNow ?? (() => DateTime.UtcNow);
            _local = toLocal ?? (t => t.ToLocalTime());
            var saved = store.Read("day");
            _state = saved.Length > 0 ? JsonUtility.FromJson<State>(saved) : new State();
        }

        public int Used { get { Roll(); return _state.used; } }
        public int Remaining { get { Roll(); return Mathf.Max(0, _config.FreeCutsPerDay + _state.granted - _state.used); } }
        public int AdsLeft { get { Roll(); return Mathf.Max(0, _config.AdsPerDay - _state.adsDone); } }
        public TimeSpan UntilReset { get { var here = _local(_now()); return here.Date.AddDays(1) - here; } }

        /// <summary>A paid-for haircut. The same job never counts twice.</summary>
        public bool Count(string job)
        {
            Roll();
            if (_state.cuts.Contains(job)) return false;
            Keep(_state.cuts, job);
            _state.used++;
            Save();
            return true;
        }

        /// <summary>One finished rewarded advertisement. A repeated callback gets nothing.</summary>
        public bool Reward(string completion)
        {
            Roll();
            if (_state.ads.Contains(completion) || _state.adsDone >= _config.AdsPerDay) return false;
            Keep(_state.ads, completion);
            _state.adsDone++;
            _state.granted += _config.CutsPerAd;
            Save();
            return true;
        }

        static void Keep(List<string> list, string id)
        {
            list.Add(id);
            if (list.Count > 32) list.RemoveAt(0);
        }

        // A new day starts when the local date moves forward and the clock has not been wound back.
        void Roll()
        {
            var now = _now();
            var date = _local(now);
            int day = date.Year * 10000 + date.Month * 100 + date.Day;
            bool woundBack = now.Ticks < _state.lastSeen - TimeSpan.FromSeconds(_config.ClockSlackSeconds).Ticks;
            if (day > _state.day && !woundBack)
            {
                _state.day = day;
                _state.used = _state.adsDone = _state.granted = 0;
                _state.lastSeen = Math.Max(_state.lastSeen, now.Ticks);
                Save();
            }
            else _state.lastSeen = Math.Max(_state.lastSeen, now.Ticks);
        }

        void Save() => _store.Write("day", JsonUtility.ToJson(_state));
    }

    public enum PurchaseResult { Bought, Cancelled, Failed, Pending, AlreadyOwned }

    /// <summary>Apple's shop, or a pretend one. It reports only purchases it has verified.</summary>
    public interface IPurchases
    {
        void Buy(string product, Action<PurchaseResult> done);
        void Restore(Action<bool, IReadOnlyList<string>> done);     // ok, everything owned
    }

    /// <summary>What has been paid for, remembered so it works offline.</summary>
    public class Entitlements
    {
        readonly MonetizationConfig _config;
        readonly IStore _store;
        readonly HashSet<string> _owned;

        public Entitlements(MonetizationConfig config, IStore store)
        {
            _config = config;
            _store = store;
            _owned = new HashSet<string>(store.Read("owned").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
        }

        public bool Owns(string product) => _owned.Contains(product);
        public bool FullGame => Owns(_config.FullGame) || Owns(_config.Deluxe);
        public void Grant(string product) { if (_owned.Add(product)) Save(); }
        public void Revoke(string product) { if (_owned.Remove(product)) Save(); }      // refunded

        /// <summary>The shop's own full list replaces what was remembered.</summary>
        public void Replace(IEnumerable<string> products)
        {
            _owned.Clear();
            _owned.UnionWith(products);
            Save();
        }

        void Save() => _store.Write("owned", string.Join(",", _owned));
    }

    public interface IAds
    {
        bool RewardedReady { get; }
        void ShowRewarded(Action<bool, string> done);                // watched to the end, id of that viewing
        bool InterstitialReady { get; }
        void ShowInterstitial(Action done);
    }

    /// <summary>The only thing gameplay asks. Providers are null until real ones are chosen.</summary>
    public class Monetization
    {
        public readonly MonetizationConfig Config;
        public readonly DailyAllowance Allowance;
        public readonly Entitlements Owned;
        readonly IPurchases _shop;
        readonly IAds _ads;
        readonly Func<DateTime> _now;
        int _sinceAd;
        DateTime _lastAd;

        public Monetization(MonetizationConfig config, IStore store, IPurchases shop = null, IAds ads = null, Func<DateTime> utcNow = null)
        {
            Config = config;
            _shop = shop;
            _ads = ads;
            _now = utcNow ?? (() => DateTime.UtcNow);
            Allowance = new DailyAllowance(config, store, _now);
            Owned = new Entitlements(config, store);
        }

        public bool CanStartCut => !Config.Enforce || Owned.FullGame || Allowance.Remaining > 0;
        public bool CanOpenChapter(int chapter) => !Config.Enforce || chapter <= Config.LastFreeChapter || Owned.FullGame;

        public void CountCut(string job)
        {
            if (!Owned.FullGame && Allowance.Count(job)) _sinceAd++;
        }

        public bool CanWatchForCuts => !Owned.FullGame && Allowance.Remaining == 0 && Allowance.AdsLeft > 0;

        /// <summary>False: nothing to show right now, so say so kindly.</summary>
        public bool WatchForCuts(Action<bool> done)
        {
            if (!CanWatchForCuts || _ads == null || !_ads.RewardedReady) return false;
            _ads.ShowRewarded((watched, id) => done(watched && Allowance.Reward(id)));
            return true;
        }

        /// <summary>Call between haircuts only, never during one.</summary>
        public bool ShowInterstitialIfDue(Action done)
        {
            if (!Config.Enforce || Owned.FullGame || _ads == null || !_ads.InterstitialReady) return false;
            if (_sinceAd < Config.CutsBetweenInterstitials || (_now() - _lastAd).TotalSeconds < Config.SecondsBetweenInterstitials) return false;
            _sinceAd = 0;
            _lastAd = _now();
            _ads.ShowInterstitial(done);
            return true;
        }

        public void Buy(string product, Action<PurchaseResult> done)
        {
            if (Owned.Owns(product)) { done(PurchaseResult.AlreadyOwned); return; }
            if (_shop == null) { done(PurchaseResult.Failed); return; }
            _shop.Buy(product, result =>
            {
                if (result == PurchaseResult.Bought) Owned.Grant(product);
                done(result);
            });
        }

        public void Restore(Action<bool> done)
        {
            if (_shop == null) { done(false); return; }
            _shop.Restore((ok, products) =>
            {
                if (ok) Owned.Replace(products);
                done(ok);
            });
        }
    }

#if UNITY_EDITOR || UNITY_STANDALONE      // pretend shop and pretend ads: never part of a phone build
    public class MockPurchases : IPurchases
    {
        public PurchaseResult Next = PurchaseResult.Bought;
        public readonly List<string> Account = new();               // what this pretend Apple account owns

        public void Buy(string product, Action<PurchaseResult> done)
        {
            if (Next == PurchaseResult.Bought) Account.Add(product);
            done(Next);
        }

        public void Restore(Action<bool, IReadOnlyList<string>> done) => done(true, Account);
    }

    public class MockAds : IAds
    {
        public bool Available = true, WatchToEnd = true;
        public int Shown;
        public bool RewardedReady => Available;
        public bool InterstitialReady => Available;
        public void ShowRewarded(Action<bool, string> done) => done(WatchToEnd, "view" + ++Shown);
        public void ShowInterstitial(Action done) { Shown++; done(); }
    }
#endif
}
