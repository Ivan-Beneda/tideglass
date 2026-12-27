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
            Art(48,Disc(x,y,29));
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
            if (Shown.Solved && !Watching) return;
            for (int i = 0; i < Current.Ports.Length; i++)
            {
                if (Shown.Spring[i] != 0)
                {
                    Vector2 p = Units(islands.SignalPosition(i));
                    LightMark(p.x,p.y-8,Shown.Spring[i],false,false);
                }
                if (Shown.Beacon[i] != 0)
                {
                    Vector2 p = Units(islands.ChannelPosition(i,true));
                    LightMark(p.x,p.y-7,Shown.Beacon[i],true,Shown.IsLit(i));
                }
                if (Shown.Inlet[i] != 0 && (Shown.Blocked[i] || Current.Size >= 5 || Compact))
                {
                    Vector2 p = Units(islands.GatePosition(i, out Vector2 d));
                    Vector2 normal = new Vector2(-d.y,d.x);
                    bool blocked = Shown.Blocked[i];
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
            if (Current.Gardens)
            {
                if (Current.Level == 6) return T("Modrý kvet otočí kanály v rohoch.", "The blue flower turns diagonal canals.");
                if (Current.Level > 6) return T("Červený kvet zaberá do strán, modrý šikmo.", "Red drives the sides, blue the corners.");
                if (Current.FlowerCount > 1) return T("Jeden kanál môžu otáčať dva kvety.", "A channel can be driven by two flowers.");
                return T("Ťukni na červený kvet. Otočí aj susedov.", "Tap the red flower to turn its neighbours.");
            }
            if (Current.Tide) return T("Rovnaké písmená sa otáčajú spolu.", "Matching letters turn together.");
            if (!Current.Keepers) return T("Ťukni na kanál. Priveď vodu na každý ostrov.", "Tap a canal. Bring water to every island.");
            if (Current.ClosedGates > 0) return T("Šípka musí smerovať po prúde.", "The arrow must point downstream.");
            if (Current.Conflicts > 0) return T("Oddeľ vodu slnka od vody mesiaca.", "Keep sun and moon water separate.");
            if (Current.Lit == 2) return T("Doplň vodu do zvyšných kanálov.", "Fill the remaining canals.");
            if (Current.Pairs > 0) return T("Aj tu otočíš rovnaké písmená naraz.", "Matching flags still turn together.");
            if (Current.Gates > 0) return T("Voda tečie len v smere šípky.", "Water can only follow the arrow.");
            return T("Spoj slnko so slnkom, mesiac s mesiacom.", "Match sun with sun and moon with moon.");
        }

        private Rect LogBox => Centred(Mid,H*.5f,Mathf.Min(W-8,Compact ? 505 : 713),Mathf.Min(H-7,540));
        private Rect PageArea(float x,float y,float width,float height)
        {
            var r=LogBox;
            return At(r,x,y*r.height/540,width,height*r.height/540);
        }
        private Rect LogClose => PageArea(LogBox.width-74,26,49,49);
        private Rect MovieClose => Disc(W-Margin-29,Margin+28,56);
        private Rect MovieKey(int id)
        {
            float x=id==Play?Mid:id==Earlier?Mid-111:Mid+111;
            return Centred(x,H-48,96,88);
        }

        private static readonly int[] Choices = { Motion, Perspective, Large, Audio, Lang, Watch };
        private Rect BookAction(int id)
        {
            int k=System.Array.IndexOf(Choices,id);
            float width=(LogBox.width-67)/3;
            return PageArea(31+k%3*(width+2),312+(k/3)*75,width,70);
        }

        private int LogTarget(Vector2 p)
        {
            if (BookOpen)
            {
                if (LogClose.Contains(p)) return Book;
                if (Current.Keepers && Envelope.Contains(p)) return Mail;
                if (Current.Gardens && Envelope.Contains(p)) return Album;
                foreach (int id in Choices) if (BookAction(id).Contains(p)) return id;
                return None;
            }
            if (MovieClose.Contains(p)) return EndWatch;
            for (int i=Play; i<=Later; i++) if (MovieKey(i).Contains(p)) return i;
            return None;
        }
        private void CloseKey(int id,Rect rect) => PorcelainKey(id,rect,14);

        private string FieldNote(int line)
        {
            if (Current.Gardens)
            {
                if (line==0) return T("Otoč kvet o štvrť otáčky doprava.", "Turn a flower one quarter clockwise.");
                if (line==1) return T("Kanály vedľa neho sa točia opačne.", "It drives plain channels in reverse.");
                return Current.Level<6 ? T("Ostatné kvety a prameň stoja.", "Other flowers and the spring stay put.") :
                    T("Modrý kvet siaha do štyroch rohov.", "Blue petals drive the diagonals.");
            }
            if (!Current.Keepers)
            {
                if (line==0) return Current.Tide
                    ? T("Rovnaké písmená sa otočia spolu.", "Matching flags turn in pairs.")
                    : T("Voda tečie z modrého prameňa.", "Water starts at the blue spring.");
                if (line==1) return T("Spoj všetky kanály bez únikov.", "Fill every canal without a leak.");
                return T("Ostrovy s nitmi v rohoch sú pevné.", "Corner rivets mark fixed islands.");
            }
            if (line==0) return T("Každý prameň má svoj maják.", "Each spring feeds its own light.");
            if (line==1) return T("Ružové pásy značia zmiešanú vodu.", "Pink bands mean the currents mixed.");
            return Current.Gates>0 ? T("Šípka na hati ukazuje smer vody.", "Water must follow each gate arrow.")
                : T("Napoj aj poslednú odbočku.", "Fill every branch of both routes.");
        }

        private void Sheet(string title,string subtitle,int icon,int close)
        {
            Fill(new Rect(0,0,W,H),Dim);
            GUI.DrawTexture(Pixels(LogBox),paper);
            float w=LogBox.width;
            Art(icon,PageArea(35,33,48,46));
            Text(PageArea(88,26,w-166,35),title,25,Ink,Left,true);
            Text(PageArea(88,60,w-165,26),subtitle,15,Bay,Left);
            CloseKey(close,LogClose);
            Art(56,PageArea(34,77,w-68,24));
        }

        private void Setting(int id)
        {
            var box=Lift(id,BookAction(id));
            string name,state;
            bool active;
            switch(id)
            {
                case Motion: name=T("Pohyb","Motion"); active=!still; state=active?T("Plný","Full"):T("Vypnutý","Reduced"); break;
                case Perspective: name=T("Pohľad","View"); active=overhead; state=active?T("Zhora","Overhead"):T("Šikmý","Angled"); break;
                case Large: name=T("Písmo","Text"); active=largeType; state=active?T("Veľké","Large"):T("Bežné","Regular"); break;
                case Audio: name=T("Zvuk","Sound"); active=!muted; state=active?T("Hrá","On"):T("Ticho","Off"); break;
                case Lang: name=T("Jazyk","Language"); active=slovak; state=T("SK","EN"); break;
                default: name=T("Záznam","Replay"); active=voyage.CanWatch; state=active?T("Prehrať","Watch"):T("Prázdny","Empty"); break;
            }
            string key=id==Motion?"V":id==Perspective?"C":id==Large?"G":id==Audio?"M":id==Lang?"F":"P";
            if (!Compact) name+="  ·  "+key;
            float x=box.center.x;
            Text(Centred(x,box.y+13,box.width-5,24),name,15,Bay);
            var choice=Centred(x,box.y+box.height*.689f,box.width,box.height*.76f);
            Art(Held(id)||hovering==id&&Enabled(id)?36:active?60:32,choice);
            bool dark=active && hovering!=id && !Held(id);
            Text(Centred(x,choice.center.y,box.width*.719f,28),state,16,dark?Paper:Ink);
        }

        private void ShowBook()
        {
            Sheet(T("Lodný denník","Ship’s log"),Journey(Page)+"   /   "+Ordinal(Current.Level)+"   "+IslandName(Current.Level),11,Book);
            float w=LogBox.width;
            if (!Compact)
            {
                Art(24+(int)Page,PageArea(33,94,117,105));
                if (Current.Keepers)
                {
                    LightMark(LogBox.x+83,LogBox.y+138,Canals.Sun,false,false);
                    LightMark(LogBox.x+109,LogBox.y+138,Canals.Moon,false,false);
                }
                else Art(Current.Gardens?31:Current.Tide?50:29,PageArea(72,123,44,43));
            }
            float left=Compact?41:158;
            for (int i=0; i<3; i++)
            {
                Dot(LogBox.x+left+1,PageArea(0,96+i*26,1,25).center.y,2.1f,i==0?Rust:Lagoon);
                Text(PageArea(left+10,96+i*26,w-left-47,26),FieldNote(i),17,Ink,Left);
            }
            Text(PageArea(36,179,w-73,26),T("Pečate","Seals")+"  ·  "+voyage.Complete(Page)+"/12",15,Rust,Left);
            Text(PageArea(38,179,w-76,26),T("Rekord ","Best ")+BestText(Current.Level),15,Bay,Right);
            var marks=voyage.Awards(Page,Current.Level);
            float cell=(w-62)/3;
            for (int j=0; j<3; j++)
            {
                bool got=(marks&(Voyage.Seal)(1<<j))!=0;
                var r=PageArea(31+cell*j,206,cell,45);
                Art(got?48:22,Disc(r.x+15,r.center.y,29));
                string caption=j==0?T("Hotovo","Clear"):j==1?T("Bez rád","No hints"):T("Cieľ ","Par ")+Current.Par;
                Text(At(r,32,1,cell-34,r.height-2),caption,15,got?Rust:Ink,Left);
            }
            if (Current.Keepers) MailButton(Mail,Best(Current.Level)>0);
            else if (Current.Gardens)
            {
                RibbonKey(Album,Envelope,T("Herbár  ·  ","Herbarium  ·  ")+voyage.Complete(Page)+"/12",true);
                Botanical(Best(Current.Level)>0 ? Current.Level : 14,Disc(Envelope.x+Envelope.width*.216f,Envelope.center.y,35));
            }
            else
            {
                Art(56,PageArea(36,240,w-72,22));
                Text(PageArea(31,259,w-62,25),T("Prvá rada označí ťah. Druhá ho ukáže.", "One hint marks a move. A second previews it."),15,Ink);
                Text(PageArea(31,282,w-62,24),T("Ťukni na kanál alebo použi šípky a Enter.", "Tap a canal or use arrows and Enter."),15,Bay);
            }
            foreach (int id in Choices) Setting(id);
            string captionLine=Compact ? T("Nastavenia platia aj pri ďalšom spustení.", "Your settings apply on the next visit.") :
                T("H   rada     Z   späť     R   odznova     L   mapa     Esc   zavrieť", "H   hint     Z   undo     R   reset     L   chart     Esc   close");
            Text(PageArea(38,455,w-76,31),captionLine,15,Bay);
        }

        private void ShowPlayback()
        {
            float width=Mathf.Min(508,W-118);
            var r=Centred(Mid-12,44,width,78);
            Art(32,r);
            Text(Centred(r.center.x,r.y+25,width*.78f,29),
                T("Záznam  ·  ","Replay  ·  ")+IslandName(Current.Level),18,Ink,TextAnchor.MiddleCenter,true);
            float length=width*.49f;
            float first=r.x+width*.141f;
            int ticks=Mathf.Min(playback.Length,21);
            for (int i=0; i<ticks; ++i)
            {
                float offset=(i+.5f)*length/ticks;
                Dot(first+offset,r.y+50,Mathf.Min(3.21f,length/ticks*.346f),
                    (float)i/ticks < (float)Current.Turns/playback.Length ? Rust : Muted);
            }
            Text(Centred(r.x+width*.762f,r.y+49,width*.23f,28),Current.Turns+" / "+playback.Length,15,Bay);
            CloseKey(EndWatch,MovieClose);
            for (int id=Play; id<=Later; id++)
            {
                var key=MovieKey(id);
                bool main=id==Play;
                PorcelainKey(id,Disc(key.center.x,H-56,main?70:56),main?(automatic?19:18):id==Earlier?16:17,main);
                string title=main ? automatic ? T("Pauza","Pause") : playback.AtEnd ? T("Znova","Again") :
                    T("Prehrať","Play") : id==Earlier ? T("Späť","Back") : T("Ďalej","Next");
                Text(Centred(key.center.x,H-13,key.width,26),title,16,Paper,TextAnchor.MiddleCenter,false,true);
            }
        }

        private float Actions => Mathf.Min(408,W*.94f-107);
        private Rect NextBox => new Rect(Mid-Actions*.5f,H-65,Actions*.665f,58);
        private Rect WatchBox => new Rect(NextBox.xMax,H-65,Actions*.335f,58);
        private void ShowVictory()
        {
            bool full=voyage.Complete(Page)==Canals.LevelCount;
            bool mastery=voyage.Awards(Page,Current.Level)==AllSeals;
            string title=Current.Gardens ? T("Záhrada rozkvitla!", "The garden blooms!") :
                Current.Keepers ? T("Oba majáky svietia!", "Both beacons are lit!") :
                T("Všetky kanály tečú!", "Every canal is flowing!");
            if (full) title=T("Plavba dokončená!","Voyage complete!");
            float w=Mathf.Min(W-15,582);
            var edge=Centred(Mid,H-132,w,97);
            Art(32,edge);
            if (Current.Gardens) Botanical(Current.Level,Disc(edge.x+w*.161f,H-137,47));
            else Art(mastery?48:21,Disc(edge.x+w*.161f,H-137,42));
            Text(Centred(Mid+w*.041f,H-149,w*.667f,35),title,Compact?21:24,Ink,TextAnchor.MiddleCenter,true);
            string text=Current.Gardens ? T("V herbári  ·  ","Collected  ·  ")+FlowerName(Current.Level) :
                Current.Keepers ? Letter : mastery ? T("Zlatá pečať za všetky tri úlohy.", "Gold seal for all three goals.") :
                T("V denníku nájdeš svoje pečate.", "See your seals in the ship’s log.");
            Text(Centred(Mid+w*.041f,H-121,w*.694f,25),text,15,Bay);
            string summary=T("Ťahy ","Turns ")+Current.Turns+T("    ·    Rekord ","    ·    Best ")+Best(Current.Level)+T("    ·    Cieľ ","    ·    Par ")+Current.Par;
            Text(Centred(Mid,H-79,w*.94f,31),summary,17,Paper,TextAnchor.MiddleCenter,false,true);
            int next=voyage.Unfinished(Page,Current.Level+1);
            string destination=next>=0 ? (Compact?T("Ďalej","Next"):T("Ďalej  ·  ","Next  ·  ")+IslandName(next)) :
                Current.Keepers ? T("Mirina pošta","Mira’s mail") : Current.Gardens ? T("Herbár","Herbarium") :
                T("Ďalšia plavba","Next voyage");
            RibbonKey(Next,NextBox,destination,true,18);
            RibbonKey(Watch,WatchBox,T("Záznam","Replay"),false,17);
        }
    }
}
