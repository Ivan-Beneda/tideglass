using UnityEngine;

namespace Tideglass
{
    // One small bilingual field guide, reachable from play or the result screen.
    public sealed partial class Tidegame
    {
        private static readonly string[] KeeperNames = {
            "Two lanterns", "Headwind", "Tangled lines", "The sluice", "Dry dock", "Upriver",
            "Signal flags", "Salt market", "Amber quay", "Star clock", "Night watch", "Home waters"
        };
        private static readonly string[] KeeperSlovak = {
            "Dva lampáše", "Protivietor", "Uzly", "Stavidlo", "Suchý dok", "Proti prúdu",
            "Vlajky", "Soľný trh", "Jantárové mólo", "Hviezdne hodiny", "Nočná hliadka", "Domov"
        };

        // Each delivery is a chapter of the same voyage. The end of the letter
        // is visible when the lights return, and on later visits to the book.
        private static readonly string[] Letters = {
            "Our post boat casts off at last.", "Mira ties down the mail sacks.",
            "The harbour pilot hands over a key.", "The mill above the lock turns again.",
            "New planks seal the leak in our bow.", "The baker sends bread for the watch.",
            "Two flags signal a safe crossing.", "We trade salt for a jar of lamp oil.",
            "A warm glow reaches the outer reef.", "Mira sets our course by the stars.",
            "A bell answers from the breakwater.", "The last letter is for Mira. Welcome home."
        };
        private static readonly string[] Listy = {
            "Poštová loď konečne vyráža.", "Mira priväzuje vrecia s poštou.",
            "Lodivod nám podáva kľúč od hate.", "Koleso nad haťou sa znova točí.",
            "Nové dosky utesnili provu.", "Pekár posiela chlieb pre hliadku.",
            "Dve vlajky značia bezpečnú cestu.", "Za soľ sme dostali olej do lámp.",
            "Svetlo už siaha až k útesu.", "Mira určuje smer podľa hviezd.",
            "Z hrádze sa ozval lodný zvon.", "Posledný list je pre Miru. Vitaj doma."
        };

        private const Voyage.Seal AllSeals = Voyage.Seal.Lit | Voyage.Seal.Unassisted | Voyage.Seal.Par;
        private static readonly Color Sky = new Color32(121,222,255,255);
        private static readonly Color Coral = new Color32(255,154,139,255);
        private string Letter => (slovak ? Listy : Letters)[Current.Level];
        private string Chapter => ChapterTitle(Current.Level / 3);

        private void SealMark(float x, float y)
        {
            Dot(x,y,11,Deep);
            Dot(x,y,9,Accent);
            Tick(x,y,Deep);
        }
        private void LightMark(float x, float y, int id, bool receiver, bool lit)
        {
            float s = BadgeSize / 24;
            var colour = id == Canals.Sun ? Accent : Sky;
            if (lit) Dot(x,y,16*s,Paper);
            Dot(x,y,13*s,Deep);
            if (receiver)
            {
                Dot(x,y,11.8f*s,lit ? Sea : Muted);
                Dot(x,y,10.2f*s,Deep);
            }
            if (id == Canals.Moon)
            {
                Dot(x,y,7.15f*s,colour);
                Dot(x+3.45f*s,y-2.03f*s,6.27f*s,Deep);
            }
            else
            {
                Dot(x,y,4.31f*s,colour);
                for (int ray = 0; ray < 8; ++ray)
                {
                    float a = ray * Mathf.PI / 4;
                    Dot(x+Mathf.Cos(a)*7.19f*s,y+Mathf.Sin(a)*7.19f*s,1.31f*s,colour);
                }
            }
        }
        private void Waymarks()
        {
            if (Current.Solved && !Watching) return;
            for (int i = 0; i < Current.Ports.Length; i++)
            {
                if (Current.Spring[i] != 0)
                {
                    Vector2 p = islands.SignalPosition(i) / Scale;
                    LightMark(p.x,p.y-8,Current.Spring[i],false,false);
                }
                if (Current.Beacon[i] != 0)
                {
                    Vector2 p = islands.ChannelPosition(i,true) / Scale;
                    LightMark(p.x,p.y-7,Current.Beacon[i],true,Current.IsLit(i));
                }
                if (Current.Inlet[i] != 0 && (Current.Blocked[i] || Current.Size >= 5 || Compact))
                {
                    Vector2 p = islands.GatePosition(i, out Vector2 d) / Scale;
                    Vector2 normal = new Vector2(-d.y,d.x);
                    bool blocked = Current.Blocked[i];
                    float scale = Current.Size == 6 && !overhead ? .86f : 1;
                    var ink = blocked ? Deep : Paper;
                    Dot(p.x,p.y,8.4f*scale,Deep);
                    if (blocked) Dot(p.x,p.y,7.3f*scale,Coral);
                    var head = p + d * (4.4f*scale);
                    var tail = p - d * (4.4f*scale);
                    Stroke(tail.x,tail.y,head.x-tail.x,head.y-tail.y,2f,ink);
                    for (int j = -1; j <= 1; j += 2)
                    {
                        Vector2 wing = (-4.2f*d + 3.8f*normal*j)*scale;
                        Stroke(head.x,head.y,wing.x,wing.y,2f,ink);
                    }
                }
            }
        }

