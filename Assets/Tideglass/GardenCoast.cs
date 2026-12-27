using UnityEngine;

namespace Tideglass
{
    // Garden architecture stays in one static mesh, separate from the water
    // wheel, wildlife, pennants, foliage on the tiles and moving mechanisms.
    public sealed partial class CoastMesh
    {
        private void Pebble(Vector3 p, float r, int colour, float height = 1, int count = 7)
        {
            Round(p.x,p.y-r*.41f*height,p.z,r*.66f,r,r*.49f*height,colour,count);
            Round(p.x,p.y+r*.08f*height,p.z,r,r*.67f,r*.54f*height,colour,count);
            Round(p.x,p.y+r*.62f*height,p.z,r*.67f,r*.28f,r*.23f*height,colour,count,1,true);
        }

        public void Shelf(float x, float z, float size, float y, int seed, bool low = false)
        {
            Vector3 point(int j, float r, float h)
            {
                float t = j*Mathf.PI/7f;
                float arm = (1 + Mathf.Sin(t*3 + seed)*.071f + Mathf.Cos(t*5)*.084f)*r;
                return new Vector3(x+Mathf.Sin(t)*arm*size,h,z+Mathf.Cos(t)*arm*size*.93f);
            }
            int[] rock = { 0xb46e44,0xd9874e,0xe29d5d,0xc17a51,0xecac65 };
            for (int j = 0; j < 14; j++)
            {
                float u = (1 + Mathf.Cos(j*5.7f))* .032f;
                float mid = -.214f + .11f * Mathf.Cos(j*1.6f+seed);
                Quad(point(j,1.14f,-.64f),point(j+1,1.14f,-.64f),
                    point(j+1,1,mid),point(j,1,mid),Paint(rock[(j+seed)%5]));
                Quad(point(j,1,mid-.08f),point(j+1,1,mid-.08f),
                    point(j+1,.919f,y-.069f),point(j,.919f,y-.069f),Paint(rock[(j+seed+2)%5]));
                Quad(point(j,.919f,y-.094f),point(j+1,.919f,y-.094f),
                    point(j+1,.831f,y),point(j,.831f,y),Paint(0xffdb92));
                Triangle(new Vector3(x,y+.005f,z),point(j,.831f,y),point(j+1,.831f,y),Paint(0xffe6aa));
                if (!low && j%2 == seed%2)
                {
                    Vector3 p = point(j,.881f,y-.038f);
                    Pebble(p,.082f+u*1.7f,j%3 == 0 ? 0x3d9461 : 0x74b658,1.2f,6);
                }
            }
        }

        private void Cypress(float x, float y, float z, float height)
        {
            float s = height;
            Cone(x,y,z,.041f*s,.033f*s,s*.27f,0x9b5932,6);
            Round(x,y+.13f*s,z,.087f*s,.155f*s,s*.21f,0x145b52,7);
            Round(x,y+.34f*s,z,.155f*s,.122f*s,s*.32f,0x2d8460,7);
            Round(x,y+.66f*s,z,.122f*s,.008f*s,s*.34f,0x50ac62,7,1,true);
        }

        private void Lemon(float x, float y, float z, float s)
        {
            Cone(x,y,z,.083f*s,.056f*s,s*.62f,0xa35a2a,7);
            Vector3 p = new Vector3(x,y+.59f*s,z);
            Pebble(p,.37f*s,0x31854d,1.13f);
            Pebble(p+new Vector3(.186f,.107f,.101f)*s,.298f*s,0x699e37,1.22f);
            Pebble(p+new Vector3(-.085f,.203f,-.12f)*s,.261f*s,0x83b845,1.08f);
            for (int j = 0; j < 8; j++)
            {
                float a = j*.7854f;
                var fruit = p + new Vector3(.315f*Mathf.Cos(a),.136f+.175f*Mathf.Sin(3*a),.332f*Mathf.Sin(a))*s;
                Pebble(fruit,.073f*s,0xffb519,1.42f,5);
            }
        }

