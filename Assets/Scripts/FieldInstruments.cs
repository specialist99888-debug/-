using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static ShiftArt;

internal static partial class EquipmentModels
{
    // All three share the same wrist convention as the existing hand tools.
    static void HandleRubber(Geo g){
        g.Rod(-Y*.108f,Y*.102f,.032f,.033f,Black,10);
        for(int i=-4;i<=4;i++)g.Rod(Y*(i*.021f-.004f),Y*(i*.021f+.004f),.0344f,.0344f,Dark,10);
        g.Rod(-Y*.105f,-Y*.121f,.039f,.037f,Brass,10);
        g.Rod(-Y*.121f,-Y*.131f,.037f,.031f,Black,10);
    }

    static void Detector(Geo g,bool detail){
        HandleRubber(g);
        Press(g,new V(0,.176f,0),new V(.212f,.179f,.092f),.014f,Black,Steel);
        Press(g,new V(0,.176f,-.044f),new V(.203f,.167f,.034f),.012f,"db7624",Brass);
        Press(g,new V(0,.194f,-.0604f),new V(.172f,.109f,.0176f),.007f,Ink,Steel);
        Press(g,new V(0,.194f,-.069f),new V(.156f,.095f,.004f),.004f,"1f3031","30494b");
        for(int j=-7;j<=7;j++){
            var q=Q.AngleAxis(j*7.5f,Z);
            var at=new V(0,.153f,-.072f);
            bool major=j%3==0;
            g.Bar(at+q*Y*(major?.068f:.074f),at+q*Y*.082f,major?.004f:.002f,.002f,
                j<=-5?"!54eed3":j>=5?"!fa4e25":"!ffe291");
        }
        g.Rod(new V(0,.158f,-.071f),new V(0,.158f,-.081f),.009f,.009f,Brass);
        Press(g,new V(-.024f,.117f,-.064f),new V(.118f,.029f,.013f),.005f,Dark,Ink);
        for(int j=0;j<5;j++)g.Box(new V(-.066f+.021f*j,.117f,-.071f),new V(.016f,.016f,.002f),"314345");
        V knob=new(.065f,.12f,-.056f);
        g.Rod(knob,knob-Z*.023f,.021f,.02f,Ink,12);
        g.Rod(knob-Z*.022f,knob-Z*.027f,.016f,.016f,Steel,10);
        g.Box(knob-Z*.028f,new V(.002f,.024f,.003f),White,Q.Euler(0,0,-28));
        for(int i=-1;i<=1;i+=2){
            V mount=new(.071f*i,.262f,0);
            g.Rod(mount,mount+Y*.031f,.019f,.017f,Cold,8);
            V fork=mount+new V(i*.033f,.118f,0);
            g.Rod(mount+Y*.03f,fork,.01f,.009f,Copper,8);
            for(int j=0;j<3;j++)
                g.Rod(V.Lerp(mount,fork,.51f+j*.094f),V.Lerp(mount,fork,.566f+j*.094f),.012f,.012f,Brass,8);
            g.Ball(fork,V.one*.014f,Black,8);
            if(detail)Plate(g,new V(.091f*i,.244f,-.061f),.005f);
        }
        if(detail)Scuffs(g,new V(-.09f,.242f,-.0614f),X*.182f,Y*.016f,14,"8b4617");
    }

    static void BeaconPistol(Geo g,bool detail){
        V heel=new(0,-.183f,-.066f),neck=new(0,-.014f,-.011f);
        g.Rod(heel,neck,.033f,.036f,Black,10);
        g.Rod(heel-Y*.012f,heel+Y*.005f,.038f,.04f,Steel,10);
        for(int i=1;i<9;i++)
            g.Rod(V.Lerp(heel,neck,i*.1f),V.Lerp(heel,neck,i*.1f+.04f),.036f,.036f,"62362a",10);
        g.Bar(new V(0,-.072f,-.009f),new V(0,-.072f,.071f),.014f,.012f,Black);
        g.Bar(new V(0,-.072f,.071f),new V(0,-.007f,.092f),.013f,.013f,Black);
        g.Bar(new V(0,-.016f,.031f),new V(0,-.058f,.02f),.01f,.015f,Brass);
        Press(g,new V(0,.002f,.019f),new V(.069f,.064f,.155f),.009f,"b93d21",Black);
        Press(g,new V(0,.05f,-.034f),new V(.082f,.094f,.059f),.013f,"c14721",Black);
        Plate(g,new V(0,.056f,-.064f),.023f);
        g.Bar(new V(0,.074f,-.049f),new V(0,.101f,-.096f),.019f,.033f,Steel);
        g.Box(new V(0,.103f,-.095f),new V(.044f,.017f,.022f),Black);
        for(int i=-1;i<=1;i+=2){
            g.Rod(new V(.032f*i,.005f,.08f),new V(.045f*i,.005f,.08f),.018f,.016f,Brass,8);
            g.Box(new V(i*.026f,.101f,-.043f),new V(.013f,.023f,.022f),Black);
            g.Box(new V(i*.025f,.105f,-.055f),V.one*.006f,"!ffbd72");
        }
        if(detail)Scuffs(g,new V(-.031f,.023f,-.0642f),X*.068f,Y*.06f,12,Copper);
    }
    static void Hinge(Geo g){
        V at=new(0,.051f,-.08f);
        void Band(float start,float end,float radius,string tone)=>
            g.Rod(at+Z*start,at+Z*end,radius,radius,tone,14);
        Band(0,.223f,.041f,Black);Band(.004f,.02f,.044f,Brass);
        Band(.023f,.173f,.043f,"ce3a20");
        for(int i=0;i<5;i++)Band(.112f+i*.014f,.119f+i*.014f,.044f,i<2?White:Black);
        Band(.181f,.222f,.046f,Dark);
        Band(.222f,.225f,.035f,"19131a");
        Band(-.002f,.001f,.032f,"241925");
        g.Box(at+new V(0,.048f,.207f),new V(.008f,.021f,.017f),GoldTint);
    }
    const string GoldTint="!ff8e18";

    static void Baton(Geo g,bool detail){
        HandleRubber(g);
        g.Rod(Y*.081f,Y*.095f,.061f,.063f,Black,10);
        g.Rod(Y*.095f,Y*.121f,.056f,.048f,Brass,10);
        g.Rod(Y*.12f,Y*.246f,.046f,.044f,Dark,10);
        for(int i=0;i<6;i++)g.Rod(Y*(.134f+.017f*i),Y*(.143f+.017f*i),.048f,.048f,
            i%2==0?Copper:Brass,10);
        g.Box(new V(0,.184f,-.046f),new V(.042f,.103f,.012f),Black);
        for(int i=0;i<4;i++)g.Box(new V(0,.15f+.021f*i,-.053f),new V(.021f,.013f,.004f),"!58e7dc");
        g.Rod(Y*.245f,Y*.279f,.05f,.042f,Black,10);
        for(int i=-1;i<=1;i+=2){
            V start=new V(i*.024f,.267f,0),end=new V(i*.036f,.392f,0);
            g.Rod(start,end,.019f,.011f,Steel,8);
            g.Rod(start,V.Lerp(start,end,.32f),.022f,.019f,White,8);
            g.Rod(V.Lerp(start,end,.34f),V.Lerp(start,end,.57f),.018f,.016f,Lacquer,8);
            g.Ball(end,V.one*.019f,Cold,8);
            g.Rod(end,end-X*i*.016f,.008f,.006f,"!abfff6",8);
        }
        if(detail) Plate(g,new V(0,.261f,-.045f),.007f);
    }
}