        private string Guidance()
        {
            if (Current.Tide) return T("Rovnaké písmená sa otáčajú spolu.", "Matching letters turn together.");
            if (!Current.Keepers) return T("Otoč kanály a spoj ostrovy vodou.", "Turn the canals to reach every island.");
            if (Current.ClosedGates > 0) return T("Šípka musí smerovať po prúde.", "The arrow must point downstream.");
            if (Current.Conflicts > 0) return T("Oddeľ vodu slnka od vody mesiaca.", "Keep sun and moon water separate.");
            if (Current.Lit == 2) return T("Doplň vodu do zvyšných kanálov.", "Fill the remaining canals.");
            if (Current.Pairs > 0) return T("Aj tu otočíš rovnaké písmená naraz.", "Matching flags still turn together.");
            if (Current.Gates > 0) return T("Voda tečie len v smere šípky.", "Water can only follow the arrow.");
            return T("Spoj slnko so slnkom, mesiac s mesiacom.", "Match sun with sun and moon with moon.");
        }
        private void ShowNote()
        {
            if (!ShowTip) return;
            var r = TipBox;
            Fill(r,Ink,14);
            bool notice = Time.unscaledTime < tipEnd;
            string line = notice ? note : hint ? HintText : Guidance();
            Color ink = confirmReset || hint ? Accent : Current.Conflicts != 0 && !notice ? Coral : Paper;
            Text(Pad(r,4),line,15,ink);
        }

        private Rect LogBox
        {
            get
            {
                float width = Mathf.Min(W - Margin * 2, 532);
                return new Rect(Mid - width / 2, H * .5f - 229, width, 458);
            }
        }
        private Rect LogClose => At(LogBox,LogBox.width-57,11,46,46);
        private Rect BookAction(int id)
        {
            float span = (LogBox.width - 52) / 3;
            int k = id == Motion ? 0 : id == Perspective ? 1 : 2;
            return At(LogBox,18+k*(span+8),390,span,48);
        }
        private Rect MovieClose => new Rect(W-Margin-49,Margin,49,49);
        private Rect MovieKey(int id)
        {
            float dock = Mathf.Min(W - Margin * 2, 364);
            float left = Mid - dock/2;
            if (id == Play) return new Rect(left + 79, H-Margin-49, dock-158, 48);
            return new Rect(id == Earlier ? left : left+dock-71,H-Margin-49,71,48);
        }
        private int LogTarget(Vector2 p)
        {
            if (BookOpen)
            {
                if (LogClose.Contains(p)) return Book;
                if (Current.Keepers && Envelope.Contains(p)) return Mail;
                if (BookAction(Motion).Contains(p)) return Motion;
                if (BookAction(Perspective).Contains(p)) return Perspective;
                if (BookAction(Watch).Contains(p)) return Watch;
                return None;
            }
            if (MovieClose.Contains(p)) return EndWatch;
            for (int i = Play; i <= Later; i++) if (MovieKey(i).Contains(p)) return i;
            return None;
        }
        private void TextKey(int id, Rect bounds, string caption, bool hot = false)
        {
            var r = Held(id) ? Shift(bounds,0,2) : bounds;
            Plaque(r,Surface(id,hot),9);
            Text(Pad(r,6),caption,16,Enabled(id) ? hot ? Deep : Paper : Muted);
        }
        private void ChoiceKey(int id, string title, string state)
        {
            var r = BookAction(id);
            if (Held(id)) r.y += 2;
            Plaque(r,Surface(id),9);
            Text(At(r,4,0,r.width-8,24),title,14,Muted);
            Text(At(r,4,20,r.width-8,25),state,16,Paper);
        }
        private void CloseKey(int id, Rect bounds)
        {
            var r = Held(id) ? Shift(bounds,0,2) : bounds;
            Plaque(r,Surface(id),9);
            Symbol(Close,r.center,Paper,Ink);
        }
        private string FieldNote(int line)
        {
            if (!Current.Keepers)
            {
                if (line == 0) return Current.Tide
                    ? T("Rovnaké písmená sa otočia spolu.", "Matching flags turn in pairs.")
                    : T("Voda tečie z modrého prameňa.", "Water starts at the blue spring.");
                if (line == 1) return T("Spoj všetky kanály bez únikov.", "Fill every canal without a leak.");
                return T("Ostrovy so sivými skalami sú pevné.", "Grey rocks mark fixed islands.");
            }
            if (line == 0) return T("Každý prameň má svoj maják.", "Each spring feeds its own light.");
            if (line == 1) return T("Ružové pásy značia zmiešanú vodu.", "Pink bands mean the currents mixed.");
            return Current.Gates > 0 ? T("Šípka na hati ukazuje smer vody.", "Water must follow each gate arrow.")
                : T("Napoj aj poslednú odbočku.", "Fill every branch of both routes.");
        }

