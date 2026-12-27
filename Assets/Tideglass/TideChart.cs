using UnityEngine;

namespace Tideglass
{
    // Geometry is shared by the hit test and by the view. Text is rasterised
    // at target pixel size, including high-DPI WebGL canvases.
    public sealed partial class Tidegame
    {
        private GUIStyle label;
        private bool Compact => Screen.width < Screen.height * 1.10f;
        private float Scale => Mathf.Max(.12f, Mathf.Min(Screen.width / (Compact ? 376f : 700f),
            Screen.height / (Compact ? 528f : 510f), Mathf.Max(1f, Screen.height / 608f), 3.5f));
        private float W => Screen.width / Scale;
        private float H => Screen.height / Scale;
        private float Mid => W * .5f;
        private float Margin => Compact ? 9 : 16;
        private int Columns => Compact ? 2 : 3;
        private float HeaderY => Compact ? 110 : 72;
        private float FooterY => Compact ? 65 : 72;
        private float DockWidth => Compact ? Mathf.Min(448, W - 18) : 492;
        private Rect KeyBox(int id)
        {
            float x = Margin;
            if (id == Map) return new Rect(x, x, Compact ? Mathf.Min(W - x * 2 - 164, 295) : 220, 54);
            if (id == Book) return new Rect(W - x - 159, x, 49, 50);
            if (id == Audio) return new Rect(W - x - 104, x, 49, 50);
            if (id == Lang) return new Rect(W - x - 49, x, 49, 50);
            float step = (DockWidth + 6) / 3;
            return new Rect(Mid - DockWidth * .5f + (id - Back) * step, H - Margin - 49, step - 6, 48);
        }
        private Rect GaugeBox => Compact ? new Rect(Mid - 136, 73, 272, 35)
            : new Rect(Mathf.Max(246, Mid - 133), Margin, 266, 54);
        private bool ShowTip => hint || Time.unscaledTime < tipEnd || Current.Keepers && Current.Conflicts > 0 ||
            (Current.Level == 0 || Current.Tide && Current.Level == 1 || Current.Keepers) && Current.Turns == 0;
        private Rect TipBox
        {
            get
            {
                float width = Compact ? Mathf.Min(424, W - 18) : 458;
                return new Rect(Mid - width * .5f, H - FooterY - 34, width, 30);
            }
        }
        private float ChartW => Mathf.Min(Compact ? 560 : 814, W - 2 * Margin);
        private float ChartH => Mathf.Min(Compact ? 716 : 524, H - 2 * Margin);
        private Rect Panel => new Rect((W - ChartW) / 2, (H - ChartH) / 2, ChartW, ChartH);
        private Rect CloseBox => new Rect(Panel.xMax - 59, Panel.y + 13, 46, 46);
        private Rect PageBox(SeaChart page)
        {
            float left = Compact ? 10 : 175;
            float width = (ChartW - left - 83) / Canals.ChartCount;
            return At(Panel, left + (int)page * (width + 5), 13, width, 46);
        }
        private Rect IslandBox(int i)
        {
            float inset = Compact ? 10 : 20;
            float dx = (ChartW - 2 * inset + 8) / Columns;
            float dy = (ChartH - 111) / (Canals.LevelCount / Columns);
            return new Rect(Panel.x + inset + i % Columns * dx, Panel.y + 76 + i / Columns * dy, dx - 8, dy - 7);
        }
        private string IslandName(int i) => Page == SeaChart.Keepers
            ? (slovak ? KeeperSlovak[i] : KeeperNames[i]) : TidePage
            ? (slovak ? TideSlovak[i] : TideNames[i]) : (slovak ? Slovak[i] : Names[i]);
        private string Journey(SeaChart page) => page == SeaChart.Keepers ? T("Strážcovia","Keepers") :
            page == SeaChart.HighTide ? T("Príliv","High tide") : T("Ostrovy","Islands");
        private static string Ordinal(int i) => (i + 1).ToString("00");
        private int Best(int i) => voyage.Best(Page, i);
        private string BestText(int i) => Best(i) > 0 ? Best(i).ToString() : "–";
        private static Rect Pad(Rect r, float d) => new Rect(r.x + d, r.y + d, r.width - 2*d, r.height - 2*d);
        private Rect Pixels(Rect r) => Rect.MinMaxRect(Mathf.Round(r.x * Scale), Mathf.Round(r.y * Scale),
            Mathf.Round(r.xMax * Scale), Mathf.Round(r.yMax * Scale));
        private void Fill(Rect frame, Color fill, float radius = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // The WebGL player applies sRGB transfer to the tinted white panel,
            // while GUIStyle text and imported sRGB textures keep their colours.
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) fill = fill.linear;
#endif
            GUI.DrawTexture(Pixels(frame), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, fill, 0, radius * Scale);
        }
        private void Text(Rect frame, string content, int size, Color ink, TextAnchor align = TextAnchor.MiddleCenter, bool bold = true)
        {
            if (label == null)
                label = new GUIStyle(GUI.skin.label)
                {
                    padding = new RectOffset(0,0,0,0), richText = false,
                    wordWrap = false, clipping = TextClipping.Clip
                };
            var box = Pixels(frame);
            label.fontSize = Mathf.Max(9, Mathf.RoundToInt(size * Scale));
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.alignment = align;
            label.normal.textColor = ink;
            if (content.Length > 7 && (size * .72f * content.Length) > frame.width)
            {
                float width = label.CalcSize(new GUIContent(content)).x;
                if (width > box.width - 1)
                    label.fontSize = Mathf.Max(Mathf.RoundToInt(12 * Scale),
                        Mathf.FloorToInt(label.fontSize * (box.width - 1) / width));
            }
            GUI.Label(box, content, label);
        }
        // Sun-bleached enamel, deep water and a single signal-yellow flag.
        private static readonly Color Ink = new Color32(9, 40, 58, 255);
        private static readonly Color Deep = new Color32(4, 25, 39, 255);
        private static readonly Color Bay = new Color32(22, 68, 87, 255);
        private static readonly Color Lagoon = new Color32(32, 90, 106, 255);
        private static readonly Color Accent = new Color32(255, 205, 88, 255);
        private static readonly Color Pressed = new Color32(255, 178, 52, 255);
        private static readonly Color Paper = new Color32(255, 251, 233, 255);
        private static readonly Color Sea = new Color32(120, 239, 211, 255);
        private static readonly Color Muted = new Color32(182, 214, 219, 255);
        private static readonly Color Shadow = new Color32(2, 20, 33, 72);
        private static readonly Color Dim = new Color32(4, 26, 43, 149);
        private const TextAnchor Left = TextAnchor.MiddleLeft;
        private const TextAnchor Right = TextAnchor.MiddleRight;

