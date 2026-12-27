using UnityEngine;

namespace Tideglass
{
    // The tiles are hollow-looking pieces of fired clay. Their gilded rims
    // and the wetted trough follow the same plan, including curved elbows.
    public sealed partial class CoastMesh
    {
        private const int Cobalt = 0x174d91, Porcelain = 0xfff1cc, Brass = 0xe59a38;
        private const float Glaze = .87f, Enamel = .92f, Bed = .84f;
        private static Vector3 Axis(int d) => d switch {
            0 => Vector3.forward, 1 => Vector3.right, 2 => Vector3.back, _ => Vector3.left
        };

        // A turned profile with an arbitrary count of facets.
        private void Round(float x, float y, float z, float low, float high, float rise,
                           int colour, int segments, float effect = 1, bool cap = false)
        {
            var a = new Vector3(x,y,z);
            var b = a + Vector3.up * rise;
            var col = Paint(colour, effect);
            for (int j = 0; j < segments; ++j)
            {
                float u = 2 * Mathf.PI * j / segments, v = u + 2 * Mathf.PI / segments;
                var p = new Vector3(Mathf.Sin(u),0,Mathf.Cos(u));
                var q = new Vector3(Mathf.Sin(v),0,Mathf.Cos(v));
                Quad(a+p*low, a+q*low, b+q*high, b+p*high, col);
                if (cap) Triangle(b,b+p*high,b+q*high,col);
            }
        }

        private void Pillow(float half, float radius, float bottom, float top, int wall, int cap)
        {
            const int count = 20;
            var points = new Vector3[count];
            for (int j = 0; j < count; ++j)
            {
                int corner = j / 5;
                float a = Mathf.PI * .5f * (corner + j % 5 * .25f);
                var p = (Axis(corner) + Axis((corner + 1)&3)) * (half - radius);
                points[j] = p + new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*radius;
            }
            var lining = Paint(wall, Enamel);
            var clay = Paint(cap, Glaze);
            var lip = Paint(cap, Enamel);
            for (int j = 0; j < count; ++j)
            {
                var a = points[j]; var b = points[(j+1)%count];
                var u = a + Vector3.up * (top - .037f); var v = b + Vector3.up * (top - .037f);
                var p = a*.957f + Vector3.up*top; var q = b*.957f + Vector3.up*top;
                Quad(a*.981f + Vector3.up * bottom, b*.981f + Vector3.up * bottom, v,u,lining);
                Quad(u,v,q,p,lip);
                Triangle(Vector3.up*top,p,q,clay);
            }
        }

        public void Plinth(bool anchored, int tint)
        {
            Box(0,-.213f,0,1.947f,.528f,1.947f,0xa15938,.218f);
            Pillow(.988f,.249f,.041f,.186f,0xd78d54,0xffc778);
            Pillow(.995f,.223f,.16f,.294f,tint,0xffbf5c);
            Pillow(.985f,.237f,.274f,.369f,0xd9be8f,anchored ? 0xf9d9a1 : Porcelain);
            // Applied edge tiles. The gaps at the centre are the four ports.
            for (int side = 0; side < 4; side++)
                for (int dir = -1; dir <= 1; dir += 2)
                {
                    var p = Axis(side)*.877f + Axis((side+1)&3)*(.596f * dir);
                    Box(p.x,.374f,p.z,.356f,.009f,.042f,tint,0,90*side,Glaze);
                }
        }

        private static Vector3 Curve(int inlet, int outlet, float t)
        {
            var a = Axis(inlet)*1.031f;
            if (outlet == -1) return a*(.17f+.83f*t);
            var b = Axis(outlet)*1.031f;
            if ((inlet+2)%4 == outlet) return Vector3.Lerp(a,b,t);
            // Two straight throats and a rounded earthenware elbow.
            if (t <= .25f) return a*(1-2*t);
            if (t >= .75f) return b*(2*t-1);
            float angle = (t-.25f)*Mathf.PI;
            return (a*(1-Mathf.Sin(angle))+b*(1-Mathf.Cos(angle)))*.5f;
        }

