using UnityEngine;

public static partial class Structures
{
    // One bank of number meshes shared by the warehouse and the weighbridge.
    public sealed class Tally
    {
        readonly MeshFilter[] slots=new MeshFilter[6];
        readonly Mesh[] digits;
        int previous=-1;
        public Tally(Transform parent,Vector3 centre,float size,Mesh[] digits){
            this.digits=digits;
#if !PINE_WORKER
            for(int i=0;i<6;i++){
                var g=new Geo();
                if(!digits[0]){
                    for(int j=0;j<10;j++){
                        var glyph=new Geo();Label(glyph,Vector3.zero,-X,j.ToString(),1,"!ffda79");
                        digits[j]=glyph.Bake("Табло "+j);
                    }
                }
                Label(g,Vector3.zero,-X,"0",1,Hot);
                var number=Place(g,parent,"Разряд "+i,centre+X*(i-2.5f)*size*.88f);
                number.localScale=Vector3.one*size;
                slots[i]=number.GetComponent<MeshFilter>();
            }
            Show(0);
#endif
        }
        public void Show(int amount){
            if(previous==amount)return;
            previous=amount;
            int value=Mathf.Min(amount,999999);
            for(int i=0;i<slots.Length;i++){
                slots[i].sharedMesh=i==0||value>0?digits[value%10]:null;value/=10;
            }
        }
    }

