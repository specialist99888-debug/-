using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

// The fixed perimeter wire is mounted on a pair of steel flare launchers.
// The travelling cable in the forest has two independent, portable feet.
public sealed class SnareArt
{
    const string Dark="241d2a",Shell="423746",Lip="978d84",Ochre="bf6026",Gold="f7b443",
        Lamp="!ff5834",Fire="!ffce62",Cinder="6a3024",Spring="a8866c",Chalk="ffdc9b";
    public readonly Transform root;
    readonly Transform[] claws=new Transform[2],ends=new Transform[2];
    readonly Transform live;
    readonly Transform[] tongues=new Transform[2];
    static V X=>V.right;
    static V Y=>V.up;
    static V Z=>V.forward;
    static V P(float x,float y,float z)=>new V(x,y,z);
    static Q Turn(float z)=>Q.AngleAxis(z,V.forward);
    bool tension;
    float kick;
    public SnareArt(Transform gate){
        root=ShiftArt.Joint(gate,"Пороговая растяжка",Z*Contract.WireOffset);
        const float span=Contract.WinchHalfWidth;
        var g=new Geo();
        for(int i=0;i<2;i++){
            int s=i*2-1;
            V spot=X*(s*span);
            g.Box(spot+Y*.037f,P(.464f,.086f,.576f),Shell);
            g.Box(spot+Y*.112f,P(.371f,.114f,.451f),Lip);
            g.Box(spot+Y*.498f,P(.26f,.691f,.353f),Ochre);
            g.Box(spot+Y*.443f,P(.143f,.611f,.376f),Dark);
            for(int j=0;j<4;j++){
                V a=spot+Y*(.266f+.119f*j);
                g.Box(a,P(.126f,.057f,.388f),Gold,Turn(s*-33));
                V basePin=spot+P(.165f*((j&1)==0?1:-1),0,.211f*(j<2?1:-1));
                g.Rod(basePin-Y*.084f,basePin+Y*.109f,.027f,.036f,Dark,6);
                g.Rod(basePin+Y*.098f,basePin+Y*.131f,.048f,.047f,Gold,6);
            }
            V reel=spot+Y*.678f;
            g.Rod(reel-Z*.117f,reel+Z*.117f,.268f,.263f,Dark,12);
            for(int r=0;r<6;r++){
                V thread=reel+Z*(r*.038f-.123f);
                g.Rod(thread,thread+Z*.031f,.268f,.272f,Spring,14);
            }
            for(int f=-1;f<=1;f+=2){
                V rim=reel+Z*(f*.142f);
                g.Rod(rim-Z*.041f,rim+Z*.041f,.288f,.288f,Shell,14);
                g.Rod(rim,rim+Z*(f*.053f),.244f,.243f,Lip,14);
                g.Rod(rim,rim+Z*(f*.067f),.202f,.2f,Dark,14);
                g.Rod(rim,rim+Z*(f*.086f),.092f,.079f,Gold,6);
                for(int n=0;n<6;n++){
                    var q=Turn(n*60);
                    g.Box(rim+q*P(0,.162f,f*.069f),P(.044f,.054f,.021f),Gold,q);
                }
            }
            V hat=spot+Y*.987f;
            g.Box(hat,P(.222f,.106f,.247f),Dark);
            g.Rod(hat,hat+Y*.146f,.086f,.081f,Lamp,10);
            g.Box(hat+Y*.164f,P(.196f,.06f,.216f),Shell);
            var lever=new Geo();
            lever.Rod(V.zero,-X*(.368f*s)+Y*.233f,.05f,.046f,Lip,7);
            lever.Rod(-X*(.234f*s)+Y*.153f,-X*(.38f*s)+Y*.242f,.074f,.07f,Cinder,8);
            for(int j=0;j<4;j++)lever.Box(P(-s*(.271f+.029f*j),.176f+j*.018f,0),P(.017f,.146f,.079f),Ochre,Turn(-s*36));
            claws[i]=lever.Make(root,"Взвод");
            claws[i].localPosition=reel+Y*.041f+Z*.201f;
            var flash=new Geo();
            for(int f=0;f<10;f++){
                var turn=Turn(f*36);
                ShiftArt.Lock(flash,V.zero,turn*P(0,.435f+.243f*Mathf.Sin(f*33.1f),.096f),
                    turn*X*.052f,Z*.11f,f%3==0?Fire:Lamp,Gold);
            }
            tongues[i]=flash.Make(root,"Срыв стопора");
            tongues[i].localPosition=reel;
            var lash=new Geo();
            for(int wire=0;wire<2;wire++){
                V last=V.zero;
                for(int j=1;j<=18;j++){
                    float a=j/18f;
                    V next=P(-s*(span-.047f)*a,-.27f*a*(2-a),wire==0?.057f:-.063f);
                    lash.Rod(last,next,.023f,.022f,j%4==0?Chalk:Lip,5);
                    if(wire==1&&j%3==0&&j<18)lash.Rod(next-Y*.07f,next+Y*.07f,.033f,.013f,Lip,5);
                    last=next;
                }
            }
            ends[i]=lash.Make(root,"Тетива");
            ends[i].localPosition=reel;
        }
        g.Make(root,"Парные лебёдки");
        var trigger=new Geo();
        trigger.Box(V.zero,P(.321f,.238f,.199f),Dark);
        trigger.Box(V.zero,P(.243f,.171f,.214f),Cinder);
        for(int i=-1;i<=1;i++)trigger.Box(X*(i*.071f),P(.032f,.104f,.221f),Lamp,Turn(-21));
        live=trigger.Make(root,"Запал");
        live.localPosition=Y*.416f;
        Pose(true,0,0);
    }
    static void Set(Transform t,bool visible){
        if(t.gameObject.activeSelf!=visible)t.gameObject.SetActive(visible);
    }
    public void Show(bool on,bool trip,float dt){
        if(on){kick=0;tension=true;}
        else{
            if(tension&&trip)kick=.654f;
            else if(!trip)kick=0;
            tension=false;kick=Mathf.Max(0,kick-dt);
        }
        Set(root,on||kick>0);
        if(on||kick>0)Pose(on,kick>0?.654f-kick:0,kick);
    }
    void Pose(bool on,float age,float remains){
        float released=on?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.01f,.288f,age));
        float bend=on?0:Mathf.Sin(released*Mathf.PI);
        root.localPosition=Z*Contract.WireOffset-Y*(on?0:1.28f*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01(remains/.36f))));
        Set(live,on);
        for(int i=0;i<2;i++){
            int side=i*2-1;
            var strand=ends[i];
            strand.localRotation=Turn(side*31*bend);
            strand.localScale=P(1-.963f*released,1,1);
            claws[i].localRotation=Turn(side*(-9+released*92+11*bend));
            Set(tongues[i],!on&&age<.206f);
            tongues[i].localScale=V.one*(.061f+1.031f*Mathf.Clamp01(1-age*4.85f));
        }
    }
}
