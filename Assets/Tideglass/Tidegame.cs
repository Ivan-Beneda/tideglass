using UnityEngine;
using UnityEngine.InputSystem;

namespace Tideglass
{
    [RequireComponent(typeof(Camera))]
    public sealed partial class Tidegame : MonoBehaviour
    {
        public Canals Current { get; private set; }
        private Islands islands;
        private Material paint;
        private Camera view;
        private AudioSource sound;
        private AudioClip click, chord, rush, rattle, bubbles, light;
        private readonly Voyage voyage = new Voyage();
        private int selected = -1;
        private bool hint, slovak, muted = true;
        private string note = "";
        private float tipEnd;
        private bool checking;
        private string T(string sk, string en) => slovak ? sk : en;
        private static readonly string[] Names = { "Palm Key", "Lemon Bay", "Mango Point", "Sea Garden", "White Reef", "Blue Ferry", "Salt Pier", "Sundial", "Coral Reach", "North Star", "Gold Coast", "Tideglass" };
        private static readonly string[] Slovak = { "Palmový ostrov", "Záliv citrónov", "Mangový mys", "Morská záhrada", "Biely útes", "Modrá kompa", "Soľné mólo", "Slnečné hodiny", "Korálový breh", "Polárka", "Zlaté pobrežie", "Tideglass" };

        private static readonly string[] TideNames = { "Twins", "Twin Shoals", "Sand Spit", "White Wake", "Bell Rock", "Fisher's Cove", "Gull Bay", "Nor'easter", "Signal Point", "Wind Rose", "Brass Helm", "High Water" };
        private static readonly string[] TideSlovak = { "Dvojičky", "Dve plytčiny", "Piesočný cíp", "Biela pena", "Zvonová skala", "Rybárska zátoka", "Záliv čajok", "Severák", "Signálny mys", "Ružica vetrov", "Mosadzné kormidlo", "Veľký príliv" };

        void Start()
        {
            view = GetComponent<Camera>();
            OpenStudio();
            Application.targetFrameRate = 60;
            paint = new Material(Resources.Load<Shader>("Coast"));
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLInput.captureAllKeyboardInput=false;
#endif
            string lang = Query("lang");
            slovak = lang == "sk" || lang != "en" && Application.systemLanguage == SystemLanguage.Slovak;
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            click = Tone(560, 805, .13f);
            chord = Tone(440, 880, .57f);
            rush = Foley(0, .34f);
            rattle = Foley(1, .132f);
            bubbles = Foley(2, .294f);
            light = Tone(815, 1241, .305f);
            checking = Application.isEditor && Application.isBatchMode;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            checking = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-tide-check") >= 0;
#endif
            FirstLandfall();
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (checking)
            {
                Application.runInBackground = true;
                StartCoroutine(PlayerCheck());
            }
#endif
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // Optional QA pass. A hidden player has no swapchain or IMGUI repaint.
        // Ask the active URP camera to render its world to a private target.
        // Never enabled by default and never writes an existing photo.
        private System.Collections.IEnumerator ProofFrame(string name)
        {
            yield return null;
            islands.Tick(Time.time, Watching ? playback.Next : selected, TopClearance, BottomClearance);
            string folder = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "Proof");
            System.IO.Directory.CreateDirectory(folder);
            string path = System.IO.Path.Combine(folder, name + ".png");
            var snapshot = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            var target = RenderTexture.GetTemporary(Screen.width, Screen.height, 24, RenderTextureFormat.ARGB32);
            var active = RenderTexture.active;
            byte[] data;
            try
            {
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(view,
                    new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = target });
                RenderTexture.active = target;
                snapshot.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
                data = snapshot.EncodeToPNG();
            }
            finally
            {
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(target);
                Destroy(snapshot);
            }
            using (var file = new System.IO.FileStream(path, System.IO.FileMode.CreateNew))
                file.Write(data, 0, data.Length);
            if (new System.IO.FileInfo(path).Length != data.Length) throw new System.IO.IOException("Photo");
            UnityEngine.Debug.Log("Tideglass photo " + name + " " + Screen.width + "x" + Screen.height);
        }