    public static Transform DockHouse(Transform yard,Transform hull,Transform[] freight,out Tally ground,out Tally aboard){
        var numbers=new Mesh[10];
        var g=new Geo();
        // Shed faces the clear yard. Three shelves each have four load positions.
        B(g,0,1.19f,.493f,4.421f,2.38f,.135f,Dark);
        for(int i=0;i<14;i++)B(g,(i-6.5f)*.306f,1.223f,.404f,.299f,2.44f,.084f,Plank(i));
        for(int i=0;i<4;i++){
            float y=.146f+i*.727f;
            B(g,0,y,.014f,4.38f,.084f,.963f,Iron);
            B(g,0,y,-.485f,4.4f,.115f,.068f,Tire);
            B(g,0,y+.016f,-.524f,4.258f,.03f,.012f,Gold);
            for(int k=-3;k<=3;k+=2){
                B(g,.5275f*k,y,-.53f,.355f,.105f,.018f,i==0?Gold:Edge);
                for(int n=-1;n<=1;n++)B(g,.5275f*k+.092f*n,y,-.545f,.052f,.085f,.013f,Tire,Rz(-32));
            }
        }
        for(int side=-1;side<=1;side+=2){
            B(g,side*2.19f,1.496f,0,.175f,2.992f,1.056f,Iron);
            B(g,side*2.19f,1.493f,-.542f,.158f,2.983f,.056f,Gold);
            B(g,side*2.19f,1.492f,-1.47f,.161f,2.997f,.166f,Wood);
            B(g,side*2.19f,.225f,-1.47f,.19f,.45f,.193f,Tire);
            B(g,side*2.19f,.48f,-1.47f,.19f,.062f,.193f,Glass);
            g.Bar(V(side*2.19f,2.346f,-1.47f),V(side*1.7f,2.905f,-1.47f),.122f,.172f,Wood);
            g.Bar(V(side*2.19f,2.4f,-1.47f),V(side*2.19f,2.9f,-.58f),.126f,.125f,Wood);
            for(int j=0;j<6;j++)B(g,side*2.19f,.64f+j*.296f,-.58f,.068f,.068f,.031f,Tire,Rz(45));
        }
        for(int i=-8;i<=8;i++){
            B(g,.288f*i,3.045f,-.55f,.29f,.126f,2.57f,Tin[(i+8)%5],Rx(-6));
            B(g,.288f*i,3.116f,-.55f,.047f,.081f,2.57f,Iron,Rx(-6));
        }
        B(g,0,2.637f,-.689f,4.237f,.61f,.247f,Tire);
        B(g,0,2.637f,-.828f,4.172f,.543f,.065f,Ink);
        B(g,-.863f,2.64f,-.872f,2.325f,.463f,.033f,"313d3e");
        Label(g,V(-.874f,2.637f,-.897f),X,"СКЛАД",.346f,Hot);
        B(g,0,2.34f,-.708f,3.929f,.046f,.134f,Hot);
        var rack=Place(g,yard,"Грузовой навес",Contract.Shed,-90);
        Solid(rack,V(0,1.486f,.012f),V(4.551f,2.975f,1.073f),"wood");
        for(int s=-1;s<=1;s+=2)Solid(rack,V(s*2.19f,1.49f,-1.47f),V(.168f,2.97f,.168f),"wood");
        var plate=new GameObject("Ведомость склада").transform;
        plate.SetParent(rack,false);plate.localRotation=Ry(180);
        ground=new Tally(plate,V(-1.183f,2.64f,.9f),.278f,numbers);

        g=new Geo();
        B(g,0,5.298f,0,6.51f,4.23f,.25f,Iron);
        for(int i=0;i<7;i++){
            float y=3.506f+.596f*i;
            B(g,0,y,-.147f,6.3f,.566f,.096f,Tin[(i+1)%5]);
            for(int s=-1;s<=1;s+=2){
                B(g,1.626f*s,y,-.198f,2.705f,.36f,.044f,Iron);
                B(g,1.626f*s,y+.147f,-.225f,2.688f,.023f,.022f,Edge);
            }
        }
        for(int s=-1;s<=1;s+=2){
            B(g,.145f*s,5.281f,-.22f,.238f,4.119f,.08f,Tire);
            for(int k=0;k<11;k++)B(g,.145f*s,3.478f+k*.356f,-.273f,.278f,.163f,.029f,Gold,Rz(s*34));
            B(g,2.724f*s,4.593f,-.3f,.248f,.649f,.17f,Ink);
            B(g,2.724f*s,4.685f,-.391f,.158f,.302f,.035f,"!fa5629");
        }
        B(g,0,5.42f,-.408f,2.395f,.517f,.131f,Tire);
        Label(g,V(0,5.42f,-.48f),X,"В ПОЛЕТЕ",.248f,Hot);
        var door=Place(g,hull,"Грузовой затвор",V(0,0,-19.77f));
        Solid(door,V(0,5.28f,-.083f),V(6.51f,4.23f,.43f),"metal");
        g=new Geo();
        B(g,0,3.228f,-21.364f,4.542f,.042f,3.133f,"35313a");
        for(int j=0;j<24;j++)B(g,0,3.249f,-22.82f+j*.128f,4.393f,.013f,.089f,j%2==0?Iron:Tin[4]);
        for(int s=-1;s<=1;s+=2){
            B(g,2.21f*s,3.265f,-21.363f,.151f,.023f,3.085f,Gold);
            B(g,0,3.27f,-21.363f+s*1.479f,4.49f,.011f,.109f,Gold);
            for(int k=0;k<9;k++)B(g,2.211f*s,3.28f,-22.6f+.31f*k,.179f,.013f,.123f,Ink,Ry(32));
            g.Bar(V(0,3.282f,-21.872f),V(s*.73f,3.282f,-21.479f),.192f,.018f,Gold);
            B(g,s*2.749f,3.389f,-21.46f,.198f,.304f,2.925f,Tire);
            for(int j=0;j<5;j++)B(g,2.75f*s,3.543f,-22.516f+j*.53f,.125f,.035f,.319f,"!74e4b7");
            g.Bar(V(1.944f*s,7.23f,-22.877f),V(1.944f*s,6.396f,-22.877f),.069f,.069f,Iron);
        }
        B(g,0,6.136f,-22.877f,4.402f,.777f,.183f,Iron);
        B(g,0,6.136f,-22.759f,4.28f,.659f,.07f,Tire);
        Label(g,V(.981f,6.136f,-22.708f),-X,"ВЕСЫ",.344f,"!74e4b7");
        B(g,0,5.74f,-22.877f,4.12f,.023f,.108f,Hot);
        var deck=Place(g,hull,"Весовая платформа",Vector3.zero);
        Solid(deck,V(0,3.222f,-21.364f),V(4.54f,.096f,3.135f),"metal");
        aboard=new Tally(deck,V(-1.007f,6.136f,-22.699f),.364f,numbers);
        CabinInterior(hull);
        for(int k=0;k<freight.Length;k++){
            var model=Parcel(hull,Contract.PackageKind.Freight);
            model.localPosition=V(k%2==0?-2.74f:2.74f,3.823f,-20.47f-(k/2)*.945f);
            model.localRotation=Ry(90);model.localScale=.76f*Vector3.one;
            freight[k]=model;
        }
        return door;
    }

