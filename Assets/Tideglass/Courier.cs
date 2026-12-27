using UnityEngine;

namespace Tideglass
{
    // A letter is delivered when a bay is lit. Completing a three-stop leg
    // raises its pennant at the harbour. The record for a level is enough to
    // recover a delivered letter, including after a restart.
    public sealed partial class Tidegame
    {
        private int mailChapter, mailRow;
        public bool MailOpen { get; private set; }
        public int Delivery => mailChapter * 3 + mailRow;
        private static readonly string[] Tasks = {
            "Light a pair of lanterns for the boat.", "Find a sheltered channel for the mail.",
            "Unravel the lines at the pilot station.", "Reverse the gate above the tide mill.",
            "Separate the two streams by the yard.", "Take a gate through the bend.",
            "Turn both signal flags at once.", "Bring clean water to the salt market.",
            "Light the beacon above the oil store.", "Read gates and flags together.",
            "Send the signal to the breakwater.", "Open the ten gates to Mira’s home."
        };
        private static readonly string[] Ulohy = {
            "Zažni oba lampáše pre poštovú loď.", "Nájdi pre poštu cestu v závetrí.",
            "Rozmotaj laná pri stanici lodivoda.", "Otoč stavidlo nad prílivovým mlynom.",
            "Oddeľ prúdy v lodenici.", "Otoč stavidlo v zákrute.",
            "Otoč obe vlajky naraz.", "Priveď čistú vodu na soľný trh.",
            "Rozsvieť maják pri sklade oleja.", "Sleduj stavidlá aj vlajky.",
            "Pošli signál k ochrannej hrádzi.", "Otvor desať hatí na ceste k Mire."
        };
        private string DeliveryText(int level) => Best(level) > 0
            ? (slovak ? Listy : Letters)[level] : (slovak ? Ulohy : Tasks)[level];
        private string ChapterTitle(int chapter) => chapter switch
        {
            0 => T("Poštová loď", "The post boat"),
            1 => T("Mlyny pri hati", "Tide mills"),
            2 => T("Pobrežie vlajok", "Signal coast"),
            _ => T("Cesta domov", "Homeward")
        };

