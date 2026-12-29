using UnityEngine;
using V=UnityEngine.Vector3;

public static partial class Outposts
{
    sealed class SawAssembly{
        public Transform dial,pointer,throttle,pressure,hot,ready,handle,warning,brake,slack,belt,lockPin;
        public Transform[] lamps=new Transform[3];
        public Transform[] drums=new Transform[6];
        public float angle,crank;
    }
    static void CaseBody(Site s,Geo g,V foot,float width,string type){
        s.Block(foot+Y*.902f,P(width,1.804f,.915f));
        void Part(float x,float y,float z,float w,float h,float d,string c)
          =>g.Box(foot+P(x,y,z),P(w,h,d),c);
        Part(0,.067f,0,width+.082f,.134f,1.04f,Metal);
        Part(0,.52f,0,width-.182f,.88f,.741f,Tar);
        Part(0,1.25f,0,width,1.19f,.89f,"90502f");
        Part(0,1.23f,-.421f,width-.115f,1.091f,.091f,Metal);
        Part(0,1.861f,0,width+.101f,.135f,1.026f,Coal);
        Part(0,1.792f,-.48f,width-.083f,.114f,.081f,Gold);
        Part(0,1.788f,-.531f,width-.205f,.046f,.024f,Hot);
        for(int i=-1;i<=1;i+=2){
            Part(i*(width/2-.022f),1.25f,-.449f,.083f,1.105f,.066f,"dc8c38");
            Part(i*(width/2-.103f),.375f,-.35f,.078f,.49f,.096f,Dull);
            for(int j=-1;j<=1;j+=2){
                V v=foot+P(i*(width/2-.116f),1.195f+.454f*j,-.45f);
                g.Rod(v,v-Z*.041f,.029f,.031f,Silver,6);
            }
        }
        for(int n=0;n<6;n++)Part(0,.211f+n*.067f,-.39f,width*.61f,.032f,.071f,Coal);
        Sign(g,foot+P(0,2.117f,.224f),type,width-.07f,.309f,Coal,Hot);
        for(int i=-1;i<=1;i+=2)Part(i*.4f,1.961f,.243f,.048f,.264f,.053f,Metal);
    }
    static Transform Needle(Site s,Geo g,V centre,float rad,bool heat){
        g.Rod(centre+Z*.022f,centre-Z*.034f,rad,rad,Coal,26);
        g.Rod(centre-Z*.032f,centre-Z*.055f,rad*.923f,rad*.912f,"d2b077",26);
        g.Rod(centre-Z*.054f,centre-Z*.066f,rad*.845f,rad*.851f,"20262d",26);
        for(int j=0;j<=16;j++){
            float a=67.5f-135f*j/16;
            string hue=heat?(j>11?Red:j>8?Amber:Mint):j%8==0?Hot:Bone;
            V tick=centre-Z*.075f+Rz(a)*Y*(rad*.676f);
            g.Box(tick,P(rad*(j%4==0?.058f:.033f),rad*(j%4==0?.22f:.11f),.011f),hue,Rz(a));
        }
        var arrow=new Geo();
        arrow.Box(Y*rad*.238f,P(rad*.061f,rad*.865f,.013f),heat?Bone:Red);
        arrow.Rod(Z*.006f,-Z*.027f,rad*.134f,rad*.112f,Gold);
        var pivot=arrow.Make(s.root,heat?"Нагрев":"Подача");
        pivot.localPosition=centre-Z*.096f;return pivot;
    }
    static void SawShop(Site s,Geo g){
        var a=s.saw=new SawAssembly();
        V left=Station(0,0),right=Station(0,1);
        CaseBody(s,g,left,1.58f,"ФИКСАТОР");CaseBody(s,g,right,1.86f,"ПОДАЧА");
        V pin=left+P(-.073f,1.256f,-.472f);
        g.Rod(pin,pin-Z*.066f,.471f,.455f,Coal,24);
        for(int i=0;i<6;i++){
            var q=Rz(-60*i);
            g.Box(pin+q*Y*.408f-Z*.072f,P(.041f,.087f,.024f),Bone,q);
            Structures.DepotLabel(g,pin+q*Y*.523f-Z*.05f,(i+1).ToString(),.081f,Bone);
        }
        var arc=new Geo();
        arc.Box(Y*.417f,P(.154f,.081f,.024f),Mint);
        a.pointer=arc.Make(s.root,"Паз");a.pointer.localPosition=pin-Z*.098f;
        var hub=new Geo();
        hub.Rod(V.zero,-Z*.079f,.251f,.234f,Silver,12);
        hub.Rod(-Z*.078f,-Z*.132f,.168f,.132f,Coal,6);
        for(int j=0;j<6;j++){
            V point=Rz(60*j)*X*.167f;
            hub.Rod(point-Z*.071f,point-Z*.112f,.027f,.031f,Gold,6);
            hub.Box(Rz(60*j)*Y*.238f,P(.071f,.098f,.062f),Metal,Rz(60*j));
        }
        hub.Box(Y*.214f-Z*.148f,P(.047f,.302f,.04f),Hot);
        hub.Rod(-Z*.126f,-Z*.202f,.088f,.081f,Silver,6);
        a.dial=hub.Make(s.root,"Вороток");a.dial.localPosition=pin-Z*.102f;
        V clamp=left+P(.602f,1.137f,-.555f);
        g.Box(clamp,P(.165f,.658f,.086f),Coal);
        var bolt=new Geo();
        bolt.Rod(V.zero,-Z*.172f,.054f,.055f,Silver);
        bolt.Rod(-Y*.108f-Z*.17f,Y*.108f-Z*.17f,.057f,.055f,"c5331c");
        a.lockPin=bolt.Make(s.root,"Штифт");a.lockPin.localPosition=clamp;
        V face=right-Z*.477f;
        a.throttle=Needle(s,g,face+P(-.416f,1.389f,0),.306f,false);
        a.pressure=Needle(s,g,face+P(.416f,1.389f,0),.306f,true);
        Structures.DepotLabel(g,face+P(-.416f,1.288f,-.086f),"ХОД",.059f,Bone);
        Structures.DepotLabel(g,face+P(.416f,1.288f,-.086f),"ЖАР",.059f,Bone);
        for(int j=0;j<3;j++){
            V spot=face+P(-.665f+j*.244f,.946f,0);
            g.Box(spot,P(.193f,.202f,.059f),Coal);
            Structures.DepotLabel(g,spot-Z*.044f,(j+1).ToString(),.108f,Bone);
            var lit=new Geo();lit.Box(V.zero,P(.147f,.046f,.022f),Mint);
            a.lamps[j]=lit.Make(s.root,"Нужная подача");a.lamps[j].localPosition=spot-Y*.149f;
        }
        var lever=new Geo();
        lever.Bar(V.zero,P(0,.224f,-.144f),.057f,.053f,Silver);
        lever.Rod(P(-.071f,.221f,-.146f),P(.071f,.221f,-.146f),.053f,.052f,Gold);
        a.handle=lever.Make(s.root,"Регулятор");a.handle.localPosition=face+P(.131f,.792f,-.09f);
        var spoke=new Geo();
        for(int j=0;j<16;j++){
            V v=Rz(j*22.5f)*X*.214f;
            spoke.Rod(v,Rz(22.5f)*v,.028f,.03f,Gold,7);
            if(j%4==0)spoke.Bar(v,V.zero,.037f,.042f,Silver);
        }
        spoke.Rod(Z*.085f,-Z*.021f,.064f,.056f,Coal);
        spoke.Rod(X*.209f,X*.209f-Z*.172f,.043f,.038f,Rust);
        a.brake=spoke.Make(s.root,"Ручной ход");a.brake.localPosition=face+P(.503f,.89f,-.108f);
        var lamp=new Geo();lamp.Rod(V.zero,Y*.184f,.115f,.118f,Mint);
        a.ready=lamp.Make(s.root,"Готово");a.ready.localPosition=right+P(-.68f,1.929f,-.28f);
        var warning=new Geo();warning.Rod(V.zero,Y*.184f,.119f,.118f,Red);
        a.hot=warning.Make(s.root,"Перегрев");a.hot.localPosition=right+P(.68f,1.929f,-.28f);
        for(int i=-1;i<=1;i+=2)Column(g,right+P(i*.68f,1.929f,-.28f),.182f,.101f,Coal);
        V cut=Contract.MillStop-District.Sites[0]+Y*1.35f;
        g.Box(cut,P(.571f,.609f,.194f),Gold);
        g.Box(cut-Z*.095f,P(.477f,.521f,.068f),Metal);
        g.Rod(cut-Z*.129f,cut-Z*.232f,.133f,.15f,"af251e",12);
        g.Rod(cut-Z*.232f,cut-Z*.243f,.141f,.133f,Red,12);
        Sign(g,cut+P(0,.542f,0),"СТОП",1.17f,.31f,Coal,Red);
        var strobe=new Geo();strobe.Rod(V.zero,Y*.331f,.15f,.127f,Red);
        a.warning=strobe.Make(s.root,"Авария");a.warning.localPosition=cut+Y*.812f;
        // A guarded drive, two choices of physical fault and three painted loading bays.
        V drive=left+P(-1.032f,1.266f,.553f);
        g.Box(drive,P(.467f,.861f,.545f),Metal);
        for(int i=-1;i<=1;i+=2)g.Rod(drive+Y*.248f*i-Z*.233f,drive+Y*.248f*i-Z*.323f,.143f,.136f,Silver,14);
        var strap=new Geo();var kink=new Geo();
        for(int i=-1;i<=1;i+=2){
            strap.Box(X*i*.128f,P(.044f,.502f,.051f),Coal);
            kink.Bar(X*.129f*i+Y*.254f,P(.227f*i,.043f,-.03f),.049f,.052f,Coal);
            kink.Bar(P(.227f*i,.043f,-.03f),X*.129f*i-Y*.254f,.049f,.052f,Coal);
        }
        a.belt=strap.Make(s.root,"Ремень");a.slack=kink.Make(s.root,"Соскочивший ремень");
        a.belt.localPosition=a.slack.localPosition=drive-Z*.305f;
        for(int j=0;j<6;j++){
            var rotor=new Geo();
            rotor.Rod(V.zero,-Z*.054f,.139f,.127f,Metal,12);
            rotor.Box(-Z*.062f,P(.221f,.035f,.023f),Gold);
            rotor.Rod(-Z*.064f,-Z*.099f,.059f,.049f,Silver,6);
            a.drums[j]=rotor.Make(s.root,"Ролик");
            a.drums[j].localPosition=P(-5.151f+.47f*j,1.235f,1.348f);
        }
        for(int j=0;j<3;j++){
            V pos=Contract.Outfeed(j)-District.Sites[0];pos.y=0;
            for(int k=-1;k<=1;k++)g.Box(pos+P(k*.545f,.059f,0),P(.113f,.116f,1.223f),Board);
            for(int k=0;k<6;k++)g.Box(pos+P(0,.123f,(k-2.5f)*.214f),P(1.46f,.042f,.186f),Timber(9*j+k));
            for(int k=-1;k<=1;k+=2)g.Box(pos+P(k*.71f,.083f,0),P(.072f,.127f,1.211f),Gold);
            s.Floor(pos+Y*.068f,P(1.463f,.137f,1.25f),"wood");
        }
        // Braced back panel, pendant lights, motor wiring and the travel rail.
        for(int i=0;i<23;i++){
            float x=-13.36f+i*.361f;
            B(g,x,2.354f,4.92f,.356f,4.677f,.15f,Timber(7*i));
        }
        s.Block(-9.4f,2.28f,4.92f,8.35f,4.61f,.191f);
        for(int i=0;i<3;i++)B(g,-9.41f,1.216f+1.619f*i,4.806f,8.65f,.178f,.203f,Creosote);
        B(g,-7.62f,4.335f,2.68f,12.08f,.262f,.305f,Metal);
        for(int j=-1;j<=1;j+=2){
            V end=P(-7.74f+j*3.1f,3.763f,.103f);
            g.Bar(end,end+Y*1.53f,.041f,.041f,Coal);
            Lamp(g,end,1.12f);
            Cable(g,end+Y*.19f,end-X*j*2.99f+Y*.21f,.54f,.034f);
        }
        Sign(g,P(-9.427f,3.63f,4.652f),"БЕРЕГИ РУКИ",4.54f,.62f,"8b301d",Bone);
        B(g,-8.22f,4.049f,-1.462f,6.206f,.095f,.122f,Hot);
        for(int j=-1;j<=1;j+=2)B(g,-8.22f+j*2.88f,4.439f,-1.462f,.056f,.807f,.059f,Coal);
        // Suspended cable follows the new fuse block, keeping the yard walkable.
        Cable(g,P(-13.44f,5.2f,-1.53f),left+P(0,2.281f,.351f),.423f,.041f);
        V desk=Contract.DeskAt[0];
        B(g,desk.x,1.578f,desk.z+.49f,1.61f,.89f,.147f,Wood);
        Sign(g,desk+P(0,1.788f,.28f),"КЛАДОВАЯ",1.571f,.281f,Metal,Hot);
    }
    static void SawPose(Site s,Contract c,float dt){
        var a=s.saw;var m=c.mill;
        float rpm=c.sawTime>0?.94f:m.rpm;
        a.angle=Mathf.Repeat(a.angle+dt*rpm*472,360);
        s.motion.localRotation=Rz(a.angle);
        float spin=360*(m.cranks-Mathf.SmoothStep(0,1,m.pulse/Contract.Stroke));
        a.crank=m.power?a.angle*1.2f:spin;
        a.brake.localRotation=Rz(a.crank);
        foreach(var drum in a.drums)drum.localRotation=Rz(m.power?a.angle:a.crank);
        a.dial.localRotation=Rz(-60*m.pin);
        a.pointer.localRotation=Rz(-60*c.PinGoal);
        a.lockPin.localPosition=Station(0,0)+P(.602f,c.stations[0]==0?1.137f:1.324f,-.555f);
        a.handle.localRotation=Rz(32*(2-m.gear));
        a.throttle.localRotation=Rz(67.5f*(2-m.gear));
        a.pressure.localRotation=Rz(67.5f-135*(m.power||m.cooldown>0?m.heat:Mathf.Clamp01(m.pulse/Contract.Stroke)));
        for(int j=0;j<3;j++)Lit(a.lamps[j],m.power&&j+1==c.MillTarget);
        Lit(a.ready,c.stations[0]!=0&&m.cooldown<=0&&(m.power?m.gear==c.MillTarget:m.Safe&&!m.Exhausted));
        Lit(a.hot,m.power&&m.gear!=c.MillTarget||m.cooldown>0);
        Lit(a.warning,m.power&&Mathf.Repeat(Time.time*1.94f,1)<.45f);
        Lit(a.slack,c.Belt&&c.stations[0]==0);Lit(a.belt,!c.Belt||c.stations[0]!=0);
    }
}
