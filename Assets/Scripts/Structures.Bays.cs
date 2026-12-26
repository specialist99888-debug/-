using UnityEngine;
using Pt=UnityEngine.Vector3;

public static partial class Structures
{
    // Round, glazed openings cut right through both skins of the airship.
    // The full height side colliders remain in place. The forest seen
    // through the brass rims is the actual district at this time of day.
    static void HullWall(Geo g,int sign){
        float x=3.78f*sign;
        B(g,x,3.825f,-.55f,1.038f,1.49f,9.674f,Tin[3]);
        B(g,x,6.742f,-.55f,1.038f,1.796f,9.674f,Tin[2]);
        B(g,x,5.207f,-3.199f,1.038f,1.274f,4.376f,Tin[3]);
        B(g,x,5.207f,4.211f,1.038f,1.274f,.154f,Tin[3]);
        for(int j=0;j<3;j++){
            float z=3.2765f-j*1.715f;
            Pt Mid(float a,float depth,float radius)=>V(depth*sign,5.207f+Mathf.Sin(a)*radius,z+Mathf.Cos(a)*radius);
            Pt Rect(float a,float depth){
                float p=Mathf.Cos(a),q=Mathf.Sin(a);
                float r=1/Mathf.Max(Mathf.Abs(p),Mathf.Abs(q));
                return V(depth*sign,5.207f+q*r*.637f,z+p*r*.8575f);
            }
            const int n=32;
            for(int i=0;i<n;i++){
                float a=i*2*Mathf.PI/n,b=(i+1)*2*Mathf.PI/n;
                g.Quad(Rect(a,3.261f),Rect(b,3.261f),Mid(b,3.261f,.558f),Mid(a,3.261f,.558f),"634c42");
                g.Quad(Rect(b,4.299f),Rect(a,4.299f),Mid(a,4.299f,.558f),Mid(b,4.299f,.558f),Tin[1]);
                void Band(float d0,float d1,float r0,float r1,string colour){
                    g.Quad(Mid(a,d0,r0),Mid(b,d0,r0),Mid(b,d1,r1),Mid(a,d1,r1),colour);
                }
                Band(3.267f,3.161f,.606f,.629f,Tire);
                Band(3.161f,3.094f,.629f,.594f,"8c5529");
                Band(3.094f,3.093f,.594f,.517f,"d59344");
                Band(3.093f,3.179f,.517f,.479f,"805735");
                Band(3.179f,3.26f,.479f,.471f,Ink);
                Band(3.26f,3.36f,.471f,.479f,Zinc);
                Band(3.36f,4.249f,.479f,.558f,"39313c");
                Band(4.249f,4.361f,.558f,.539f,Tire);
                Band(4.361f,4.302f,.539f,.632f,"ce7540");
                if(i%4==0)g.Rod(Mid(a,3.093f,.556f),Mid(a,3.071f,.556f),.021f,.017f,Iron,6);
                if(i==17||i==18||i==19)Band(3.177f,3.177f,.495f,.474f,"!feb958");
            }
            for(int latch=-1;latch<=1;latch+=2)
                B(g,3.074f*sign,5.207f,z+latch*.581f,.071f,.216f,.093f,Zinc);
        }
    }

