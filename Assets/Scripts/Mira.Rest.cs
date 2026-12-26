using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

internal sealed partial class Mira
{
    // A three-point support. The elbow stays on the desk while the cheek,
    // glove and wrist follow the small changes of pose independently.
    static readonly V Elbow=new(-25.8f,109.06f,41.45f);
    static readonly V Knuckle=F(-6.05f,-4.32f,.11f);
    static readonly V Socket=new(-4.64f,-9.6f,.2f);
    Transform chinHand,support;

    void LeanOnGlove(){
        chinHand.localPosition=root.InverseTransformPoint(head.TransformPoint(PilotForm.World(Knuckle)));
        chinHand.localRotation=Q.Euler(-2.2f+.31f*pitch,.7f*yaw,11);
        V wrist=chinHand.localPosition+chinHand.localRotation*PilotForm.World(Socket);
        V link=wrist-support.localPosition;
        support.localRotation=Q.FromToRotation(V.up,link.normalized);
        support.localScale=new V(1,link.magnitude/.268f,1);
    }

    void SupportArm(V shoulder){
        var cloth=new PilotForm();
        cloth.Sweep((t,a)=>Paint("a53219","fa6619",.81f-.25f*Bell(t,.56f,.2f)-.56f*Bell(t,.606f,.019f)
             -.33f*Bell(t,.758f,.041f)+.23f*Bell(t,.26f,.11f)),
            new(shoulder+new V(3.21f,.31f,-1.62f),4.3f,4.61f),new(shoulder,7.06f,7.36f),
            new(-21.61f,130.74f,18.42f,7.91f,8.35f),new(-24.6f,124.5f,22.64f,8.53f,8.92f),
            new(-25.6f,120.4f,25.79f,8.48f,8.51f),new(-26.06f,117.26f,28.28f,9.23f,9.61f),
            new(-27.06f,114.04f,31.54f,8.88f,9.47f),new(-26.68f,110.49f,36.89f,9.66f,8.87f),
            new(Elbow,8.83f,8.32f),new(Elbow+new V(0,.66f,4.57f),6.37f,5.91f),
            new(Elbow+new V(0,1.51f,7.62f),0));
        cloth.Sweep((t,a)=>Geo.C(t<.11f||t>.89f?"dd8c6b":"fcc7a1"),
            new(-22.71f,128.76f,19.73f,8.35f,8.65f),new(-23.56f,127.13f,20.86f,8.57f,8.84f),
            new(-24.26f,125.44f,22.07f,8.68f,9.1f));
        cloth.Ball(Elbow+new V(-.57f,-.21f,-.27f),9.16f,8.43f,8.23f,"ce4616",-7,28);
        cloth.Make(root,"Правый рукав",V.zero,rest:true);

        var fore=new PilotForm();
        fore.Sweep((t,u)=>Paint("ac4d30","ffac7b",Ease(.08f,.52f,t)),new(0,5,0,5.67f),
            new(0,9,0,5.67f,5.3f),new(0,12,0,5.42f,5.14f),
            new(.09f,16.3f,.23f,4.98f,4.65f),new(.1f,22,.12f,4.05f,3.98f),
            new(0,26.8f,0,3.34f,3.32f),new(0,28,0,2.4f));
        support=fore.Make(root,"Правое предплечье",V.zero,skin:true);
        support.localPosition=PilotForm.World(Elbow);
        // Rolled cuff with a gathered inside hem. Its local Y is the forearm.
        var roll=new PilotForm();
        roll.Sweep((t,u)=>Paint("9e2e14","ff7016",.72f-.53f*Bell(t,.386f,.052f)
            -.49f*Bell(t,.57f,.039f)-.57f*Bell(t,.93f,.11f)+.26f*Bell(t,.721f,.098f)),
            new(0,-4,0,5.83f),new(0,0,0,8.63f,8.49f),new(-.26f,3,.37f,9.13f,8.73f),
            new(.47f,5.92f,.23f,8.23f,8.53f),new(.26f,7.34f,.36f,8.89f,8.68f),
            new(0,9.56f,.11f,8.37f,8.2f),new(0,10.48f,0,7.34f,7.13f),
            new(0,10.53f,0,6.18f,6.08f));
        roll.Sweep("812411",new(0,10.53f,0,6.18f,6.08f),new(0,10.24f,0,5.56f),new(0,9.32f,0,5.11f));
        roll.Sweep((t,a)=>Geo.C(t<.23f?"932611":t>.71f?"ed5516":"ff7923"),
            new(0,5.21f,.31f,8.25f,8.67f),new(.09f,6.42f,.34f,9.12f,8.95f),
            new(.21f,8.32f,.3f,9.07f,8.77f),new(0,9.29f,0,8.42f,8.13f));
        roll.Make(support,"Подворот правого рукава",V.zero);
        var glove=new PilotForm();
        glove.Sweep((t,u)=>Geo.C(t<.38f?Ink:t<.42f?"9d5616":t>.81f?"de8814":Work),
            new(Socket-V.up*2.97f,3.4f),new(Socket-V.up*2.48f,4.59f),new(Socket+V.up*.08f,4.42f),
            new(-4.58f,-7.41f,.25f,4.58f),new(-4.46f,-6.61f,.26f,4.22f));
        glove.Sweep("dd8115",new(-4.53f,-8.32f,.21f,3.72f),new(-4.28f,-5.26f,.11f,4.31f,4.41f),
            new(-3.59f,-3.11f,.24f,4.04f,4.64f),new(-2.89f,-1.42f,.11f,2.01f,3.66f),new(-2.88f,-1.05f,.24f,0));
        for(int i=0;i<4;i++){
            // Each finger wraps inward. The index knuckle rests below the
            // cheekbone, clear of the lower eyelid even at maximum yaw.
            float z=3.77f-2.14f*i,h=-1.07f-.19f*i-.14f*Sq(i-1);
            glove.Sweep(i%2==0?Work:"ffa71b",new(-6.62f,-6.2f,z*.82f,1.31f),
                new(-6.54f,-4.04f,z,1.51f),new(-5.09f,h-.78f,z,1.33f),
                new(-2.78f,h,z,1.27f),new(-.47f,h-.07f,z-.22f,1.35f),
                new(-.46f,h-1.42f,z-.44f,1.16f),new(-1.54f,h-2.59f,z-.42f,.89f),
                new(-2.11f,h-2.83f,z-.49f,.31f));
        }
        glove.Sweep("ffaf24",new(-4.24f,-7.66f,2.33f,1.36f),new(-2.77f,-6.26f,3.25f,1.78f),
            new(-.91f,-4.83f,3.66f,1.53f),new(.61f,-3.28f,3.48f,1.29f),new(.37f,-2.94f,2.94f,1.18f),
            new(.36f,-2.44f,2.27f,.35f));
        glove.Line("b65515",.16f,new(-6.47f,-5.53f,4.92f),new(-5.32f,-5.35f,4.97f),
            new(-3.47f,-5.39f,4.87f),new(-2.28f,-5.24f,4.49f));
        glove.Line("b85b19",.12f,new(-5.79f,-3.89f,4.76f),new(-5.29f,-3.11f,4.99f),
            new(-4.71f,-2.19f,4.87f),new(-4.57f,-1.71f,4.53f));
        chinHand=glove.Make(root,"Правая рука",V.zero);
    }
}