        private static Vector3 Lateral(int a, int b, float t)
        {
            var tangent = Curve(a,b,t+.001f)-Curve(a,b,t-.001f);
            return new Vector3(tangent.z,0,-tangent.x).normalized;
        }

        private void Path(CoastMesh wet, int a, int b, int dye)
        {
            int steps = b < 0 || (a+2)%4 == b ? 1 : 12;
            Vector3 from = Curve(a,b,0), first = Lateral(a,b,0);
            for (int s = 1; s <= steps; s++)
            {
                float t = (float)s / steps;
                var to = Curve(a,b,t); var last = Lateral(a,b,t);
                void Strip(CoastMesh target, float x0, float x1, float y0, float y1, int col, float effect)
                {
                    target.Quad(from+first*x0+Vector3.up*y0,to+last*x0+Vector3.up*y0,
                        to+last*x1+Vector3.up*y1,from+first*x1+Vector3.up*y1,Paint(col,effect));
                }
                // Tile joins are flush. One-way gates get their own carved bridge.
                Strip(this,-.251f,.251f,.385f,.385f,0x414f68,Bed);
                Strip(wet,-.235f,.235f,.446f,.446f,0x03c5ec,.53f);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    float x0 = sign < 0 ? -.354f : .238f;
                    float x1 = sign < 0 ? -.238f : .354f;
                    float y0 = sign < 0 ? .381f : .392f;
                    float y1 = sign < 0 ? .392f : .381f;
                    Strip(this,x0,x0+.034f,y0,.463f,dye,Enamel);
                    Strip(this,x0+.034f,x1-.034f,.463f,.463f,s%4 == 2 ? 0xffeda4 : 0xf3b24d,Enamel);
                    Strip(this,x1-.034f,x1,.463f,y1,dye,Enamel);
                }
                from = to; first = last;
            }
        }

        public void Carve(CoastMesh wet, int ports, int dye)
        {
            int a = -1, b = -1, count = 0;
            for (int d = 0; d < 4; ++d)
            {
                if ((ports & (1 << d)) == 0) continue;
                if (a < 0) a = d;
                else b = d;
                count++;
            }
            if (count == 2)
            {
                Path(wet,a,b,dye);
                return;
            }
            // One or several spokes. A separate ceramic basin covers their
            // common ends, keeping even the short dead ends clearly visible.
            for (int d = 0; d < 4; d++) if ((ports & (1<<d)) != 0) Path(wet,d,-1,dye);
            int steps = count == 1 ? 20 : 16;
            for (int j = 0; j < steps; j++)
            {
                float l = 2*Mathf.PI*j/steps, r = l+2*Mathf.PI/steps;
                var p = new Vector3(Mathf.Sin(l),0,Mathf.Cos(l));
                var q = new Vector3(Mathf.Sin(r),0,Mathf.Cos(r));
                int face = Mathf.RoundToInt((l+r)/Mathf.PI)&3;
                if ((ports & (1<<face)) != 0) continue;
                Quad(p*.343f+Vector3.up*.378f,q*.343f+Vector3.up*.378f,q*.316f+Vector3.up*.463f,p*.316f+Vector3.up*.463f,Paint(dye,Enamel));
                Quad(p*.316f+Vector3.up*.463f,q*.316f+Vector3.up*.463f,q*.268f+Vector3.up*.463f,p*.268f+Vector3.up*.463f,Paint(0xf3b24d,Enamel));
                Quad(p*.268f+Vector3.up*.463f,q*.268f+Vector3.up*.463f,q*.247f+Vector3.up*.385f,p*.247f+Vector3.up*.385f,Paint(dye,Enamel));
            }
            Round(0,.381f,0,.24f,.253f,.01f,0x414f68,steps,Bed,true);
            wet.Round(0,.435f,0,.245f,.245f,.015f,0x03cef6,steps,.53f,true);
        }

        // A painted corner sprig, modelled only four triangles per leaf.
        private void Leaf(Vector3 origin, Vector3 forward, float width, float arch, int colour, float effect = Glaze)
        {
            var across = new Vector3(-forward.z,0,forward.x).normalized*width;
            var ridge = origin+forward*.46f+Vector3.up*arch;
            var lower = ridge-Vector3.up*arch*.58f;
            var tip = origin+forward;
            var ink = Paint(colour,effect);
            Triangle(origin,lower+across,ridge,ink);
            Triangle(lower+across,tip,ridge,ink);
            Triangle(origin,ridge,lower-across,ink);
            Triangle(lower-across,ridge,tip,ink);
        }

