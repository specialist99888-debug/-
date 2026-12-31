using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using A=Contract.Animal;
using K=Contract.Breed;
using State=Contract.Temper;

public sealed partial class WildArt
{
    static Geo RavenChest(){
        var g=new Geo();
        Coat(g,"^394461","^252a44","^242036","191827",
            (-.245f,0,.052f,.036f,.053f),(-.123f,0,.104f,.114f,.101f),(.045f,.004f,.123f,.13f,.147f),
            (.123f,.036f,.089f,.089f,.134f),(.166f,.041f,.035f,.055f,.095f));
        for(int i=0;i<5;i++){
            V a=P((i-2)*.034f,-.004f,.142f-.015f*Mathf.Abs(i-2));
            Leaf(g,a+Up*.056f,a,a-Up*(.132f-.017f*Mathf.Abs(i-2)),Side*.031f,F*.026f,"343151","252238");
        }
        return g;
    }
    static Geo RavenHead(){
        var g=new Geo();
        Coat(g,"^384462","^282845","^221e32","191520",
            (-.118f,.013f,.056f,.062f,.043f),(-.036f,.023f,.098f,.092f,.111f),(.056f,.016f,.089f,.081f,.106f),
            (.109f,.004f,.048f,.047f,.045f));
        Coat(g,"414357","292638","191929","1a1927",(.07f,.021f,.076f,.026f,.056f),
            (.16f,.019f,.044f,.017f,.052f),(.225f,-.014f,.019f,.019f,.023f),(.228f,-.045f,.008f,.009f,.009f));
        g.Rod(P(0,-.049f,.073f),P(0,-.031f,.227f),.027f,.003f,"171626",5);
        foreach(int s in Both){
            V e=P(s*.084f,.036f,.05f);
            g.Ball(e,V.one*.02f,"e8ae60",7,4);g.Ball(e+P(s*.01f,0,.005f),V.one*.014f,"17101f",7,4);
            g.Ball(e+P(s*.018f,.007f,.009f),V.one*.0049f,Glint,6,3);
            g.Rod(e+P(0,.026f,-.038f),e+P(0,.019f,.016f),.013f,.008f,"3a3658",6);
        }
        return g;
    }
    static Geo RavenTail(){
        var g=new Geo();
        for(int i=-3;i<=3;i++){
            int n=Mathf.Abs(i);
            Quill(g,P(.01f*i,0,0),P(.044f*i,.033f-.009f*n,-.432f+.032f*n),.041f,.015f,"1c1c30",n%2==0?"292944":"313454");
        }
        return g;
    }
    static Geo RestWing(int s){
        var g=new Geo();
        Coat(g,"^394361","^292e4b","^211f34","181523",
            (-.359f,-.053f,.007f,.017f,.014f),(-.234f,-.031f,.033f,.045f,.059f),(-.115f,0,.062f,.068f,.088f),
            (.006f,.012f,.066f,.075f,.098f),(.093f,.023f,.024f,.043f,.058f));
        for(int i=0;i<5;i++){
            float y=.049f-.026f*i;
            V p=P(s*(.055f-.002f*i),y,-.074f);
            Leaf(g,p+F*.117f,p,p+P(-s*.041f,-.044f,-.286f+.035f*i),Up*.027f,Side*(s*.012f),"343c5d","1c223c");
            Leaf(g,p+F*.103f,p+F*.041f+Side*(s*.009f),p-P(-s*.01f,.019f,.05f),Up*.021f,Side*(s*.009f),"435478","2e324f");
        }
        return g;
    }
    void BirdBones(int s){
        int i=(s+1)/2;
        var g=new Geo();
        g.Rod(P(-s*.041f,0,0),P(s*.237f,.031f,-.016f),.056f,.037f,"2d334c",7);
        g.Rod(P(s*.237f,.031f,-.016f),P(s*.314f,.008f,.083f),.038f,.021f,"34385a",7);
        for(int j=0;j<7;j++){
            float x=j*.044f;
            V from=P(x*s,.027f,.016f+j*.013f);
            Quill(g,from,P((x+.087f)*s,-.039f,-.26f+.016f*j),.051f,.019f,"19192d",j%2==0?"2c2d48":"222840");
            Quill(g,from+Up*.032f,P((x+.088f)*s,.007f,-.122f+.016f*j),.049f,.023f,"242941","435275");
        }
        wing[i]=Place(g,body,"Малые маховые",P(s*.081f,.05f,.046f));
        folded[i]=Place(RestWing(s),body,"Сложенное крыло",P(s*.086f,.021f,-.029f));
        g=new Geo();
        for(int j=0;j<9;j++){
            float angle=(j*10f+4)*Mathf.Deg2Rad;
            float length=.248f+.024f*j-.0026f*(j-4)*(j-4);
            V start=P(-s*.078f,.012f,.013f*(j-7));
            V tip=P(s*(Mathf.Sin(angle)*length+.023f),.038f-.013f*j,-Mathf.Cos(angle)*length-.042f);
            Quill(g,start,tip, .056f-j*.0014f,.014f,"161629",j%2==0?"33395a":"252943");
            Quill(g,start+Up*.021f,V.Lerp(start,tip,.71f)+Up*.01f,.047f,.009f,"252340","38466c");
        }
        fan[i]=Place(g,wing[i],"Длинные маховые",P(s*.279f,.022f,.065f));
        g=new Geo();
        V joint=P(0,-.078f,-.049f),toe=P(0,-.15f,-.009f);
        g.Rod(V.zero,joint,.027f,.013f,"272136",6);
        g.Rod(joint,toe,.014f,.008f,"493848",5);
        for(int toeId=-1;toeId<=2;toeId++){
            V p=toe+(toeId==2?-F*.045f:P(toeId*.035f,0,.064f));
            g.Rod(toe,p,.009f,.006f,"503b4a",5);
            g.Rod(p,p-Up*.01f,.006f,0,"211e2c",5);
        }
        limbs[i,0]=Place(g,body,"Лапа",P(s*.053f,-.066f,0));
    }
    void Leg(int s,bool front){
        int j=(front?0:2)+(s+1)/2;
        float w=deer?(front?.095f:.136f):.14f;
        string hair=deer?(stag?"^8b442a":"^ab542d"):"^5b3730",low=deer?"d09458":"452936";
        var g=new Geo();
        g.Ball(P(0,-.026f,0),P(w*.823f,w*1.41f,w*1.13f),hair,8,5);
        g.Rod(V.zero,-Up*.414f,w*.96f,w*.397f,hair,8);
        g.Rod(P(s*w*.21f,-.09f,-.012f),P(s*w*.017f,-.411f,-.027f),w*.76f,w*.32f,front?hair:low,7);
        g.Ball(-Up*.419f,V.one*(w*.427f),low,7,4);
        limbs[j,0]=Place(g,body,front?"Лопатка":"Бедро",V.zero);
        g=new Geo();
        g.Rod(V.zero,-Up*.36f,w*.413f,w*.251f,low,7);
        g.Rod(-Up*.201f,-Up*.367f,w*.315f,w*.244f,deer?"a56338":"392532",7);
        limbs[j,1]=Place(g,body,"Сустав",V.zero);
        g=new Geo();
        float k=deer?1f:.862f;
        g.Rod(P(0,.183f*k,-.048f),P(0,.056f,-.018f),.033f,.027f,deer?"694232":"37232e",7);
        g.Ball(P(0,.18f*k,-.048f),P( .036f,.046f,.039f),deer?"81513b":"3a242d",7,4);
        g.Rod(P(0,.172f*k,-.053f),P(0,.118f*k,-.088f),.023f,.002f,Onyx,5);
        foreach(int split in Both){
            var rot=Q.Euler(0,split*9,0);
            g.Box(P(split*.024f,.025f,.016f),P(.043f,.05f,.11f),Onyx,rot);
            g.Rod(P(split*.024f,.051f,-.014f),P(split*.028f,.026f,.053f),.032f,.018f,"432e2f",6);
        }
        limbs[j,2]=Place(g,body,"Раздвоенное копыто",V.zero);
    }
    static void Reach(Transform t,V origin,V tip,float length){
        V d=tip-origin;
        t.localPosition=origin;t.localScale=P(1,d.magnitude/length,1);
        t.localRotation=Q.FromToRotation(-Up,d);
    }
    void Step(int j,float pace,float bow,float stride,float offset,bool terrain){
        bool front=j<2;
        int s=j%2==0?-1:1;
        V anchor=P(s*(deer?.181f:.227f),-.021f,front?.331f:-.414f);
        float leap=Mathf.Max(0,Mathf.Sin(offset));
        float extension=Mathf.Cos(offset)*stride;
        V pad=anchor+P(.014f*s,.021f-height-bow+leap*leap*pace*(deer?.31f:.191f),extension);
        if(terrain&&fallen<.01f){
            V at=body.TransformPoint(pad);
            float floor=District.Height(at.x,at.z);
            pad.y+=Mathf.Clamp((floor-at.y)/root.localScale.y,-.36f,.36f)+leap*leap*pace*(deer?.31f:.191f);
        }
        pad=V.Lerp(pad,anchor+P(-s*.048f,-height*.64f,front?-.34f:.32f),fallen);
        V ankle=pad+P(0,deer?.18f:.155f,-.048f);
        V joint=V.Lerp(anchor,ankle,.541f);
        float difference=(ankle-anchor).magnitude;
        float fold=Mathf.Clamp01(1-difference/(height*.92f));
        joint.z+=(front?-1:1)*((front?.065f:.12f)+.29f*fold)*(deer?1:.71f);
        Reach(limbs[j,0],anchor,joint,.42f);
        Reach(limbs[j,1],joint,ankle,.36f);
        limbs[j,2].localPosition=pad;
        limbs[j,2].localRotation=Q.Euler(-leap*pace*20f,0,0);
    }
    public void Show(bool display){
        if(root.gameObject.activeSelf!=display)root.gameObject.SetActive(display);
    }
    public void Pose(A a,float time,float dt,bool guest=false,bool terrain=true){
        Show(true);bool cut=serial!=a.serial||(root.position-a.p).sqrMagnitude>7*7;
        serial=a.serial;float blend=cut||!guest?1:1-Mathf.Exp(-dt*15.3f);
        V ground=V.Lerp(root.position,a.p,blend);
        if(terrain&&a.air<.001f&&guest)ground.y=District.Height(ground.x,ground.z);
        root.SetPositionAndRotation(ground,Q.Slerp(root.rotation,Q.Euler(0,a.yaw,0),blend));
        float age=time+seed;
        float motion=Mathf.Clamp01(a.speed*(bird?1.1f:.758f)),gallop=Mathf.InverseLerp(2,7,a.speed);
        float graze=a.mode==State.Graze?1:0,wingbeat=a.air>.012f||a.mode==State.Flee?1:0;
        float alarm=a.mode==State.Alert||a.mode==State.Rush?1:0;
        grazing=Mathf.MoveTowards(grazing,graze,cut?1:dt*(graze>0?1.23f:3.85f));
        startled=Mathf.MoveTowards(startled,alarm,cut?1:dt*5);
        flying=Mathf.MoveTowards(flying,wingbeat,cut?1:dt*7);
        float fall=a.mode==State.Resting?1:a.mode==State.Falling?1-Mathf.Clamp01(a.left/Contract.CollapseTime):0;
        fallen=Mathf.SmoothStep(0,1,fall);
        phase+=dt*(bird?Mathf.Lerp(9,24,flying):Mathf.Lerp(5.1f,16.9f,gallop))*(1-fallen);
        float hear=Mathf.Sin(age*2.7f)*(1-fallen),sway=Mathf.Sin(age*1.3f)*(1-fallen);
        float bow=(hear*.009f+Mathf.Sin(phase*2)*motion*(.016f+.027f*gallop))*(1-fallen);
        body.localPosition=Up*Mathf.Lerp(height+bow,bird?.087f:deer?.254f:.304f,fallen);
        body.localRotation=Q.Euler(-motion*gallop*3.1f*Mathf.Cos(phase),0,(serial%2==0?1:-1)*fallen*91);
        if(bird){
            float beat=Mathf.Sin(phase);
            neck.localRotation=Q.Euler(grazing*(19+Mathf.Max(0,hear)*48)-startled*17-flying*25,sway*(1-flying)*34,0);
            skull.localRotation=Q.Euler(grazing*16+flying*18,0,hear*14);
            tail.localRotation=Q.Euler(hear*5-flying*12,sway*5,0);
            foreach(int s in Both){
                int j=(s+1)/2;
                bool spread=flying>.16f;
                if(wing[j].gameObject.activeSelf!=spread)wing[j].gameObject.SetActive(spread);
                if(folded[j].gameObject.activeSelf==spread)folded[j].gameObject.SetActive(!spread);
                folded[j].localRotation=Q.Euler(0,0,s*(sway*4+startled*6));
                float down=Mathf.Lerp(-23,beat*46+6,flying);
                wing[j].localRotation=Q.Euler(0,s*78*(1-flying),0)*Q.Euler(0,0,s*down);
                fan[j].localRotation=Q.Euler(0,s*(7+37*(1-flying)),0)*Q.Euler(0,0,s*(Mathf.Sin(phase-.9f)*29*flying-8));
                limbs[j,0].localRotation=Q.Euler(flying*82+motion*(1-flying)*s*beat*28,0,0);
            }
            return;
        }
        float tilt=deer?grazing*(118+hear*2.7f)-startled*9+gallop*20:grazing*(22+hear*4)-startled*9;
        neck.localPosition=deer?P(0,.047f-grazing*.174f,.397f+grazing*.1f):P(0,.014f,.316f);
        neck.localRotation=Q.Euler(tilt+sway*3*(1-gallop),sway*10*(1-motion),-13*fallen);
        skull.localRotation=Q.Euler(-tilt*(deer?.54f:.38f)+hear*3,hear*(1-motion)*7,fallen*27);
        tail.localRotation=Q.Euler(deer?gallop*98-8:12*hear,sway*13,hear*18);
        foreach(int s in Both){
            float twitch=Mathf.Pow(Mathf.Max(0,Mathf.Cos(3.9f*age+s*1.22f)),23);
            ear[(s+1)/2].localRotation=Q.Euler(0,s*(twitch*31+gallop*29),s*(startled*19-twitch*22));
        }
        float stride=motion*Mathf.Lerp(.221f,deer?.463f:.347f,gallop);
        for(int j=0;j<4;j++){
            // Diagonal pairs at a trot, hind pair gathers under the trunk in a bound.
            float step=phase+(j<2?0:Mathf.PI)+(j%2==0?0:Mathf.Lerp(Mathf.PI,.59f,gallop));
            Step(j,motion,bow,stride,step,terrain);
        }
    }
}
