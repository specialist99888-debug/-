using UnityEngine;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using static ShiftArt;

public sealed partial class Contract
{
    // One world is displayed at a time. Rigs are owned by the display root, not
    // individual contracts. Starting another shift does not recreate the meshes.
    static Transform theatre;
    static HorrorPuppet[,] puppets;
    public void ShowHorrors(Transform root,V eye,float t)
    {
        if(!root)return;
        if(!theatre||theatre!=root){
            theatre=root;
            puppets=new HorrorPuppet[Limit,speciesNames.Length];
        }
        for(int i=0;i<Limit;i++){
            Horror h=horrors[i];
            bool inView=h.mode!=Hunt.Dormant && (h.pos-eye).sqrMagnitude<160*160;
            for(int k=0;k<speciesNames.Length;k++){
                var rig=puppets[i,k];
                if(inView&&k==(int)h.species){
                    rig??=puppets[i,k]=new HorrorPuppet(root,h.species);
                    rig.Draw(h,t+.71f*i,TowPoint(h));
                } else if(rig!=null&&rig.root.gameObject.activeSelf)rig.root.gameObject.SetActive(false);
            }
        }
    }

    V? TowPoint(Horror h){
        if(h.species!=Species.Drowned||h.mode!=Hunt.Recover)return null;
        V? target=null;
        float nearest=6.1f;
        for(int i=0;i<Limit;i++){
            if(!Dragged(i)||crew[i]==null||crew[i].Dead)continue;
            if(hooks[i]!=null&&hooks[i]!=h)continue;
            V d=crew[i].p-h.pos;
            float distance=Flat(d);
            if(distance>=nearest)continue;
            if(hooks[i]==null&&distance>1.3f&&V.Dot(FlatDir(d),h.Facing)<.3f)continue;
            nearest=distance;target=crew[i].p+V.up*.94f;
        }
        return target;
    }

    sealed partial class HorrorPuppet
    {
        public readonly Transform root;
        readonly Transform torso,head;
        readonly Transform[] arms=new Transform[2],feet=new Transform[2],tips=new Transform[2];
        Transform jaw,tail,hook,chain,wake;
        readonly float pivot;
        float stride,walk,tense,strike,shock;
        const string Tar="14131e", Ash="302636", Bark="493032", Pale="cdbb92", BarkEdge="795041";
        const string Rusted="885134", Iron="413747", Amber="!ff951d", Yellow="!ffe780", Aqua="!3effda";
        static readonly V X=V.right,Y=V.up,Z=V.forward;

        internal HorrorPuppet(Transform parent,Species species)
        {
            root=Joint(parent,speciesNames[(int)species],V.zero);
            torso=Joint(root,"Spine",V.zero);
            head=Joint(torso,"Head",V.zero);
            switch(species){
                case Species.Watcher:pivot=2.14f;Watcher();break;
                case Species.Rattle:pivot=.89f;Rattle();break;
                case Species.Drowned:pivot=1.13f;Drowned();break;
                case Species.Mimic:pivot=1.12f;Mimic();break;
                default:pivot=1.82f;Moth();break;
            }
            root.gameObject.SetActive(false);
        }

        static void Finger(Geo g,V origin,V middle,V tip,float width,string material)
        {
            g.Rod(origin,middle,width,.64f*width,material,5);
            g.Rod(middle,tip,width*.7f,0,Pale,5);
        }
        static void Bough(Geo g,V a,V b,V c,float w)
        {
            g.Rod(a,b,w,w*.69f,Bark,6);
            g.Rod(b,c,w*.74f,0,BarkEdge,5);
            g.Rod(V.Lerp(a,b,.72f),V.Lerp(a,b,.72f)+Y*w*3-Z*w,.58f*w,0,Tar,5);
        }

