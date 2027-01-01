using System;
using UnityEngine;
using System.Reflection;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public static class ProwlTests
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Run(){
        var t=new SiteTrial("Затаился",1);
        var c=t.c;
        var b=(BearArt)typeof(Shift).GetField("beast",Hidden).GetValue(t.scene);
        var last=new V[2];var planted=new bool[2];
        float age=0,gap=0,slip=0,hitch=0,aim=0;
        int contacts=0,drag=0,cycles=0,frames=0;
        string spot="",bad="",jump="";
        c.time=Contract.Dusk+1;c.bossHP=c.bossMax=4800;c.spotted=true;
        c.huntingMode=Contract.HuntingMode.Pursuit;
        void Frame(float dt,V p,float yaw,float mps,bool turning=false,bool brake=false){
            c.bear=District.Ground(p);c.face=Q.Euler(0,yaw,0)*V.forward;
            c.bearPace=Mathf.Clamp01(mps/8);
            c.crew[0].p=District.Ground(c.bear+c.face*18+V.right*1.6f);
            b.root.SetPositionAndRotation(c.bear,Q.LookRotation(c.face));
            b.Pose(age,c.bearPace,false,false,false,c,true,dt);age+=dt;frames++;
            t.Check(b.ProwlWeight>.999f,"four paws");
            if(mps>0){
                float error=V.Angle(b.Looking,c.crew[0].p+V.up*1.62f-b.Nose);
                aim=Mathf.Max(aim,error);
            }
            if(brake)t.Check(b.Touches==0,"no trailing footstep at rest");
            for(int i=0;i<2;i++){
                V a=b.ForeSole(i);
                bool down=b.OnForepaw(i);
                float y=a.y-District.Height(a.x,a.z);
                string info=$" frame {frames}/{i} dt={dt} mps={mps} heading={yaw} local={b.root.InverseTransformPoint(a)} prior={last[i]} now={a}";
                if(last[i]!=default){
                    float shift=V.Distance(last[i],a)*(.04f/dt);
                    if(shift>hitch){hitch=shift;jump=info;}
                }
                if(down){
                    if(planted[i]&&V.Distance(last[i],a)>slip){slip=V.Distance(last[i],a);spot=info;}
                    if(Mathf.Abs(y)>gap){gap=Mathf.Abs(y);bad=info;}
                    contacts++;
                }
                t.Check(float.IsFinite(a.sqrMagnitude),"bad pose"+info);
                if((b.Touches&(1<<i))!=0){t.Check(down&&!planted[i],"false step"+info);cycles++;}
                if((b.Touches&(4<<i))!=0){t.Check(b.OnHindPaw(i),"rear beat"+info);drag++;}
                last[i]=a;planted[i]=down;
            }
        }
        try{
            int test=0;
            foreach(float dt in new[]{.04f,1f/60,1f/144}){
                foreach(float speed in new[]{3.13f,6.6f,11.2f,0f}){
                    var at=new V(test++%2*14,0,18);
                    for(int i=0;i<2;i++){last[i]=default;planted[i]=false;}
                    float yaw=0;
                    for(float v=0;v<.88f;v+=dt){
                        c.woods.stare=Mathf.Max(0,Contract.LookDuration-v);
                        Frame(dt,at,yaw,0,false,true);
                    }
                    c.woods.stare=0;
                    for(float v=0;v<3.73f;v+=dt){
                        if(speed==0)yaw+=dt*112;
                        else at.z+=speed*dt;
                        Frame(dt,at,yaw,speed,speed==0);
                    }
                    for(float v=0;v<.59f;v+=dt)Frame(dt,at,yaw,0,false,true);
                }
            }
            string report=$"{frames} frames, {contacts} plants, {cycles}/{drag} sounds. Slip {slip:F5}{spot}. Gap {gap:F5}{bad}. Aim {aim:F1} degrees. Max step at 25 Hz {hitch:F2}{jump}.";
            t.Check(cycles>56&&drag>56&&contacts>frames,"footfalls "+report);
            t.Check(gap<.012f&&slip<.003f&&aim<4&&hitch<1.46f,report);
            return "PASS "+t.checks+" checks, "+report;
        }finally{t.Begin(1);}
    }
}
