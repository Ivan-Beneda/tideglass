using System;
using UnityEngine;
using UnityEngine.Scripting;

namespace Tideglass
{
    public sealed partial class Tidegame
    {
        private bool still, motionChosen, automatic, resumeBook, overhead;
        public bool Overhead => overhead;
        public void ToggleView()
        {
            overhead = !overhead;
            islands.SetView(overhead);
            SaveSetting("top", overhead);
            tapArmed = hovering = None;
            if (!BookOpen && !Watching && !Current.Solved)
                Message(overhead ? T("Pohľad zhora.", "Overhead view.") : T("Šikmý pohľad.", "Angled view."));
        }
        private Voyage.Playback playback;
        private float nextBeat;
        private int beforeWatch = -1;
        public bool BookOpen { get; private set; }
        public bool Watching => playback != null;
        public bool ReducedMotion => still;
        public int ReplayLength => playback?.Length ?? 0;
        public SeaChart Page => voyage.Page;

        private static string Query(string key)
        {
            foreach (var token in Application.absoluteURL.Split('?', '&', '#'))
                if (token.StartsWith(key + "=", StringComparison.Ordinal))
                    return token.Substring(key.Length + 1);
            return "";
        }

        private void FirstLandfall()
        {
            string mode = Query("mode"), bay = Query("bay");
            still = Query("motion") == "reduce";
            overhead = Query("view") == "top";
#if UNITY_WEBGL && !UNITY_EDITOR
            if (Query("motion") == "") still = TideglassPrefersLessMotion() != 0;
#endif
            int last = LoadLocal(Query("lang"));
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            var args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-tide-gardens") >= 0) mode = "gardens";
            if (Array.IndexOf(args, "-tide-top") >= 0) overhead = true;
            if (Array.IndexOf(args, "-tide-large") >= 0) largeType = true;
            if (Array.IndexOf(args, "-tide-keepers") >= 0) mode = "keepers";
            if (Array.IndexOf(args, "-tide-high") >= 0) mode = "tide";
            if (Array.IndexOf(args, "-tide-still") >= 0) still = true;
            if (Array.IndexOf(args, "-tide-sk") >= 0) slovak = true;
            if (Array.IndexOf(args, "-tide-en") >= 0) slovak = false;
            int k = Array.IndexOf(args, "-tide-island");
            if (k >= 0 && k + 1 < args.Length) bay = args[k + 1];
            if (checking) { mode = bay = ""; }
#endif
            bool resume = mode == "" && bay == "" && last >= 0;
            voyage.SetPage(resume ? (SeaChart)(last / Canals.LevelCount) :
                mode == "gardens" ? SeaChart.Gardens : mode == "keepers" ? SeaChart.Keepers :
                mode == "tide" ? SeaChart.HighTide : SeaChart.Islands);
            int level = int.TryParse(bay, out int requested) && requested >= 1 && requested <= Canals.LevelCount
                ? requested - 1 : Mathf.Max(0, voyage.Unfinished(Page));
            if (resume && voyage.Peek(last % Canals.LevelCount)?.Solved == false) level = last % Canals.LevelCount;
            Begin(level);
        }

        // Called by the WebGL shell. A manual choice takes precedence over a
        // later system preference change in the same game.
        [Preserve]
        public void RespectMotion(string preference)
        {
            if (!motionChosen && Query("motion") == "")
            {
                still = preference == "reduce";
                islands?.SetStill(still);
            }
        }

        public void SetMotion(bool reduce)
        {
            motionChosen = true;
            SaveSetting("still", reduce);
            still = reduce;
            islands?.SetStill(still);
            if (!BookOpen && !Watching && !Current.Solved)
                Message(still ? T("Pohyb je obmedzený.", "Reduced motion is on.")
                              : T("Pohyb je zapnutý.", "Motion is on."));
        }