        // Explicit smoke-test mode exercises scene rebuilds in a real standalone player.
        // It neither records scores nor touches the player's progress.
        private System.Collections.IEnumerator PlayerCheck()
        {
            yield return null;
            // Manual playback keeps this deterministic even on a busy machine.
            SetMotion(true);
            bool proof = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-tide-proof") >= 0;
            if (proof) slovak = true;
            int visited = 0;
            int count = Canals.ChartCount * Canals.LevelCount;
            for (int n = 0; n < count; ++n)
            {
                if (n != 0 && n % Canals.LevelCount == 0)
                {
                    ShowChart();
                    SwitchPage((SeaChart)(n / Canals.LevelCount));
                }
                Begin(n % Canals.LevelCount);
                if ((int)Current.Chart != n / Canals.LevelCount) break;
                islands.Tick(Time.time, -1, TopClearance, BottomClearance);
                yield return null;
                if (proof && n == 0) yield return ProofFrame("island");
                if (proof && n == 12) { Suggest(); yield return ProofFrame("signal"); }
                if (proof && n == 27)
                {
                    ShowChart();
                    SwitchPage(SeaChart.Keepers);
                    ShowChart();
                    Suggest();
                    yield return ProofFrame("gate");
                    ToggleBook();
                    ToggleBook();
                }
                if (Current.Keepers && Current.Level == 4 && Current.Conflicts == 0) break;
                if (Current.Keepers && Current.Level == 11)
                {
                    ToggleView();
                    islands.Tick(Time.time, -1, TopClearance, BottomClearance);
                    if (!overhead) break;
                    yield return null;
                    ToggleView();
                    if (overhead) break;
                }
                if (Current.Gardens && Current.Level == 7)
                {
                    if (proof) yield return ProofFrame("garden");
                    Suggest();
                    Suggest();
                    if (!Forecasting || Current.Turns != 0 || Shown.Turns != 1) break;
                    if (proof) yield return ProofFrame("forecast");
                    CancelForecast();
                    if (Forecasting || Current.Turns != 0) break;
                }
                for (int k = 0; k < 160 && !Current.Solved; ++k)
                {
                    int move = Current.Hint(), previous = Current.Turns;
                    Turn(move);
                    if (Current.Turns != previous + 1) break;
                    islands.Tick(Time.time, -1, TopClearance, BottomClearance);
                    if (k % 8 == 0) yield return null;
                }
                if (proof && n == 0) yield return ProofFrame("solved");
                if (proof && n == count-1) yield return ProofFrame("last-garden");
                if (!Current.Solved || Current.Connected != Current.Ports.Length) break;
                if (Current.Keepers && (Current.Lit != 2 || Current.Conflicts != 0)) break;
                if (voyage.Best(Page,Current.Level) != Current.Par) break;
                var replay = voyage.Watch();
                if (replay == null) break;
                while (!replay.AtEnd && replay.Step(true) >= 0) { }
                if (!replay.Board.Solved || replay.Step(false) < 0 || !Current.Solved) break;
                if (Current.Keepers && Current.Level == 11)
                {
                    if (voyage.Pennants != 15) break;
                    yield return null;
                    StartWatch();
                    if (!Watching) break;
                    StepWatch(true);
                    islands.Tick(Time.time, playback.Next);
                    yield return null;
                    if (Current.Turns != 1) break;
                    StopWatch();
                    if (!Current.Solved || Watching) break;
                    ToggleMail();
                    if (!MailOpen) break;
                    yield return null;
                    ToggleBook();
                }
                if (Current.Gardens && Current.Level == 11)
                {
                    if (voyage.Complete(Page) != Canals.LevelCount) break;
                    ToggleAlbum();
                    if (!AlbumOpen || AlbumFocus != 11) break;
                    MoveAlbum(1);
                    if (AlbumFocus != 8) break;
                    ToggleBook();
                    if (AlbumOpen || BookOpen) break;
                }
                ++visited;
                yield return null;
            }
            UnityEngine.Debug.Log("Tideglass player check passed levels " + visited + "/" + count);
            Application.Quit(visited == count ? 0 : 1);
        }
#endif