        private void ShowBook()
        {
            Fill(new Rect(0,0,W,H),Dim);
            var r = LogBox;
            Plaque(r,Deep,17);
            Symbol(Book,new Vector2(r.x+32,r.y+33),Accent,Deep);
            Text(At(r,55,9,r.width-120,27),T("Lodný denník","Ship’s log"),21,Paper,Left);
            Text(At(r,55,32,r.width-120,22),Journey(Page)+"   /   "+Ordinal(Current.Level)+"   "+IslandName(Current.Level),14,Sea,Left);
            CloseKey(Book,LogClose);
            var sheet = At(r,15,68,r.width-30,180);
            Fill(sheet,Paper,8);
            float x = sheet.x + 23;
            float y = sheet.y + 27;
            if (Current.Keepers)
            {
                LightMark(x,y,Canals.Moon,false,false);
                LightMark(x+30,y,Canals.Sun,false,false);
            }
            else Compass(x,y,Ink,Paper);
            float left = Current.Keepers ? 76 : 45;
            Text(At(sheet,left,9,sheet.width-left-9,34),Current.Keepers ? Chapter : IslandName(Current.Level),19,Ink,Left);
            for (int i = 0; i < 3; i++)
                Text(At(sheet,15,48+26*i,sheet.width-30,26),FieldNote(i),16,Ink,Left,false);
            Fill(At(sheet,15,134,sheet.width-30,1),Muted);
            if (Current.Keepers) MailButton(Mail,Best(Current.Level)>0);
            else Text(At(sheet,15,138,sheet.width-30,38),
                T("Ťukni na kanál alebo použi šípky a Enter.", "Tap a canal or use arrows and Enter."),15,Bay,Left);
            int iLevel = Current.Level;
            var marks = voyage.Awards(Page,iLevel);
            Text(At(r,19,254,r.width-38,28),T("PEČATE","SEALS")+"     "+voyage.Complete(Page)+"/12   "+
                T("ostrovov","islands"),14,Sea,Left);
            Text(At(r,20,254,r.width-40,28),T("Rekord  ","Best  ")+BestText(iLevel),15,Paper,Right);
            for (int j = 0; j < 3; j++)
            {
                bool got = (marks & (Voyage.Seal)(1<<j)) != 0;
                float xv = r.x + 19 + (r.width-38)*(j+.5f)/3;
                Dot(xv,r.y+302,13,got ? Accent : Bay);
                if (got) Tick(xv,r.y+302,Deep);
                else Dot(xv,r.y+302,6,Deep);
                string label = j == 0 ? T("Hotovo","Clear") : j == 1 ? T("Bez rád","No hints") :
                    T("Cieľ  ","Par  ")+Current.Par;
                Text(new Rect(xv-52,r.y+318,104,23),label,15,got ? Accent : Paper);
            }
            Text(At(r,18,350,r.width-36,27),Compact ?
                T("Na väčšie políčka skús pohľad zhora.", "Try overhead view for larger tiles.") :
                Current.Keepers ?
                T("A  pošta    P  záznam    V  pohyb    C  pohľad    M  zvuk", "A  mail    P  replay    V  motion    C  view    M  sound") :
                T("J  denník   P  záznam   V  pohyb   C  pohľad   M  zvuk", "J  log    P  replay    V  motion    C  view    M  sound"),14,Muted);
            ChoiceKey(Motion,T("Pohyb","Motion"),still ? T("Vypnutý","Off") : T("Zapnutý","On"));
            ChoiceKey(Perspective,T("Pohľad","View"),overhead ? T("Zhora","Overhead") : T("Šikmý","Angled"));
            TextKey(Watch,BookAction(Watch),T("Záznam","Replay"),voyage.CanWatch);
        }

