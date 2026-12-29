using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static ShiftArt;

// A fitted work glove in the coordinate system of the *handle*. The wrist
// is a socket on the glove, not the centre of the object or of the fist.
public sealed partial class HandArt
{
    readonly V[] sleeveSocket=new V[EquipmentModels.Count];
    readonly Transform[] grasp=new Transform[EquipmentModels.Count];
    static readonly V axeHeel=new(.104f,-.322f,.356f),axeEye=new(.428f,.087f,.551f);

    // One closed, bevelled tube follows each finger around the handle. Straight
    // segments in the centre of a finger bend at the joints. The inner surface
    // uses darker leather, and the back has stitched patches and a ribbed welt.
    static void Digit(Geo g,V[] path,V across,float radius,bool thumb=false){
        const int facets=10;
        V[] prev=new V[facets],next=new V[facets];
        int end=path.Length-1;
        V up=across;
        for(int i=0;i<=end;i++){
            V tangent=(path[Mathf.Min(i+1,end)]-path[Mathf.Max(0,i-1)]).normalized;
            V outwards=V.Cross(up,tangent).normalized;
            up=V.Cross(tangent,outwards).normalized;
            float size=i==end?.46f:i==end-1?.89f:i==0?.93f:i==2?1.03f:.986f;
            for(int j=0;j<facets;j++){
                float angle=(j+.5f)*Mathf.PI*2/facets;
                next[j]=path[i]+radius*size*(outwards*Mathf.Cos(angle)*1.12f+up*Mathf.Sin(angle));
            }
            if(i>0){
                for(int j=0;j<facets;j++){
                    int k=(j+1)%facets;
                    bool pad=j>=2&&j<=6;
                    bool ridge=j==9||j==0||j==8;
                    string color=pad?(j==4?"4c2921":"78351d"):
                        j==7?"7d391b":j==1?"ab451c":thumb?(i<3?"d76019":"ed7825"):
                        i==end?"aa461c":i<3?"e66a1d":"d85918";
                    g.Quad(prev[j],next[j],next[k],prev[k],color);
                    if(ridge&&(i==2||i==4||i==6)){
                        V a=V.Lerp(prev[j],next[j],.12f),b=V.Lerp(prev[k],next[k],.12f);
                        V lift=(a+b-2*V.Lerp(path[i-1],path[i],.12f)).normalized*.00048f;
                        g.Quad(a+lift,b+lift,V.Lerp(b,next[k],.148f)+lift,V.Lerp(a,next[j],.148f)+lift,"79351e");
                    }
                }
            }
            if(i==0||i==end)for(int j=0;j<facets;j++)g.Tri(path[i],next[j],next[(j+1)%facets],i==0?"924529":"73371d");
            (prev,next)=(next,prev);
        }
    }

