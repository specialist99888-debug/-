using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using V=UnityEngine.Vector3;

public static class HuntTests
{
    // Hidden player scene: all the real camp props, streamed forest and crew.
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying)throw new Exception("Test requires hidden Play mode");
        var shift=UnityEngine.Object.FindFirstObjectByType<Shift>();
        var bodies=(CharacterController[])typeof(Shift).GetField("bodies",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(shift);
        var block=new GameObject("Hunt test obstacles");
        Contract c=null;
        int n=0,steps=0;
        var overlaps=new Collider[32];
        void Check(bool ok,string s){
            if(!ok)throw new Exception(s+" at "+c.bear+" / "+c.huntingMode+" / aim "+c.LastEvidence+" / motor "+c.broken+" / "+c.time+" / "+n);
            n++;
        }
        void Place(int id,V spot){
            var p=c.crew[id];
            p.p=District.Ground(spot)+V.up*.09f;p.fall=p.speed=0;
            bodies[id].enabled=false;bodies[id].transform.position=p.p;bodies[id].enabled=true;
            Physics.SyncTransforms();
        }
        void Begin(V worker,V beast,int day=1,bool blackout=true){
            shift.StartContract(0);c=shift.game;
            Place(0,worker);
            c.day=day;c.time=Contract.Dusk-.01f;
            c.Step(.04f);c.time=Contract.Dusk+2.25f;
            c.broken=blackout;c.bear=District.Ground(beast);c.face=(worker-beast).normalized;
            c.face.y=0;c.face.Normalize();c.rest=c.stalk=0;
            Physics.SyncTransforms();
        }
        void Tick(int count=1){
            for(int j=0;j<count;j++){
                V last=c.bear;c.Step(.04f);steps++;
                if((last-c.bear).magnitude>.78f)Check(false,"jump between waypoints");
                int seen=Physics.OverlapCapsuleNonAlloc(c.bear+V.up*1.89f,c.bear+V.up*5.7f,1.055f,overlaps);
                for(int k=0;k<seen;k++)if(!(overlaps[k] is CharacterController)&&!c.map.IsTerrain(overlaps[k]))Check(false,"body intersects "+overlaps[k].name);
            }
        }
        BoxCollider Wall(float x,float z,float w,float d){
            var b=block.AddComponent<BoxCollider>();b.center=new V(x,4,z);b.size=new V(w,8,d);return b;
        }
        void Replica(){
            using var r=new BinaryReader(new MemoryStream(c.Snapshot()));
            r.ReadByte();var m=new Contract(c.map,new CharacterController[6]);m.ReadSnapshot(r);
            Check(c.spotted==m.spotted&&c.huntingMode==m.huntingMode&&m.bear==c.bear,"observed hunt posture");
        }
        try{
            // A load of timber cuts the lowered animal off from the worker.
            // Test relative to both feet so the slope doesn't determine sight.
            Begin(V.forward*17,V.forward*35);
            var screen=Wall(0,25.625f,9,.27f);
            float rim=(c.crew[0].p.y+1.62f+c.bear.y+4.91f)*.5f;
            screen.center=new V(0,rim-3,25.625f);screen.size=new V(9,6,.27f);
            Physics.SyncTransforms();Tick();
            Check(!c.spotted&&c.woods.stare==0,"low eye line blocked by log stack");
            screen.enabled=false;Physics.SyncTransforms();
            Tick(5);Check(c.spotted,"sight returns past the logs");

            Begin(V.forward*17,V.forward*35);
            Tick();
            Check(c.spotted&&c.huntingMode==Contract.HuntingMode.Pursuit,"acquisition at road");Replica();
            float z=c.bear.z;
            Tick(10);Check(c.bear.z==z&&c.woods.stare>0&&c.spotted,"first sight freezes the approach");
            using(var mark=new BinaryReader(new MemoryStream(c.ForestFrame()))){
                var guest=new Contract(c.map,new CharacterController[6]);
                Check(mark.ReadByte()==7,"predator channel");guest.ReadForestFrame(mark);
                Check(guest.woods.stare==c.woods.stare,"same stare on the guest");
            }
            Tick(8);Check(c.bear.z<z&&z-c.bear.z<.48f,"measured first step");
            Tick(10);Check(c.bear.z<z-2,"close on prey after first step");
            var wall=Wall(0,25,11,.46f);
            Physics.SyncTransforms();Tick(4);
            Check(!c.spotted&&c.woods.stare==0&&c.huntingMode!=Contract.HuntingMode.Pursuit,"wall breaks lock");
            V evidence=c.LastEvidence;
            Place(0,new V(2,0,16));Tick(4);
            Check(!c.spotted&&Contract.Flat(c.LastEvidence-evidence)<.02f,"no position updates in hiding");Replica();
            c.crew[0].tar=2;Tick(22);
            Check(c.LastEvidence.x>1.91f&&!c.spotted,"scent without seeing through a wall");
            wall.enabled=false;Physics.SyncTransforms();
            Tick(5);Check(c.spotted&&c.woods.stare==0,"a quick peek grants no second pause");

            Begin(new V(0,0,17),new V(0,0,31));
            c.face=V.forward;c.rest=3.1f;
            Tick();
            Check(!c.spotted,"quiet target behind the head");
            c.crew[0].sprint=true;c.crew[0].move=-1;Tick(3);
            Check(!c.spotted&&c.LastEvidence.z<=17.1f,"heard running without sight");
            c.crew[0].move=0;c.crew[0].sprint=false;
            c.face=V.back;Tick(4);Check(c.spotted,"turn and reacquire");

            // U-shaped trap opens away from the destination. A sidestep or
            // a single wall-following rule cannot get out without backing up.
            Begin(V.forward*15,V.forward*29);
            var left=Wall(-3.65f,28,.34f,10);
            var right=Wall(3.65f,28,.34f,10);
            wall.enabled=true;wall.center=new V(0,4,23);wall.size=new V(7.4f,8,.45f);
            Physics.SyncTransforms();
            c.Lure(V.forward*16,0);
            float furthest=0,across=0;
            for(int i=0;i<190;i++){
                Tick();
                furthest=Mathf.Max(furthest,c.bear.z);
                across=Mathf.Max(across,Mathf.Abs(c.bear.x));
            }
            Check(furthest>33.9f&&across>4.65f&&c.bear.z<20.2f,"escape the U and reach the beacon, peak "+furthest+" / "+across);
            Check(c.crew[0].hp==100,"no hit during lure");
            wall.enabled=left.enabled=right.enabled=false;Physics.SyncTransforms();

            Begin(V.forward*17,V.forward*21);
            wall.enabled=true;wall.center=new V(0,4,19);wall.size=new V(9,8,.35f);
            Physics.SyncTransforms();Tick(33);
            Check(c.crew[0].hp==100&&!c.spotted&&c.windup==0,"wall prevents close melee damage");
            wall.enabled=false;Physics.SyncTransforms();

            Begin(V.zero,V.forward*28,2,false);
            c.gates[0]=3;Tick();
            Check(c.huntingMode==Contract.HuntingMode.Circling,"tries the neighbouring entrance");Replica();
            float wide=0;
            for(int i=0;i<400&&!c.broken&&c.crew[0].hp==100;i++){
                Tick();
                wide=Mathf.Max(wide,Mathf.Abs(c.bear.x));
                if(Mathf.Abs(c.bear.x)<4&&c.bear.z>10.7f&&c.bear.z<12.5f)Check(false,"clipped north gate");
            }
            Check(c.gates[0]==3&&wide>12&&(c.crew[0].hp<100||c.broken),"protected entrance bypassed via open gate, max x "+wide);

            for(int k=0;k<4;k++){
                Begin(V.zero,Contract.Gate(k)*2.12f,1,false);
                bool hit=false;
                for(int j=0;j<485;j++){
                    Tick();
                    if(c.broken||c.crew[0].hp<100){hit=true;break;}
                }
                Check(hit,"actual approach "+Contract.Sides[k]+" failed");
            }
            Begin(V.forward*16,V.forward*35);
            c.Add(1,"Партнёр");Place(1,V.forward*30);Tick();
            Check(c.spotted&&c.prey==1&&c.windup>0,"nearer visible threat");
            c.Remove(1);Tick(4);
            Check(c.spotted&&c.prey==0&&c.windup==0,"disconnect abandons a committed target");


            // A hiding worker is not visible through a wood wall. The blocked
            // approach must turn into a search away from the hideout.
            Begin(Contract.Office+V.right*1.12f,V.forward*25,1,true);
            float beyond=0,walked=0;
            V from=c.bear;
            for(int j=0;j<800;j++){
                Tick();
                walked+=Contract.Flat(c.bear-from);from=c.bear;
                if(j>345)beyond=Mathf.Max(beyond,Contract.Flat(c.bear-c.LastEvidence));
            }
            Check(c.crew[0].hp==100&&walked>38&&beyond>6,"hidden in office, patrol after loss "+walked+" / "+beyond);

            // The broad contact area is not allowed to use the exact same
            // worker as a path obstacle or slide through a group of trunks.
            int forests=0;
            for(int k=0;k<16;k++){
                V centre=District.Camps[k];
                V span=Quaternion.Euler(0,22.5f*k,0)*V.forward;
                Begin(centre+V.right*7,centre+span*17.4f);
                V Clear(V p){
                    for(int i=0;i<80;i++){
                        V q=District.Ground(p+Quaternion.Euler(0,137.5f*i,0)*V.forward*(.17f*i));
                        int h=Physics.OverlapCapsuleNonAlloc(q+V.up*1.89f,q+V.up*5.7f,1.31f,overlaps);
                        bool free=true;
                        for(int ix=0;ix<h;ix++)if(!c.map.IsTerrain(overlaps[ix]))free=false;
                        if(free)return q;
                    }
                    throw new Exception("No clearing near "+p);
                }
                V origin=Clear(centre+span*18.5f);
                V end=Clear(centre-span*17.3f);
                c.bear=origin;c.face=(end-origin).normalized;
                c.Lure(end,0);
                for(int j=0;j<190&&Contract.Flat(c.bear-end)>4.12f;j++)Tick();
                if(Contract.Flat(c.bear-end)<=4.12f)forests++;
                else Check(false,"forest detour "+k+" from "+origin+" to "+end+" remaining "+Contract.Flat(c.bear-end));
            }
            Check(forests==16,"forest route count");

            Begin(V.forward*18,V.forward*23,1,true);
            Tick();Check(c.windup>0&&c.snarl==0,"telegraph precedes contact");
            Tick(34);Check(c.crew[0].hp==64&&c.snarl>0&&c.snarlReach>4.5f,"single hit with snap");Replica();
            Tick(23);Check(c.snarl==0,"contact ends");

            return "PASS "+n+" checks, "+steps+" guarded steps. Sight, scent, hard cover, U detour, flanking, four live gates, 16 forest routes and bite.";
        }
        finally{block.SetActive(false);UnityEngine.Object.Destroy(block);}
    }
}
