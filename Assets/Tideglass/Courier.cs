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

        private Rect Envelope => PageArea(27,250,LogBox.width-54,59);
        private Rect MailArrow(int id) => PageArea(id==PrevLetter?32:LogBox.width-82,97,50,51);
        private Rect MailRow(int i) => PageArea(34,159+i*87,LogBox.width-68,81);
        private int MailTarget(Vector2 p)
        {
            if (LogClose.Contains(p)) return Mail;
            if (MailArrow(PrevLetter).Contains(p)) return PrevLetter;
            if (MailArrow(NextLetter).Contains(p)) return NextLetter;
            for (int j=0; j<3; j++) if (MailRow(j).Contains(p)) return LetterRow+j;
            return None;
        }
        private void MailButton(int id,bool done)
        {
            var r=Lift(id,Envelope);
            Art(hovering==id || done?36:32,r);
            Art(28,Disc(r.x+r.width*.191f,r.center.y,29));
            string label=T("Mirina pošta","Mira’s mail")+"   ·   "+voyage.Complete(Page)+"/12";
            Text(Centred(r.center.x+r.width*.066f,r.center.y,r.width*.616f,32),label,17,Ink);
        }
        private void ShowMail()
        {
            string delivery=T("Doručené","Delivered")+"  "+voyage.Complete(Page)+"/12";
            Sheet(T("Mirina pošta","Mira’s mail"),delivery,28,Mail);
            PorcelainKey(PrevLetter,MailArrow(PrevLetter),16);
            PorcelainKey(NextLetter,MailArrow(NextLetter),17);
            float w=LogBox.width;
            int progress=voyage.ChapterProgress(mailChapter);
            Text(PageArea(88,93,w-176,32),ChapterTitle(mailChapter),20,Ink,TextAnchor.MiddleCenter,true);
            Text(PageArea(83,122,w-166,25),T("Kapitola ","Chapter ")+(mailChapter+1)+"/4   ·   "+progress+"/3",15,Bay);
            for (int j=0; j<3; j++)
            {
                int i=3*mailChapter+j, id=LetterRow+j;
                var cell=Lift(id,MailRow(j));
                bool selected=mailRow==j || hovering==id;
                bool done=Best(i)>0;
                if (selected) Art(60,At(cell,-5,-10,cell.width+10,cell.height+22));
                else Art(56,At(cell,3,cell.height-9,cell.width-6,19));
                int inset=Compact?21:34;
                float mid=cell.y+cell.height*.362f;
                if (done) Art(48,Disc(cell.x+inset+14,mid,32));
                else Text(At(cell,inset,cell.height*.157f,31,cell.height*.423f),Ordinal(i),16,selected?Accent:Rust);
                Text(At(cell,inset+36,cell.height*.144f,cell.width-2*inset-68,cell.height*.438f),
                    IslandName(i),19,selected?Paper:Ink,Left,true);
                string body=DeliveryText(i);
                Text(At(cell,inset+2,cell.height*.481f,cell.width-2*inset-5,cell.height*.35f),body,16,selected?Paper:Bay,Left);
                if (selected) Art(50,Disc(cell.xMax-inset-19,mid,31));
                else Art(17,Disc(cell.xMax-inset-15,mid,18));
            }
            bool home=voyage.Complete(Page)==Canals.LevelCount;
            string reward=home?T("Mira je doma. Všetky štyri vlajky vejú!","Mira is home. All four flags are flying!") :
                progress==3 ? T("V prístave veje nová vlajka.","Your pennant flies in the harbour.") :
                T("Za tri listy získaš prístavnú vlajku.","Three letters raise a harbour pennant.");
            Text(PageArea(35,426,w-70,33),reward,17,Rust,TextAnchor.MiddleCenter,true);
            Text(PageArea(33,461,w-66,28),Compact ? T("Vyber list a vyplávaj.","Pick a letter to sail.") :
                T("Šípky   výber      Enter   hrať      Esc   denník","Arrows   choose      Enter   play      Esc   log"),15,Bay);
        }
    }
}
