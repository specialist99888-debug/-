using UnityEngine;
using V=UnityEngine.Vector3;

public static partial class Outposts {
    // All dimensions below are in site space. The walking surfaces, hardware
    // and pilings use the same end points, even on a short crosswalk.
    static void Landing(Geo g,V a,V b,float width){
        V d=(b-a).normalized,side=V.Cross(Y,d);
        float len=(b-a).magnitude;
        int n=Mathf.Max(1,Mathf.CeilToInt((len-.52f)/3.45f));
        V prev=V.zero;
        for(int i=0;i<=n;i++){
            V mid=V.Lerp(a+d*.277f,b-d*.277f,(float)i/n);
            g.Bar(mid-side*(width*.5f+.18f)+Y*.029f,mid+side*(width*.5f+.18f)+Y*.029f,.24f,.27f,Board);
            for(int k=-1;k<=1;k+=2){
                V off=k*side*(width*.5f-.174f);
                V p=mid+off;
                Column(g,p-Y*1.531f,1.79f,.153f,Creosote,7);
                if(len<6)continue;
                // Keep both exits, the controls and the crane completely open.
                bool main=Mathf.Abs(a.x)<.001f&&Mathf.Abs(b.x)<.001f;
                bool letThrough=main ? (p.z< -6.68f||Mathf.Abs(p.z+3)<3f||p.x<0&&p.z<.7f||p.z>12.1f)
                    : i==0||i==n||Mathf.Abs(Mathf.Abs(p.x)-14)<2.33f&&p.z> -3f&&p.z< -1;
                if(letThrough)continue;
                p=mid+side*k*(width*.5f+.008f);
                float rise=i%3==0?1.06f:.77f;
                Column(g,p-Y*.83f,.83f+rise,.128f,Timber(2*i+1),8);
                Column(g,p+Y*(rise-.235f),.112f,.135f,Metal,8);
                Column(g,p+Y*rise,.046f,.132f,i%4==0?Gold:"b78354",8);
                V front=p-side*k*.131f+Y*.497f;
                g.Rod(front,front+side*k*.06f,.037f,.043f,Silver,5);
                if(i==0||i==n)continue;
                if(main&&prev.z>.1f&&mid.z<11.62f&&k>0)
                    Cable(g,prev+side*k*(width*.5f+.008f)+Y*.583f,p+Y*.583f,.203f,.045f);
            }
            prev=mid;
        }
    }

    // Right may point along either world axis. Frame, glazing and weather
    // boards all share this basis so the reverse elevation also reads well.
    static void Sash(Geo g,Geo lit,V origin,V right,float width,float height,int type){
        V front=V.Cross(Y,right);
        var q=Quaternion.LookRotation(-front);
        void Plate(float x,float y,float z,float w,float h,float depth,string col){
            g.Box(origin+right*x+Y*y+front*z,P(w,h,depth),col,q);
        }
        Plate(0,0,0,width+.268f,height+.228f,.156f,Creosote);
        Plate(0,0,.086f,width+.02f,height+.03f,.055f,Coal);
        for(int j=-1;j<=1;j+=2){
            for(int k=-1;k<=1;k+=2){
                var p=origin+right*j*width*.25f+Y*k*height*.25f+front*.122f;
                g.Box(p,P(width*.5f-.103f,height*.5f-.092f,.032f),k>0?"577681":"33414a",q);
                if(type==1)lit.Box(p+front*.022f,P(width*.5f-.11f,height*.5f-.095f,.023f),k>0?Amber:"!c37e32",q);
            }
            Plate(j*(width*.5f+.057f),0,.085f,.126f,height+.2f,.172f,Wood);
            Plate(0,j*(height*.5f+.078f),.119f,width+.483f,.157f,j>0?.27f:.364f,Timber(type+2));
        }
        Plate(0,0,.14f,width,.087f,.08f,Board);
        Plate(0,0,.141f,.092f,height,.083f,Board);
        if(type==0||type==3){
            var v=right*(width*.5f+.087f)+Y*(type==3?.469f:-.35f);
            var p=origin+front*.232f;
            g.Bar(p-v,p+v,.214f,.078f,Timber(type+1));
            foreach(int k in new[]{-1,1}){
                V a=p+k*v*.912f;
                g.Rod(a,a+front*.071f,.04f,.039f,Silver,6);
            }
        }
        if(type==2||type==3){
            float x=(width*.5f+.533f)*(type==3?-1:1);
            Plate(x,0,.045f,.756f,height+.132f,.147f,Creosote);
            for(int i=0;i<8;i++)Plate(x,(i-3.5f)*height*.119f,.154f,.679f,height*.105f,.095f,Timber(2*i+type));
            for(int j=-1;j<=1;j+=2)Plate(x,j*height*.344f,.199f,.802f,.078f,.052f,Metal);
        }
    }