    static void SideBays(Geo g,int s){
        const string brass="d99b48",pine="314844",leather="88462f";
        Pt N=-s*X,R=-s*Z;
        Pt P(float x,float y,float z)=>V(x*s,y,z);
        void Slab(float x,float y,float z,float dx,float dy,float dz,string colour)=>B(g,x*s,y,z,dx,dy,dz,colour);
        // Long overhead cable duct with short curved supports.
        Slab(3.122f,6.075f,1.161f,.124f,.128f,6.313f,Dark);
        for(int i=0;i<4;i++){
            float z=3.969f-i*1.715f;
            Slab(3.118f,6.062f,z,.157f,.174f,.115f,brass);
            Wire(g,P(3.067f,6.026f,z),P(3.067f,6.026f,z-1.715f),.226f,.017f,10);
        }
        // Floor lockers, recessed kickplate, brass pulls.
        for(int k=0;k<6;k++){
            float z=-1.506f+k*.921f;
            Slab(2.84f,3.344f,z,.714f,.263f,.906f,Tire);
            Slab(2.795f,3.507f,z,.774f,.216f,.893f,k%2==0?pine:"435451");
            Slab(2.383f,3.515f,z,.041f,.043f,.211f,brass);
            Slab(2.372f,3.515f,z,.032f,.018f,.14f,Ink);
        }
        Slab(2.791f,3.631f,.698f,.771f,.093f,5.477f,Cut);
        // A riveted storage cupboard stands between the counter and first
        // porthole. Medical kits on one side, fire bottles on the other.
        Slab(2.89f,4.722f,-1.527f,.595f,2.088f,.938f,Iron);
        Slab(2.574f,4.718f,-1.527f,.064f,2.023f,.854f,s>0?"923a2c":pine);
        Slab(2.51f,4.593f,-1.813f,.052f,.298f,.048f,brass);
        for(int k=0;k<5;k++)Slab(2.531f,4.032f+.056f*k,-1.527f,.029f,.024f,.513f,Ink);
        for(int t=-1;t<=1;t+=2)Slab(2.537f,4.744f+t*.753f,-1.114f,.085f,.159f,.067f,Zinc);
        if(s>0){
            Slab(2.53f,5.143f,-1.527f,.028f,.422f,.135f,White);
            Slab(2.53f,5.143f,-1.527f,.028f,.135f,.422f,White);
            // Two upholstered folding jump seats with lap belts.
            for(int j=0;j<2;j++){
                float z=-.208f+j*1.019f;
                Slab(2.81f,3.762f,z,.689f,.163f,.919f,"6b3528");
                Slab(2.81f,3.814f,z,.655f,.131f,.889f,leather);
                Slab(3.111f,4.145f,z,.167f,.921f,.911f,Dark);
                for(int row=0;row<4;row++)Slab(3.013f,3.931f+row*.179f,z,.127f,.164f,.837f,row==3?"b16942":leather);
                for(int i=-1;i<=1;i+=2){
                    g.Bar(P(2.465f,3.78f,z+i*.418f),P(2.708f,3.897f,z+i*.216f),.085f,.026f,Ink);
                    g.Bar(P(2.708f,3.897f,z+i*.216f),P(2.735f,3.905f,z),.086f,.025f,Tire);
                }
                Slab(2.733f,3.923f,z,.105f,.041f,.115f,Zinc);
                Slab(2.733f,3.946f,z,.068f,.013f,.064f,Red);
            }
        }else{
            BoltMark(g,P(2.531f,5.132f,-1.527f),.456f,R);
            // Shortwave set: analogue dial, tuning screen, speaker and two
            // meters above a long drawer. A cable exits the handset cradle.
            var p=P(2.769f,4.06f,.067f);
            Slab(2.77f,3.736f,.067f,.639f,.119f,1.648f,Iron);
            Slab(2.77f,4.096f,.067f,.602f,.66f,1.566f,"435550");
            Slab(2.454f,4.105f,.067f,.054f,.574f,1.489f,Ink);
            Slab(2.422f,4.203f,-.162f,.035f,.206f,.794f,"!73b49b");
            for(int k=-6;k<=6;k++)
                Slab(2.399f,4.188f,-.162f+k*.055f,.013f,k%3==0?.125f:.063f,.013f,Iron);
            Slab(2.392f,4.193f,-.19f,.01f,.178f,.017f,Red);
            for(int k=-4;k<=4;k++)Slab(2.412f,4.149f,.557f+k*.036f,.036f,.287f,.014f,Zinc);
            for(int k=0;k<6;k++){
                var dial=p+N*.328f+R*(k*.204f-.516f)-Y*.122f;
                g.Rod(dial,dial+N*.054f,.056f,.051f,k==0?Gold:Edge,10);
                g.Bar(dial+N*.059f,dial+N*.063f+Y*.037f+R*(.019f*Mathf.Cos(k)),.011f,.013f,Tire);
            }
            Wire(g,P(2.57f,4.238f,-.724f),P(2.469f,3.878f,-1.014f),.371f,.022f,16);
            Slab(2.494f,4.267f,-.891f,.114f,.415f,.139f,Tire);
            for(int i=-1;i<=1;i+=2)Slab(2.526f,4.267f+.203f*i,-.891f,.211f,.141f,.167f,Iron);
        }
        // Purpose-built storage in the last two bays.
        for(int k=0;k<2;k++){
            float z=1.673f+k*1.141f;
            if((s==1)==(k==0)){
                for(int i=-1;i<=1;i+=2){
                    var foot=P(2.844f,3.686f,z+.213f*i);
                    g.Rod(foot,foot+Y*.079f,.172f,.18f,Tire,12);
                    g.Rod(foot+Y*.079f,foot+Y*.731f,.175f,.175f,Red,12);
                    g.Rod(foot+Y*.731f,foot+Y*.812f,.175f,.078f,"d65026",12);
                    g.Rod(foot+Y*.81f,foot+Y*.909f,.044f,.042f,Zinc,8);
                    g.Rod(foot+Y*.908f,foot+Y*.935f,.088f,.091f,Gold,9);
                    g.Rod(foot+Y*.336f,foot+Y*.49f,.176f,.176f,White,12);
                    Wire(g,foot+Y*.871f,foot+Y*.271f+N*.211f,.113f,.018f,9);
                }
                for(int l=0;l<2;l++)Slab(2.594f,3.901f+l*.412f,z,.089f,.072f,1.036f,Iron);
            }else{
                Crate(g,P(2.838f,3.682f,z-.162f),.597f,0);
                Crate(g,P(2.839f,3.684f,z+.311f),.312f,2);
                Crate(g,P(2.839f,4.277f,z-.186f),.253f,1);
                // Cinched canvas ties over the actual top of the case.
                for(int j=-1;j<=1;j+=2){
                    float strap=z-.162f+.218f*j;
                    Slab(2.526f,3.976f,strap,.031f,.619f,.043f,leather);
                    Slab(2.831f,4.292f,strap,.647f,.028f,.044f,leather);
                    Slab(2.495f,3.922f,strap,.037f,.102f,.063f,brass);
                }
            }
        }
    }
}
