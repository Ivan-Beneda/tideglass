using System.Text;
using System.Runtime.InteropServices;

namespace Tideglass
{
    // A semantic summary for the web shell. Only changes to keyboard focus,
    // settings or the actual board produce an announcement. No timer spam.
    public sealed partial class Tidegame
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void TideglassAnnounce(string message, int slovak);
        [DllImport("__Internal")] private static extern int TideglassPrefersLessMotion();
        private Canals announced;
        private int lastFlags = -1, lastFocus = -1, lastTurns = -1;
        private float lastTip;

        private void ReportChanges()
        {
            int flags = (int)Page | (ChartOpen ? 4 : 0) | (Watching ? 8 : 0) | (BookOpen ? 16 : 0) |
                (still ? 32 : 0) | (slovak ? 64 : 0) | (muted ? 128 : 0) | (automatic ? 256 : 0) |
                (hint ? 512 : 0) | (overhead ? 1024 : 0);
            if (MailOpen) flags |= 2048;
            if (Forecasting) flags |= 4096;
            if (largeType) flags |= 8192;
            if (AlbumOpen) flags |= 16384;
            int focus = AlbumOpen ? AlbumFocus : MailOpen ? Delivery : ChartOpen ? ChartFocus : selected;
            if (Current == announced && lastFlags == flags && lastFocus == focus &&
                lastTurns == Current.Turns && lastTip == tipEnd) return;
            announced = Current;
            lastFlags = flags;
            lastFocus = focus;
            lastTurns = Current.Turns;
            lastTip = tipEnd;
            TideglassAnnounce(Description(), slovak ? 1 : 0);
        }
#endif

        public string Description()
        {
            int level = AlbumOpen ? AlbumFocus : MailOpen ? Delivery : ChartOpen ? ChartFocus : Current.Level;
            var summary = new StringBuilder(240);
            summary.Append(Journey(Page)).Append(". ").Append(Ordinal(level)).Append(". ")
                .Append(IslandName(level)).Append(". ");
            if (ChartOpen)
            {
                summary.Append(T("Mapa. Šípky vyberú ostrov. T prepne plavbu, Enter spustí hru.",
                    "Chart. Arrow keys select an island. T switches voyages, Enter plays."));
                if (Best(level) > 0) summary.Append(T(" Rekord "," Best ")).Append(Best(level)).Append('.');
                return summary.ToString();
            }
            if (AlbumOpen)
            {
                summary.Append(T("Herbár. ","Herbarium. "));
                if (Best(level)>0) summary.Append(FlowerName(level)).Append(". ");
                summary.Append(GardenNote(level)).Append(T(" Kresby "," Drawings "))
                    .Append(voyage.Complete(Page)).Append(T(" z 12. Šípky vyberú kresbu. Enter otvorí záhradu.",
                    " of 12. Arrows select a drawing. Enter visits the garden."));
                return summary.ToString();
            }
            if (MailOpen)
            {
                summary.Append(T("Mirina pošta. ", "Mira’s mail. ")).Append(ChapterTitle(mailChapter)).Append(". ")
                    .Append(DeliveryText(level)).Append(' ').Append(T("Doručené ", "Delivered "))
                    .Append(voyage.Complete(Page)).Append(T(" z 12. Šípky zmenia list. Enter otvorí ostrov.",
                    " of 12. Arrows select a letter. Enter visits the island."));
                return summary.ToString();
            }
            if (BookOpen)
            {
                summary.Append(T("Lodný denník. ", "Ship’s log. "));
                for (int i = 0; i < 3; i++) summary.Append(FieldNote(i)).Append(' ');
                if (Current.Keepers)
                {
                    if (Best(level) > 0) summary.Append(Letter).Append(' ');
                    summary.Append(T("A otvorí poštu. ", "A opens mail. "));
                }
                if (Current.Gardens) summary.Append(T("A otvorí herbár. ","A opens the herbarium. "));
                summary.Append(T("Cieľ ", "Par ")).Append(Current.Par).Append(". ");
                if (Best(level) > 0) summary.Append(T("Rekord ", "Best ")).Append(Best(level)).Append(". ");
                summary.Append(T("V zmení pohyb. C zmení pohľad. G zmení písmo. M zmení zvuk. F zmení jazyk. P prehrá ťahy. Esc zavrie knihu. ",
                    "V toggles motion. C changes view. G changes text size. M toggles sound. F switches language. P replays moves. Escape closes the book. "));
            }
            else if (Watching)
            {
                summary.Append(T("Záznam. ", "Replay. ")).Append(Current.Turns).Append(T(" z ", " of "))
                    .Append(playback.Length).Append(". ").Append(automatic ? T("Hrá sa. ", "Playing. ") :
                        T("Pozastavené. ", "Paused. ")).Append(T("Šípky vľavo a vpravo po krokoch, Esc späť. ",
                        "Left and right step through moves, Escape returns. "));
            }
            else
            {
                if (Current.Solved)
                {
                    summary.Append(T("Hotovo. ", "Solved. "));
                    if (Current.Keepers) summary.Append(Letter).Append(' ');
                    if (Current.Gardens) summary.Append(FlowerName(level)).Append(". ");
                    summary.Append(T("Enter pokračuje. P prehrá ťahy. ", "Enter continues. P replays moves. "));
                }
                else
                {
                    if (Forecasting)
                    {
                        summary.Append(T("Skúška. Voda po ťahu ","Preview. Flow after this turn ")).Append(Shown.Connected)
                            .Append(T(" z "," of ")).Append(Shown.Ports.Length).Append(". ");
                        if (Shown.Solved) summary.Append(T("Ostrov bude hotový. ","The island will be complete. "));
                        summary.Append(T("Enter potvrdí. Esc zruší. ","Enter applies. Escape cancels. "));
                    }
                    else if (UnityEngine.Time.unscaledTime < tipEnd && (!hint || note != HintText))
                        summary.Append(note).Append(' ');
                    else if (hint) summary.Append(HintText).Append(T(" H na skúšku. "," H to preview. "));
                    else if (selected < 0 || Current.Conflicts > 0) summary.Append(Guidance()).Append(' ');
                    if (selected >= 0) DescribeCell(summary, selected);
                }
                summary.Append(T("Voda ", "Flow ")).Append(Current.Connected)
                    .Append(T(" z ", " of ")).Append(Current.Ports.Length).Append(T(". Ťahy ", ". Turns "))
                    .Append(Current.Turns).Append(". ");
                if (Current.Keepers) summary.Append(T("Majáky ", "Beacons ")).Append(Current.Lit).Append("/2. ");
            }
            summary.Append(largeType?T("Veľké písmo. ","Large type. "):T("Bežné písmo. ","Regular type. "));
            summary.Append(muted ? T("Zvuk vypnutý. ", "Sound off. ") : T("Zvuk zapnutý. ", "Sound on. "));
            summary.Append(still ? T("Pohyb vypnutý. ", "Motion off. ") : T("Pohyb zapnutý. ", "Motion on. "));
            summary.Append(overhead ? T("Pohľad zhora.", "Overhead view.") : T("Šikmý pohľad.", "Angled view."));
            return summary.ToString();
        }