        public void Sprig(int d, int variation, bool fixedTile, int ink)
        {
            var f = Axis(d);
            var side = Axis((d+1)&3);
            var edge = (f+side)*.775f+Vector3.up*.376f;
            var inward = -(f+side).normalized;
            if (fixedTile)
            {
                Round(edge.x,.37f,edge.z,.087f,.067f,.046f,0x42546c,7,Enamel,true);
                Round(edge.x,.415f,edge.z,.043f,.039f,.013f,0xffca64,7,Enamel,true);
                return;
            }
            Leaf(edge,inward*.31f,.059f,.014f,ink);
            Leaf(edge,-f*.302f-side*.056f,.056f,.017f,0x329e94);
            Leaf(edge,-side*.302f-f*.056f,.055f,.017f,0x329e94);
            if (variation%3 == 0)
            {
                Vector3 p = edge + inward*.154f;
                Round(p.x,.38f,p.z,.088f,.061f,.063f,variation%2 == 0 ? 0xf37357 : 0xffb11e,7,Enamel,true);
            }
            else Round(edge.x,.377f,edge.z,.058f,.044f,.017f,0xe89c34,6,Glaze,true);
        }

        public void Source(Vector3 centre, int colour)
        {
            float x = centre.x, z = centre.z;
            Round(x,.37f,z,.273f,.263f,.09f,Cobalt,12,Enamel,true);
            Round(x,.459f,z,.269f,.228f,.063f,Brass,12,Enamel,true);
            Round(x,.522f,z,.227f,.178f,.058f,Porcelain,12,Glaze,true);
            for (int k = 0; k < 8; ++k)
            {
                float angle = k*Mathf.PI*.25f;
                Leaf(new Vector3(x,.538f,z),new Vector3(Mathf.Cos(angle)*.235f,.123f,Mathf.Sin(angle)*.235f),.083f,.012f,colour,.56f);
            }
            Round(x,.58f,z,.126f,.166f,.146f,colour,12,.56f);
            Round(x,.726f,z,.166f,.013f,.253f,0xafecfa,12,.56f,true);
        }

        public void Dial(int kind)
        {
            Round(0,0,0,.303f,.293f,.056f,0x733b20,20,Enamel,true);
            Round(0,.056f,0,.294f,.279f,.04f,0xf5b338,20,Enamel,true);
            Round(0,.096f,0,.254f,.25f,.024f,kind == 1 ? 0xb52c43 : 0x374189,16,Glaze,true);
            for (int k = 0; k < 4; k++)
            {
                float angle = k * 90f + (kind == 2 ? 45 : 0);
                var f = Quaternion.Euler(0, angle, 0) * Vector3.forward;
                Leaf(Vector3.up*.125f,f*.248f+Vector3.up*.021f,.086f,.039f,0xffefb5,.64f);
            }
            Round(0,.136f,0,.071f,.058f,.067f,0xffb329,8,Enamel,true);
        }

        // Four open corners avoid hiding any port. Brass contacts identify the
        // selected hub. Blue satellite corners show its whole swept footprint.
        public void Selection(bool follower)
        {
            for (int k = 0; k < 4; k++)
            {
                var a = Axis(k); var b = Axis((k+1)%4);
                var outer = (a+b)*.948f;
                for (int s = 0; s < 2; s++)
                {
                    var p = outer-(s == 0 ? b : a)*.216f;
                    Box(p.x,.442f,p.z,.576f,.081f,.159f,follower ? 0x13444e : 0x8d3623,.061f,(k+s)*90,.59f);
                    Box(p.x,.505f,p.z,.558f,.067f,.098f,follower ? 0x3eccc5 : 0xff9623,.04f,(k+s)*90,.59f);
                }
                Round(outer.x,.523f,outer.z,.092f,.085f,.045f,0xffd987,8,.66f,true);
            }
        }
    }
}