    // Width and thickness describe the two radii of the grip. The fingers
    // travel over the far side of the haft, the thumb opposes them on the near
    // side. This leaves an actual open bore all the way through the hand.
    static V Wrap(Geo g,V hub,V axis,V side,float width,float depth,bool firearm=false){
        V u=axis.normalized,x=V.ProjectOnPlane(side,u).normalized,z=V.Cross(x,u).normalized;
        V P(float r,float h,float f)=>hub+x*r+u*h+z*f;
        float back=width+.021f;
        V wrist=P(width+.053f,-.022f,-depth-.037f);
        V heel=P(back+.002f,-.008f,-.012f);
        // Tapered cross sections, with a flat pressure zone next to the handle.
        V[] bottom=new V[10],top=new V[10];
        for(int i=0;i<5;i++){
            float s=i==0?.49f:i==1?.91f:i==2?1:i==3?.94f:.61f;
            float y=i switch {0=>-.056f,1=>-.042f,2=>-.009f,3=>.032f,_=>.05f};
            float lean=i==0?-.016f:i==1?-.011f:i==4?.003f:0;
            for(int j=0;j<10;j++){
                float a=j*Mathf.PI/5;
                top[j]=P(back+.022f*s*Mathf.Cos(a),y,lean+s*(depth+.014f)*Mathf.Sin(a));
            }
            for(int j=0;j<10;j++){
                int k=(j+1)%10;
                if(i>0)g.Quad(bottom[j],bottom[k],top[k],top[j],j==5||j==4?"632d21":j>6?"ac4316":j==0||j==9?"e96819":"cd5214");
                if(i==0||i==4)g.Tri(top[j],top[k],P(back,y,lean),"a34412");
            }
            (bottom,top)=(top,bottom);
        }
        V toPalm=(heel-wrist).normalized;
        g.Rod(wrist,heel,.039f,.036f,"a73c16",10);
        g.Rod(wrist-toPalm*.002f,wrist+toPalm*.009f,.042f,.041f,"301e1e",12);
        g.Rod(wrist+toPalm*.0085f,wrist+toPalm*.014f,.0412f,.0405f,"85401e",12);
        g.Rod(wrist+toPalm*.0135f,wrist+toPalm*.016f,.0409f,.0406f,"eda64d",12);
        for(int j=-2;j<3;j++){
            V a=wrist+toPalm*.013f+u*(j*.0096f);
            V b=P(back+.018f,.012f+j*.013f,-depth*.69f);
            V ridge=V.Cross(toPalm,u).normalized;
            if(V.Dot(ridge,x)<0)ridge=-ridge;
            a+=ridge*(.04f-j*j*.00135f);
            g.Tri(a+u*.0028f,a-u*.003f,b,"6b321e");
        }
        int count=firearm?3:4;
        for(int f=0;f<count;f++){
            float y=(firearm?.0205f:.037f)-f*.0251f;
            float r=f==count-1?.0111f:.01235f;
            float spread=1-(f==count-1?.116f:f==1?-.047f:0);
            float a=width+r*1.22f,b=depth+r*1.23f;
            float Angle(int k)=>k switch {0=>.28f,1=>.78f,2=>1.29f,3=>1.89f,4=>2.46f,5=>2.99f,6=>3.51f,7=>3.86f,_=>4.02f};
            var path=new V[9];
            for(int k=0;k<path.Length;k++){
                float arc=Angle(k)*spread;
                float flat=firearm?1.07f:1;
                path[k]=P(a*Mathf.Cos(arc)*flat,y-.004f*Mathf.Sin(arc)+k*.00036f,b*Mathf.Sin(arc)*flat);
            }
            Digit(g,path,u,r);
        }
        if(firearm){
            // The index finger goes inside the trigger guard, above the three
            // fingers on the pistol grip. Keep it clear of the receiver walls.
            Digit(g,new[]{P(back,.031f,.011f),P(back,.038f,.032f),
                new V(width+.02f,-.076f,.006f),new V(.044f,-.075f,.035f),
                new V(.024f,-.080f,.055f),new V(.005f,-.083f,.057f),
                new V(-.009f,-.086f,.05f)},u,.0118f);
        }
        // Separate the pad of the opposable thumb from the flexed index.
        float th=firearm?.024f:.035f;
        V[] thumb={
            P(back+.004f,-.007f,-depth*.81f),
            P(back+.007f,.005f,-depth-.013f),
            P(back+.002f,.014f,-depth-.021f),
            P(width+.003f,th-.006f,-depth-.024f),
            P(width*.45f,th-.002f,-depth-.022f),
            P(-width*.18f,th-.002f,-depth-.02f),
            P(-width*.68f,th-.005f,-depth-.016f),
            P(-width*.96f,th-.008f,-depth-.014f)};
        Digit(g,thumb,-u,.0163f,true);
        return wrist;
    }

    void Tailor(){
        for(int i=0;i<tools.Length;i++){
            var leather=new Geo();
            V axis=Y,side=X,centre=V.zero;
            float w=.0335f,d=.0335f;
            switch(i){
                case 0:
                    axis=(axeEye-axeHeel).normalized;
                    centre=Upper(i,0);
                    side=V.Cross(axis,Z).normalized;
                    side=Q.AngleAxis(-18,axis)*side;
                    w=d=.026f;break;
                case 1:
                    axis=-Z;centre=new V(0,.222f,.012f);w=.037f;d=.029f;break;
                case 2:
                    axis=new V(0,.132f,.08f);
                    centre=new V(0,-.116f,-.077f);w=.044f;d=.038f;break;
                case 3:
                    axis=new V(0,.145f,.053f);
                    centre=new V(0,-.111f,-.046f);w=.031f;d=.031f;break;
                case Contract.Launcher:
                    axis=new V(0,.169f,.055f);centre=new V(0,-.106f,-.041f);
                    w=.035f;d=.036f;break;
                case 5:centre=-Y*.012f;w=.034f;d=.025f;break;
                case 6:side=Q.AngleAxis(-36,Y)*X;centre=Upper(i,0);w=d=.032f;break;
                default:centre=-Y*.011f;break;
            }
            if(ToolStroke.Active(i))PivotHands(i);
            sleeveSocket[i]=Wrap(leather,centre,axis,side,w,d,i==2||i==3||i==Contract.Launcher);
            grasp[i]=leather.Make(tools[i],"Хват     "+EquipmentModels.Names[i]);
        }
    }

    void SeatSleeve(int slot){
        var tool=tools[slot];
        V wrist=InView(grasp[slot].TransformPoint(sleeveSocket[slot]));
        right.Show(false,true);
        V elbow=new V(slot==1?.643f:.52f,slot==1?-.583f:-.5f,.133f);
        right.SleeveTo(wrist,elbow,.815f);
        if(slot==1){
            V rest=InView(tool.TransformPoint(new V(-.082f,-.157f,.004f)));
            left.Hold(rest,wrists.localRotation*tool.localRotation*Q.Euler(-6,56,170),.38f,.46f);
        }
    }
}