        private string Direction(int d) => d switch {
            0 => T("sever","north"), 1 => T("východ","east"),
            2 => T("juh","south"), _ => T("západ","west")
        };
        private void DescribeCell(StringBuilder summary, int cell)
        {
            summary.Append((char)('A' + cell % Current.Size)).Append(1 + cell / Current.Size).Append(". ");
            if (Current.Gardens)
            {
                int flower=Current.Flower(cell);
                if (flower!=0)
                {
                    summary.Append(flower==1 ? T("Červený kvet. Otočí do strán ","Red flower. Drives the sides ") :
                        T("Modrý kvet. Otočí šikmo ","Blue flower. Drives diagonals "));
                    for (int d=0; d<4; d++)
                    {
                        int neighbour=Current.Follower(cell,d);
                        if (neighbour<0) continue;
                        summary.Append((char)('A'+neighbour%Current.Size)).Append(1+neighbour/Current.Size).Append(". ");
                    }
                }
                else
                {
                    int driver=Current.Driver(cell);
                    if (driver<0) summary.Append(T("Pevný ostrov. ","Fixed. "));
                    else summary.Append(T("Poháňa ho kvet ","Driven by flower "))
                        .Append((char)('A'+driver%Current.Size)).Append(1+driver/Current.Size).Append(". ");
                }
            }
            else if (Current.Fixed[cell]) summary.Append(T("Pevný ostrov. ", "Fixed. "));
            if (Current.Signal(cell) > 0)
                summary.Append(T("Dvojica ", "Pair ")).Append(SignalNames[Current.Signal(cell)]).Append(". ");
            if (Current.Keepers)
            {
                int landmark = Current.Beacon[cell] | Current.Spring[cell];
                if (landmark != 0)
                {
                    summary.Append(Current.Beacon[cell] != 0 ? T("Maják ", "Beacon ") : T("Prameň ", "Spring "));
                    summary.Append(landmark == Canals.Sun ? T("slnko. ", "sun. ") : T("mesiac. ", "moon. "));
                }
                if (Current.Blocked[cell]) summary.Append(T("Stavidlo je zatvorené. ", "Gate blocked. "));
                for (int d = 0; d < 4; d++)
                    if (Current.Inlet[cell] == 1 << d)
                        summary.Append(T("Vstup ", "Inlet ")).Append(Direction(d)).Append(". ");
                if (Current.Wet[cell]) summary.Append(Current.Currents[cell] == Canals.Mixed ?
                    T("Zmiešaná voda. ", "Mixed water. ") : Current.Currents[cell] == Canals.Sun ?
                    T("Slnečný prúd. ", "Sun current. ") : T("Mesačný prúd. ", "Moon current. "));
            }
            if (!Current.Wet[cell]) summary.Append(T("Bez vody. ", "Dry. "));
            else if (!Current.Keepers) summary.Append(T("Pod vodou. ", "Flowing. "));
            summary.Append(T("Kanál", "Channel"));
            for (int d = 0; d < 4; d++) if ((Current.Ports[cell] & (1 << d)) != 0)
                summary.Append(' ').Append(Direction(d));
            summary.Append(". ");
        }
    }
}