        private void Flowers(Vector3 p, int seed, float size)
        {
            for (int j = 0; j < 12; j++)
            {
                float a = j*2.39996f+seed;
                var f = new Vector3(Mathf.Sin(a),.11f,Mathf.Cos(a));
                var end = f*(.11f+.02f*j)*size;
                Leaf(p,end,.066f*size,.084f*size,j%2==0?0x246e59:0x62a551,1);
                int bloom = seed%3 == 1 ? 0xffc235 : seed%3 == 2 ? 0xde477c : 0xf9575c;
                if (j%2 == 0)
                    Round(p.x+end.x,p.y+.051f*size,p.z+end.z,.052f*size,.095f*size,.12f*size,bloom,6,1,true);
            }
        }

        private void Chapel(float x, float y, float z, float size, bool dome, int colour)
        {
            float s = size, h = y + s*.857f;
            Box(x,y+.418f*s,z,.964f*s,.896f*s,.849f*s,0xffecd0,.046f*s);
            Box(x,y+.032f*s,z,1.023f*s,.159f*s,.922f*s,0xdb9266,.064f*s);
            Box(x,h,z,1.061f*s,.076f*s,.951f*s,colour,.037f*s);
            Box(x,h+.064f*s,z,1.083f*s,.069f*s,.964f*s,Porcelain,.04f*s);
            Box(x,y+.24f*s,z-.436f*s,.254f*s,.512f*s,.077f*s,0x173f65,.035f*s);
            Box(x,y+.23f*s,z-.485f*s,.191f*s,.453f*s,.026f*s,colour);
            for (int j = -1; j <= 1; j += 2)
            {
                float xx = x+.31f*j*s, zz = z-.427f*s;
                Box(xx,y+.512f*s,zz,.143f*s,.218f*s,.063f*s,0x1f5171);
                Box(xx,y+.405f*s,zz,.198f*s,.042f*s,.116f*s,0xf5c071);
                Box(xx+.099f*s*j,y+.512f*s,zz,.051f*s,.229f*s,.068f*s,colour);
                Box(x+.483f*s,y+.43f*s,z+j*.205f*s,.045f*s,.221f*s,.111f*s,0x184863);
            }
            if (dome)
            {
                Round(x,h+.10f*s,z,.379f*s,.376f*s,.155f*s,Porcelain,18,Enamel);
                for (int j = 0; j < 5; j++)
                {
                    float a = j*Mathf.PI*.1f, b = a + Mathf.PI*.1f;
                    Round(x,h+(.25f+Mathf.Sin(a)*.396f)*s,z,.372f*s*Mathf.Cos(a),.372f*s*Mathf.Cos(b),
                        (Mathf.Sin(b)-Mathf.Sin(a))*.396f*s,colour,18,Enamel);
                }
                Round(x,h+.63f*s,z,.065f*s,.029f*s,.159f*s,0xeaa844,8,Enamel,true);
            }
            else
            {
                for (int j = 0; j < 6; j++)
                    Box(x,h+(.128f+.045f*j)*s,z,(1.064f-.171f*j)*s,.062f*s,.985f*s,
                        j%2 == 0 ? 0xe15d35 : 0xf8884b,.018f*s);
                Box(x+.298f*s,h+.324f*s,z+.21f*s,.133f*s,.411f*s,.134f*s,0xffe5b7);
            }
            Flowers(new Vector3(x-.182f*s,h+.124f*s,z-.387f*s),2,.825f*s);
            for (int j = 0; j < 3; j++)
                Pebble(new Vector3(x-.382f*s,h+(.021f-.206f*j)*s,z-.416f*s),(.157f-.026f*j)*s,
                    j%2 == 0 ? 0xdc3e63:0xff6a86,1.31f);
        }