        public void ToggleMail()
        {
            if (Watching || ChartOpen || !Current.Keepers) return;
            if (!BookOpen) ToggleBook();
            MailOpen = !MailOpen;
            if (MailOpen) { mailChapter = Current.Level / 3; mailRow = Current.Level % 3; }
            tapArmed = hovering = None;
            if (!muted) sound.PlayOneShot(rattle,.6f);
        }
        public void MoveMail(int dir)
        {
            if (!MailOpen) return;
            if (dir == 1 || dir == 3) mailChapter = (mailChapter + (dir == 1 ? 1 : 3)) % 4;
            if (dir == 0 || dir == 2) mailRow = (mailRow + (dir == 0 ? 2 : 1)) % 3;
            tapArmed = hovering = None;
            if (!muted) sound.PlayOneShot(click,.38f);
        }
        public void OpenDelivery(int row)
        {
            if (!MailOpen || row < 0 || row > 2) return;
            int destination = mailChapter * 3 + row;
            ToggleBook();
            SailTo(destination);
        }
        private Rect Envelope => At(LogBox,15,202,LogBox.width-30,46);
        private Rect MailArrow(int id) => At(LogBox,id == PrevLetter ? 17 : LogBox.width-63,69,46,46);
        private Rect MailRow(int i) => At(LogBox,17,127+i*84,LogBox.width-34,76);
        private int MailTarget(Vector2 p)
        {
            if (LogClose.Contains(p)) return Mail;
            if (MailArrow(PrevLetter).Contains(p)) return PrevLetter;
            if (MailArrow(NextLetter).Contains(p)) return NextLetter;
            for (int j = 0; j < 3; j++) if (MailRow(j).Contains(p)) return LetterRow + j;
            return None;
        }
        private void Stitch(float x, float y, float side, Color ink)
        {
            Stroke(x - 3*side,y - 6,6*side,6,2.4f,ink);
            Stroke(x - 3*side,y + 6,6*side,-6,2.4f,ink);
        }
        private void MailButton(int id, bool done)
        {
            var r = Envelope;
            var tone = Held(id) ? Pressed : hovering == id ? Accent : done ? Sea : Muted;
            Fill(r,tone,7);
            float x = r.x + 25, y = r.center.y;
            Fill(new Rect(x-12,y-8,24,16),Ink,2);
            Stroke(x-10,y-6,10,7,1.8f,tone); Stroke(x+10,y-6,-10,7,1.8f,tone);
            string label = T("Mirina pošta","Mira’s mail")+"   ·   "+voyage.Complete(Page)+"/12";
            Text(At(r,47,0,r.width-79,r.height),label,16,Ink,Left);
            Stitch(r.xMax-21,y,1,Ink);
        }
        private void ShowMail()
        {
            Fill(new Rect(0,0,W,H),Dim);
            var r = LogBox;
            Plaque(r,Deep,17);
            Flag(r.x+30,r.y+33,Accent);
            Text(At(r,52,10,r.width-116,26),T("Mirina pošta","Mira’s mail"),21,Paper,Left);
            string delivery = T("Doručené","Delivered")+"  "+voyage.Complete(Page)+"/12";
            Text(At(r,52,33,r.width-116,21),delivery,14,Sea,Left);
            CloseKey(Mail,LogClose);
            for (int id = PrevLetter; id <= NextLetter; id++)
            {
                var arrow = MailArrow(id);
                if (Held(id)) arrow.y += 2;
                Plaque(arrow,Surface(id),8);
                Stitch(arrow.center.x,arrow.center.y,id == PrevLetter ? -1 : 1,Paper);
            }
            int progress = voyage.ChapterProgress(mailChapter);
            Text(At(r,68,67,r.width-136,26),ChapterTitle(mailChapter),18,Paper);
            Text(At(r,68,90,r.width-136,21),T("Kapitola ","Chapter ")+(mailChapter+1)+"/4   ·   "+progress+"/3",14,Sea);
            for (int j = 0; j < 3; j++)
            {
                int level = 3 * mailChapter + j, id = LetterRow + j;
                var cell = MailRow(j);
                if (Held(id)) cell.y += 2;
                bool current = mailRow == j;
                bool done = Best(level) > 0;
                var fill = Held(id) ? Pressed : current ? Accent : hovering == id ? Paper : done ? Paper : Bay;
                var ink = fill == Bay ? Paper : Ink;
                Fill(cell,fill,9);
                float mid = cell.y + 24;
                if (done) SealMark(cell.x+21,mid);
                else Text(At(cell,5,10,32,28),Ordinal(level),14,ink);
                Text(At(cell,41,10,cell.width-72,28),IslandName(level),17,ink,Left);
                Stitch(cell.xMax-21,mid,1,ink);
                Text(At(cell,12,39,cell.width-24,28),DeliveryText(level),15,ink,Left,false);
            }
            bool home = voyage.Complete(Page) == 12;
            string reward = home ? T("Mira je doma. Všetky štyri vlajky vejú!", "Mira is home. All four flags are flying!") :
                progress == 3 ? T("V prístave veje nová vlajka.", "Your pennant flies in the harbour.") :
                T("Za tri listy získaš prístavnú vlajku.", "Three letters raise a harbour pennant.");
            Text(At(r,13,384,r.width-26,28),reward,15,home || progress == 3 ? Accent : Sea);
            Text(At(r,13,415,r.width-26,24),Compact ? T("Vyber list a vyplávaj.", "Pick a letter to sail.") :
                T("Šípky  výber     Enter  hrať     Esc  denník", "Arrows  choose     Enter  play     Esc  log"),14,Muted);
        }
    }
}
