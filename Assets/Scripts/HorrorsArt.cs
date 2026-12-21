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
                    rig.Draw(h,t+.71f*i);
                } else if(rig!=null&&rig.root.gameObject.activeSelf)rig.root.gameObject.SetActive(false);
            }
        }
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

        internal void Draw(Horror h,float t)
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
            float fall=h.mode==Hunt.Collapse?Mathf.SmoothStep(0,1,1-h.left/1.35f):0;
            float sink=h.mode==Hunt.Surface?Mathf.SmoothStep(0,1,h.left/1.35f):
                h.mode==Hunt.Retreat?Mathf.Clamp01(1-h.left):0;
            float attack=rushing?1:h.mode==Hunt.Recover?Mathf.InverseLerp(2.4f,2.7f,h.left):
                brace?Mathf.InverseLerp(.21f,0,h.left):0;
            walk=Mathf.MoveTowards(walk,walking?1:0,dt*11);
            tense=Mathf.MoveTowards(tense,brace?1:0,dt*6.8f);
            strike=Mathf.MoveTowards(strike,attack,dt*15);
            shock=Mathf.MoveTowards(shock,blind?1:h.impact>0?h.impact/.22f:0,dt*12.5f);
            if(!still)stride+=dt*walk*(rushing?21:h.species==Species.Rattle?13:7.8f);
            float wave=Mathf.Sin(stride)*walk;
            float breathing=Mathf.Sin(t*2.7f);
            float drift=still?0:.05f*breathing+Mathf.Abs(wave)*.13f;
            V destination=h.pos-Y*(sink*(h.species==Species.Drowned?2f:1.55f)*pivot+fall*.4f*pivot);
            root.position=start?destination:V.Lerp(root.position,destination,1-Mathf.Exp(-dt*29));
            Q rotation=Q.Euler(-fall*78,h.yaw,fall*49);
            root.rotation=start?rotation:Q.Slerp(root.rotation,rotation,1-Mathf.Exp(-dt*19));
            torso.localPosition=new V(0,pivot+drift-.15f*tense,.28f*strike);
            torso.localRotation=Q.Euler(13*strike-14*shock,6*wave,shock*Mathf.Sin(22*t)*6);
            head.localRotation=Q.Euler(-6*breathing-11*tense,-5*wave,8*Mathf.Sin(1.7f*t)-26*shock);
            switch(h.species){
                case Species.Watcher:
                    if(still)head.localRotation=Q.Euler(-8,0,29);
                    for(int i=0;i<2;i++){
                        float s=i==0?-1:1;
                        arms[i].localRotation=Q.Euler(22*wave*s-75*strike-25*tense,0,s*(6+39*tense+16*shock));
                        tips[i].localRotation=Q.Euler(-10-44*tense-8*wave*s,0,3*Mathf.Sin(t*2.7f));
                        feet[i].localRotation=Q.Euler(-30*wave*s,0,0);
                    }
                    break;
                case Species.Rattle:
                    jaw.localRotation=Q.Euler(5+breathing*3+33*tense+22*strike+shock*11,0,0);
                    tail.localRotation=Q.Euler(Mathf.Sin(t*3)*6+24*tense,23*Mathf.Sin(5*t),0);
                    for(int i=0;i<2;i++){
                        float s=i==0?-1:1;
                        arms[i].localRotation=Q.Euler(36*wave*s-36*strike,0,s*tense*12);
                        feet[i].localRotation=Q.Euler(-39*wave*s+strike*21,0,0);
                        tips[i].localRotation=Q.Euler(36*tense-3*Mathf.Sin(18*t),7*s*Mathf.Sin(23*t),s*tense*21);
                    }
                    break;
                case Species.Drowned:
                    for(int i=0;i<2;i++){
                        float s=i==0?-1:1;
                        arms[i].localRotation=Q.Euler(-21-21*s*wave-65*strike-67*tense,0,s*(8+13*shock));
                        feet[i].localRotation=Q.Euler(18*s*wave,0,0);
                    }
                    hook.localPosition=V.down*strike*1.86f;
                    chain.localScale=new V(1,.01f+strike,1);
                    wake.localScale=V.one*(.84f+.22f*Mathf.Sin(t*4.1f)+walk*.19f);
                    wake.localPosition=Y*(District.Depth(h.pos)+.044f+sink*2*pivot);
                    wake.localRotation=Q.Euler(0,t*44-h.yaw,0);
                    if(wake.gameObject.activeSelf!=(fall<=0))wake.gameObject.SetActive(fall<=0);
                    break;
                case Species.Mimic:
                    float split=Mathf.Max(tense,strike,shock);
                    head.localRotation=Q.Euler(12-35*split,9*Mathf.Sin(t),18+41*split);
                    head.localPosition=new V(0,.37f+.22f*split,.04f+.23f*split);
                    jaw.localRotation=Q.Euler(5+64*split,0,-12*split);
                    for(int i=0;i<2;i++){
                        float s=i==0?-1:1;
                        arms[i].localRotation=Q.Euler((i==0?-138:7)-s*wave*24+(i==0?50:-98)*split,
                            0,s*(6+21*split+(i==0?6*breathing:0)));
                        tips[i].localScale=new V(1,.27f+.96f*split,1);
                        feet[i].localRotation=Q.Euler(29*s*wave,0,0);
                    }
                    break;
                case Species.Moth:
                    torso.localPosition+=new V(.18f*Mathf.Sin(t*3),.19f*Mathf.Sin(t*5f)-.36f*strike,.46f*strike);
                    torso.localRotation=Q.Euler(25*walk-16*shock,10*wave,13*Mathf.Sin(t*2.1f));
                    for(int i=0;i<2;i++){
                        float s=i==0?-1:1;
                        arms[i].localRotation=Q.Euler(0,s*(33+42*Mathf.Sin(25*t))*(1-.82f*tense),s*7);
                        tips[i].localRotation=Q.Euler(0,s*(38+42*Mathf.Sin(25*t-.83f))*(1-.79f*tense),s*6);
                    }
                    break;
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
            g.Rod(-Y*.419f+Z*.174f,Y*.33f+Z*.16f,.166f,.358f,"a6815b",7);
            g.Rod(-Y*.332f+Z*.285f,Y*.201f+Z*.28f,.14f,.29f,Tar,8);
            for(int j=-2;j<=2;j++){
                V a=new V(.084f*j,.143f-.022f*Mathf.Abs(j),.578f-.016f*j*j);
                g.Rod(a,a-Y*(.221f-.015f*j*j)-Z*.034f,.028f,.012f,Yellow,5);
                g.Rod(a-Y*.19f-Z*.025f,a-Y*(j%2==0?.48f:.38f)-Z*.11f,.039f,0,Tar,4);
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