        internal void Draw(Horror h,float t,V? tether)
        {
            float dt=Mathf.Clamp(Time.deltaTime,.001f,.085f);
            bool start=!root.gameObject.activeSelf || (root.position-h.pos).sqrMagnitude>16;
            if(start){
                stride=walk=tense=strike=shock=0;
                root.gameObject.SetActive(true);
            }
            bool rushing=h.mode==Hunt.Dash;
            bool walking=h.mode==Hunt.Chase||h.mode==Hunt.Retreat||rushing;
            bool brace=h.mode==Hunt.Brace,blind=h.mode==Hunt.Blind;
            bool still=h.mode==Hunt.Listen&&h.species==Species.Watcher;
            if(h.mode==Hunt.Collapse){Collapse(h,start);return;}
            if(dying){ash?.Clear();dying=false;}
            bool wet=h.species==Species.Drowned;
            float appear=h.mode==Hunt.Surface?Mathf.SmoothStep(0,1,h.left/(wet?1.35f:1.04f)):0;
            float recede=h.mode==Hunt.Retreat?Mathf.SmoothStep(0,1,1-h.left):0;
            float sink=wet?appear+recede:0;
            if(!wet&&recede>0){
                ash??=new ResinAsh(root);ash.Show(recede,h.pos.y,false);
            }else ash?.Clear();
            // Coil first. The hit lands exactly at the end of the wind-up.
            bool runner=h.species is Species.Rattle or Species.Mimic;
            float recover=h.mode==Hunt.Recover?Mathf.Max(Mathf.InverseLerp(2.44f,2.83f,h.left),
                !runner&&h.left<=1.81f?Mathf.InverseLerp(1.52f,1.8f,h.left):0):0;
            float attack=rushing?1:brace?Mathf.InverseLerp(runner?.14f:.27f,.045f,h.left):recover;
            if(tether.HasValue)attack=1;
            walk=Mathf.MoveTowards(walk,walking?1:0,dt*11);
            tense=Mathf.MoveTowards(tense,brace?1:0,dt*6.8f);
            strike=Mathf.MoveTowards(strike,attack,dt*15);
            shock=Mathf.MoveTowards(shock,blind?1:h.impact>0?h.impact/.22f:0,dt*12.5f);
            if(!still)stride+=dt*walk*(rushing?21:h.species==Species.Rattle?13:7.8f);
            float wave=Mathf.Sin(stride)*walk;
            float coil=tense*(1-strike);
            float prowl=walk*(1-strike);
            float reach=strike*(1-shock);
            float breathing=still?0:Mathf.Sin(t*2.7f);
            float drift=still?0:.016f*breathing+Mathf.Abs(wave)*.047f;
            V destination=h.pos-Y*(sink*2*pivot);
            root.position=start?destination:V.Lerp(root.position,destination,1-Mathf.Exp(-dt*29));
            Q rotation=Q.Euler(0,h.yaw,0);
            root.rotation=start?rotation:Q.Slerp(root.rotation,rotation,1-Mathf.Exp(-dt*19));
            torso.localPosition=new V(0,pivot+drift,.202f*reach);
            switch(h.species){
                case Species.Watcher:
                    // When a worker turns around the trunk goes dead still.
                    // It then winds up one limb, leading with a lowered mask.
                    torso.localRotation=Q.Euler(6*prowl-7*coil+22*reach-13*shock,6*wave-13*coil+12*reach,5*coil);
                    torso.localPosition+=new V(.07f*coil,-.165f*coil-.186f*reach,-.14f*coil+.127f*reach);
                    head.localRotation=still?Q.Euler(11,0,13):
                        Q.Euler(13-8*reach-5*breathing,9*coil-11*reach-5*wave,8*Mathf.Sin(1.7f*t)-26*shock+15*coil);
                    for(int i=0;i<2;i++){
                        float s=i==0?-1:1;
                        arms[i].localRotation=Q.Euler(22*wave*s-(i==0?105:65)*reach+(i==0?24:-37)*coil,
                            s*8*reach,s*(6+(i==0?33:14)*coil+12*shock));
                        tips[i].localRotation=Q.Euler(-10-(i==0?37:16)*coil-8*wave*s,-s*14*reach,still?0:3*Mathf.Sin(t*2.7f));
                        feet[i].localRotation=Q.Euler(-23*wave*s-9*prowl-22*reach+9*coil,0,s*(8*coil+4*reach));
                    }
                    break;
                case Species.Rattle:
                    torso.localRotation=Q.Euler(4*prowl+9*coil-6*reach-14*shock,3*wave,5*shock);
                    torso.localPosition+=new V(0,-.254f*coil-.131f*reach,-.162f*coil);
                    head.localRotation=Q.Euler(-7*coil+12*reach-1.6f*breathing,4*wave,6*coil+7*shock);
                    jaw.localRotation=Q.Euler(4+breathing*2+36*coil+22*reach+shock*11,0,0);
                    tail.localRotation=Q.Euler(13*Mathf.Sin(t*3)+24*tense,23*Mathf.Sin(5*t),0);
                    for(int i=0;i<2;i++){
                        float s=i==0?-1:1;
                        arms[i].localRotation=Q.Euler(34*wave*s-17*reach-19*coil,0,s*(4+37*coil));
                        feet[i].localRotation=Q.Euler(-33*wave*s+reach*24+11*coil,0,s*(22*coil+4*prowl));
                        tips[i].localRotation=Q.Euler(7*coil-3*Mathf.Sin(18*t)-19*reach,7*s*Mathf.Sin(23*t),-s*(13+25*coil+6*reach));
                    }
                    break;
                case Species.Drowned:
                    torso.localRotation=Q.Euler(5+7*prowl-13*coil+9*reach-12*shock,4*wave-24*coil+9*reach,-4-6*coil);
                    torso.localPosition+=new V(0,-.093f*coil-.071f*prowl,-.13f*coil);
                    head.localRotation=Q.Euler(9-9*reach+5*breathing,16*coil-6*reach,10+6*coil+8*shock);
                    for(int i=0;i<2;i++){
                        float s=i==0?-1:1;
                        float cast=i==0?-17-103*coil-80*reach:-29+31*coil-17*reach;
                        arms[i].localRotation=Q.Euler(cast-16*s*wave,-s*13*coil-8*reach,s*(6+19*coil+13*shock));
                        feet[i].localRotation=Q.Euler(18*s*wave,0,0);
                    }
                    // The hand holds the first link. Turn the whole arm and
                    // pay out the chain to the actual worker while hauling.
                    var wrist=arms[0];
                    V aim=tether??(h.pos+h.Facing*3.47f+Y*1.06f);
                    V aimRay=aim-wrist.position;
                    float line=Mathf.Clamp(aimRay.magnitude-1.42f,0,4.91f)*reach;
                    V hookEnd=chain.localPosition-Y*(line+.47f);
                    if(aimRay.sqrMagnitude>.005f){
                        Q turn=Q.FromToRotation(wrist.rotation*hookEnd,aimRay);
                        wrist.rotation=Q.Slerp(Q.identity,turn,reach)*wrist.rotation;
                    }
                    hook.localPosition=V.down*line;
                    chain.localScale=new V(1,.007f+line/1.86f,1);
                    wake.localScale=V.one*(.84f+.22f*Mathf.Sin(t*4.1f)+walk*.19f);
                    wake.localPosition=Y*(District.Depth(h.pos)+.044f+sink*2*pivot);
                    wake.localRotation=Q.Euler(0,t*44-h.yaw,0);
                    if(!wake.gameObject.activeSelf)wake.gameObject.SetActive(true);
                    break;
                case Species.Mimic:
                    // The false rescuer folds over its ribs, then leads with
                    // one claw. The helmet stays trained on the target.
                    float split=Mathf.Max(Mathf.Max(tense,reach),shock);
                    float drag=1-split;
                    torso.localPosition+=new V(-.052f*coil,-.173f*coil-.105f*reach,-.115f*coil);
                    torso.localRotation=Q.Euler(6+12*prowl+18*coil+24*reach-15*shock,
                        11*coil-17*reach+5*wave,-7*coil+6*reach);
                    head.localRotation=Q.Euler(-3-36*split-11*prowl,4*Mathf.Sin(t)-9*coil+16*reach,11-27*coil-6*reach);
                    head.localPosition=new V(-.058f*coil,.316f+.149f*split,.073f+.124f*split);
                    jaw.localRotation=Q.Euler(1+52*split,0,-6*split);
                    for(int i=0;i<2;i++){
                        float s=i==0?-1:1;
                        float hail=i==0?-127+58*prowl:-12;
                        float claw=(i==0?-52:16)*coil+(i==0?-115:-67)*reach;
                        arms[i].localRotation=Q.Euler(hail*drag-s*wave*19+claw-27*shock,
                            (i==0?23:-22)*coil+12*reach,s*(8+(i==0?16:31)*coil+(i==0?5*breathing:0)));
                        tips[i].localRotation=Q.Euler(-8-(i==0?34:14)*coil,-6*s,7*s*split);
                        tips[i].localScale=new V(1,.214f+.91f*split,1);
                        feet[i].localRotation=Q.Euler(23*s*wave-6-10*prowl-(i==0?36:4)*coil-(i==0?46:17)*reach,0,
                            s*(5+19*coil));
                    }
                    break;
                case Species.Moth:
                    torso.localPosition+=new V(.14f*Mathf.Sin(t*3),.145f*Mathf.Sin(t*5f)+.216f*coil-.315f*reach,.45f*reach-.17f*coil);
                    torso.localRotation=Q.Euler(21*prowl-16*shock+12*coil+17*reach,7*wave,11*Mathf.Sin(t*2.1f));
                    head.localRotation=Q.Euler(-18*reach,4*Mathf.Sin(t*5),7*shock);
                    for(int i=0;i<2;i++){
                        float s=i==0?-1:1;
                        arms[i].localRotation=Q.Euler(0,s*((33+42*Mathf.Sin(25*t))*(1-.84f*coil)+19*reach),s*7);
                        tips[i].localRotation=Q.Euler(0,s*((38+42*Mathf.Sin(25*t-.83f))*(1-.8f*coil)+15*reach),s*6);
                    }
                    break;
            }
            if(!wet&&appear>0){
                torso.localPosition-=Y*.159f*appear;
                torso.localRotation*=Q.Euler(18*appear,0,0);
            }
        }