        static AudioClip Tone(int f, int g, float length)
        {
            int n = (int)(22050 * length);
            var samples = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / 22050f;
                samples[i] = .105f * (Mathf.Sin(f * t * 6.28318f) + .6f * Mathf.Sin(g * t * 6.28318f)) * Mathf.Sin(i * Mathf.PI / n);
            }
            var clip = AudioClip.Create("Bell", n, 1, 22050, false);
            clip.SetData(samples, 0);
            return clip;
        }
        void Begin(int i, bool reset = false)
        {
            islands?.Dispose();
            forecast = null;
            Current = voyage.Visit(Mathf.Clamp(i, 0, Canals.LevelCount - 1), reset);
            BookOpen = MailOpen = AlbumOpen = false;
            playback = null;
            confirmReset = false; tapArmed = hovering = None; pulseEnd = 0;
            islands = new Islands(Current, paint, view);
            islands.SetStill(still);
            islands.SetView(overhead);
            islands.SetPennants(voyage.Pennants);
            hint = false; selected = -1; tipEnd = 0;
            if (reset) SaveIsland();
        }
        void Message(string text) { note = text; tipEnd = Time.unscaledTime + 2.25f; }
        public void Turn(int i)
        {
            if (ChartOpen || BookOpen || Watching || Current.Solved || i < 0) return;
            int flow = Current.Connected, lit = Current.Lit, trouble = Current.Conflicts;
            confirmReset = false;
            CancelForecast();
            if (!Current.Turn(i))
            {
                if (Current.Gardens && Current.Driver(i) >= 0)
                {
                    selected = Current.Driver(i);
                    hint = false;
                    Message(T("Tento kanál poháňa označený kvet.", "The marked flower drives this channel."));
                }
                else Message(T("Tento ostrov je pevný.", "This island is fixed."));
                return;
            }
            selected = i; hint = false; tipEnd = 0;
            islands.Turn(i, 1);
            pulseEnd = Time.unscaledTime + .17f;
            if (!muted) PlayTurn(i, flow, lit, trouble);
            if (Current.Solved)
            {
                voyage.Finish();
                islands.SetPennants(voyage.Pennants);
            }
            SaveIsland(Current.Solved);
        }
        public void Undo()
        {
            if (ChartOpen || BookOpen || Watching) return;
            confirmReset = false;
            if (Forecasting) { CancelForecast(); return; }
            int i = Current.Undo();
            if (i < 0) return;
            hint = false; tipEnd = 0; selected = i; islands.Turn(i, -1);
            SaveIsland();
            if (!muted) sound.PlayOneShot(rattle, .66f);
        }
        private Canals forecast;
        private Canals Shown => forecast ?? Current;
        public bool Forecasting => forecast != null;

        public void CancelForecast()
        {
            if (!Forecasting) return;
            islands.Preview(Current, selected, -1);
            forecast = null;
            tipEnd = 0;
            tapArmed = hovering = None;
        }
        public void Suggest()
        {
            if (Current.Solved || ChartOpen || BookOpen || Watching) return;
            confirmReset = false;
            if (Forecasting) { CancelForecast(); return; }
            if (hint)
            {
                forecast = Current.Forecast(selected);
                if (forecast == null) return;
                islands.Preview(forecast, selected, 1);
                if (!muted) sound.PlayOneShot(rattle, .47f);
                tipEnd = 0;
                return;
            }
            Current.MarkHint();
            SaveIsland();
            selected = Current.Hint();
            hint = true;
            Message(HintText);
        }
        public bool ChartOpen => voyage.ChartOpen;
        public int ChartFocus => voyage.Cursor;
        public bool TidePage => voyage.TidePage;
        public void SwitchPage(bool tide) => SwitchPage(tide ? SeaChart.HighTide : SeaChart.Islands);
        public void SwitchPage(SeaChart page)
        {
            if (!ChartOpen || page == voyage.Page) return;
            voyage.SetPage(page);
            tapArmed = hovering = None;
            UpdateStamps();
            if (!muted) sound.PlayOneShot(click, .4f);
        }
        public void ShowChart()
        {
            if (BookOpen || Watching) return;
            CancelForecast();
            voyage.Toggle();
            if (ChartOpen) UpdateStamps();
            tipEnd = 0;
            confirmReset = false;
            tapArmed = -1;
            if (!muted) sound.PlayOneShot(click, .4f);
        }
        public void SailTo(int level)
        {
            if (level < 0 || level >= Canals.LevelCount || Watching || BookOpen) return;
            if (Current.Level == level && Current.Chart == voyage.Page)
            {
                if (ChartOpen) ShowChart();
                return;
            }
            if (!muted) sound.PlayOneShot(click, .55f);
            Begin(level);
        }
        public void Replay()
        {
            if (ChartOpen || BookOpen || Watching || Current.Turns == 0 && !Current.Assisted) return;
            CancelForecast();
            if (confirmReset && Time.unscaledTime < tipEnd || Current.Solved)
            {
                Begin(Current.Level, true);
                return;
            }
            confirmReset = true;
            Message(T("Ešte raz na potvrdenie reštartu.", "Press reset again to confirm."));
        }
        void Continue()
        {
            if (!Current.Solved) return;
            int next = voyage.Unfinished(Page, Current.Level + 1);
            if (next >= 0) { Begin(next); return; }
            if (Current.Keepers) { ToggleMail(); return; }
            if (Current.Gardens) { ToggleAlbum(); return; }
            SeaChart onward = (SeaChart)((int)Page + 1);
            ShowChart();
            SwitchPage(onward);
            next = voyage.Unfinished(onward);
            if (next >= 0) Begin(next);
        }
        void Sound()
        {
            muted = !muted;
            SaveSetting("sound", !muted);
            if (!muted) sound.PlayOneShot(click);
            else sound.Stop();
        }
        void Language() { slovak = !slovak; SaveSetting("sk", slovak); tipEnd = 0; confirmReset = false; }
        void SelectCell(int dir)
        {
            if (ChartOpen) { voyage.Focus(dir, Columns); return; }
            if (Current.Solved) return;
            CancelForecast();
            int j = selected < 0 ? (Current.Gardens ? Current.FirstFlower : 1) : Current.Neighbour(selected, dir);
            if (j >= 0) { selected = j; hint = false; tipEnd = 0; confirmReset = false; }
        }
        void Confirm()
        {
            if (ChartOpen) SailTo(voyage.Cursor);
            else if (Current.Solved) Continue();
            else if (selected == -1) SelectCell(1);
            else Turn(selected);
        }
        const int None = -1, Map = 0, Audio = 1, Lang = 2, Back = 3, Help = 4, Reset = 5, Next = 6, Close = 7, Card = 8, Calm = 20, Tide = 21,
            Keepers = 22, Garden = 23, Book = 24, Motion = 25, Watch = 26, EndWatch = 27, Play = 28,
            Earlier = 29, Later = 30, Perspective = 31, Mail = 32, PrevLetter = 33,
            NextLetter = 34, LetterRow = 35, Large = 38, Rehearse = 39, Water = 40;
        int tapArmed = None, hovering = None;
        bool confirmReset;
        float pulseEnd;
        int Target(Vector2 screen)
        {
            var p = new Vector2((screen.x - Safe.x) / Scale, H - (screen.y - Safe.y) / Scale);
            if (AlbumOpen) return AlbumTarget(p);
            if (MailOpen) return MailTarget(p);
            if (BookOpen || Watching) return LogTarget(p);
            if (ChartOpen)
            {
                if (CloseBox.Contains(p)) return Close;
                for (int j = 0; j < Canals.ChartCount; j++)
                    if (PageBox((SeaChart)j).Contains(p)) return Calm + j;
                for (int i = 0; i < Canals.LevelCount; i++) if (IslandBox(i).Contains(p)) return Card + i;
                return None;
            }
            for (int id = Map; id <= Reset; ++id) if (KeyBox(id).Contains(p)) return id;
            if (KeyBox(Book).Contains(p)) return Book;
            if (Forecasting && PlayHintBox.Contains(p)) return Rehearse;
            if (Current.Solved) return NextBox.Contains(p) ? Next : WatchBox.Contains(p) ? Watch : None;
            if (p.y < HeaderY || p.y > H - FooterY || ShowTip && TipBox.Contains(p)) return None;
            int index = SignalAt(p);
            if (index < 0 && Current.Gardens) index = FlowerAt(p);
            if (index < 0) index = islands.Pick(screen);
            return index < 0 ? None : Water + index;
        }
        bool Enabled(int id) => id switch
        {
            Back => Forecasting || Current.Turns > 0,
            Reset => Current.Turns > 0 || Current.Assisted,
            Help => !Current.Solved,
            Watch => voyage.CanWatch,
            Earlier => Watching && Current.Turns > 0,
            Later => Watching && !playback.AtEnd,
            None => false,
            _ => true
        };
        void Activate(int id)
        {
            if (!Enabled(id)) return;
            switch (id)
            {
                case Map: case Close: ShowChart(); break;
                case Calm: SwitchPage(false); break;
                case Tide: SwitchPage(true); break;
                case Keepers: SwitchPage(SeaChart.Keepers); break;
                case Garden: SwitchPage(SeaChart.Gardens); break;
                case Large: ToggleType(); break;
                case Rehearse: if (Forecasting) Turn(selected); break;
                case Book: ToggleBook(); break;
                case Motion: SetMotion(!still); break;
                case Perspective: ToggleView(); break;
                case Mail: ToggleMail(); break;
                case Album: ToggleAlbum(); break;
                case PrevLetter: MoveMail(3); break;
                case NextLetter: MoveMail(1); break;
                case Watch: StartWatch(); break;
                case EndWatch: StopWatch(); break;
                case Play: ToggleWatch(); break;
                case Earlier: StepWatch(false); break;
                case Later: StepWatch(true); break;
                case Audio: Sound(); break;
                case Lang: Language(); break;
                case Back: Undo(); break;
                case Help: Suggest(); break;
                case Reset: Replay(); break;
                case Next: if (AlbumOpen) OpenGarden(); else Continue(); break;
                default:
                    if (id >= Specimen && id<Specimen+Canals.LevelCount && AlbumOpen)
                    {
                        AlbumFocus=id-Specimen;
                        if (!muted) sound.PlayOneShot(rattle,.32f);
                    }
                    else if (id >= Water && id < Album) Turn(id - Water);
                    else if (id >= LetterRow && id < LetterRow+3) OpenDelivery(id-LetterRow);
                    else if (id >= Card && id < Card+Canals.LevelCount) SailTo(id - Card);
                    break;
            }
        }
        void OnApplicationFocus(bool focused)
        {
            if (!focused) { tapArmed = hovering = None; }
        }
        void ReadPointer()
        {
            var t = Touchscreen.current?.primaryTouch;
            bool touch = t != null && (t.press.isPressed || t.press.wasReleasedThisFrame);
            var cursor = Mouse.current;
            if (!touch && cursor == null) { hovering = tapArmed = None; return; }
            var press = touch ? t.press : cursor.leftButton;
            var point = touch ? t.position.ReadValue() : cursor.position.ReadValue();
            hovering = Target(point);
            if (press.wasPressedThisFrame) tapArmed = hovering;
            if (press.wasReleasedThisFrame)
            {
                if (hovering == tapArmed) Activate(hovering);
                tapArmed = None;
                if (touch) hovering = None;
            }
            if (!press.isPressed) tapArmed = None;
        }
        void Update()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (checking) return;