        // A freestanding aqueduct. The arch is a sequence of tapered
        // voussoirs, with gaps below the small spillways.
        private void RunArc(Vector3 a, Vector3 b, int spans, float height)
        {
            Vector3 step = (b-a)/spans;
            float yaw = Mathf.Atan2(step.x,step.z)*Mathf.Rad2Deg;
            Vector3 side = Quaternion.Euler(0,yaw,0)*Vector3.right*.196f;
            for (int n = 0; n <= spans; n++)
            {
                Vector3 p = a+step*n;
                Box(p.x,(height-.52f)*.5f,p.z,.47f,height+.52f,.245f,0xe8a264,.037f,yaw);
                Box(p.x,-.275f,p.z,.596f,.312f,.371f,0xc58054,.068f,yaw);
                Box(p.x,height-.08f,p.z,.544f,.195f,.371f,0xffdf98,.041f,yaw);
                if (n == spans) break;
                Vector3 c = p+step*.5f;
                Vector3 edge(int j, float r)
                {
                    float angle = j*Mathf.PI/9;
                    return c + Vector3.up*(height-.48f + Mathf.Sin(angle)*r*.436f) + step*(.451f*r*Mathf.Cos(angle));
                }
                for (int j = 0; j < 9; j++)
                {
                    var v = edge(j,1); var w = edge(j+1,1);
                    var aa = edge(j,.66f); var bb = edge(j+1,.66f);
                    var clay = Paint(j%2 == 0 ? 0xffd687 : 0xf6b975);
                    Quad(v-side,w-side,bb-side,aa-side,clay);
                    Quad(w+side,v+side,aa+side,bb+side,clay);
                    Quad(aa-side,bb-side,bb+side,aa+side,Paint(0xb5764e));
                    Quad(v-side,v+side,w+side,w-side,clay);
                }
                Box(c.x,height-.036f,c.z,.371f,.107f,step.magnitude+.05f,0x2ba6cc,0,yaw,.63f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 point = c + side*s;
                    Box(point.x,height,point.z,.077f,.178f,step.magnitude+.04f,Porcelain,.023f,yaw);
                }
            }
        }

        private void Rill(float x, float y, float z, float span)
        {
            int steps = 9;
            for (int j = 0; j < steps; j++)
            {
                Vector3 p(float u, float w) => new Vector3(x+w*span,y-(y+.38f)*u*u,z-u*.396f);
                float a = (float)j/steps, b = (float)(j+1)/steps;
                Quad(p(a,-.52f),p(a,.52f),p(b,.52f),p(b,-.52f),Paint(0x43c9ed,.72f));
                for (int k = -1; k <= 1; k++)
                {
                    float w = k*.352f;
                    var offset = new Vector3(0,.012f,-.009f);
                    Quad(p(a,w)+offset,p(a,w+.078f)+offset,p(b,w+.078f)+offset,p(b,w)+offset,Paint(0xabf9ff,.74f));
                }
            }
            for (int k = 0; k < 5; k++)
                Round(x+(k-2)*.184f*span,-.369f,z-.414f-.028f*(k%2),span*.224f,span*.166f,.038f+.032f*(k%3),
                    0xf8ffea,7,.65f,true);
        }