    static void CabinInterior(Transform hull){
        var g=new Geo();
        for(int s=-1;s<=1;s+=2){
            float x=2.741f*s;
            // Each crew member gets a bunk over the cargo rails and their own locker.
            for(int j=0;j<3;j++){
                float y=4.24f+.91f*j;
                B(g,x,y,-21.584f,.819f,.109f,2.369f,Iron);
                B(g,x,y+.095f,-21.584f,.762f,.111f,2.272f,"dbb889");
                B(g,x,y+.17f,-21.921f,.781f,.137f,1.58f,j==2?"954633":j==1?"406567":"485260");
                for(int n=0;n<3;n++)B(g,x,y+.232f,-21.341f-.045f*n,.783f,.016f,.027f,Cut);
                B(g,x,y+.154f,-20.71f,.619f,.157f,.405f,White,Rx(-7));
                B(g,x-.4f*s,y+.084f,-21.82f,.042f,.274f,1.704f,"533f3d");
                B(g,x-.4f*s,y+.251f,-21.82f,.05f,.06f,1.716f,Cut);
                B(g,x-.416f*s,y+.064f,-21.418f,.046f,.16f,.307f,Iron);
                Label(g,V(x-.446f*s,y+.074f,-21.418f),-Z*s,(1+j+(s<0?3:0)).ToString(),.131f,Hot);
                B(g,x+.326f*s,y+.528f,-20.681f,.092f,.096f,.237f,Hot);
            }
            for(int k=-1;k<=1;k+=2){
                B(g,x-.412f*s,5.301f,-21.58f+k*1.155f,.078f,3.682f,.085f,Tire);
                B(g,x-.428f*s,5.269f,-20.771f+k*.217f,.049f,2.678f,.049f,Gold);
            }
            for(int j=0;j<8;j++)B(g,x-.428f*s,4.117f+.328f*j,-20.771f,.055f,.036f,.398f,Edge);
            B(g,x,4.474f,-25.65f,.868f,2.475f,.741f,Tire);
            for(int i=0;i<3;i++){
                float at=3.665f+i*.79f;
                B(g,x-.435f*s,at,-25.65f,.07f,.753f,.642f,i%2==0?"465953":"594954");
                for(int k=0;k<4;k++)B(g,x-.482f*s,at+.24f-k*.056f,-25.655f,.03f,.025f,.433f,Ink);
                B(g,x-.495f*s,at-.123f,-25.422f,.066f,.183f,.033f,Cut);
                B(g,x-.492f*s,at-.18f,-25.762f,.032f,.13f,.238f,Tire);
                Label(g,V(x-.518f*s,at-.17f,-25.76f),-Z*s,"0"+(1+i+(s<0?3:0)),.105f,White);
            }
            B(g,x,4.12f,-24.056f,.887f,.149f,2.368f,Cut);
            B(g,x,3.668f,-24.056f,.734f,.846f,2.293f,Wood);
            for(int k=0;k<4;k++){
                float z=-24.915f+k*.566f;
                for(int j=0;j<3;j++){
                    B(g,x-.368f*s,3.463f+.253f*j,z,.077f,.237f,.534f,Plank(k+j));
                    B(g,x-.418f*s,3.463f+.253f*j,z,.046f,.042f,.21f,Iron);
                }
            }
            B(g,3.061f*s,4.904f,-24.056f,.161f,1.474f,2.347f,Tire);
            B(g,2.962f*s,4.878f,-24.056f,.095f,1.319f,2.248f,s<0?"314848":Wood);
            B(g,2.772f*s,5.626f,-24.056f,.674f,.146f,2.443f,Iron);
            B(g,2.566f*s,5.54f,-24.056f,.177f,.047f,1.971f,Hot);
            B(g,2.429f*s,5.833f,-24.056f,.118f,.34f,1.948f,Tire);
            Label(g,V(2.347f*s,5.833f,-24.056f),-Z*s,s<0?"МАРШРУТ":"ВЕРСТАК",.205f,Hot);
        }
        // Pinned topographic sheet with islands, ridges and a compass rose.
        for(int i=0;i<13;i++)B(g,-2.889f,4.889f,-24.997f+.157f*i,.015f,1.097f,.007f,"53695e");
        for(int i=0;i<8;i++)B(g,-2.889f,4.343f+.157f*i,-24.056f,.015f,.007f,1.891f,"53695e");
        var route=new[]{V(-2.861f,4.55f,-24.82f),V(-2.861f,5.132f,-24.452f),V(-2.861f,4.732f,-24.136f),
            V(-2.861f,5.277f,-23.617f),V(-2.861f,4.543f,-23.32f)};
        for(int j=0;j<route.Length;j++){
            if(j>0)g.Bar(route[j-1],route[j],.019f,.019f,Gold);
            g.Rod(route[j],route[j]+X*.038f,.077f,.06f,j==0?Hot:"d57232",7);
            Label(g,route[j]+Y*.129f+X*.043f,Z,(17+j).ToString(),.09f,White);
        }
        for(int j=-1;j<=1;j++){
            B(g,-2.673f,4.244f,-23.35f+j*.124f,.379f,.09f,.117f,"684331");
            B(g,-2.667f,4.25f,-23.35f+j*.124f,.391f,.069f,.104f,White);
        }
        B(g,-2.569f,4.221f,-24.119f,.418f,.043f,.628f,White,Ry(-8));
        B(g,-2.569f,4.247f,-24.119f,.418f,.018f,.038f,Wood,Ry(-8));
        for(int j=0;j<5;j++){
            float z=-23.222f-j*.264f;
            B(g,2.812f,4.915f,z,.101f,.778f,.07f,Edge);
            B(g,2.812f,4.689f,z,.13f,.352f,.113f,j<3?Gold:Red);
            B(g,2.812f,5.281f,z,.104f,.11f,.214f,"adb1aa");
        }
        B(g,2.56f,4.385f,-24.672f,.479f,.343f,.772f,"374a54");
        B(g,2.56f,4.58f,-24.672f,.503f,.093f,.81f,Red);
        for(int j=-1;j<=1;j+=2)B(g,2.319f,4.455f,-24.672f+j*.239f,.047f,.141f,.092f,Gold);
        for(int j=0;j<3;j++)g.Rod(V(2.531f,4.2f,-23.331f-.228f*j),V(2.531f,4.251f,-23.331f-.228f*j),.096f,.09f,Iron,9);
        var fittings=Place(g,hull,"Кубрик и штурманская карта",Vector3.zero);
        for(int s=-1;s<=1;s+=2){
            Solid(fittings,V(2.747f*s,4.985f,-23.199f),V(.896f,3.554f,5.722f),"metal");
        }
    }

