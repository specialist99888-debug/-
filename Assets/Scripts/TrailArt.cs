using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public static class TrailArt
{
    const string Iron="37343b",Tin="70626a",Pine="714532",Brown="503332",Bone="c39e71",
        Red="863326",Glass="233744",Gold="d99328",Ruby="!ec411d",Heat="!ffbd4f";
    static V P(float x,float y,float z)=>new(x,y,z);
    static void B(Geo g,float x,float y,float z,float w,float h,float d,string tint,float a=0)
        =>g.Box(P(x,y,z),P(w,h,d),tint,Q.Euler(0,0,a));
    static void Stop(Transform t,float x,float y,float z,float w,float h,float d){
        var b=t.gameObject.AddComponent<BoxCollider>();b.center=P(x,y,z);b.size=P(w,h,d);
    }
    public static Transform Build(Transform parent,int i){
        var k=Trails.Type(i);
        var t=new GameObject(Trails.Names[k]).transform;t.SetParent(parent,false);t.position=Trails.At(i);
        var g=new Geo();var loot=new Geo();
        switch(k){
            case 0:case 6:Truck(g,t,k==6);break;
            case 1:Shack(g,t);break;
            case 2:Radio(g,t);break;
            case 3:Grotto(g,t);break;
            case 4:Train(g,t);break;
            case 5:Bridge(g,t);break;
        }
        // A red lamp and a painted locker mark unsearched wrecks. Leave a small recess when open.
        B(g,0,.33f,0,1.14f,.6f,.68f,Iron);Stop(t,0,.35f,0,1.07f,.7f,.63f);
        B(loot,0,.69f,0,1.22f,.17f,.74f,k==6?Bone:Gold);
        B(loot,0,.69f,-.396f,.21f,.27f,.084f,Tin);
        for(int j=-1;j<=1;j+=2){
            B(g,j*.47f,.33f,0,.083f,.69f,.71f,Tin);
            B(loot,j*.47f,.7f,0,.083f,.21f,.756f,Brown);
        }
        B(loot,.41f,.84f,.12f,.25f,.11f,.22f,Iron);
        loot.Rod(P(.41f,.865f,.12f),P(.41f,1.12f,.12f),.087f,.076f,Ruby);
        if(k==6){
            B(loot,0,.38f,-.355f,.31f,.092f,.04f,Ruby);B(loot,0,.38f,-.355f,.091f,.305f,.04f,Ruby);
        }
        for(int j=0;j<16;j++){
            float x=3.97f*Mathf.Cos(j*2.39f+i)*(.54f+j*.025f);
            float z=-1.38f+2.86f*Mathf.Sin(21*j+i);
            if(j%3==0)g.Box(P(x,.052f,z),P(.22f,.12f,.49f),j%2==0?Brown:Tin,Q.Euler(0,j*32,7));
            else g.Ball(P(x,.024f,z),P(.24f+j*.014f,.026f,.27f),j%2==0?"551d1a":"3c2931",6,2);
        }
        g.Make(t,"Следы");
        return loot.Make(t,"Пломба");
    }
    static void Truck(Geo g,Transform t,bool med){
        string paint=med?"a89e86":"8c4928";
        B(g,-.14f,.84f,2.38f,6.64f,.52f,2.1f,Iron);Stop(t,-.14f,1.24f,2.38f,6.64f,2.5f,2.11f);
        B(g,-2.36f,1.35f,2.38f,2.31f,.76f,2.25f,paint);
        B(g,-2.02f,2.03f,2.38f,1.36f,1.61f,2.17f,paint);
        B(g,-2.02f,2.25f,2.38f,1.391f,.79f,2.202f,Glass);
        B(g,-2.02f,2.89f,2.38f,1.55f,.169f,2.36f,Iron);
        B(g,-3.53f,1.24f,2.38f,.135f,.53f,1.16f,Iron);
        for(int j=-1;j<=1;j+=2){
            B(g,-3.59f,1.42f,2.38f+j*.78f,.15f,.23f,.27f,j>0?Heat:Tin);
            B(g,-2.05f,2.2f,2.38f+j*1.12f,.07f,.9f,.09f,Tin);
            B(g,-1.59f,1.59f,2.38f+j*1.156f,.24f,.09f,.08f,Iron);
            for(int n=0;n<3;n++){
                float x=n==0?-2.36f:n+.45f;
                V a=P(x,.579f,2.38f+j*1.02f);
                g.Rod(a,a+V.forward*j*.35f,.59f,.59f,"201e26",12);
                g.Rod(a+V.forward*j*.35f,a+V.forward*j*.41f,.34f,.31f,Tin,8);
                g.Rod(a+V.forward*j*.41f,a+V.forward*j*.44f,.13f,.13f,Brown);
            }
            if(med){
                B(g,1,1.96f,2.38f,4.23f,1.95f,2.31f,paint);
                B(g,.92f,2,2.38f+j*1.17f,.33f,1.18f,.035f,Red);
                B(g,.92f,2,2.38f+j*1.17f,1.18f,.33f,.036f,Red);
                B(g,-2,3.04f,2.38f+j*.59f,.49f,.174f,.32f,j>0?"216575":Ruby);
            }else{
                for(int n=0;n<3;n++)B(g,-.8f+n*1.77f,1.8f,2.38f+j*1.01f,.098f,1.84f,.08f,Tin);
            }
        }
        if(!med)for(int n=0;n<8;n++){
            float y=1.38f+n/3*.525f,z=1.74f+n%3*.648f;
            g.Rod(P(-1.06f,y,z),P(3.89f,y,z),.31f,.29f,Pine);
            g.Rod(P(3.89f,y,z),P(3.92f,y,z),.228f,.23f,Bone);
        }
    }
    static void Shack(Geo g,Transform t){
        for(int n=0;n<13;n++){
            string c=n%3==0?Brown:Pine;
            B(g,0,.129f+.235f*n,2.92f,5.9f,.222f,.19f,c);
            for(int j=-1;j<=1;j+=2){
                if(n<5||n>9)B(g,2.9f*j,.129f+.235f*n,.1f,.19f,.222f,5.85f,c);
                else for(int m=-1;m<=1;m+=2)B(g,2.9f*j,.129f+.235f*n,.1f+1.92f*m,.19f,.222f,2.01f,c);
                B(g,2.02f*j,.129f+.235f*n,-2.7f,1.99f,.222f,.21f,c);
            }
        }
        Stop(t,0,1.49f,2.92f,5.91f,3.02f,.23f);
        for(int j=-1;j<=1;j+=2){
            Stop(t,j*2.9f,1.5f,.1f,.235f,3,5.85f);Stop(t,j*2,1.5f,-2.7f,1.98f,3,.18f);
            for(int n=0;n<9;n++)B(g,j*1.61f,3.726f,-2.78f+n*.74f,3.74f,.22f,.706f,n%4==0?Tin:Iron,-j*24);
            B(g,j*1.06f,1.48f,-2.88f,.16f,3.21f,.16f,Bone);
            B(g,j*2.9f,1.78f,0,.23f,1.42f,.135f,Brown);
            B(g,j*2.9f,2.02f,0,.24f,.12f,2.19f,Brown,3);
            g.Tri(P(-3,3,j*2.78f),P(3,3,j*2.78f),P(0,4.39f,j*2.78f),Pine);
        }
        B(g,-1.7f,.51f,1.67f,1.6f,.12f,1.02f,Bone);
        B(g,-1.84f,.86f,1.82f,.42f,.49f,.22f,Iron);
        B(g,0,2.91f,-2.91f,1.51f,.114f,.15f,Heat);
        B(g,2,3.96f,1.44f,.48f,2.55f,.48f,Red);
    }
    static void Radio(Geo g,Transform t){
        Stop(t,0,1,2.5f,1.6f,2,1.55f);
        for(int j=0;j<3;j++){
            V a=Q.Euler(0,120*j,0)*V.forward*.93f,b=Q.Euler(0,120*(j+1),0)*V.forward*.93f;
            V root=P(0,0,2.5f);
            g.Rod(root+a,root+.12f*a+V.up*9,.11f,.056f,Tin);
            for(int n=0;n<6;n++){
                V low=root+V.up*1.5f*n,high=low+V.up*1.5f;
                g.Bar(low+a*(1-n*.145f),high+b*(.855f-n*.145f),.086f,.08f,n%2==0?Red:Bone);
            }
            g.Bar(root+a*3,root+a*.39f+V.up*6,.032f,.037f,Iron);
        }
        B(g,0,9.12f,2.51f,.2f,.34f,.2f,Ruby);
        for(int i=0;i<5;i++)B(g,.17f*i,7.88f+i*.21f,2.47f,3.02f-i*.39f,.055f,.13f,Tin,18);
        for(int n=0;n<3;n++)B(g,1.8f,.42f+n*.812f,1.24f,.98f,.79f,.95f,Pine);
    }
    static void Grotto(Geo g,Transform t){
        for(int i=0;i<14;i++){
            float a=i*Mathf.PI/13f;
            for(int j=0;j<3;j++){
                V p=P(Mathf.Cos(a)*4.3f,Mathf.Sin(a)*4.26f,-2.47f+2.43f*j);
                g.Ball(p,P(1.44f+.3f*Mathf.Sin(7*i),1.46f,1.92f),i%3==0?Tin:"50484c",7,4,Q.Euler(i*15,j*14,12));
            }
        }
        for(int j=-1;j<=1;j+=2)Stop(t,3.95f*j,1.57f,0,2.63f,3.14f,6.11f);
        Stop(t,0,3.82f,0,7.4f,1.7f,6.3f);
        for(int i=0;i<9;i++){
            var a=P((i%2==1?-1:1)*2.22f,0,-1.5f+.45f*i);
            g.Rod(a,a+P(.25f,.63f+i*.132f,.33f),.23f,.04f,i%2==1?"!8a4ab2":"563281",5);
        }
    }
    static void Train(Geo g,Transform t){
        for(int k=-1;k<=1;k+=2){
            B(g,0,.23f,2.38f+k*.82f,9.6f,.17f,.132f,Tin);B(g,0,3.78f,2.38f+k*1.31f,8.48f,.142f,.106f,Iron);
            for(int n=0;n<2;n++){
                V a=P((2.29f+n*.94f)*k,.59f,1.39f);g.Rod(a,a+V.forward*2.04f,.46f,.46f,Iron);
            }
        }
        for(int i=-6;i<=6;i++)B(g,i*.76f,.087f,2.38f,.26f,.13f,3.01f,Brown);
        B(g,0,2.39f,2.39f,8.18f,2.77f,2.47f,Red);Stop(t,0,1.9f,2.39f,8.18f,3.8f,2.47f);
        for(int i=-11;i<=11;i++)B(g,i*.35f,2.43f,1.124f,.086f,2.65f,.14f,Brown);
        B(g,0,2.33f,1.02f,2.64f,2.57f,.189f,Iron);
        for(int j=-1;j<=1;j+=2)B(g,j*1.08f,2.41f,.88f,.11f,2.21f,.19f,Tin);
        B(g,0,2.2f,.908f,2.32f,.187f,.14f,Gold);
        B(g,0,3.97f,2.42f,8.64f,.32f,2.99f,Iron);
    }
    static void Bridge(Geo g,Transform t){
        for(int n=0;n<17;n++){
            float x=(n-8)*.554f;
            B(g,x,.17f+Mathf.Abs(x)*.09f,2.38f,.516f,.18f,3.47f,n%3==0?Pine:Brown,n>5&&n<11?38:4);
            if(n%4==0)for(int k=-1;k<=1;k+=2)B(g,x,.88f,2.38f+1.52f*k,.167f,2.13f,.18f,Bone);
        }
        for(int k=-1;k<=1;k+=2){
            g.Bar(P(4.44f*k,1.84f,.86f),P(1.24f*k,.52f,.86f),.143f,.136f,Brown);
            g.Bar(P(4.44f*k,1.84f,3.89f),P(1.24f*k,.52f,3.89f),.143f,.136f,Brown);
            Stop(t,2.65f*k,.29f,2.38f,3.4f,.55f,3.06f);
        }
    }
}