        public void HarbourGarden(float r, SeaChart chart, int stage)
        {
            int season = (int)chart, seed = stage+season*13;
            int shade = season == 1 ? 0x0472b2 : season == 2 ? 0xda5b3e : season == 3 ? 0x118978 : Cobalt;
            float west = -r-2.27f, north = r*1.05f;
            Shelf(west,north,1.309f,.095f,seed);
            if (season == 0 || season == 1)
            {
                Palm(west+.043f,.124f,north+.069f,1.674f);
                Palm(west-.482f,.113f,north-.186f,.958f);
                Flowers(new Vector3(west+.572f,.12f,north-.34f),seed,.87f);
            }
            else
            {
                Chapel(west-.216f,.103f,north+.088f,.938f,season == 3,shade);
                Cypress(west+.442f,.119f,north+.28f,1.526f);
                Lemon(west+.545f,.114f,north-.377f,.72f);
            }
            Quay(west+.123f,north-.915f);
            float east = r+2.55f, south = -r*.68f;
            Shelf(east,south,1.484f,.11f,seed+3);
            Shelf(east-.112f,south+.109f,.831f,.273f,seed+1);
            if (chart == SeaChart.Gardens)
            {
                Chapel(east-.148f,.279f,south+.097f,1.106f,true,0x188c9c);
                Cypress(east-.641f,.113f,south+.51f,1.626f);
            }
            else Lighthouse(east-.11f,.27f,south+.16f,1.319f,season == 1 ? 0x078ac4 : 0xe44c2f);
            Lemon(east+.572f,.121f,south+.36f,.966f);
            Flowers(new Vector3(east-.534f,.123f,south-.667f),seed+1,1.13f);
            Flowers(new Vector3(east+.16f,.123f,south-.744f),seed+2,1.02f);

            // The bay also reads from above, with recognisable silhouettes
            // framing the play space in wide ratios.
            float high = r+2.39f, outer = r+3.33f;
            Shelf(outer,high,.916f,.057f,seed+8);
            Palm(outer,.07f,high,1.34f);
            Flowers(new Vector3(outer+.3f,.074f,high-.37f),seed+2,.88f);
            float millX = -r-2.01f, millZ = -r-1.47f;
            Shelf(millX,millZ,1.091f,.161f,seed+5);
            Mill(millX,millZ);
            Flowers(new Vector3(millX+.596f,.167f,millZ-.272f),seed,.84f);
            Lemon(millX-.596f,.162f,millZ+.316f,.948f);

            float cliff = -r-4.569f, z = -r*.419f;
            Shelf(cliff,z,1.7f,.043f,seed+18);
            Shelf(cliff-.16f,z+.214f,1.262f,.6f,seed+20);
            Chapel(cliff-.09f,.614f,z+.249f,1.158f,season != 2,shade);
            Cypress(cliff-.668f,.628f,z+.611f,1.633f);
            Cypress(cliff+.503f,.63f,z+.711f,1.383f);
            Lemon(cliff+.834f,.072f,z-.633f,.958f);
            Rill(cliff-.218f,.63f,z-.806f,.574f);
            if (season == 3 || season == 1)
                RunArc(new Vector3(cliff+.117f,0,z-1.01f),new Vector3(millX-.662f,0,millZ+.336f),
                    r>5 ? 4 : 3,.591f);
            else Flowers(new Vector3(cliff+.443f,.612f,z-.257f),seed+2,1.24f);

            float x = r+4.622f, quay = r*.16f;
            Shelf(x,quay,1.721f,.139f,seed+23);
            Chapel(x+.218f,.141f,quay-.108f,1.27f,false,shade);
            Lemon(x-.712f,.16f,quay+.473f,1.045f);
            Cypress(x+.782f,.166f,quay+.495f,1.818f);
            Flowers(new Vector3(x-.71f,.15f,quay-.517f),seed+4,1.23f);
            if (season == 3 || season == 2)
                RunArc(new Vector3(x-.57f,0,quay-.622f),new Vector3(east+.41f,0,south+.746f),r>4 ? 3 : 2,.338f);

            // Rock pools differ per island, but all clear both the puzzle
            // footprint and the turning radius of the cutter.
            for (int j = 0; j < 20; j++)
            {
                float a = j*2.39996f + stage*.201f;
                float distance = r*1.44f+2.223f+Mathf.Sin(j*1.377f+season)*1.31f;
                float px = Mathf.Cos(a)*distance, pz = Mathf.Sin(a)*distance*.947f;
                if (Mathf.Abs(px) < r+1.175f && Mathf.Abs(pz) < r+1.175f) continue;
                if (px > r && px < r+2.721f && pz > 0) continue;
                float size = .139f+.081f*(j%4);
                Pebble(new Vector3(px,-.313f,pz),size,j%2==0 ? 0xc18356 : 0x7d8c86,.92f);
                Pebble(new Vector3(px+size*.7f,-.345f,pz+size*.614f),size*.69f,0xdea877,.78f);
            }
        }

        private static readonly int[] PetalCounts = { 5,6,3,5,8,6,6,5,5,7,10,12 };
        private static readonly int[] PetalColours = {
            0xdf4452,0xffd474,0xe25d83,0x4299ce,0xde603c,0xffeec4,0x7372c5,0xd25da5,0xfff5d8,0x56a6c9,0xff805c,0xed477a
        };
        private static readonly int[] PetalTints = {
            0xff8b74,0xfff7cd,0xf39eb3,0x8cdeff,0xff9965,0xffbd5b,0xbaa3ec,0xfa9ab6,0xf3c044,0x9edfd4,0xfcb75e,0xff9fb7
        };
        public void WaterLily(int level)
        {
            int petals=PetalCounts[level];
            for (int i = 0; i < petals; i++)
            {
                float a = i*Mathf.PI*2/petals;
                var f = new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                if ((i&1)==0) Leaf(Vector3.zero, f*.298f+Vector3.up*.053f,.122f,.043f,0x448958,1);
                Leaf(Vector3.up*.054f, f*.329f+Vector3.up*(.153f+.068f*(i%2)),.063f+.351f/petals,.041f,
                    i%2==0 ? PetalColours[level] : PetalTints[level],Enamel);
            }
            Round(0,.103f,0,.108f,.073f,.134f,0xffc634,10,.64f,true);
        }
    }
}
