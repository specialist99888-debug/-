using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Shift
{
    // The safe remains solid when its lid swings up. A walkable raised
    // floor keeps the door and the supply locker above the flood mark at the pier.
    void Archive(Transform scene,int site){
        var house=Piece("Архив",scene);
        house.position=District.Sites[site]+Contract.ArchiveOffset;
        var g=new Geo();
        string mark=site switch{0=>"ce6930",1=>"369692",2=>"9360a9",3=>"bc4b41",4=>"419382",_=>"ba862e"};
        const string page="d8c29a",edge="423335";
        void Wall(float x,float z,float w,float d){
            Box(g,x,1.67f,z,w,3.45f,d,"48444a");
            Solid(house,Pt(x,1.67f,z),Pt(w,3.45f,d));
        }
        Wall(0,3.16f,6.3f,.21f);
        V tray=Pt(0,.046f,-.243f),span=Pt(6.182f,.298f,6.856f);
        g.Box(tray,span,"41414b");Solid(house,tray,span);Footing.Register(house,tray,span,"metal");
        for(int i=0;i<8;i++){
            Box(g,0,.199f,i*.835f-3.211f,6.04f,.016f,.817f,i%2==0?"524b52":"4f4a51");
            for(int j=-1;j<=1;j+=2){
                Box(g,j*1.768f,.211f,i*.835f-3.196f,.067f,.019f,.715f,paint);
                Box(g,j*1.525f,.212f,i*.835f-3.202f,.097f,.018f,.099f,darkMetal);
            }
        }
        for(int j=-1;j<=1;j+=2){
            Wall(3.1f*j,0,.21f,6.34f);Wall(2.12f*j,-3.1f,2.15f,.21f);
            for(int k=0;k<6;k++){
                Box(g,3.205f*j,1.4f,k-2.5f,.09f,3.37f,.136f,tin);
                Box(g,j*2.12f,.24f+k*.51f,-3.22f,2.06f,.46f,.083f,k==3?mark:"626364");
                Box(g,j*2.918f,1.64f,k-2.48f,.141f,3.33f,.081f,tin);
            }
            Box(g,j*1.071f,1.39f,-3.245f,.147f,2.798f,.205f,darkMetal);
            Box(g,j*3.114f,1.62f,-3.238f,.15f,3.326f,.211f,darkMetal);
            Box(g,j*2.099f,.431f,-3.281f,2.079f,.46f,.158f,darkMetal);
            Box(g,j*1.965f,1.319f,3.031f,.113f,2.551f,.111f,tin);
            Solid(house,Pt(j*2.58f,1.495f,1.2f),Pt(.779f,2.605f,3.416f));
            for(int n=0;n<3;n++)Box(g,j*2.211f,1.494f,-.454f+1.632f*n,.063f,2.582f,.069f,darkMetal);
            for(int n=0;n<4;n++){
                Box(g,j*2.58f,.316f+n*.664f,1.2f,.74f,.088f,3.4f,tin);
                for(int k=0;k<4;k++){
                    int m=site*5+k*17+n*23+j*7+99;
                    float z=.052f+k*.755f,h=.359f+n*.664f;
                    if(m%11==0)continue;
                    if(m%4==0){
                        for(int f=0;f<3;f++){
                            float tall=.364f+(m+f)%3*.069f;
                            Box(g,j*2.58f,h+tall*.5f,z+f*.174f-.174f,.481f,tall,.153f,f==1?mark:wood);
                            Box(g,j*2.334f,h+.195f,z+f*.174f-.174f,.022f,.152f,.095f,page);
                        }
                        continue;
                    }
                    float w=.37f+.068f*(m%3);
                    Box(g,j*2.58f,h+w*.5f,z,.52f,w,.619f,m%3==0?"554539":m%3==1?wood:"473b39");
                    Box(g,j*2.58f,h+w-.038f,z,.563f,.076f,.64f,m%5==1?mark:"9b6742");
                    Box(g,j*2.306f,h+.156f,z-.082f,.025f,.117f,.228f,page);
                    Box(g,j*2.286f,h+.171f,z-.115f,.019f,.027f,.122f,edge);
                }
            }
        }
        Box(g,0,3.42f,0,6.8f,.226f,6.97f,tin);
        Solid(house,Pt(0,3.42f,0),Pt(6.8f,.226f,6.97f));
        Box(g,0,2.98f,-3.1f,2.14f,.8f,.23f,darkMetal);
        Solid(house,Pt(0,2.98f,-3.1f),Pt(2.14f,.8f,.23f));
        Striped(g,Pt(0,2.67f,-3.29f),2.36f);
        Box(g,0,3.05f,-3.29f,1.873f,.497f,.21f,edge);
        Structures.DepotLabel(g,Pt(0,3.05f,-3.412f),"АРХИВ",.292f,bulb);
        Box(g,-2.14f,1.61f,-3.33f,1.003f,1.094f,.096f,darkMetal);
        Box(g,-2.14f,1.61f,-3.391f,.956f,1.023f,.047f,mark);
        Structures.DepotLabel(g,Pt(-2.14f,1.62f,-3.429f),"0"+(site+1),.491f,page);
        Box(g,0,3.307f,-3.556f,1.458f,.087f,.406f,darkMetal);
        Box(g,0,3.244f,-3.551f,1.312f,.063f,.201f,bulb);
        Box(g,0,3.219f,0,2.04f,.123f,.467f,darkMetal);
        Box(g,0,3.136f,0,1.85f,.077f,.339f,"!ffdfa1");
        // Manifest above the safe. The colours and pinned route identify this stop.
        Box(g,0,2.112f,2.956f,3.623f,1.858f,.178f,edge);
        Box(g,0,2.11f,2.852f,3.474f,1.699f,.052f,"896049");
        Box(g,0,2.755f,2.803f,3.414f,.335f,.075f,mark);
        string title=site switch{0=>"ЛЕСОПИЛКА",1=>"ПАРОМ",2=>"ШАХТА",3=>"СВЯЗЬ",4=>"КАРАНТИН",_=>"ГЭС"};
        Structures.DepotLabel(g,Pt(0,2.752f,2.754f),title,.233f,page);
        Box(g,-.652f,1.957f,2.788f,1.766f,1.042f,.086f,"baab84");
        V from=Pt(-1.398f,1.566f,2.724f);
        for(int i=0;i<5;i++){
            V to=Pt(-1.173f+.292f*i,1.926f+Mathf.Sin((site*12+i)*2.344f)*.337f,2.72f);
            g.Bar(from,to,.033f,.03f,"903828");
            g.Rod(to,to-V.forward*.064f,.044f,.054f,"9b412b",6);from=to;
        }
        for(int i=0;i<2;i++){
            float x=.662f+.652f*i;
            Box(g,x,1.964f,2.756f,.501f,.866f,.039f,page,i*8-4);
            for(int j=0;j<5;j++)Box(g,x,2.211f-.107f*j,2.721f,.219f+j%2*.149f,.037f,.021f,wood);
            Box(g,x,2.341f,2.704f,.134f,.062f,.054f,mark);
        }
        Box(g,0,.464f,2,1.72f,.541f,.876f,darkMetal);
        for(int side=-1;side<=1;side+=2){
            Box(g,0,.891f,2+side*.407f,1.72f,.325f,.06f,darkMetal);
            Box(g,side*.811f,.887f,2,.099f,.323f,.787f,darkMetal);
        }
        Solid(house,Pt(0,.628f,2),Pt(1.72f,.876f,.876f));
        Box(g,0,.742f,2,1.561f,.018f,.756f,"18191d");
        for(int i=-1;i<=1;i+=2){
            Box(g,i*.753f,.659f,1.543f,.111f,.788f,.062f,tin);
            Box(g,i*.852f,1.098f,2,.084f,.167f,.921f,tin);
            Box(g,i*.508f,.734f,1.491f,.162f,.269f,.087f,copper);
        }
        Box(g,0,.364f,1.532f,1.62f,.138f,.091f,mark);
        g.Make(house,"Склад");
        var door=new Geo();
        for(int j=0;j<10;j++)Box(door,0,.126f+j*.263f,-3.1f,2.115f,.245f,.222f,j==4?mark:tin);
        for(int j=-1;j<=1;j+=2)Box(door,j*.912f,1.284f,-3.232f,.081f,2.589f,.06f,edge);
        Box(door,.76f,1.3f,-3.29f,.34f,.466f,.195f,darkMetal);
        Box(door,.76f,1.37f,-3.391f,.16f,.06f,.068f,"!ee3437");
        Box(door,.76f,1.204f,-3.391f,.216f,.032f,.081f,tin);
        shedDoors[site]=door.Make(house,"Замок");
        Solid(shedDoors[site],Pt(0,1.31f,-3.1f),Pt(2.15f,2.62f,.22f));
        var safe=new Geo();
        Box(safe,0,1.108f,2,1.76f,.159f,.94f,paint);
        Striped(safe,Pt(0,1.111f,1.505f),1.321f);
        Box(safe,0,.93f,1.481f,.792f,.198f,.086f,edge);
        Box(safe,0,.94f,1.423f,.674f,.073f,.062f,"!a5e55b");
        vault[site]=new ChestArt(house,safe,Pt(0,1.051f,2.447f),Pt(-.108f,.751f,2),.888f,8);
    }
}
