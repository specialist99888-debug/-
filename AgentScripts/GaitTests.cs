using System;
using System.Reflection;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public static class GaitTests
{
    const BindingFlags Hidden=BindingFlags.NonPublic|BindingFlags.Instance;
    public static string Run(){
        var t=new SiteTrial("Задние лапы",1);
        var c=t.c;
        var b=(BearArt)typeof(Shift).GetField("beast",Hidden).GetValue(t.scene);
        var pads=(Transform[])typeof(BearArt).GetField("feet",Hidden).GetValue(b);
        var front=new V[2];var last=new V[2];var set=new bool[2];
        int contacts=0,steps=0,frames=0;
        string reach="",trace="";
        float frontSlip=0,frontGap=0,foreLift=0;int foreHits=0;
        V[] paw=new V[2];bool[] strike=new bool[2];
        float age=0,maxSlip=0,maxGap=0,high=0,worstTurn=0,worstStop=0,climb=0;
        string spot="",slipLoc="";
        void Reset(){
            set[0]=set[1]=false;
            last[0]=last[1]=default;strike[0]=strike[1]=false;
        }
        void Frame(V pos,float yaw,float dt,float speed,bool run,bool still=false){
            c.rushing=run;c.bear=District.Ground(pos);c.face=Q.Euler(0,yaw,0)*V.forward;
            b.root.SetPositionAndRotation(c.bear,Q.LookRotation(c.face));
            b.Pose(age,speed,false,false,run,c,true,dt);age+=dt;frames++;
            for(int i=0;i<2;i++){
                var p=b.HindSole(i);
                bool down=b.OnHindPaw(i);
                float y=p.y-District.Height(p.x,p.z);
                t.Check(float.IsFinite(p.sqrMagnitude)&&Mathf.Abs(p.y-c.bear.y)<1.86f,"leg reach");
                float x=b.root.InverseTransformPoint(p).x*(2*i-1);
                t.Check(x>0,"crossed paw "+x);
                t.Check(Mathf.Abs((pads[i].position-pads[i].parent.position).magnitude-1.668f)<.001f,"shin length");
                if(still&&last[i]!=default){
                    float shift=V.Distance(last[i],p);
                    if(shift>worstStop){worstStop=shift;spot="at "+frames+" dt "+dt+" "+last[i]+" -> "+p;}
                }
                if(down){
                    if(set[i]){
                        if(Contract.Flat(p-last[i])>maxSlip)slipLoc=" at "+frames+" face "+yaw+" run "+run+" last "+last[i]+" now "+p;
                        maxSlip=Mathf.Max(maxSlip,Contract.Flat(p-last[i]));
                        worstTurn=Mathf.Max(worstTurn,V.Angle(front[i],pads[i].forward));
                    }else steps++;
                    contacts++;maxGap=Mathf.Max(maxGap,Mathf.Abs(y));
                    climb=Mathf.Max(climb,Mathf.Abs(District.Height(p.x,p.z)-c.bear.y));
                }else high=Mathf.Max(high,y);
                if(run){
                    V at=b.ForeSole(i);
                    float gap=at.y-District.Height(at.x,at.z);
                    if(b.OnForepaw(i)){
                        if(Mathf.Abs(gap)>frontGap)reach=$" frame {frames}/{i} {at} rel {at-c.bear}, mode {c.huntingMode}, down {strike[i]}";
                        foreHits++;frontGap=Mathf.Max(frontGap,Mathf.Abs(gap));
                        if(strike[i]&&Contract.Flat(at-paw[i])>frontSlip){
                            frontSlip=Contract.Flat(at-paw[i]);
                            trace=$" at {frames} side {i} on {c.bear} last {paw[i]} now {at} rel {at-c.bear}";
                        }
                    }else if(strike[i]||foreHits>0)foreLift=Mathf.Max(foreLift,gap);
                    strike[i]=b.OnForepaw(i);paw[i]=at;
                }else strike[i]=false;
                last[i]=p;set[i]=down;front[i]=pads[i].forward;
            }
        }
        void Plant(V loc,float yaw,float dt){
            for(int n=0;n<Mathf.CeilToInt(.66f/dt);n++)Frame(loc,yaw,dt,0,false,true);
            t.Check(set[0]&&set[1],"settled");
            t.Check(Contract.Flat(last[0]-last[1])>2.42f,"stance");
        }
        try{
            c.time=Contract.Dusk+1;
            c.bossHP=c.bossMax=4800;
            foreach(float dt in new[]{.04f,1f/60,1f/144}){
                foreach(float speed in new[]{6.2f,18.75f,-4.43f}){
                    Reset();
                    V loc=new V(0,0,speed<0?61:16);
                    Plant(loc,0,dt);
                    for(int j=0;j<Mathf.CeilToInt(2.27f/dt);j++){
                        loc+=V.forward*(speed*dt);
                        Frame(loc,0,dt,Mathf.Min(1,Mathf.Abs(speed)/8),speed>12);
                    }
                    Plant(loc,0,dt);
                }
                Reset();
                var slope=new V(18,0,56);
                Plant(slope,0,dt);
                for(int n=0;n<Mathf.CeilToInt(4/dt);n++)Frame(slope,90*n*dt,dt,0,false);
                Plant(slope,360,dt);
            }
            foreach(var skill in new[]{Contract.Instinct.Sweep,Contract.Instinct.Roots}){
                var g=c.woods;g.move=skill;
                float prep=Contract.WindupOf(skill),duration=Contract.RecoveryOf(skill);
                for(float n=0;n<prep+duration;n+=.025f){
                    g.tell=Mathf.Max(0,prep-n);g.after=n<prep?0:duration-(n-prep);
                    Frame(c.bear,0,.025f,0,false);
                    t.Check(set[0]&&set[1],"strike stance");
                }
            }
            c.woods.move=Contract.Instinct.None;
            var prior=b.HindSole(0);
            b.Fall(0);
            t.Check(V.Distance(prior,b.HindSole(0))<.001f,"collapse entry");
            for(float n=.05f;n<Contract.BearFallDuration;n+=.05f){
                b.Fall(n);
                t.Check(float.IsFinite(b.HindSole(0).sqrMagnitude+b.HindSole(1).sqrMagnitude),"collapse continuity");
            }
            Reset();Plant(V.back*29,141,.04f);
            string stats=$"{frames} frames, {contacts} contacts, {steps} landings. Slip {maxSlip:F5} {slipLoc}, turn {worstTurn:F2}, gap {maxGap:F5}, rise {climb:F3}, lift {high:F2}, braking {worstStop:F3} {spot}. Front {foreHits} contacts, slip {frontSlip:F5}{trace}, gap {frontGap:F5} {reach}, lift {foreLift:F2}";
            t.Check(contacts>frames*.94f&&steps>64&&high>.5f&&high<1.17f,"cadence "+stats);
            t.Check(maxSlip<.002f&&maxGap<.003f&&worstTurn<.12f,"planted "+stats);
            t.Check(worstStop<.87f,"braking "+stats);
            t.Check(foreHits>300&&frontSlip<.002f&&frontGap<.01f&&foreLift>.5f,"rush support "+stats);
            return "PASS "+t.checks+" checks, "+stats;
        }finally{t.Begin(1);}
    }
}