        private void ShowPlayback()
        {
            var info = new Rect(Margin, Margin, Mathf.Min(382, W-2*Margin-58), 52);
            Plaque(info, Ink, 10);
            Text(At(info,13,3,info.width-26,26),T("Záznam   /   ","Replay   /   ") + IslandName(Current.Level),17,Paper,Left);
            var bar = At(info,14,34,info.width-115,6);
            Fill(bar,Lagoon,3);
            float ratio = (float)Current.Turns / playback.Length;
            if (ratio > 0) Fill(At(bar,0,0,bar.width*ratio,bar.height),Sea,3);
            Text(At(info,info.width-96,24,84,25),Current.Turns+" / "+playback.Length,15,Accent,Right);
            CloseKey(EndWatch,MovieClose);
            TextKey(Earlier,MovieKey(Earlier),T("Späť","Back"));
            TextKey(Play,MovieKey(Play),automatic ? T("Pauza","Pause") : playback.AtEnd ?
                T("Znova","Again") : T("Prehrať","Play"),true);
            TextKey(Later,MovieKey(Later),T("Ďalej","Next"));
        }

        private Rect WinBox => new Rect(Mid - Mathf.Min(W - 18, 436) * .5f, H * .5f - 146, Mathf.Min(W - 18, 436), 292);
        private Rect NextBox => At(WinBox,18,166,WinBox.width-36,49);
        private Rect WatchBox => At(WinBox,18,223,WinBox.width-36,49);

        private void ShowVictory()
        {
            var r = WinBox;
            Plaque(r,Deep,18);
            Dot(Mid,r.y+2,24,Accent);
            Flag(Mid,r.y+2,Deep);
            bool mastery = voyage.Awards(Page,Current.Level) == AllSeals;
            string title = Current.Keepers ? T("Oba majáky svietia!", "Both beacons are lit!") :
                T("Voda je na každom ostrove!", "Every island is flowing!");
            if (voyage.Complete(Page) == Canals.LevelCount) title = T("Plavba dokončená!","Voyage complete!");
            Text(At(r,15,30,r.width-30,32),title,Compact ? 21 : 24,Paper);
            string text = Current.Keepers ? Letter : mastery ? T("Zlatá pečať za všetky tri úlohy.", "Gold seal for all three goals.") :
                T("V denníku nájdeš svoje pečate.", "See your seals in the ship’s log.");
            Text(At(r,18,62,r.width-36,26),text,15,mastery ? Accent : Sea);
            for (int i=0; i<3; i++)
            {
                float w = (r.width-36)/3;
                string caption = i == 0 ? T("ŤAHY","TURNS") : i==1 ? T("REKORD","BEST") : T("CIEĽ","PAR");
                int value = i==0 ? Current.Turns : i==1 ? Best(Current.Level) : Current.Par;
                Text(At(r,18 + i*w,97,w,21),caption,14,Muted);
                Text(At(r,18 + i*w,116,w,40),value.ToString(),25,i==1 ? Sea : Paper);
            }
            int target = voyage.Unfinished(Page, Current.Level + 1);
            string next = target < 0
                ? Page == SeaChart.Keepers ? T("Mirina pošta","Mira’s mail") :
                    T("Ďalšia plavba  ·  ","Next voyage  ·  ") + Journey((SeaChart)((int)Page+1))
                : T("Ďalej  ·  ","Next  ·  ")+IslandName(target);
            TextKey(Next,NextBox,next,true);
            TextKey(Watch,WatchBox,T("Prehrať ťahy","Watch moves")+(Compact ? "" : "   ·   P"));
        }
    }
}
