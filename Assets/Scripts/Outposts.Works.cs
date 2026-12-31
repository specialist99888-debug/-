using UnityEngine;
using V=UnityEngine.Vector3;

public static partial class Outposts
{
    sealed class Cabinet
    {
        public Transform drawer,kit;
        public float open;
    }
    // The drawer front and its contents have separate transforms, so players
    // see what a teammate took and the open drawer stays behind.
    static Cabinet ToolCabinet(Site s,Geo g,V at){
        var box=new Cabinet();
        s.Block(at+Y*.55f,P(1.6f,1.10f,.94f));
        void Part(float x,float y,float z,float w,float h,float d,string c)
            =>g.Box(at+P(x,y,z),P(w,h,d),c);
        Part(0,.14f,0,1.64f,.18f,.89f,Metal);
        Part(0,.45f,0,1.52f,.52f,.9f,"3a5355");
        Part(0,.81f,.37f,1.55f,.34f,.17f,Coal);
        Part(0,1.09f,0,1.72f,.125f,1.071f,Wood);
        Part(0,1.041f,-.53f,1.65f,.062f,.044f,"c48a52");
        for(int i=-1;i<=1;i+=2){
            Part(i*.749f,.838f,0,.097f,.472f,.954f,"56716e");
            Part(i*.69f,.906f,-.404f,.025f,.08f,.122f,Silver);
            Part(i*.688f,.715f,-.421f,.046f,.06f,.117f,Gold);
        }
        for(int k=0;k<2;k++){
            Part(0,.338f+k*.239f,-.471f,1.331f,.217f,.049f,"506865");
            Part(.332f,.351f+k*.239f,-.504f,.421f,.051f,.077f,Metal);
            Part(.335f,.394f+k*.239f,-.548f,.44f,.039f,.031f,Silver);
            Part(-.424f,.362f+k*.239f,-.502f,.205f,.077f,.018f,"dbb272");
        }
        var slide=new Geo();
        B(slide,0,.738f,0,1.321f,.074f,.889f,Tar);
        for(int j=-1;j<=1;j+=2){
            B(slide,.624f*j,.837f,0,.082f,.192f,.861f,Board);
            B(slide,.653f*j,.796f,0,.022f,.051f,.863f,Silver);
        }
        B(slide,0,.865f,-.484f,1.379f,.271f,.078f,"b56323");
        B(slide,0,.885f,-.539f,.375f,.097f,.051f,Coal);
        B(slide,0,.909f,-.582f,.398f,.046f,.04f,Hot);
        B(slide,0,.801f,.367f,1.182f,.132f,.078f,Wood);
        B(slide,-.264f,.783f,-.084f,.471f,.018f,.535f,"e8cb95",Ry(-7));
        for(int i=0;i<5;i++)B(slide,-.261f,.797f,-.235f+.074f*i,.315f,.009f,.016f,Tar,Ry(-3));
        box.drawer=slide.Make(s.root,"Ящик с записями");
        box.drawer.localPosition=at;
        var kit=new Geo();
        B(kit,.247f,.844f,-.121f,.386f,.141f,.405f,"ac4020");
        B(kit,.247f,.934f,-.121f,.407f,.062f,.416f,"cf6031");
        B(kit,.247f,.976f,-.121f,.236f,.019f,.072f,Bone);
        B(kit,.247f,.976f,-.121f,.072f,.021f,.235f,Bone);
        for(int i=0;i<2;i++)B(kit,.081f+i*.331f,.897f,-.328f,.033f,.078f,.025f,Metal);
        box.kit=kit.Make(box.drawer,"Полевой набор");
        Lamp(g,at+P(.489f,1.429f,.087f),.914f);
        Part(-.234f,1.166f,.123f,.522f,.031f,.482f,"d5b883");
        return box;
    }
    static void Workshop(Site s,Geo g,int id){
        s.cabinet=ToolCabinet(s,g,Contract.DeskAt[id]);
        if(id==0)SawShop(s,g);
        if(id==1)BuildPier(s,g);
        if(id==2)BuildPit(s,g);
    }
    static void Lit(Transform tr,bool on){
        if(tr&&tr.gameObject.activeSelf!=on)tr.gameObject.SetActive(on);
    }
    public static void SyncField(Contract game){
        Lit(sites[3]?.receiver?.root,game.fieldOps);
        Lit(sites[4]?.still?.root,game.fieldOps);
        Lit(sites[5]?.canal?.root,game.fieldOps);
        if(game.fieldOps)SyncChannel(game);
    }
    public static void AnimateWorks(Contract game,V viewpoint,float dt){
        if(game==null)return;
        SyncCage(game);SyncField(game);
        for(int id=0;id<sites.Length;id++){
            var s=sites[id];
            if(s==null||!s.root||s.cabinet==null||!s.root.gameObject.activeInHierarchy||
                (District.Sites[id]-viewpoint).sqrMagnitude>95*95)continue;
            if(id>=3&&!game.fieldOps)continue;
            var desk=s.cabinet;
            float catchup=dt<=0?1:dt*3.25f;
            desk.open=Mathf.MoveTowards(desk.open,game.DrawerOpen(id)?1:0,catchup);
            desk.drawer.localPosition=Contract.DeskAt[id]-Z*Mathf.SmoothStep(0,.644f,desk.open);
            Lit(desk.kit,!game.DrawerLooted(id));
            if(id==0)SawPose(s,game,dt);
            if(id==1)PierPose(s,game,dt);
            if(id==2)PitPose(s,game,dt);
            if(id==3)RelayPose(s,game,dt);
            if(id==4)CulturePose(s,game,dt);
            if(id==5)ChannelPose(s,game,dt);
        }
    }
}