        public void ToggleBook()
        {
            if (Watching || ChartOpen) return;
            CancelForecast();
            BookOpen = !BookOpen;
            MailOpen = AlbumOpen = false;
            tapArmed = hovering = None;
            confirmReset = false;
            tipEnd = 0;
            if (!muted) sound.PlayOneShot(rattle, .44f);
        }

        private void Display(Canals board)
        {
            islands?.Dispose();
            Current = board;
            islands = new Islands(board, paint, view);
            islands.SetStill(still);
            islands.SetView(overhead);
            islands.SetPennants(voyage.Pennants);
            tipEnd = pulseEnd = 0;
            tapArmed = hovering = None;
            confirmReset = hint = false;
        }

        public void StartWatch()
        {
            if (Watching || AlbumOpen || !voyage.CanWatch) return;
            CancelForecast();
            playback = voyage.Watch();
            beforeWatch = selected;
            resumeBook = BookOpen;
            BookOpen = false;
            Display(playback.Board);
            automatic = !still;
            nextBeat = Time.unscaledTime + .95f;
        }

        public void StopWatch()
        {
            if (!Watching) return;
            playback = null;
            Display(voyage.Active);
            selected = beforeWatch;
            BookOpen = resumeBook;
        }

        public void ToggleWatch()
        {
            if (!Watching) return;
            if (playback.AtEnd)
            {
                playback = voyage.Watch();
                Display(playback.Board);
            }
            automatic = !automatic;
            nextBeat = Time.unscaledTime + .32f;
        }

        public void StepWatch(bool forward)
        {
            if (!Watching) return;
            automatic = false;
            WatchMove(forward);
        }

        private void AdvanceWatch()
        {
            if (!Watching || !automatic || Time.unscaledTime < nextBeat) return;
            WatchMove(true);
            nextBeat = Time.unscaledTime + .64f;
        }

        private void WatchMove(bool forward)
        {
            int move = playback.Step(forward);
            if (move >= 0)
            {
                islands.Turn(move, forward ? 1 : -1);
                if (!muted) sound.PlayOneShot(playback.AtEnd && Current.Solved ? chord : click, .62f);
            }
            if (playback.AtEnd || move < 0) automatic = false;
        }

        // Short procedural effects. Filtered spray, a damped wooden latch
        // and a descending bubble each answer a different change in the flow.
        private static AudioClip Foley(int kind, float length)
        {
            const int rate = 22050;
            var samples = new float[(int)(rate * length)];
            uint seed = 93751;
            float low = 0, middle = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate, u = t / length;
                seed = unchecked(seed * 1664525u + 1013904223u);
                float random = (seed >> 8) / 8388608f - 1;
                low += .061f * (random - low);
                middle += .47f * (random - middle);
                float spray = middle - low;
                float impact = Mathf.Exp(-34 * t);
                float env = Mathf.Sin(Mathf.PI * u);
                float x = kind == 0 ? (.21f * low + .086f * spray) * env :
                    kind == 1 ? (.21f * spray + .13f * Mathf.Sin(1633*t) + .053f * Mathf.Sin(3548*t))
                        * impact * Mathf.Min(1, t * 740) :
                    (.081f * Mathf.Sin((1533 - 912*t)*t) + .051f * Mathf.Sin((1693 - 689*t)*t)
                        + .039f * low) * env;
                samples[i] = x * Mathf.Min(1, (length - t) * 390);
            }
            var clip = AudioClip.Create(kind == 0 ? "Spillway" : kind == 1 ? "Latch" : "Backwater",
                samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void PlayTurn(int i, int flow, int lit, int trouble)
        {
            sound.PlayOneShot(rattle, Current.Partner(i) < 0 ? .7f : 1f);
            if (Current.Solved) sound.PlayOneShot(chord);
            else if (Current.Conflicts > trouble) sound.PlayOneShot(bubbles);
            else if (Current.Lit > lit) sound.PlayOneShot(light);
            else if (Current.Connected > flow) sound.PlayOneShot(rush);
            else sound.PlayOneShot(click, .34f);
        }
    }
}
