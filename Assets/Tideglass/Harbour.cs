using UnityEngine;

namespace Tideglass
{
    // Geometry for the working harbour. The wheel, gulls, sail and canal water
    // have independent transforms or vertex motion. Everything on land shares
    // one static mesh, including individual shingles and mooring posts.
    public sealed partial class CoastMesh
    {
        public void Mill(float x, float z)
        {
            // Whitewashed pump house above a timber crib.
            for (int i = 0; i < 4; i++)
            {
                float dx = (i % 2 - .5f) * .96f, dz = (i / 2 - .5f) * .74f;
                Cone(x + dx, -.49f, z + dz, .101f, .086f, .81f, 0x6f3a29, 7);
            }
            Box(x, .22f, z, 1.4f, .17f, 1.13f, 0x874125, .04f);
            Box(x, .62f, z, 1.15f, .71f, .91f, 0xffe6be, .025f);
            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? -1 : 1;
                Box(x + .52f * side, .61f, z, .08f, .67f, .98f, 0x994825);
                Box(x + .578f * side, .7f, z, .035f, .25f, .31f, 0x0c5566);
                Box(x + .587f * side, .7f, z, .04f, .25f, .035f, 0xffca79);
                Box(x + .318f * side, .69f, z - .465f, .23f, .28f, .05f, 0x196779);
            }
            // The roof is built of overlapping courses. No texture atlas.
            for (int k = 0; k < 5; k++)
                Box(x, .994f + .055f * k, z, 1.4f - .262f * k, .092f, 1.16f,
                    k % 2 == 0 ? 0xc84427 : 0xec6131, .021f);
            Box(x, 1.267f, z, .18f, .09f, 1.24f, 0xf99042, .04f);
            Box(x - .38f, 1.17f, z + .3f, .23f, .56f, .28f, 0xffd69a, .017f);
            Box(x - .38f, 1.45f, z + .3f, .26f, .08f, .32f, 0x772c20, .026f);
            for (int d = 0; d < 2; ++d)
            {
                float u = d == 0 ? .605f : -.605f;
                Box(x + u, -.012f, z - .74f, .094f, .83f, .12f, 0x62322a, .017f);
                Box(x + u, .4f, z - .74f, .132f, .108f, .15f, 0xebb758, .022f);
            }
        }

