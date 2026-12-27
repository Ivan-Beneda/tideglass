using UnityEngine;

namespace Tideglass
{
    // All four charts are open from the start. The tiny watercourses come
    // from the actual board, including its current rotation and wet branches.
    public sealed partial class Tidegame
    {
        private static readonly string[] GardenNames = {
            "First petal", "Two wheels", "Clover", "Rills", "Cedar mill", "The potter",
            "Four corners", "Orchid court", "Orange grove", "Cascade", "Irrigation day", "Tidal garden"
        };
        private static readonly string[] Zahrady = {
            "Prvý lupeň", "Dve kolesá", "Ďatelina", "Potôčiky", "Cédrový mlyn", "Hrnčiar",
            "Štyri rohy", "Dvor orchideí", "Pomarančový háj", "Kaskáda", "Deň závlahy", "Záhrada prílivu"
        };

        private string IslandName(int i) => Page == SeaChart.Gardens ? (slovak ? Zahrady[i] : GardenNames[i]) :
            Page == SeaChart.Keepers ? (slovak ? KeeperSlovak[i] : KeeperNames[i]) : TidePage
            ? (slovak ? TideSlovak[i] : TideNames[i]) : (slovak ? Slovak[i] : Names[i]);
        private string Journey(SeaChart page) => page == SeaChart.Gardens ? T("Záhrady","Gardens") :
            page == SeaChart.Keepers ? T("Strážcovia","Keepers") :
            page == SeaChart.HighTide ? T("Príliv","High tide") : T("Ostrovy","Islands");
        private static string Ordinal(int i) => (i+1).ToString("00");
        private int Best(int i) => voyage.Best(Page,i);
        private string BestText(int i) => Best(i)>0 ? Best(i).ToString() : "–";

        private readonly Texture2D[] stamps = new Texture2D[Canals.LevelCount];
        private void UpdateStamps()
        {
            for (int i=0; i<stamps.Length; i++)
            {
                Canals board = voyage.Peek(i) ?? new Canals(i,Page);
                const int pitch=24;
                int size = pitch*board.Size;
                if (!stamps[i])
                {
                    stamps[i]=new Texture2D(size,size,TextureFormat.RGBA32,false)
                    {
                        name="Chart "+Ordinal(i),filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp
                    };
                }
                var pixels = new Color32[size*size];
                for (int p=0; p<pixels.Length; ++p)
                {
                    int x=p%size, y=size-1-p/size, tile=y/pitch*board.Size+x/pitch;
                    int u=x%pitch, v=y%pitch, mask=board.Ports[tile];
                    float tx=(u+.5f)*2/pitch-1, ty=(v+.5f)*2/pitch-1;
                    float line;
                    if (mask==3 || mask==6 || mask==9 || mask==12)
                    {
                        float along=(mask&2)!=0 ? tx : -tx;
                        float away=(mask&4)!=0 ? ty : -ty;
                        line=Mathf.Abs(Mathf.Sqrt((along-1)*(along-1)+(away-1)*(away-1))-1);
                    }
                    else
                    {
                        line=Mathf.Sqrt(tx*tx+ty*ty);
                        if ((mask&(tx<0 ? 8:2))!=0) line=Mathf.Min(line,Mathf.Abs(ty));
                        if ((mask&(ty<0 ? 1:4))!=0) line=Mathf.Min(line,Mathf.Abs(tx));
                    }
                    bool canal=line<.322f;
                    if ((board.Signal(tile)!=0 || board.Flower(tile)!=0) && u<8 && v<8)
                        pixels[p]=new Color32(196,47,45,255);
                    else if (canal) pixels[p] = !board.Wet[tile] ? new Color32(39,66,79,255) :
                        !board.Keepers || board.Currents[tile]==Canals.Moon ? new Color32(3,154,201,255) :
                        board.Currents[tile]==Canals.Sun ? new Color32(255,154,0,255) : new Color32(226,66,86,255);
                    else
                    {
                        float round=Mathf.Max(0,Mathf.Abs(tx)-.578f), lip=Mathf.Max(0,Mathf.Abs(ty)-.578f);
                        byte alpha=(byte)Mathf.Lerp(245,0,Mathf.InverseLerp(.079f,.211f,round*round+lip*lip));
                        pixels[p]=new Color32(255,244,197,alpha);
                    }
                }
                stamps[i].SetPixels32(pixels);
                stamps[i].Apply(false,false);
            }
        }

