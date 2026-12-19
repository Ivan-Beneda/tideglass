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
        private AudioClip click, chord;
        private readonly Voyage voyage = new Voyage();
        private int selected = -1;
        private bool hint, slovak, muted = true;
        private string note = "";
        private float tipEnd;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private bool checking;
#endif
        private string T(string sk, string en) => slovak ? sk : en;
        private static readonly string[] Names = { "Palm Key", "Lemon Bay", "Mango Point", "Sea Garden", "White Reef", "Blue Ferry", "Salt Pier", "Sundial", "Coral Reach", "North Star", "Gold Coast", "Tideglass" };
        private static readonly string[] Slovak = { "Palmový ostrov", "Záliv citrónov", "Mangový mys", "Morská záhrada", "Biely útes", "Modrá kompa", "Soľné mólo", "Slnečné hodiny", "Korálový breh", "Polárka", "Zlaté pobrežie", "Tideglass" };

        private static readonly string[] TideNames = { "Twins", "Twin Shoals", "Sand Spit", "White Wake", "Bell Rock", "Fisher's Cove", "Gull Bay", "Nor'easter", "Signal Point", "Wind Rose", "Brass Helm", "High Water" };
        private static readonly string[] TideSlovak = { "Dvojičky", "Dve plytčiny", "Piesočný cíp", "Biela pena", "Zvonová skala", "Rybárska zátoka", "Záliv čajok", "Severák", "Signálny mys", "Ružica vetrov", "Mosadzné kormidlo", "Veľký príliv" };

        void Start()
        {
            view = GetComponent<Camera>();
            Application.targetFrameRate = 60;
            paint = new Material(Resources.Load<Shader>("Coast"));
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLInput.captureAllKeyboardInput=false;
#endif
            slovak = Application.absoluteURL.Contains("lang=sk") || (!Application.absoluteURL.Contains("lang=en") && Application.systemLanguage == SystemLanguage.Slovak);
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            click = Tone(560, 805, .13f);
            chord = Tone(440, 880, .57f);
            voyage.SetPage(Application.absoluteURL.Contains("mode=tide"));
            Begin(0);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            checking = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-tide-check") >= 0;
            if (checking)
            {
                Application.runInBackground = true;
                StartCoroutine(PlayerCheck());
            }
#endif
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // Explicit smoke-test mode exercises scene rebuilds in a real standalone player.
        // It neither records scores nor touches the player's progress.
        private System.Collections.IEnumerator PlayerCheck()
        {
            yield return null;
            int visited = 0;
            int count = 2 * Canals.LevelCount;
            for (int n = 0; n < count; ++n)
            {
                if (n == Canals.LevelCount)
                {
                    ShowChart();
                    SwitchPage(true);
                }
                Begin(n % Canals.LevelCount);
                if (Current.Tide != (n >= Canals.LevelCount)) break;
                yield return null;
                for (int k = 0; k < 160 && !Current.Solved; ++k)
                {
                    int move = Current.Hint();
                    if (!Current.Turn(move)) break;
                    islands.Turn(move, 1);
                    islands.Tick(Time.time, -1);
                    if (k % 8 == 0) yield return null;
                }
                if (!Current.Solved || Current.Connected != Current.Ports.Length) break;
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
            Current = voyage.Visit(Mathf.Clamp(i, 0, Canals.LevelCount - 1), reset);
            confirmReset = false; tapArmed = hovering = None; pulseEnd = 0;
            islands = new Islands(Current, paint, view);
            hint = false; selected = -1; tipEnd = 0;
        }
        void Message(string text) { note = text; tipEnd = Time.unscaledTime + 2.25f; }
        public void Turn(int i)
        {
            if (ChartOpen || Current.Solved || i < 0) return;
            confirmReset = false;
            if (!Current.Turn(i)) { Message(T("Tento ostrov je pevný.", "This island is fixed.")); return; }
            selected = i; hint = false; tipEnd = 0;
            islands.Turn(i, 1);
            pulseEnd = Time.unscaledTime + .17f;
            if (!muted) sound.PlayOneShot(Current.Solved ? chord : click);
            if (Current.Solved)
            {
                string key = Canals.Record(Current.Level, Current.Tide);
                int old = PlayerPrefs.GetInt(key, int.MaxValue);
                if (Current.Turns < old) { PlayerPrefs.SetInt(key, Current.Turns); PlayerPrefs.Save(); }
            }
        }
        public void Undo()
        {
            if (ChartOpen) return;
            confirmReset = false;
            int i = Current.Undo();
            if (i < 0) return;
            hint = false; tipEnd = 0; selected = i; islands.Turn(i, -1);
        }
        public void Suggest()
        {
            if (Current.Solved || ChartOpen) return;
            confirmReset = false;
            selected = Current.Hint();
            hint = true;
            Message(HintText);
        }
        public bool ChartOpen => voyage.ChartOpen;
        public int ChartFocus => voyage.Cursor;
        public bool TidePage => voyage.TidePage;
        public void SwitchPage(bool tide)
        {
            if (!ChartOpen || tide == TidePage) return;
            voyage.SetPage(tide);
            tapArmed = hovering = None;
            UpdateStamps();
            if (!muted) sound.PlayOneShot(click, .4f);
        }
        public void ShowChart()
        {
            voyage.Toggle();
            if (ChartOpen) UpdateStamps();
            tipEnd = 0;
            confirmReset = false;
            tapArmed = -1;
            if (!muted) sound.PlayOneShot(click, .4f);
        }
        public void SailTo(int level)
        {
            if (level < 0 || level >= Canals.LevelCount) return;
            if (Current.Level == level && Current.Tide == TidePage)
            {
                if (ChartOpen) ShowChart();
                return;
            }
            if (!muted) sound.PlayOneShot(click, .55f);
            Begin(level);
        }
        public void Replay()
        {
            if (ChartOpen || Current.Turns == 0) return;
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
            if (Current.Level == Canals.LevelCount - 1) { ShowChart(); return; }
            Begin(Current.Level + 1);
        }
        void Sound()
        {
            muted = !muted;
            if (!muted) sound.PlayOneShot(click);
        }
        void Language() { slovak = !slovak; tipEnd = 0; confirmReset = false; }
        void SelectCell(int dir)
        {
            if (ChartOpen) { voyage.Focus(dir, Columns); return; }
            if (Current.Solved) return;
            int j = selected < 0 ? 1 : Current.Neighbour(selected, dir);
            if (j >= 0) { selected = j; hint = false; tipEnd = 0; }
        }
        void Confirm()
        {
            if (ChartOpen) SailTo(voyage.Cursor);
            else if (Current.Solved) Continue();
            else if (selected == -1) SelectCell(1);
            else Turn(selected);
        }
        const int None = -1, Map = 0, Audio = 1, Lang = 2, Back = 3, Help = 4, Reset = 5, Next = 6, Close = 7, Card = 8, Calm = 20, Tide = 21, Water = 32;
        int tapArmed = None, hovering = None;
        bool confirmReset;
        float pulseEnd;
        int Target(Vector2 screen)
        {
            var p = new Vector2(screen.x / Scale, H - screen.y / Scale);
            if (ChartOpen)
            {
                if (CloseBox.Contains(p)) return Close;
                if (PageBox(false).Contains(p)) return Calm;
                if (PageBox(true).Contains(p)) return Tide;
                for (int i = 0; i < Canals.LevelCount; i++) if (IslandBox(i).Contains(p)) return Card + i;
                return None;
            }
            for (int id = Map; id <= Reset; ++id) if (KeyBox(id).Contains(p)) return id;
            if (Current.Solved) return NextBox.Contains(p) ? Next : None;
            if (p.y < HeaderY || p.y > H - FooterY || ShowTip && TipBox.Contains(p)) return None;
            int index = SignalAt(p);
            if (index < 0) index = islands.Pick(screen);
            return index < 0 ? None : Water + index;
        }
        bool Enabled(int id) => id switch
        {
            Back => Current.Turns > 0,
            Reset => Current.Turns > 0,
            Help => !Current.Solved,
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
                case Audio: Sound(); break;
                case Lang: Language(); break;
                case Back: Undo(); break;
                case Help: Suggest(); break;
                case Reset: Replay(); break;
                case Next: Continue(); break;
                default:
                    if (id >= Water) Turn(id - Water);
                    else if (id >= Card) SailTo(id - Card);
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
            if (open || close && ChartOpen) ShowChart();
            else if (k?.tKey.wasPressedThisFrame == true || g?.rightShoulder.wasPressedThisFrame == true)
            {
                if (!ChartOpen) ShowChart();
                SwitchPage(!TidePage);
            }
            else if (dir >= 0) SelectCell(dir);
            else if (k?.enterKey.wasPressedThisFrame == true || k?.spaceKey.wasPressedThisFrame == true || g?.buttonSouth.wasPressedThisFrame == true)
                Confirm();
            else if (!ChartOpen)
            {
                if (k?.rKey.wasPressedThisFrame == true || g?.buttonNorth.wasPressedThisFrame == true) Replay();
                else if (k?.zKey.wasPressedThisFrame == true || east) Undo();
                else if (k?.hKey.wasPressedThisFrame == true || west) Suggest();
                else if (k?.mKey.wasPressedThisFrame == true) Sound();
                else if (k?.qKey.wasPressedThisFrame == true) SailTo(Current.Level - 1);
                else if (k?.eKey.wasPressedThisFrame == true) SailTo(Current.Level + 1);
                else if (k?.escapeKey.wasPressedThisFrame == true) { confirmReset = false; tipEnd = 0; }
            }
            int pointed = hovering >= Water ? hovering - Water : -1;
            islands.Tick(Time.time, !hint && Current.Partner(pointed) >= 0 ? pointed : selected);
        }
        void OnDestroy()
        {
            islands?.Dispose();
            foreach (var stamp in stamps) if (stamp) Destroy(stamp);
            if (paint) Destroy(paint);
            if (click) Destroy(click);
            if (chord) Destroy(chord);
        }
    }
}