    static void StiltHouse(Geo g,Geo lit,float x,float z,float eave,bool bell){
        var rear=P(x,0,z+4.069f);
        int height=Mathf.RoundToInt(eave/.325f);
        for(int j=0;j<height;j++)g.Box(rear+Y*((j+.5f)*eave/height)-Z*.034f,P(8.06f,eave/height-.018f,.108f),j<3?"443336":Timber(j*7));
        for(int k=-1;k<=1;k+=2){
            var v=rear+X*k*3.89f;
            g.Box(v+Y*(eave*.5f),P(.284f,eave+.185f,.326f),Creosote);
            g.Bar(v+Y*(eave-1.11f),v+Y*(eave-.084f)-k*X*1.32f,.22f,.196f,Wood);
            Sash(g,lit,rear+X*k*2.013f+Y*2.146f,-X,1.738f,1.367f,bell?1:k<0?0:3);
            Sash(g,lit,P(x+k*4.039f,2.067f,z-.41f),Z*k,2.046f,1.79f,bell?0:k<0?2:1);
            for(int j=-1;j<=1;j++){
                V a=P(x+3.782f*k,0,z+j*3.805f);
                Column(g,a-Y*1.933f,2.307f,.23f,Board,7);
                Column(g,a+.29f*Y,.14f,.243f,Metal);
                g.Bar(a-Y*.31f,a-X*k*1.2f+Y*.139f,.182f,.229f,Creosote);
            }
            V corner=P(x+k*4.323f,eave+.024f,z+4.119f);
            g.Bar(corner+Y*.092f,corner+Z*.092f+X*k*.032f-Y*(eave-.542f),.135f,.181f,Dull);
            g.Bar(corner,corner-X*k*.47f,.147f,.157f,Metal);
            for(int j=-1;j<=1;j+=2)g.Bar(P(x+k*4.218f,eave+.039f,z+4.532f*j),P(x+k*4.218f,eave+.039f,z),.156f,.232f,Metal);
        }
        g.Box(rear+Y*(eave-.147f),P(8.634f,.231f,.298f),Creosote);
        if(bell){
            g.Box(rear+Y*4.937f,P(6.326f,2.733f,.149f),Board);
            for(int j=-3;j<=3;j++){
                V a=rear+X*j*.849f+Y*4.942f;
                g.Box(a+Z*.107f,P(.697f,2.436f,.153f),Coal);
                for(int l=-3;l<=3;l++)g.Box(a+Z*.212f+Y*l*.325f,P(.75f,.198f,.171f),Wood,Rx(-27));
            }
        }
        // Both gables have barge boards. A short rope and a red lifebuoy
        // signal a mooring on the approach from across the water.
        g.Bar(rear+Y*(eave+2.449f),rear+Y*(eave-.21f),.25f,.19f,Wood);
        var ring=rear+Y*1.838f+Z*.244f;
        g.Box(ring-Z*.168f+Y*.476f,P(.174f,.229f,.274f),Metal);
        for(int j=0;j<16;j++){
            var a=ring+Rz(j*22.5f)*Y*.472f;
            var b=ring+Rz((j+1)*22.5f)*Y*.472f;
            g.Rod(a,b,.107f,.107f,j%4==0?Bone:"bf4427",6);
        }
    }

