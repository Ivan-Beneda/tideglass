using UnityEngine;

namespace Tideglass
{
    // One fictional specimen per cleared water garden. The same record used
    // for the level controls the collection. Starting again never removes it.
    public sealed partial class Tidegame
    {
        private static readonly string[] Flowers = {
            "Shore poppy", "Citrus star", "Coral clover", "Blue flax", "Copper rose", "Potter’s lily",
            "Star iris", "Quay orchid", "Lemon flower", "Waterfall bell", "Sea anemone", "Tidal lotus"
        };
        private static readonly string[] Kvety = {
            "Pobrežný mak", "Citrusová hviezda", "Korálová ďatelina", "Modrý ľan", "Medená ruža", "Hrnčiarova ľalia",
            "Hviezdny kosatec", "Prístavná orchidea", "Citrónový kvet", "Zvonček kaskád", "Morská sasanka", "Prílivový lotos"
        };
        private static readonly string[] Pages = {
            "One drop caught in the first red cup.", "Wind from the mill carried the pollen inland.",
            "A bee landed on the third petal and the lock clicked.", "Threads of blue run along the old stone bed.",
            "Salt left a green rim on the copper petals.", "The potter fired one more cup for the rain.",
            "The wind changed. A corner of the garden woke up.", "A bud opened on the post boat’s mooring rope.",
            "Lemon leaves scented the water at every bend.", "Each falling drop rang a different bell.",
            "Small fish sheltered in the orange folds.", "Mira folded the last drawing into her letter home."
        };
        private static readonly string[] Zapisky = {
            "V prvom červenom kalichu zostala kvapka.", "Vietor od mlyna rozniesol peľ do údolia.",
            "Včela sadla na tretí lupeň a hať cvakla.", "Kamenným korytom sa tiahnu modré vlákna.",
            "Soľ nechala na medených lupienkoch zelený lem.", "Hrnčiar vypálil ďalšiu misku na dážď.",
            "Vietor sa obrátil. Prebudil sa kút záhrady.", "Púčik sa otvoril na lane poštovej lode.",
            "Lístky citrónovníka prevoňali celý potok.", "Každá kvapka rozozvučala iný zvonček.",
            "V oranžových záhyboch sa ukryli rybky.", "Mira vložila poslednú kresbu do listu domov."
        };
        private Texture2D flora;
        private const int Album = 80, Specimen = 81;
        public bool AlbumOpen { get; private set; }
        public int AlbumFocus { get; private set; }
        private string FlowerName(int i) => (slovak ? Kvety : Flowers)[i];
        private string GardenNote(int i) => Best(i)>0 ? (slovak ? Zapisky : Pages)[i] :
            T("Zaveď vodu do záhrady a doplň kresbu.", "Water this garden to finish the drawing.");
        private void Botanical(int cell, Rect r)
        {
            var uv=new Rect(cell%4*.25f,1-(1+cell/4)*.25f,.25f,.25f);
            GUI.DrawTextureWithTexCoords(Pixels(r),flora,uv,true);
        }

        public void ToggleAlbum()
        {
            if (Watching || ChartOpen || !Current.Gardens) return;
            if (!BookOpen) ToggleBook();
            AlbumOpen=!AlbumOpen;
            if (AlbumOpen) AlbumFocus=Current.Level;
            tapArmed=hovering=None;
            if (!muted) sound.PlayOneShot(rattle,.57f);
        }
        public void MoveAlbum(int dir)
        {
            if (!AlbumOpen) return;
            int x=AlbumFocus%4, y=AlbumFocus/4;
            if (dir==1 || dir==3) x=(x+(dir==1?1:3))%4;
            else y=(y+(dir==2?1:2))%3;
            AlbumFocus=y*4+x;
            tapArmed=hovering=None;
        }
        private void OpenGarden()
        {
            int i=AlbumFocus;
            ToggleBook();
            SailTo(i);
        }
        private Rect FlowerBox(int i)
        {
            float w=(LogBox.width-68)/4;
            return PageArea(34+(i%4)*w,95+(i/4)*80,w,78);
        }
        private Rect VisitFlower => PageArea(LogBox.width*.17f,426,LogBox.width*.66f,57);
        private int AlbumTarget(Vector2 p)
        {
            if (LogClose.Contains(p)) return Album;
            if (VisitFlower.Contains(p)) return Next;
            for (int i=0; i<Canals.LevelCount; ++i) if (FlowerBox(i).Contains(p)) return Specimen+i;
            return None;
        }
        private void ShowAlbum()
        {
            Sheet(T("Herbár","Herbarium"),
                T("Kresby z ciest   ","Field drawings   ")+voyage.Complete(Page)+"/12",11,Album);
            int focus=AlbumFocus;
            for (int i=0; i<Canals.LevelCount; i++)
            {
                var cell=Lift(Specimen+i,FlowerBox(i));
                bool chosen=i==focus;
                float side=Mathf.Min(cell.width*.77f,cell.height*.77f);
                var r=Disc(cell.center.x,cell.y+cell.height*.418f,side);
                if (chosen) Art(5,Pad(r,-4));
                Botanical(Best(i)>0?i:14,r);
                Text(At(cell,3,cell.height*.73f,cell.width-6,cell.height*.29f),
                    Ordinal(i),14,chosen?Rust:Bay);
            }
            float w=LogBox.width;
            Art(56,PageArea(34,331,w-68,24));
            string sample=Best(focus)>0 ? FlowerName(focus) : T("Nedokončená kresba","Unfinished drawing");
            Text(PageArea(35,350,w-70,36),sample,23,Ink,TextAnchor.MiddleCenter,true);
            Text(PageArea(39,390,w-78,26),GardenNote(focus),15,Bay);
            RibbonKey(Next,VisitFlower,IslandName(focus),true);
        }

        private void FocusArrow()
        {
            if (Watching || Current.Solved) return;
            int focus=hint ? selected : Current.CanTurn(hovering-Water) ? hovering-Water : selected;
            if (!Current.CanTurn(focus)) return;
            var point=Units(islands.FocusPosition(focus));
            float d=Current.Size>=5 ? 24 : 30;
            if (Compact && Current.Size>=5) d=20;
            if (!still && hint) point.y+=Mathf.Sin(Time.unscaledTime*3.1f)*1.5f;
            Botanical(12,Disc(point.x,point.y,d));
        }
    }
}