        // A fire-scarred tree with crooked legs and a face carved out of sapwood.
        void Watcher()
        {
            Geo g=new();
            g.Rod(-Y*.63f,Y*.46f,.163f,.42f,Tar,9);
            g.Rod(Y*.38f,Y*.76f,.26f,.125f,BarkEdge,7);
            for(int j=0;j<13;j++){
                float a=j*Mathf.PI*2/13;
                V n=new V(Mathf.Cos(a),0,Mathf.Sin(a));
                V side=new V(-n.z,0,n.x);
                V top=n*.29f+Y*(.33f+(j%3)*.07f);
                V end=n*(.32f+.05f*(j%3))-Y*(.74f+(j%4)*.23f);
                Lock(g,top,end,side*.18f,n*.14f,j%2==0?Bark:Ash,Tar);
                if(j%2==0)g.Rod(top+Y*.1f,end+n*.066f,.047f,0,BarkEdge,5);
            }
            for(int side=-1;side<=1;side+=2){
                V shoulder=new V(.503f*side,.415f,0);
                g.Rod(shoulder,Y*.31f,.154f,.208f,Tar);
                for(int j=0;j<5;j++){
                    var b=new V(side*(.4f-.036f*j),.34f-.112f*j,.15f);
                    g.Rod(b,Y*(.395f-.129f*j)+Z*(.445f-.036f*j),.058f,.025f,BarkEdge,5);
                    Lock(g,b,b+new V(side*(.32f+.04f*j),-.41f,-.2f),Y*.078f,Z*.05f,Ash,Tar);
                }
                for(int j=0;j<3;j++)
                    Bough(g,shoulder,shoulder+new V(side*.25f,.19f,.17f*j-.25f),
                        shoulder+new V(side*(.35f-.099f*j),.5f-.121f*j,-.45f+.31f*j),.052f);
            }
            for(int j=0;j<5;j++){
                var a=new V((j-2)*.049f,.37f,.389f);
                g.Rod(a,a-new V(.03f,.23f+j%2*.134f,.044f),.024f,0,Amber,4);
            }
            g.Make(torso,"Scorched crown");
            head.localPosition=new V(0,.945f,.204f);
            g=new Geo();
            g.Ball(V.zero,new V(.37f,.414f,.338f),Tar,9,6);
            g.Rod(-Y*.419f+Z*.174f,Y*.33f+Z*.16f,.166f,.358f,"70503a",7);
            g.Rod(-Y*.332f+Z*.285f,Y*.201f+Z*.28f,.14f,.29f,Tar,8);
            g.Ball(Y*.019f+Z*.378f,new V(.315f,.302f,.19f),"110e18",9,6);
            for(int j=-3;j<=3;j++){
                V fang=new V(.072f*j,-.133f-.012f*Mathf.Abs(j),.553f-.012f*j*j);
                V end=fang+new V(-.024f*j,-.249f+.016f*j*j,.05f);
                g.Rod(fang,end,.039f,0,j%2==0?BarkEdge:Ash,4);
                g.Rod(fang-Z*.019f,fang-Y*(.38f+.097f*(j%3)),.033f,0,Tar,4);
            }
            for(int s=-1;s<=1;s+=2){
                V inner=new V(s*.047f,.021f,.574f),outer=new V(s*.227f,.127f,.516f);
                V joint=V.Lerp(inner,outer,.51f)-Y*.046f;
                g.Rod(inner,joint,.006f,.045f,Amber,6);
                g.Rod(joint,outer,.046f,.008f,Yellow,6);
                Lock(g,inner+Y*.03f,outer+new V(.087f*s,.159f,-.076f),X*.043f,Z*.066f,Bark,Tar);
                V split=inner+new V(s*.059f,-.009f,.018f);
                g.Rod(split,split+new V(-s*.024f,-.189f,.021f),.017f,0,Amber,5);
                for(int j=0;j<3;j++){
                    V side=outer+new V(-.03f*s,-.069f*j,0);
                    Lock(g,side,side+new V(.206f*s,-.37f-.092f*j,-.119f),X*.063f,Z*.052f,Ash,Tar);
                }
            }
            for(int j=-1;j<=1;j+=2){
                V horn=new V(.255f*j,.204f,0);
                V bend=horn+new V(.352f*j,.183f,-.147f);
                V tip=bend+new V(.17f*j,.638f,.057f);
                Bough(g,horn,bend,tip,.11f);
                Bough(g,bend,bend+new V(.38f*j,.098f,.022f),bend+new V(.618f*j,.423f,-.166f),.061f);
                Bough(g,horn,horn+new V(.054f*j,.394f,.024f),horn+new V(.225f*j,.639f,.13f),.075f);
                Lock(g,horn,new V(.43f*j,-.634f,-.171f),Z*.174f,X*.116f*j,Ash,Bark);
            }
            g.Make(head,"Sapwood mask");
            for(int i=0;i<2;i++){
                float s=i==0?-1:1;
                g=new Geo();
                V elbow=new V(.24f*s,-.965f,-.137f);
                g.Rod(V.zero,elbow,.156f,.094f,Bark);
                g.Rod(Z*.09f,elbow+Z*.069f,.076f,.046f,Tar);
                Bough(g,elbow*.66f,elbow+X*.123f*s,elbow+new V(.34f*s,-.28f,-.31f),.084f);
                arms[i]=g.Make(torso,"Elbow");
                arms[i].localPosition=new V(.52f*s,.38f,0);
                g=new Geo();
                V palm=new V(-.1f*s,-.78f,.275f);
                g.Rod(V.zero,palm,.105f,.09f,Tar);
                g.Rod(Z*.06f,palm+Z*.07f,.065f,.058f,Bark);
                for(int k=-1;k<=2;k++)
                    Finger(g,palm+X*.042f*k,new V(k*.12f,-1.03f,.31f+k*.061f),
                        new V(k*.16f,-1.31f+.039f*k*k,.47f),.052f,Bark);
                tips[i]=g.Make(arms[i],"Root fingers");tips[i].localPosition=elbow;
                g=new Geo();
                V knee=new V(.12f*s,-.75f,.194f),ankle=new V(.155f*s,-1.67f,-.052f);
                g.Rod(V.zero,knee,.162f,.104f,Tar);
                g.Rod(knee,ankle,.131f,.045f,Bark);
                g.Rod(knee+Z*.1f,ankle+Z*.026f,.046f,0,BarkEdge,5);
                for(int j=-1;j<=1;j++)g.Rod(ankle,ankle+new V(.156f*j,-.06f,.34f-.09f*j*j),.059f,0,Tar,5);
                feet[i]=g.Make(torso,"Root hoof");feet[i].localPosition=new V(.164f*s,-.452f,0);
            }
        }
    }
}