        private static Rect Shift(Rect r, float x, float y) => new Rect(r.x + x, r.y + y, r.width, r.height);
        private static Rect At(Rect r, float x, float y, float width, float height)
            => new Rect(r.x + x, r.y + y, width, height);

        private void Stroke(float x, float y, float dx, float dy, float thickness, Color tone)
        {
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg, new Vector2(x, y) * Scale);
            Fill(new Rect(x - .5f, y - thickness * .5f, Mathf.Sqrt(dx * dx + dy * dy) + 1, thickness), tone, thickness * .42f);
            GUI.matrix = matrix;
        }
        private void Dot(float x, float y, float r, Color tone)
            => Fill(new Rect(x - r, y - r, 2 * r, 2 * r), tone, r);

        // A 24-unit compass rose shared by the voyage flag and hint button.
        private void Compass(float x, float y, Color tone, Color baseTone)
        {
            Dot(x, y, 10.5f, tone); Dot(x, y, 8.5f, baseTone);
            Stroke(x - 5, y + 5, 10, -10, 2, tone);
            Stroke(x + 1, y + 2, 4, -7, 2, tone);
            Stroke(x - 2, y - 1, 7, -4, 2, tone);
            Dot(x, y, 2.4f, tone);
        }
        private void Flag(float x, float y, Color tone)
        {
            Stroke(x - 6, y + 9, 0, -18, 2.5f, tone);
            for (int i = 0; i < 6; i++)
                Fill(new Rect(x - 5 + i * 2.5f, y - 9 + i * .78f, 3.2f, 10 - i * 1.55f), tone);
            Stroke(x - 10, y + 10, 13, 0, 2.5f, tone);
        }
        private void Tick(float x, float y, Color tone)
        {
            Stroke(x - 5, y, 3.6f, 4, 2.6f, tone);
            Stroke(x - 1.4f, y + 4, 7.4f, -9, 2.6f, tone);
        }
        private void Symbol(int id, Vector2 p, Color tone, Color back)
        {
            float x = p.x, y = p.y;
            switch(id)
            {
                case Close:
                    Stroke(x - 7, y - 7, 14, 14, 3, tone);
                    Stroke(x - 7, y + 7, 14, -14, 3, tone);
                    break;
                case Audio:
                    Fill(new Rect(x - 10, y - 4, 7, 8), tone, 1);
                    for (int i = 0; i < 4; i++) Fill(new Rect(x-7+i*1.6f, y-4-i*1.5f, 2.5f, 8+i*3), tone);
                    if (muted)
                    {
                        Stroke(x+4,y-3,6,6,2.4f,tone); Stroke(x+4,y+3,6,-6,2.4f,tone);
                    }
                    else
                    {
                        Stroke(x+3,y-4,2,4,2,tone); Stroke(x+5,y,-2,4,2,tone);
                        Stroke(x+7,y-7,3,7,2,tone); Stroke(x+10,y,-3,7,2,tone);
                    }
                    break;
                case Book:
                    for (int j = -1; j <= 1; j += 2)
                    {
                        float left = x + (j < 0 ? -12 : 1);
                        Fill(new Rect(left,y-8,11,17),tone,2);
                        Fill(new Rect(left+2,y-5,7,1.7f),back);
                        Fill(new Rect(left+2,y-1,7,1.7f),back);
                        Fill(new Rect(left+2,y+3,4,1.7f),back);
                    }
                    break;
                case Help: Compass(x,y,tone,back); break;
                case Reset:
                    for (int i = 0; i < 12; i++)
                    {
                        float a = -2.35f + .44f * i;
                        float ax = x + 8.5f * Mathf.Cos(a), ay = y + 8.5f * Mathf.Sin(a);
                        Stroke(ax,ay,x + 8.5f * Mathf.Cos(a + .44f) - ax,y + 8.5f * Mathf.Sin(a + .44f) - ay,2.4f,tone);
                    }
                    Stroke(x-6,y-6,0,-6,2.2f,tone); Stroke(x-6,y-6,6,0,2.2f,tone);
                    break;
                case Back:
                    Stroke(x-9,y-3,6,-6,2.5f,tone); Stroke(x-9,y-3,6,6,2.5f,tone);
                    Stroke(x-9,y-3,12,0,2.5f,tone); Stroke(x+3,y-3,5,4,2.5f,tone);
                    Stroke(x+8,y+1,0,7,2.5f,tone); break;
            }
        }
        private void Plaque(Rect r, Color tone, float radius = 12)
        {
            Fill(Shift(r,0,4), Shadow, radius);
            Fill(Shift(r,0,2), Deep, radius);
            Fill(r,tone,radius);
        }
        private bool Held(int id) => tapArmed == id && hovering == id && Enabled(id);
        private Color Surface(int id, bool hot = false)
        {
            if (!Enabled(id)) return Bay;
            if (Held(id)) return hot ? Pressed : Deep;
            if (hovering == id) return hot ? Paper : Lagoon;
            return hot ? Accent : Ink;
        }
        private void PanelKey(int id, Rect bounds, bool hot = false)
        {
            var r = Held(id) ? Shift(bounds,0,2) : bounds;
            var tone = Surface(id,hot);
            var text = !Enabled(id) ? Muted : hot ? Deep : Paper;
            Plaque(r,tone,10);
            if (id == Audio || id == Close || id == Book)
            {
                Symbol(id,r.center,text,tone);
                return;
            }
            if (id == Lang)
            {
                Text(r,T("EN","SK"),18,text); return;
            }
            if (id == Map)
            {
                float x = r.x + 27, y = r.center.y;
                Dot(x,y,18,Accent);
                Text(new Rect(x-18,y-18,36,36),Ordinal(Current.Level),18,Deep);
                string title = Journey(Current.Chart).ToUpperInvariant();
                Text(At(r,55,4,r.width - 86,21),Compact ? title : title + "  ·  L",14,Sea,Left);
                Text(At(r,55,23,r.width - 61,27),IslandName(Current.Level),IslandName(Current.Level).Length > 15 ? 15 : Compact ? 17 : 18,text,Left);
                Stroke(r.xMax-29,r.y+12,4,4,2f,Sea);
                Stroke(r.xMax-25,r.y+16,4,-4,2f,Sea);
                return;
            }
            string caption = id == Back ? T("Späť","Undo") : id == Help ? T("Nápoveda","Hint")
                : confirmReset ? T("Potvrď","Confirm") : T("Odznova","Reset");
            if (Compact)
            {
                if (r.width < 144) Text(r,caption,16,text);
                else
                {
                    Symbol(id,new Vector2(r.x+22,r.center.y),text,tone);
                    Text(At(r,36,0,r.width-42,r.height),caption,16,text);
                }
            }
            else
            {
                Symbol(id,new Vector2(r.x+22,r.center.y),text,tone);
                Text(At(r,36,0,r.width-74,r.height),caption,16,text);
                var cap = At(r,r.width-33,12,23,24);
                Fill(cap,hot ? Ink : Bay,5);
                Text(cap,id == Back ? "Z" : id == Help ? "H" : "R",14,hot ? Paper : Muted);
            }
        }
        // The small chart is a snapshot of the actual puzzle, including partial
        // progress. Upload once per visit to the chart, never on every repaint.
        private readonly Texture2D[] stamps = new Texture2D[Canals.LevelCount];
        private void UpdateStamps()
        {
            for (int i = 0; i < stamps.Length; i++)
            {
                Canals board = voyage.Peek(i);
                if (board == null) board = new Canals(i, Page);
                int cell = 12, size = cell * board.Size;
                if (stamps[i] == null)
                {
                    stamps[i] = new Texture2D(size, size, TextureFormat.RGBA32, false)
                    {
                        name = "Chart " + Ordinal(i), filterMode = FilterMode.Bilinear,
                        wrapMode = TextureWrapMode.Clamp
                    };
                }
                var pixels = new Color32[size * size];
                var turf = new Color32(169, 209, 94, 255);
                var river = new Color32(35, 213, 248, 255);
                var gold = new Color32(255, 139, 37, 255);
                var crossed = new Color32(236, 58, 95, 255);
                var sand = new Color32(252, 221, 130, 255);
                var mud = new Color32(100, 63, 48, 255);
                for (int p = 0; p < pixels.Length; ++p)
                {
                    int x = p % size, y = size - 1 - p / size;
                    int tile = y / cell * board.Size + x / cell;
                    int u = x % cell, v = y % cell;
                    bool midX = u >= 4 && u < 8, midY = v >= 4 && v < 8;
                    int mask = board.Ports[tile];
                    bool canal = (midX && midY) ||
                        (midX && (mask & (v < 6 ? 1 : 4)) != 0) ||
                        (midY && (mask & (u < 6 ? 8 : 2)) != 0);
                    if (board.Signal(tile) != 0 && u < 4 && v < 4) pixels[p] = new Color32(9,40,58,255);
                    else if (canal) pixels[p] = !board.Wet[tile] ? mud :
                        !board.Keepers || board.Currents[tile] == Canals.Moon ? river :
                        board.Currents[tile] == Canals.Sun ? gold : crossed;
                    else if (u == 0 || u == 11 || v == 0 || v == 11) pixels[p] = sand;
                    else pixels[p] = turf;
                }
                stamps[i].SetPixels32(pixels);
                stamps[i].Apply(false, false);
            }
        }
        private void MiniMap(float x, float y, float side, int i)
        {
            var r = new Rect(x - side / 2, y - side / 2, side, side);
            Fill(Pad(r, -3), Deep, 4);
            if (stamps[i] != null) GUI.DrawTexture(Pixels(r), stamps[i]);
        }
        private void Gauge()
        {
            var r = GaugeBox;
            Plaque(r,Ink,10);
            float progress = (float)Current.Connected / Current.Ports.Length;
            bool pulse = !still && Time.unscaledTime < pulseEnd;
            string flow = Current.Connected + " / " + Current.Ports.Length;
            if (Compact)
            {
                Text(At(r,6,0,45,r.height),T("Voda","Flow"),14,Sea);
                Text(At(r,51,0,60,r.height),flow,16,Paper);
                Fill(At(r,115,14,54,7),Lagoon,4);
                Fill(At(r,115,14,54 * progress,7),Sea,4);
                Text(At(r,176,0,47,r.height),T("Ťahy","Turns"),14,Muted);
                Text(At(r,223,0,44,r.height),Current.Turns.ToString(),16,pulse ? Accent : Paper);
                return;
            }
            Text(At(r,16,5,65,26),T("Voda","Flow"),16,Sea,Left);
            Text(At(r,80,5,76,26),flow,19,Paper,Right);
            Fill(At(r,16,35,140,8),Lagoon,4);
            Fill(At(r,16,35,140 * progress,8),Sea,4);
            Fill(At(r,172,10,1,34),Lagoon);
            Text(At(r,177,1,85,23),T("ŤAHY","TURNS"),14,Muted);
            Text(At(r,177,20,85,32),Current.Turns.ToString(),pulse ? 26 : 23,pulse ? Accent : Paper);
        }
        private static readonly string[] SignalNames = { "", "A", "B", "C", "D" };
        private static readonly Color[] Enamel = {
            Paper, Accent, Sea, new Color32(255,154,119,255), new Color32(206,184,255,255)
        };
        private string HintText => Current.Keepers && selected >= 0 && Current.Inlet[selected] != 0
            ? T("Otoč stavidlo v žltom ráme.", "Turn the gate in the yellow frame.") : Current.Partner(selected) < 0
            ? T("Otoč zvýraznený ostrov.", "Turn the highlighted island.")
            : T("Otoč jeden z ostrovov s písmenom ", "Turn either island marked ") + SignalNames[Current.Signal(selected)] + ".";
        private float BadgeSize => (Compact && Current.Size >= 5) || Current.Size == 6 ? 20 : 24;
        private Rect SignalBox(int i)
        {
            Vector2 point = islands.SignalPosition(i) / Scale;
            float d = BadgeSize;
            return new Rect(point.x - d/2, point.y - d/2, d, d);
        }
        private int SignalAt(Vector2 p)
        {
            if (Current.Pairs > 0)
                for (int i = 0; i < Current.Ports.Length; i++)
                    if (Current.Signal(i) > 0 && Pad(SignalBox(i), -1).Contains(p)) return i;
            return -1;
        }
        private void Signals()
        {
            if (Current.Pairs == 0 || Current.Solved) return;
            int hot = Current.Signal(hovering - Water);
            if (hint || hot == 0) hot = Current.Signal(selected);
            for (int i = 0; i < Current.Ports.Length; i++)
            {
                int signal = Current.Signal(i);
                if (signal == 0) continue;
                var r = SignalBox(i);
                bool highlight = hot == signal;
                float d = r.width;
                if (highlight) Fill(Pad(r, -3), Paper, d);
                Fill(Shift(r,0,1.5f),Shadow,d);
                Fill(r, Deep, d);
                Fill(Pad(r,1.8f), Enamel[signal],d);
                Text(r,SignalNames[signal],d > 22 ? 16 : 14,Deep);
            }
        }
        private void Tab(SeaChart page)
        {
            int id = Calm + (int)page;
            var r = PageBox(page);
            if (Held(id)) r.y += 1;
            bool active = page == Page;
            Fill(r,active ? Paper : hovering == id ? Lagoon : Bay,8);
            int done = voyage.Complete(page);
            bool narrow = r.width < 144;
            string amount = done + "/" + Canals.LevelCount;
            if (narrow)
            {
                Text(At(r,3,1,r.width-6,23),Journey(page),15,active ? Deep : Paper);
                Text(At(r,3,21,r.width-6,21),amount,13,active ? Bay : Sea);
            }
            else
            {
                Text(At(r,11,0,r.width-62,r.height),Journey(page),17,active ? Deep : Paper,Left);
                Text(At(r,r.width-55,0,49,r.height),amount,15,active ? Bay : Sea);
            }
            if (active) Fill(At(r,9,r.height - 4,r.width-18,4),Accent,2);
        }
        private void ShowChartView()
        {
            Fill(new Rect(0,0,W,H),Dim);
            var r = Panel;
            Plaque(r,Deep,18);
            if (!Compact)
            {
                Flag(r.x + 30,r.y + 35,Accent);
                Text(At(r,52,10,115,51),T("Plavby","Voyages"),20,Paper,Left);
            }
            Tab(SeaChart.Islands);
            Tab(SeaChart.HighTide);
            Tab(SeaChart.Keepers);
            PanelKey(Close,CloseBox);
            for (int i = 0; i < Canals.LevelCount; i++)
            {
                int id = Card+i;
                var cell = IslandBox(i);
                if (Held(id)) cell.y += 2;
                bool focused = ChartFocus == i;
                bool current = i == Current.Level && Current.Chart == Page;
                bool beat = Best(i)>0;
                bool gold = voyage.Awards(Page, i) == AllSeals;
                var fill = Held(id) ? Pressed : focused ? Accent : hovering==id ? Lagoon : Bay;
                var ink = Held(id) || focused ? Deep : Paper;
                var sub = Held(id) || focused ? Ink : beat ? Sea : Muted;
                if (current && !focused) Fill(Pad(cell,-2),Accent,11);
                Fill(cell,fill,9);
                bool progress = voyage.Peek(i)?.Turns > 0 && !voyage.Peek(i).Solved;
                int size = 3 + i / 3;
                string detail = beat ? T("Rekord ","Best ") + BestText(i) : progress
                    ? T("Ťahy ","Turns ") + voyage.Peek(i).Turns : size + " × " + size;
                if (Compact)
                {
                    bool preview = cell.height >= 65;
                    float top = (cell.height-(preview ? 55 : 45))*.5f;
                    float baseline = top + (preview ? 30 : 22);
                    Text(At(cell,9,top,cell.width-18,23), IslandName(i),IslandName(i).Length > 15 ? 14 : 15,ink,Left);
                    Text(At(cell,9,baseline,30,22),Ordinal(i),14,sub,Left);
                    Text(At(cell,preview ? 67 : 41,baseline,cell.width-(preview ? 77 : 51),22),detail,14,sub,Right);
                    if (preview) MiniMap(cell.x+49,cell.y+baseline+11,24,i);
                    if (beat)
                    {
                        if (gold) SealMark(cell.x+(preview ? 74 : 47), cell.y+baseline+11);
                        else Tick(cell.x+(preview ? 74 : 47),cell.y+baseline+11,sub);
                    }
                }
                else
                {
                    var x = cell.x+30; var y = cell.center.y;
                    MiniMap(x + 4,y,40,i);
                    if (beat)
                    {
                        if (gold) SealMark(x+21,y+18);
                        else { Dot(x+21,y+18,10,Sea); Tick(x+21,y+18,Deep); }
                    }
                    Text(At(cell,66,cell.height*.5f-25,cell.width-71,27),IslandName(i),IslandName(i).Length > 15 && cell.width < 243 ? 15 : 17,ink,Left);
                    Text(At(cell,66,cell.height*.5f,cell.width-71,25),Ordinal(i)+"   ·   "+detail,15,sub,Left);
                }
            }
            string footer = Compact ? (Page == SeaChart.Keepers ? T("Zaveď oba prúdy k správnym majákom.", "Take both currents to their own lights.")
                    : TidePage ? T("Rovnaké písmená sa otáčajú spolu.", "Matching letters turn together.")
                    : T("Kniha vpravo hore ukáže pravidlá.", "Open the book to learn the rules."))
                : T("T  ·  plavba      Šípky  ·  výber      Enter  ·  hrať      Esc  ·  zatvoriť",
                    "T  ·  voyage      Arrows  ·  choose      Enter  ·  play      Esc  ·  close");
            Text(new Rect(r.x+8,r.yMax-37,r.width-16,28),footer,14,Muted);
        }
        void OnGUI()
        {
            if (Current == null || Event.current.type != EventType.Repaint) return;
            if (ChartOpen) { ShowChartView(); return; }
            if (MailOpen) { ShowMail(); return; }
            if (BookOpen) { ShowBook(); return; }
            if (Current.Keepers) Waymarks();
            Signals();
            if (Watching) { ShowPlayback(); return; }
            PanelKey(Map,KeyBox(Map));
            Gauge();
            PanelKey(Book,KeyBox(Book));
            PanelKey(Audio,KeyBox(Audio),!muted);
            PanelKey(Lang,KeyBox(Lang));
            PanelKey(Back,KeyBox(Back));
            PanelKey(Help,KeyBox(Help),hint && !Current.Solved);
            PanelKey(Reset,KeyBox(Reset),confirmReset);
            if (Current.Solved) ShowVictory();
            else ShowNote();
        }
    }
}
