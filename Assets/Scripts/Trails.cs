using UnityEngine;
using V=UnityEngine.Vector3;

// X and Z only. The terrain sampler uses these anchors before its own height cache is available.
public static class Trails
{
    public static readonly V[] Points={
        new(-124,0,158),
        new(-277,0,-211),
        new(-244,0,213),
        new(-437,0,392),
        new(45,0,174),
        new(-3,0,326),
        new(-31,0,482),
        new(-13,0,628),
        new(96,0,728),
        new(121,0,-150),
        new(264,0,-249),
        new(401,0,-212),
        new(577,0,-360),
        new(154,0,-308),
        new(-2,0,-269),
        new(-131,0,-284),
        new(-500,0,274),
        new(-498,0,133),
        new(-409,0,-183),
        new(-556,0,-153),
        new(146,0,285),
        new(303,0,265),
        new(241,0,693),
        new(302,0,546),
        new(-500,0,578),
        new(-355,0,614),
        new(-166,0,572),
        new(-11,0,816),
        new(865,0,-194),
        new(733,0,-279),
        new(433,0,-366),
        new(356,0,-484),
        new(338,0,-636),
        new(264,0,-822),
        new(128,0,-771),
        new(18,0,-677),
        new(-119,0,-669),
        new(-259,0,-635),
        new(-321,0,-495),
        new(-556,0,467),
        new(-660,0,540),
        new(-832,0,652),
        new(-912,0,547),
        new(-910,0,402),
        new(-872,0,262),
        new(-727,0,-158),
        new(-132,0,330),
        new(-534,0,734),
        new(-653,0,798),
        new(-576,0,929),
        new(453,0,306),
        new(597,0,359),
        new(671,0,493),
        new(780,0,603),
        new(899,0,703),
        new(969,0,830),
        new(114,0,13),
        new(-112,0,23),
        new(50,0,-77),
        new(538,0,85),
        new(-40,0,239),
        new(-287,0,-260),
    };
    public static int Near(V p,float distance){
        for(int i=0;i<Points.Length;i++){
            float dx=Points[i].x-p.x;
            if(dx>distance||dx< -distance)continue;
            float dz=Points[i].z-p.z;
            if(dx*dx+dz*dz<distance*distance)return i;
        }
        return -1;
    }
    public static V At(int i)=>District.Ground(Points[i]);
    public const int Kinds=7;
    public static int Type(int i)=>i%Kinds;
    public static readonly string[] Names={"Кузов лесовоза","Сейф егеря","Аварийный передатчик","Жила в гроте","Вагон почты","Завал у моста","Фургон лазарета"};
    public static readonly int[] Tool={5,-1,-1,6,-1,0,-1};
}
