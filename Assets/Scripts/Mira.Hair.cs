using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class Mira
{
    // A lock of hair runs between a pair of boundary curves. Both contours
    // are hand-fitted in the texture and in depth. Its underside closes on
    // the shaded side of the head rather than stretching the painted front.
    static void Lock(PilotForm mesh,string colour,float thickness,V[] left,V[] right,int n=16){
        var tint=Geo.C(colour);
        V At(float t,float u){
            V a=PilotForm.Curve(left,t),b=PilotForm.Curve(right,t);
            return V.Lerp(a,b,.5f+.5f*Mathf.Sin(2*Mathf.PI*u));
        }
        mesh.Patch(n,4*(left.Length-1),(t,u)=>{
            V q=At(t,u);
            V a=PilotForm.Curve(left,t),b=PilotForm.Curve(right,t);
            float r=Mathf.Min(thickness,.05f*(a-b).magnitude);
            return InHead(q.x,q.y,q.z+r*Mathf.Cos(2*Mathf.PI*u));
        },(t,u)=>tint,true,(t,u)=>{
            V q=At(t,u);
            q.z=Mathf.SmoothStep(0,1,Mathf.Cos(2*Mathf.PI*u)*3.7f);
            return q;
        });
    }
    void Coiffure(){
        var h=new PilotForm();
        h.Ball(new(0,2.1f,-3.72f),11.23f,11.67f,9.71f,Shade,0,32);
        h.Ball(new(0,7.23f,-2.61f),10.65f,7.51f,8.48f,Hair,4,30);
        h.Ball(new(0,-2.5f,-6.8f),9.03f,7.42f,6.35f,"401b20",0,28);
        // Rolled sides of the hair, behind the jaw.
        Lock(h,"572024",4.52f,
            new V[]{new(410,122,.3f),new(337,159,-.8f),new(275,245,-.4f),new(259,316,.9f),new(278,358,1),new(303,371,1.3f)},
            new V[]{new(471,135,3),new(449,173,3),new(393,238,3.8f),new(385,314,3.9f),new(318,344,2),new(303,371,1.3f)});
        Lock(h,"4f1d21",3.9f,
            new V[]{new(507,133,2),new(551,193,3),new(600,249,2),new(622,321,-1),new(622,369,-.6f),new(646,394,-1)},
            new V[]{new(551,99,1),new(623,152,-.6f),new(688,230,-3),new(678,310,-3),new(659,351,-2),new(646,394,-1)});
        // Wind-blown fringe, combed away from the eyes.
        Lock(h,"652225",2.4f,
            new V[]{new(411,137,6.36f),new(392,172,7.14f),new(361,207,6.83f),new(326,246,6.2f),new(300,292,5.9f),new(323,302,6.77f)},
            new V[]{new(466,135,8.11f),new(465,174,10.36f),new(443,231,9.85f),new(410,268,8.71f),new(356,291,7.82f),new(323,302,6.77f)},24);
        Lock(h,"75231f",1.17f,
            new V[]{new(417,143,5),new(348,214,6.4f),new(286,263,5.1f),new(259,305,5.2f),new(261,347,5),new(294,370,4)},
            new V[]{new(441,171,8),new(382,230,8.9f),new(338,263,8),new(312,294,6),new(288,339,5),new(294,370,4)});
        Lock(h,"8e2822",.7f,
            new V[]{new(389,187,6),new(339,218,6.44f),new(276,246,5.2f),new(241,285,3.5f)},
            new V[]{new(400,199,7),new(343,248,7.1f),new(278,257,5.2f),new(241,285,3.5f)});
        Lock(h,"652225",2.5f,
            new V[]{new(459,156,9.62f),new(483,182,10.2f),new(540,230,9.3f),new(587,258,8.71f),new(633,257,6.1f),new(656,231,4.7f)},
            new V[]{new(482,120,8.31f),new(557,153,7.25f),new(601,193,6.3f),new(613,229,6.1f),new(643,244,5.88f),new(656,231,4.7f)},24);
        Lock(h,"632021",1.18f,
            new V[]{new(578,251,5.67f),new(593,283,4.38f),new(614,326,3.11f),new(638,373,1.91f),new(630,395,1.3f)},
            new V[]{new(601,252,4.67f),new(626,282,3.38f),new(647,334,2.81f),new(652,371,1.71f),new(630,395,1.3f)});
        h.Make(head,"Пробор",V.zero);
        var w=new PilotForm();
        Lock(w,"722729",1.26f,
            new V[]{new(567,251,6.42f),new(577,308,6.61f),new(589,373,6.22f),new(583,441,6.36f),new(548,501,8.35f)},
            new V[]{new(586,251,5.34f),new(604,307,5.06f),new(623,375,5.72f),new(605,451,6.23f),new(548,501,8.35f)});
        Lock(w,"752524",1.47f,
            new V[]{new(348,286,4.62f),new(361,351,4.36f),new(370,431,5.12f),new(403,487,7.89f),new(410,539,10.16f),new(384,558,11.42f)},
            new V[]{new(387,276,5.99f),new(388,354,5.14f),new(399,416,6.61f),new(428,492,9.06f),new(422,536,10.71f),new(384,558,11.42f)});
        Lock(w,"9a3024",.88f,
            new V[]{new(346,326,4),new(331,367,4.07f),new(329,439,4.8f),new(349,465,5.32f),new(385,475,7.16f)},
            new V[]{new(368,308,4.7f),new(362,385,5.08f),new(352,418,5.7f),new(364,459,5.93f),new(385,475,7.16f)});
        curl=w.Make(head,"Пряди",new(0,1,4));
        var pony=new PilotForm();
        pony.Ball(new(1.11f,8.17f,-10.67f),5.41f,4.59f,4.71f,Leather,-18);
        pony.Ball(new(6.43f,10.15f,-12.1f),9.13f,7.93f,7.45f,Shade,-18);
        Lock(pony,"612023",5.4f,
            new V[]{new(463,106,-7),new(548,98,-8),new(601,170,-8),new(633,246,-9),new(641,318,-10),new(662,367,-12)},
            new V[]{new(576,33,-7),new(690,85,-12),new(741,177,-13),new(728,268,-11),new(698,337,-11),new(662,367,-12)},24);
        Lock(pony,"852326",3.55f,
            new V[]{new(365,73,-3),new(412,37,-4),new(471,27,-4),new(514,52,-4),new(549,78,-5)},
            new V[]{new(376,96,1),new(405,113,1),new(437,101,2),new(488,82,2),new(549,78,-5)});
        Lock(pony,"992c23",1.38f,
            new V[]{new(452,25,-4),new(503,8,-4),new(535,28,-5),new(553,68,-7)},
            new V[]{new(452,25,-4),new(496,20,-4),new(512,48,-5),new(525,78,-7)});
        Lock(pony,"852326",1.32f,
            new V[]{new(574,48,-11),new(645,47,-11),new(706,74,-12),new(726,97,-11)},
            new V[]{new(578,72,-11),new(624,87,-11),new(689,115,-12),new(726,97,-11)});
        tail=pony.Make(head,"Хвост",new(0,7,-10.9f));
        Goggles();
    }
    void Goggles(){
        var g=new PilotForm();
        g.Sweep(Ink,new(-11.1f,2.83f,-5.82f,1.6f),new(-11.18f,4.62f,1.03f,1.57f),
            new(-8.76f,8.25f,6.4f,1.63f),new(-5,10.61f,8.86f,1.25f),new(0,12.42f,9.53f,1),
            new(5,11.94f,8.67f,1.35f),new(9.6f,8.57f,5.4f,1.57f),new(11.67f,5.96f,.78f,1.52f),new(10.87f,2.9f,-5.84f,1.61f));
        Lock(g,Ink,1.35f,
            new V[]{new(392,112,8.21f),new(448,85,9.9f),new(476,80,10.1f),new(515,103,9.12f)},
            new V[]{new(393,158,9.57f),new(449,140,11.1f),new(481,131,11.1f),new(532,145,9.38f)});
        for(int i=0;i<2;i++){
            // Rounded, slightly domed lenses with a thick dark rubber sidewall.
            V c=i==0?new(378,143,10.1f):new(547,118,10.1f);
            V x=i==0?new(59,-27,1.84f):new(63,12,-1.84f);
            V y=i==0?new(-9,42,.87f):new(11,42,.87f);
            float Round(float a)=>Mathf.Sign(a)*Mathf.Pow(Mathf.Abs(a),.71f);
            V Lens(float t,float u){
                float a=u*Mathf.PI*2;
                return c+(x*Round(Mathf.Cos(a))+y*Round(Mathf.Sin(a)))*t;
            }
            g.Patch(40,8,(t,u)=>{
                V q=Lens(t,u);
                return InHead(q.x,q.y,q.z+2.55f-t*t*.72f);
            },(t,u)=>Geo.C(Brass),true,(t,u)=>{V q=Lens(t,u);return new V(q.x,q.y,1);});
            g.Patch(40,5,(t,u)=>{
                V q=Lens(1.013f-.047f*t,u);
                return InHead(q.x,q.y,q.z+1.84f-4.43f*t);
            },(t,u)=>Geo.C(t<.25f?"4b2923":Ink));
        }
        g.Make(head,"Очки лётчицы",V.zero,default,false);
    }
}