        private float ChartW => Mathf.Min(W-2*Margin,Compact ? 575 : 1092);
        private float ChartTop => Compact ? 89 : 94;
        private float ChartH => Mathf.Min(Compact ? 652 : 528,H-ChartTop-(Compact?64:74));
        private Rect CloseBox => Disc(W-Margin-25,Margin+24,50);
        private Rect PageBox(SeaChart page)
        {
            float width=Mathf.Min(W-2*Margin-54,Compact ? 515 : 868)/4;
            float x=Compact ? Margin : (W-4*width-54)*.5f;
            return new Rect(x+width*(int)page,Margin,width,61);
        }
        private Rect IslandBox(int i)
        {
            int row=i/Columns, col=i%Columns;
            float dx=ChartW/Columns,dy=ChartH/(Canals.LevelCount/Columns);
            float swing=Compact?2.3f:4.7f;
            float drift=Mathf.Sin(i*2.186f+(int)Page*.71f)*swing;
            float y=ChartTop+(H-ChartTop-(Compact?64:74)-ChartH)*.5f;
            return new Rect(Mid-ChartW*.5f+dx*col+2,y+dy*row+drift+swing,dx-4,dy-swing*2);
        }

        private void Tab(SeaChart page)
        {
            int id=Calm+(int)page;
            var r=Lift(id,PageBox(page));
            bool active=page==Page;
            if (active) Art(36,Pad(r,-2));
            else if (hovering==id) Art(44,Pad(r,-1));
            bool written=active || hovering==id;
            float inset=Compact?6:15;
            Text(At(r,inset,3,r.width-2*inset,29),Journey(page),Compact?15:19,
                written?Deep:Paper,TextAnchor.MiddleCenter,true,!written);
            Text(At(r,6,29,r.width-12,24),voyage.Complete(page)+"/"+Canals.LevelCount,14,
                written?Bay:Paper,TextAnchor.MiddleCenter,false,!written);
        }

        private void SeaLane(Vector2 from,Vector2 to)
        {
            var v=to-from;
            var along=v.normalized;
            var cross=new Vector2(-along.y,along.x);
            int steps=Mathf.Clamp((int)(v.magnitude/11f),5,24);
            for (int j=1; j<steps; j++)
            {
                float t=(float)j/steps;
                var point=from+v*t+cross*Mathf.Sin(t*Mathf.PI)*8;
                Dot(point.x,point.y,1.67f,Paper);
            }
        }

        private void Isle(int i)
        {
            var r=IslandBox(i);
            bool playing=Current.Level==i && Page==Current.Chart;
            int id=Card+i;
            bool focused=ChartFocus==i || hovering==id;
            bool cleared=Best(i)>0;
            float d=Mathf.Min(r.width*.91f,r.height-11);
            float x=r.center.x;
            float y=r.center.y-9+(Held(id)?2:focused&&!still?-2:0);
            if (focused && !still) y+=Mathf.Sin(Time.unscaledTime*2.7f)*1.32f;
            if (focused)
            {
                Dot(x,y,d*.484f,Accent);
                Dot(x,y,d*.449f,Ink);
            }
            Art(24+(i+(int)Page)%4,Disc(x,y,d));
            GUI.DrawTexture(Pixels(Disc(x,y,d*.455f)),stamps[i]);
            float left=x-d*.335f, top=y-d*.213f;
            var mark=Disc(left,top,Compact?28:34);
            Dot(left,top,mark.width*.475f,playing?Accent:Paper);
            Text(mark,Ordinal(i),Compact?13:15,Ink);
            if (cleared) Art(voyage.Awards(Page,i)==AllSeals?48:21,Disc(x+d*.31f,y-d*.17f,Compact?31:38));
            else if (voyage.Peek(i)?.Turns>0)
                Art(53,Disc(x+d*.32f,y-d*.16f,Compact?18:24));
            float width=Mathf.Min(r.width+3,218);
            var name=Centred(x,r.yMax-13,width,36);
            if (focused) Art(44,name);
            Text(Centred(x,name.center.y,width*.933f,28),IslandName(i),Compact?14:18,
                focused?Ink:Paper,TextAnchor.MiddleCenter,true,!focused);
        }

        private void ShowChartView()
        {
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),mapSea);
            for (int j=0; j<Canals.ChartCount; j++) Tab((SeaChart)j);
            PorcelainKey(Close,CloseBox,14);
            for (int i=0; i<Canals.LevelCount; i++)
            {
                if (i%Columns!=0) SeaLane(IslandBox(i-1).center,IslandBox(i).center);
                else if (i>=Columns) SeaLane(IslandBox(i-Columns).center,IslandBox(i).center);
            }
            for (int i=0; i<Canals.LevelCount; i++) Isle(i);
            int focus=hovering>=Card && hovering<Card+Canals.LevelCount ? hovering-Card : ChartFocus;
            var state=voyage.Peek(focus);
            string result=Best(focus)>0 ? T("Rekord ","Best ")+BestText(focus) : state?.Turns>0 ?
                T("Ťahy ","Turns ")+state.Turns : (3+focus/3)+" × "+(3+focus/3);
            float width=Mathf.Min(W-12,673);
            var caption=Centred(Mid,H-33,width,55);
            Art(60,caption);
            string title=Ordinal(focus)+"   "+IslandName(focus)+"   ·   "+result;
            if (!Compact) title+="     /     "+T("T   plavba     Enter   hrať", "T   voyage     Enter   sail");
            Text(Centred(Mid,H-33,width*.84f,32),title,16,Paper);
        }
    }
}