    public static Vector3 ParcelGrip(bool pair,int side,int hand)=>pair?
        V(side*.539f,.104f,side*hand*.173f):V(hand*.295f,.25f,-.462f);
    public static Transform Parcel(Transform parent,Contract.PackageKind kind){
        var g=new Geo();
        string tape=kind switch{
            Contract.PackageKind.Timber=>"e68a26",Contract.PackageKind.Freight=>"ce3727",
            Contract.PackageKind.Crystal=>"c171dc",Contract.PackageKind.Cell=>"70daea",
            Contract.PackageKind.Vessel=>"0ad7a8",Contract.PackageKind.Diving=>"567be1",
            Contract.PackageKind.Survey=>"6aae67",Contract.PackageKind.Vault=>"c6bb98",
            Contract.PackageKind.Post=>"d74960",Contract.PackageKind.Wild=>"dd9046",_=>Gold
        };
        bool fragile=kind==Contract.PackageKind.Crystal||kind==Contract.PackageKind.Vessel;
        B(g,0,0,0,.874f,.57f,.656f,Tire);
        for(int j=0;j<5;j++){
            float x=(j-2)*.163f;
            B(g,x,0,0,.157f,.557f,.67f,Plank(j+1));
            B(g,x,.283f,0,.156f,.051f,.629f,Plank(j+2));
        }
        for(int s=-1;s<=1;s+=2){
            B(g,0,s*.269f,0,.901f,.083f,.704f,Iron);
            B(g,0,s*.259f,0,.904f,.025f,.707f,Edge);
            B(g,s*.301f,0,0,.087f,.633f,.723f,tape);
            B(g,s*.397f,0,0,.072f,.56f,.695f,Iron);
            for(int side=-1;side<=1;side+=2){
                B(g,s*.492f,.103f,side*.243f,.147f,.079f,.066f,Tire);
                var handle=ParcelGrip(false,0,side);
                handle.z*= -s;
                for(int end=-1;end<=1;end+=2){
                    Vector3 pin=handle+X*.106f*end;
                    g.Rod(pin,pin-s*Z*.135f,.021f,.024f,Edge,8);
                    g.Rod(pin,pin+s*Z*.014f,.014f,.011f,Gold,6);
                }
                g.Rod(handle-X*.116f,handle+X*.116f,.025f,.025f,Gold,10);
                g.Rod(handle-X*.078f,handle+X*.078f,.031f,.031f,Tire,10);
                B(g,.395f*side,.075f,s*.353f,.037f,.041f,.029f,Edge);
            }
            g.Rod(V(s*.539f,.104f,-.268f),V(s*.539f,.104f,.268f),.029f,.029f,Gold,10);
            for(int j=-1;j<=1;j+=2){
                var lug=ParcelGrip(true,s,j);
                g.Rod(lug-Z*.068f,lug+Z*.068f,.032f,.032f,Tire,10);
            }
            B(g,0,0,s*.343f,.396f,.308f,.033f,Ink);
            B(g,0,.117f,s*.364f,.376f,.055f,.018f,tape);
            CargoStencil(g,kind,V(0,-.018f,s*.364f),-s*X,Y,.098f,fragile?"f99d65":White);
            for(int rivet=-1;rivet<=1;rivet+=2)
                g.Rod(V(.176f*rivet,.117f,.371f*s),V(.176f*rivet,.117f,.383f*s),.012f,.012f,Edge,6);
        }
        B(g,0,.316f,0,.281f,.017f,.281f,tape,Ry(45));
        CargoStencil(g,kind,V(0,.326f,0),X,Z,.109f,Tire);
        return Place(g,parent,Contract.PackageName(kind),Vector3.zero);
    }
}
