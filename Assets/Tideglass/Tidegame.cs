using UnityEngine;
using UnityEngine.InputSystem;

namespace Tideglass
{
    [RequireComponent(typeof(Camera))]
    public sealed class Tidegame : MonoBehaviour
    {
        public Canals Current { get; private set; }
        private Islands islands;
        private Material paint;
        private Camera view;
        private AudioSource sound;
        private AudioClip click, chord;
        private GUIStyle label;
        private int selected = -1;
        private bool hint, slovak, muted = true;
        private string note = "";
        private float until;
        private const float Bar = 56;
        private readonly Color night = new Color(.005f, .036f, .052f, .97f);
        private readonly Color paper = new Color(1f, .96f, .82f);
        private readonly Color gold = new Color(1f, .81f, .29f);
        private readonly Color mint = new Color(.59f, .99f, .85f);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private bool checking;
#endif
        private readonly Color off = new Color(.1f, .16f, .2f, .56f);
        private bool Compact => Screen.width < Screen.height;
        private float Scale => Mathf.Min(Screen.width / (Compact ? 420f : 680f), Screen.height / 510f, 2.4f);
        private float W => Screen.width / Scale;
        private float H => Screen.height / Scale;
        private string T(string sk, string en) => slovak ? sk : en;
        private static readonly string[] Names = { "Palm Key", "Lemon Bay", "Mango Point", "Sea Garden", "White Reef", "Blue Ferry", "Salt Pier", "Sundial", "Coral Reach", "North Star", "Gold Coast", "Tideglass" };
        private static readonly string[] Slovak = { "Palmový ostrov", "Záliv citrónov", "Mangový mys", "Morská záhrada", "Biely útes", "Modrá kompa", "Soľné mólo", "Slnečné hodiny", "Korálový breh", "Polárka", "Zlaté pobrežie", "Tideglass" };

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
            for (int i = 0; i < Canals.LevelCount; ++i)
            {
                Begin(i);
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
            UnityEngine.Debug.Log("Tideglass player check passed levels " + visited + "/" + Canals.LevelCount);
            Application.Quit(visited == Canals.LevelCount ? 0 : 1);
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
        void Begin(int i)
        {
            islands?.Dispose();
            Current = new Canals(Mathf.Clamp(i, 0, Canals.LevelCount - 1));
            islands = new Islands(Current, paint, view);
            hint = false; selected = -1; until = 0;
        }
        void Message(string text) { note = text; until = Time.unscaledTime + 2.25f; }
        void Turn(int i)
        {
            if (Current.Solved || i < 0) return;
            if (!Current.Turn(i)) { Message(T("Tento ostrov je pevný.", "This island is fixed.")); return; }
            selected = i; hint = false; until = 0;
            islands.Turn(i, 1);
            if (!muted) sound.PlayOneShot(Current.Solved ? chord : click);
            if (Current.Solved)
            {
                int old = PlayerPrefs.GetInt("best." + Current.Level, int.MaxValue);
                if (Current.Turns < old) { PlayerPrefs.SetInt("best." + Current.Level, Current.Turns); PlayerPrefs.Save(); }
            }
        }
        void Undo()
        {
            int i = Current.Undo();
            if (i < 0) return;
            hint = false; until = 0; selected = i; islands.Turn(i, -1);
        }
        void Suggest()
        {
            if (Current.Solved) return;
            selected = Current.Hint();
            hint = true;
            Message(T("Otoč zvýraznený ostrov.", "Rotate the highlighted island."));
        }
        Rect HeaderButton(int slot) => Compact ? new Rect(W * .5f + slot * -68 + 70, 52, 62, 38) : new Rect(W - 12 - (slot + 1) * 54, 12, 48, 38);
        Rect Action(int slot) => Compact ? new Rect(W * .5f - 202 + slot * 136, H - 53, 130, 44) : new Rect(W * .5f - 222 + slot * 150, H - 53, 144, 41);
        Rect Next => new Rect(W * .5f - 108, H * .5f + 25, 216, 44);
        void Tap(Vector2 v)
        {
            var ui = new Vector2(v.x / Scale, H - v.y / Scale);
            if (HeaderButton(0).Contains(ui)) { slovak = !slovak; until = 0; return; }
            if (HeaderButton(1).Contains(ui)) { muted = !muted; if (!muted) sound.PlayOneShot(click); return; }
            if (HeaderButton(2).Contains(ui)) { if (Current.Level + 1 < Canals.LevelCount) Begin(Current.Level + 1); return; }
            if (HeaderButton(3).Contains(ui)) { if (Current.Level > 0) Begin(Current.Level - 1); return; }
            if (Action(0).Contains(ui)) { Undo(); return; }
            if (Action(1).Contains(ui)) { Suggest(); return; }
            if (Action(2).Contains(ui)) { Begin(Current.Level); return; }
            if (Current.Solved) { if (Next.Contains(ui)) Begin((Current.Level + 1) % Canals.LevelCount); return; }
            if (ui.y < (Compact ? 94 : Bar) || ui.y > H - 60) return;
            Turn(islands.Pick(v));
        }
        void Update()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (checking) return;
#endif
            if (Current == null) return;
            var touch = Touchscreen.current;
            var mouse = Mouse.current;
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame) Tap(touch.primaryTouch.position.ReadValue());
            else if (mouse != null && mouse.leftButton.wasPressedThisFrame) Tap(mouse.position.ReadValue());
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.rKey.wasPressedThisFrame) Begin(Current.Level);
                if (k.zKey.wasPressedThisFrame) Undo();
                if (k.hKey.wasPressedThisFrame) Suggest();
                if (k.mKey.wasPressedThisFrame) muted = !muted;
                int dir = k.upArrowKey.wasPressedThisFrame ? 0 : k.rightArrowKey.wasPressedThisFrame ? 1 :
                    k.downArrowKey.wasPressedThisFrame ? 2 : k.leftArrowKey.wasPressedThisFrame ? 3 : -1;
                if (dir >= 0)
                {
                    int j = selected < 0 ? 1 : Current.Neighbour(selected, dir);
                    if (j >= 0) { selected = j; hint = false; }
                }
                if (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)
                {
                    if (Current.Solved) Begin((Current.Level + 1) % Canals.LevelCount);
                    else Turn(selected);
                }
            }
            islands.Tick(Time.time, selected);
        }
        void Tile(Rect rect, Color color)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, 8);
        }
        void Text(Rect rect, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            label.fontSize = size;
            label.alignment = anchor;
            label.normal.textColor = color;
            GUI.Label(rect, text, label);
        }
        void Button(Rect r, string text, bool enabled = true, bool hot = false)
        {
            Tile(r, !enabled ? off : hot ? gold : night);
            Text(r, text, 15, !enabled ? new Color(.83f, .89f, .92f) : hot ? night : Color.white);
        }
        void OnGUI()
        {
            if (Current == null || Event.current.type != EventType.Repaint) return;
            if (label == null) label = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, padding = new RectOffset(0, 0, 0, 0), richText = false };
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1));
            if (Compact)
            {
                Tile(new Rect(8, 7, W - 16, 40), night);
                Text(new Rect(11, 7, 53, 40), (Current.Level + 1).ToString("00") + "/12", 14, mint);
                Text(new Rect(70, 7, W - 250, 40), slovak ? Slovak[Current.Level] : Names[Current.Level], 15, paper, TextAnchor.MiddleLeft);
                Text(new Rect(W - 186, 7, 93, 40), T("Voda ", "Flow ") + Current.Connected + "/" + Current.Ports.Length, 15, mint);
                Text(new Rect(W - 96, 7, 87, 40), T("Ťahy ", "Turns ") + Current.Turns, 15, paper);
            }
            else
            {
                Tile(new Rect(12, 12, 218, 40), night);
                Text(new Rect(12, 12, 58, 40), (Current.Level + 1).ToString("00") + " / 12", 14, mint);
                Text(new Rect(77, 12, 152, 40), slovak ? Slovak[Current.Level] : Names[Current.Level], 15, paper, TextAnchor.MiddleLeft);
                float center = W * .5f;
                Tile(new Rect(center - 100, 12, 200, 40), night);
                Text(new Rect(center - 100, 12, 105, 40), T("Voda ", "Flow ") + Current.Connected + "/" + Current.Ports.Length, 15, mint);
                Text(new Rect(center + 5, 12, 95, 40), T("Ťahy ", "Turns ") + Current.Turns, 15, paper);
            }
            float mid = W * .5f;
            Button(HeaderButton(3), "<", Current.Level > 0);
            Button(HeaderButton(2), ">", Current.Level < Canals.LevelCount - 1);
            Button(HeaderButton(1), muted ? T("Zvuk", "SFX") : T("Hrá", "On"), true, !muted);
            Button(HeaderButton(0), T("EN", "SK"));
            Button(Action(0), T("Späť", "Undo") + (Compact ? "" : "  Z"), Current.Turns > 0);
            Button(Action(1), T("Nápoveda", "Hint") + (Compact ? "" : "  H"), !Current.Solved, hint);
            Button(Action(2), T("Odznova", "Reset") + (Compact ? "" : "  R"));
            if (Current.Solved)
            {
                Tile(new Rect(mid - 189, H * .5f - 91, 378, 182), night);
                Text(new Rect(mid - 185, H * .5f - 81, 370, 54), T("Všetky ostrovy žijú!", "Every island is flowing!"), 24, Color.white);
                Text(new Rect(mid - 185, H * .5f - 26, 370, 38), T("Ťahy ", "Turns ") + Current.Turns + "    " + T("Najlepšie ", "Best ") + PlayerPrefs.GetInt("best." + Current.Level) + "    " + T("Cieľ ", "Par ") + Current.Par, 17, mint);
                Button(Next, Current.Level == Canals.LevelCount - 1 ? T("Od začiatku", "Start over") : T("Ďalší ostrov", "Next level"), true, true);
            }
            else if (Time.unscaledTime < until || (Current.Level == 0 && Current.Turns == 0))
            {
                float line = Compact ? W - 20 : 520;
                Tile(new Rect(mid - line * .5f, H - 95, line, 33), night);
                string tip = Compact ? T("Otoč kanály a spoj ostrovy vodou.", "Tap the canals to connect every island.") :
                    T("Kliknutím otáčaj kanály. Priveď vodu na každý ostrov.", "Click to rotate the canals. Bring water to every island.");
                Text(new Rect(mid - line * .5f + 2, H - 95, line - 4, 33), Time.unscaledTime < until ? note : tip, 15, paper);
            }
        }
        void OnDestroy()
        {
            islands?.Dispose();
            if (paint) Destroy(paint);
            if (click) Destroy(click);
            if (chord) Destroy(chord);
        }
    }
}
