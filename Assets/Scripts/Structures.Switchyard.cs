using UnityEngine;
using V3=UnityEngine.Vector3;

public static partial class Structures
{
    static void Switchyard(Transform parent){
        WorkBay(parent,false);
        WorkBay(parent,true);
        var g=new Geo();
        // Keep the centre dirt clear. A pair of timber wheel boards, yellow corner
        // markings and steel cleats lead the loaded stretcher into the sorting bay.
        var root=new GameObject("Сортировочный двор").transform;root.SetParent(parent,false);
        for(int i=-1;i<=1;i+=2){
            float x=i*1.193f;
            for(int j=0;j<20;j++){
                float z=-5.883f+j*.613f;
                B(g,x,.016f,z,.617f,.043f,.599f,Plank((i+2)*j+4));
                B(g,x-.275f,.044f,z,.056f,.032f,.611f,Iron);
                B(g,x+.275f,.044f,z,.056f,.032f,.611f,Iron);
                for(int n=-1;n<=1;n+=2){
                    var tip=V(x+.251f*n,.062f,z+.167f);
                    g.Rod(tip,tip+Y*.009f,.029f,.029f,Zinc,6);
                }
                if(j%4==0||j%4==1)B(g,x+i*.163f,.042f,z,.068f,.007f,.412f,Gold);
            }
            Solid(root,V(x,0,-.061f),V(.607f,.076f,12.25f),"wood");
            for(int j=0;j<4;j++){
                B(g,i*.304f,.033f,j<2?-6.818f+j*.457f:6.183f+(j-2)*.457f,.719f,.017f,.115f,Ochre,Ry(i*(j<2?32:-32)));
            }
        }
        // An elevated overhead crane sits entirely out of the players' collision path.
        for(int i=-1;i<=1;i+=2){
            float x=i*4.235f;
            B(g,x,2.553f,11.548f,.342f,5.196f,.465f,Dark);
            B(g,x,2.865f,11.277f,.254f,4.619f,.122f,Ochre);
            B(g,x,3.519f,11.256f,.386f,.188f,.22f,Iron);
            g.Bar(V(x,3.449f,11.449f),V(i*2.821f,4.698f,11.449f),.202f,.183f,Wood);
            g.Bar(V(x,4.891f,11.422f),V(i*6.166f,4.421f,6.931f),.093f,.092f,Iron);
            for(int j=0;j<2;j++){

                B(g,x,4.82f+j*.314f,11.504f,.51f,.106f,.758f,Iron);
            }
            B(g,x,3.968f,11.088f,.686f,.597f,.378f,Ink,Rx(-21));
            B(g,x,3.903f,10.919f,.529f,.399f,.149f,Glass,Rx(-21));
            B(g,x,3.853f,10.816f,.44f,.24f,.049f,Hot,Rx(-21));
            B(g,x,4.998f,11.579f,.814f,.187f,1.238f,Tire);
            Solid(root,V(x,1.504f,11.5f),V(.35f,3.008f,.421f));
        }
        for(int i=-1;i<=1;i+=2){
            B(g,0,4.931f+.337f*i,11.502f,9.82f,.12f,.713f,Ink);
            B(g,0,4.928f+.318f*i,11.134f,9.907f,.104f,.081f,Ochre);
        }
        B(g,0,4.925f,11.552f,9.713f,.599f,.209f,Iron);
        for(int i=-7;i<=7;i++){
            B(g,i*.632f,4.929f,11.358f,.075f,.769f,.134f,Edge,Rz(i%2==0?47:-47));
            B(g,i*.632f,4.929f,11.718f,.069f,.769f,.113f,Iron,Rz(i%2!=0?47:-47));
        }
        // Keep the sign legible looking both into camp and out along the north trail.
        Panel(g,V(0,4.978f,11.066f),5.734f,1.074f,.278f,.166f,"562c27",Ink);
        B(g,0,4.978f,11.056f,5.47f,.772f,.074f,"a94427");
        DepotLabel(g,V(0,4.978f,11.008f),"СЕВЕР",.527f,White);
        for(int i=-1;i<=1;i+=2){
            Pine(g,V(i*2.015f,4.983f,11.001f),X,.674f,White);
            Bolt(g,i*2.598f,4.986f,10.989f,.044f);
        }
        var outside=new Geo();
        Panel(outside,V3.zero,5.682f,1,.258f,.142f,Iron,Ink);
        DepotLabel(outside,-Z*.027f,"УЧАСТОК 17",.514f,Hot);
        Place(outside,root,"Обратный путь",V(0,4.935f,11.981f),180);
        V3 hub=V(0,5.771f,11.527f);
        g.Rod(hub-Y*.482f,hub-Y*.212f,.417f,.352f,Iron,10);
        g.Rod(hub-Y*.226f,hub+Y*.223f,.285f,.285f,"682a27",10);
        g.Rod(hub+Y*.208f,hub+Y*.31f,.334f,.263f,Iron,10);
        var rotating=new Geo();
        for(int i=-1;i<=1;i+=2)B(rotating,0,0,i*.254f,.29f,.348f,.143f,"!ff3419");
        siren=Place(rotating,root,"Сирена",hub);
        for(int i=0;i<4;i++){
            var yaw=Ry(i*90);
            var post=yaw*V(-4.27f,3.115f,11.534f);
            if(i!=0){
                B(g,post.x,1.614f,post.z,.235f,3.297f,.246f,Dark);
                B(g,post.x,3.535f,post.z,.531f,.132f,.551f,Iron);
            }
            var battery=new Geo();
            for(int j=-1;j<=1;j+=2){
                B(g,post.x,post.y+j*.154f,post.z,.531f,.077f,.519f,Iron);
            }
            g.Rod(post-Y*.128f,post+Y*.128f,.211f,.211f,Patina);
            battery.Rod(-Y*.141f,Y*.141f,.321f,.321f,"!b6fff1",10);
            strobes[i]=Place(battery,root,"Кольцо света",post);
        }
        Wire(g,V(-3.468f,3.552f,3.784f),V(3.606f,3.68f,3.794f),.73f,.052f);
        Wire(g,V(-3.431f,3.533f,3.816f),V(3.641f,3.68f,3.834f),.422f,.039f);
        Wire(g,V(6.371f,3.731f,3.576f),V(6.77f,5.507f,6.91f),.371f,.058f);
        g.Make(root,"Портал и погрузочная полоса");
    }
}