#endif
            if (Current == null) return;
            Measure();
            if (Time.unscaledTime >= tipEnd) confirmReset = false;
            ReadPointer();
            var k = Keyboard.current;
            var g = Gamepad.current;
            bool west = g?.buttonWest.wasPressedThisFrame == true;
            bool east = g?.buttonEast.wasPressedThisFrame == true;
            bool open = k?.lKey.wasPressedThisFrame == true || g?.startButton.wasPressedThisFrame == true;
            bool close = k?.escapeKey.wasPressedThisFrame == true || east;
            int dir = k?.upArrowKey.wasPressedThisFrame == true || g?.dpad.up.wasPressedThisFrame == true ? 0 :
                k?.rightArrowKey.wasPressedThisFrame == true || g?.dpad.right.wasPressedThisFrame == true ? 1 :
                k?.downArrowKey.wasPressedThisFrame == true || g?.dpad.down.wasPressedThisFrame == true ? 2 :
                k?.leftArrowKey.wasPressedThisFrame == true || g?.dpad.left.wasPressedThisFrame == true ? 3 : -1;
            bool confirm = k?.enterKey.wasPressedThisFrame == true || k?.spaceKey.wasPressedThisFrame == true || g?.buttonSouth.wasPressedThisFrame == true;
            bool bookKey = k?.jKey.wasPressedThisFrame == true || g?.leftShoulder.wasPressedThisFrame == true;
            bool watchKey = k?.pKey.wasPressedThisFrame == true;
            bool motionKey = k?.vKey.wasPressedThisFrame == true;
            if (k?.gKey.wasPressedThisFrame == true) ToggleType();
            else if (Forecasting && close) CancelForecast();
            else if (!ChartOpen && (k?.cKey.wasPressedThisFrame == true || g?.rightStickButton.wasPressedThisFrame == true))
                ToggleView();
            else if (!ChartOpen && k?.fKey.wasPressedThisFrame == true) Language();
            else if (AlbumOpen)
            {
                if (close || open || bookKey || k?.aKey.wasPressedThisFrame == true) ToggleAlbum();
                else if (dir >= 0) MoveAlbum(dir);
                else if (confirm) OpenGarden();
            }
            else if (MailOpen)
            {
                if (close || open || bookKey || k?.aKey.wasPressedThisFrame == true) ToggleMail();
                else if (dir >= 0) MoveMail(dir);
                else if (confirm) OpenDelivery(mailRow);
            }
            else if (Watching)
            {
                if (close || open || bookKey) StopWatch();
                else if (confirm || watchKey) ToggleWatch();
                else if (dir == 1 || dir == 3) StepWatch(dir == 1);
                else if (motionKey) SetMotion(!still);
                else if (k?.mKey.wasPressedThisFrame == true) Sound();
                AdvanceWatch();
            }
            else if (!ChartOpen && Current.Gardens && (k?.aKey.wasPressedThisFrame == true ||
                BookOpen && g?.rightShoulder.wasPressedThisFrame == true)) ToggleAlbum();
            else if (!ChartOpen && Current.Keepers && (k?.aKey.wasPressedThisFrame == true ||
                BookOpen && g?.rightShoulder.wasPressedThisFrame == true)) ToggleMail();
            else if (BookOpen)
            {
                if (close || open || confirm || bookKey) ToggleBook();
                else if (watchKey || west) StartWatch();
                else if (motionKey || g?.buttonNorth.wasPressedThisFrame == true) SetMotion(!still);
                else if (dir == 1) ToggleType();
                else if (dir == 3) Sound();
                else if (dir == 0) Language();
                else if (dir == 2) ToggleView();
                else if (k?.mKey.wasPressedThisFrame == true) Sound();
            }
            else if (open || close && ChartOpen) ShowChart();
            else if (k?.tKey.wasPressedThisFrame == true || g?.rightShoulder.wasPressedThisFrame == true)
            {
                if (!ChartOpen) ShowChart();
                int step = k?.shiftKey.isPressed == true ? Canals.ChartCount - 1 : 1;
                SwitchPage((SeaChart)(((int)voyage.Page + step) % Canals.ChartCount));
            }
            else if (dir >= 0) SelectCell(dir);
            else if (confirm) Confirm();
            else if (!ChartOpen)
            {
                if (bookKey) ToggleBook();
                else if (motionKey) SetMotion(!still);
                else if (watchKey || west && Current.Solved) StartWatch();
                else if (k?.rKey.wasPressedThisFrame == true || g?.buttonNorth.wasPressedThisFrame == true) Replay();
                else if (k?.zKey.wasPressedThisFrame == true || east) Undo();
                else if (k?.hKey.wasPressedThisFrame == true || west) Suggest();
                else if (k?.mKey.wasPressedThisFrame == true) Sound();
                else if (k?.qKey.wasPressedThisFrame == true) SailTo(Current.Level - 1);
                else if (k?.eKey.wasPressedThisFrame == true) SailTo(Current.Level + 1);
                else if (k?.escapeKey.wasPressedThisFrame == true) { confirmReset = false; tipEnd = 0; }
            }
            int pointed = hovering >= Water ? hovering - Water : -1;
            int marked = Watching ? playback.Next : !hint && Current.CanTurn(pointed) ? pointed : selected;
            islands.Tick(Time.time, marked, TopClearance, BottomClearance);
#if UNITY_WEBGL && !UNITY_EDITOR
            ReportChanges();
#endif
        }
        void OnDestroy()
        {
            islands?.Dispose();
            foreach (var stamp in stamps) if (stamp) Destroy(stamp);
            if (paint) Destroy(paint);
            if (click) Destroy(click);
            if (chord) Destroy(chord);
            if (rush) Destroy(rush);
            if (rattle) Destroy(rattle);
            if (bubbles) Destroy(bubbles);
            if (light) Destroy(light);
        }
    }
}