        public void Wheel()
        {
            // Wheel in the XY plane, axle along Z, paddles straddling both rims.
            Vector3 V(float angle, float radius, float side) =>
                new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, side);
            for (int i = 0; i < 10; i++)
            {
                float t = i * Mathf.PI / 5, end = t + Mathf.PI / 5;
                var paddle = Paint(i % 2 == 0 ? 0xd98936 : 0xffb95b);
                Quad(V(t,.33f,-.21f), V(t,.55f,-.21f), V(t,.55f,.21f), V(t,.33f,.21f), paddle);
                Quad(V(t,.525f,-.21f), V(t+.079f,.525f,-.21f), V(t+.079f,.525f,.21f), V(t,.525f,.21f), Paint(0x96411e));
                for (int k = 0; k < 2; k++)
                {
                    float z = k == 0 ? -.159f : .159f;
                    Quad(V(t,.345f,z), V(t,.44f,z), V(end,.44f,z), V(end,.345f,z), Paint(0x732f1e));
                    Quad(V(t-.26f,.059f,z), V(t-.085f,.405f,z), V(t+.085f,.405f,z), V(t+.26f,.059f,z),
                        Paint(0xa65221));
                }
            }
            Box(0, 0, 0, .183f, .183f, .65f, 0x194358, .02f);
            Box(0, 0, -.346f, .124f, .124f, .09f, 0xffcb53);
        }

        public void Quay(float x, float z)
        {
            for (int j = 0; j < 11; j++)
            {
                Box(x + j * .146f, .056f, z, .136f, .096f, .599f, j % 3 == 0 ? 0xb66534 : 0xd48044);
                if (j % 5 == 0)
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        float dz = z + .268f * sign;
                        Cone(x + j * .146f, -.47f, dz, .059f, .05f, .72f, 0x723724, 6);
                        Cone(x + j * .146f, .22f, dz, .064f, .059f, .041f, 0xffdea8, 6);
                    }
            }
            for (int i = 0; i < 2; i++)
            {
                float dx = x + .32f + .28f * i;
                Box(dx, .227f, z, .25f, .25f, .258f, 0xf3a548, .018f);
                Box(dx, .229f, z, .055f, .262f, .27f, 0x723627);
            }
        }

        public void Cutter()
        {
            // Crown the bow and tuck the stern under the deck.
            Vector3[] Ring(float y, float s) => new Vector3[]
            {
                new Vector3(-.19f*s,y,-.61f*s), new Vector3(-.252f*s,y,-.43f*s),
                new Vector3(-.22f*s,y,.21f*s), new Vector3(0,y+.021f,.79f*s),
                new Vector3(.22f*s,y,.21f*s), new Vector3(.252f*s,y,-.43f*s),
                new Vector3(.19f*s,y,-.61f*s)
            };
            Extrude(Ring(-.14f,.83f), Ring(.029f,1f), Paint(0x0c4153));
            Extrude(Ring(.029f,1f), Ring(.11f,1.04f), Paint(0xe1502d));
            Extrude(Ring(.11f,1.04f), Ring(.142f,1.055f), Paint(0xffdb91));
            Extrude(Ring(.142f,.93f), Ring(.148f,.93f), Paint(0x9a4f22));
            Box(0, .235f, -.37f, .303f, .176f, .31f, 0xffe4ad, .034f);
            Box(0, .328f, -.366f, .33f, .045f, .34f, 0x176479, .035f);
            Cone(0, .145f, 0, .027f, .019f, 1.32f, 0x5c362a, 6);
            Box(0, .37f, .267f, .043f, .045f, .624f, 0x84472d);
            Vector3 Cloth(float v, float u, float sign)
            {
                float span = (sign > 0 ? .636f : .43f) * v;
                return new Vector3(.024f + .19f * Mathf.Sin(u * Mathf.PI) * v,
                    1.354f - .96f * v, sign * (.036f + u * span));
            }
            for (int side = -1; side <= 1; side += 2)
                for (int row = side == 1 ? 0 : 2; row < 7; row++)
                    for (int rib = 0; rib < 4; rib++)
                    {
                        float a = Mathf.Max(.02f, row / 7f), b = (row+1) / 7f, u = rib / 4f, v = (rib+1) / 4f;
                        Quad(Cloth(a,u,side), Cloth(b,u,side), Cloth(b,v,side), Cloth(a,v,side),
                            Paint(row == 3 || row == 4 && side > 0 ? 0xf15732 : 0xfff3cf));
                    }
            Triangle(new Vector3(0,1.48f,0), new Vector3(.086f,1.401f,-.376f),
                new Vector3(0,1.335f,0), Paint(0xf5552d));
        }

        public void Pennant(int i)
        {
            int[] colours = { 0xffc235, 0x11a9b5, 0xf75531, 0xffedb0 };
            var cloth = Paint(colours[i], .62f);
            var border = Paint(0x1b4051, .62f);
            var a = new Vector3(0,.141f,0); var b = new Vector3(0,-.141f,0);
            var nose = new Vector3(.69f,.035f,.055f);
            Triangle(a,b,nose,cloth);
            Triangle(new Vector3(.056f,.083f,-.004f),new Vector3(.056f,-.083f,-.004f),
                new Vector3(.25f,.01f,.009f),border);
        }

        public void Gull()
        {
            // A hinge at the shoulders is fixed. Wing tips flex in the vertex pass.
            Vector3 V(float x, float y, float z) => new Vector3(x,y,z);
            var white = Paint(0xfff5dc, .133f);
            var black = Paint(0x0a3655, .133f);
            var beak = Paint(0xffb02c, .133f);
            for (int s = -1; s <= 1; s += 2)
            {
                var shoulder = V(.059f*s,0,.048f);
                var elbow = V(.268f*s,.102f,.092f);
                var wrist = V(.419f*s,.086f,-.007f);
                var heel = V(.28f*s,.095f,-.101f);
                var hip = V(.035f*s,0,-.116f);
                Quad(shoulder, elbow, heel, hip, white);
                Triangle(elbow, wrist, heel, white);
                Triangle(wrist, V(.59f*s,.014f,-.213f), heel, black);
                Triangle(V(0,.068f,.088f), shoulder, V(0,0,-.229f), white);
                Triangle(V(0,.061f,.081f), V(.041f*s,0,.111f), V(0,.026f,.197f), beak);
            }
        }

        public void Sluice(int d)
        {
            var q = Quaternion.Euler(0, 90 * d, 0);
            Vector3 P(float x, float z) => q * new Vector3(x, .544f, z);
            var p = P(0,.612f);
            Box(p.x,.499f,p.z,.406f,.076f,.655f,0x0c3544,.043f,90*d);
            for (int side = -1; side <= 1; side+=2)
            {
                p = P(side*.215f,.612f);
                Box(p.x,.538f,p.z,.041f,.097f,.674f,0xff9641,.012f,90*d);
            }
            var ivory = Paint(0xfff4bd, .55f);
            Triangle(P(-.191f,.586f),P(0,.327f),P(.191f,.586f),ivory);
            Quad(P(-.072f,.56f),P(-.072f,.864f),P(.072f,.864f),P(.072f,.56f),ivory);
        }
    }
}