    static void MillRear(Site s,Geo g,Geo lit){
        // The original mill has a deep storage bay and an inset attic. Follow
        // both eaves, instead of bridging across the step with a floating wall.
        const float rear=13.534f;
        for(int i=-12;i<=12;i++){
            float x=5+i*.48f;
            B(g,x,5.977f,rear,.462f,4.383f,.156f,Timber(i+16));
            float h=6.294f-Mathf.Abs(i)*.304f;
            B(g,x,8.118f+h*.5f,12.668f,.46f,h,.187f,Timber(i*7+21));
        }
        B(g,5,8.13f,13.089f,12.43f,.253f,1.176f,Creosote);
        B(g,5,8.323f,13.243f,12.609f,.167f,1.426f,Metal,Rx(10));
        B(g,5,10.474f,12.847f,12.512f,.251f,.256f,Creosote);
        for(int k=-1;k<=1;k+=2){
            float outer=5+6.195f*k;
            B(g,5+5.846f*k,5.926f,13.624f,.321f,4.405f,.221f,Creosote);
            for(int j=0;j<2;j++){
                B(g,5+(1.915f+j*3.746f)*k,10.56f,12.801f,.197f,4.857f-j*3.171f,.26f,Board);
                g.Bar(P(5+k*(.08f+2.917f*j),4,13.618f),P(5+k*(2.834f+2.917f*j),7.883f,13.618f),.221f,.182f,Board);
            }
            g.Bar(P(5+k*6.353f,10.379f,13.661f),P(5,14.315f,13.661f),.285f,.289f,Creosote);
            g.Bar(P(5+k*5.76f,8.36f,12.85f),P(5+k*3.72f,10.382f,12.85f),.274f,.139f,Creosote);
            Sash(g,lit,P(5+3.173f*k,6.195f,13.746f),-X,2.77f,1.754f,k<0?1:0);
            Sash(g,lit,P(outer,9.273f,8.135f),Z*k,3.567f,1.59f,k==1?1:0);
            B(g,outer,8.207f,9.201f,.264f,.263f,7.805f,Creosote);
            for(int j=0;j<=3;j++){
                float z=5.79f+j*2.246f;
                B(g,outer,9.692f,z,.189f,2.811f,.184f,Creosote);
                g.Bar(P(outer,10.382f,z),P(outer+k*.432f,10.822f,z),.174f,.16f,Wood);
            }
            float rail=5+k*7.408f;
            for(int i=0;i<4;i++){
                V a=P(rail,3.737f,14.187f-i*2.244f);
                if(k>0&&i>0)continue;
                g.Box(a+Y*.598f,P(.158f,1.297f,.176f),Creosote);
                if(i==3||k>0)continue;
                for(int j=1;j<=2;j++)g.Bar(a+Y*(j*.588f),a+Y*(j*.588f)-Z*2.256f,.132f,.121f,Board);
            }
        }
        for(int j=-3;j<=3;j++){
            V a=P(5+j*2.47f,3.74f,14.187f);
            g.Box(a+Y*.65f,P(.183f,1.331f,.179f),Creosote);
            if(j==3)continue;
            for(int i=1;i<=2;i++)g.Bar(a+Y*(i*.59f),a+Y*(i*.59f)+X*2.47f,.117f,.154f,Timber(j*5));
        }
        s.Block(5,4.34f,14.187f,14.95f,1.194f,.158f);
        s.Block(-2.409f,4.34f,10.812f,.164f,1.194f,6.854f);
        // Exhaust fan and a pair of flues returning into the saw room.
        V fan=P(5,12.011f,12.857f);
        g.Rod(fan-Z*.111f,fan+Z*.058f,1.11f,1.119f,Metal,12);
        g.Rod(fan+Z*.041f,fan+Z*.08f,.955f,.955f,Coal,12);
        for(int j=0;j<6;j++){
            var rot=Rz(j*60);
            g.Box(fan+rot*Y*.53f+Z*.119f,P(.354f,.824f,.054f),Zinc(j+3),rot*Ry(25));
        }
        g.Rod(fan+Z*.097f,fan+Z*.21f,.31f,.263f,Rust,8);
        for(int j=0;j<2;j++){
            V a=P(5-.342f+j*.67f,4.13f,13.735f);
            g.Rod(a,a+Y*3.932f,.191f,.191f,Dull,7);
            for(int i=0;i<3;i++)Column(g,a+Y*(i*1.72f),.136f,.237f,Silver,7);
        }
    }
}
