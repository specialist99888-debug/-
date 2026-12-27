using System;
using System.Reflection;
using UnityEngine;
using V=UnityEngine.Vector3;

public static class ReachTests
{
    // Use the real six stations including the submerged planks, and introduce
    // one thin temporary shutter half way between a hand and a work surface.
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying)throw new Exception("Test requires hidden Play mode");
        var shift=UnityEngine.Object.FindFirstObjectByType<Shift>();
        var body=((CharacterController[])typeof(Shift).GetField("bodies",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(shift))[0];
        var test=new GameObject("Temporary reach occluder");
        var wall=test.AddComponent<BoxCollider>();wall.enabled=false;
        shift.StartContract(0);var c=shift.game;var p=c.crew[0];
        int n=0;
        void Require(bool good,string label){
            if(!good)throw new Exception(label+" at "+p.p+" / "+n);
            n++;
        }
        void Place(V point){
            body.enabled=false;p.p=point+V.up*.04f;p.yaw=p.pitch=0;
            body.transform.position=p.p;body.enabled=true;
            c.map.PhysicsNear(c.crew);Physics.SyncTransforms();
        }
        void Shutter(V a,bool on){
            wall.size=new V(2.84f,2.38f,.072f);
            wall.center=a+V.up*1.04f-V.forward*1.063f;
            wall.enabled=on;Physics.SyncTransforms();
        }
        try{
            for(int i=0;i<6;i++){
                for(int phase=0;phase<2;phase++){
                    c.stations[i]=(byte)phase;
                    var point=c.ConsolePos(i);
                    Place(point-V.forward*1.95f);
                    Require(c.NearbyJob(p)==i,"front contact "+i);
                    p.yaw=180;Require(c.NearbyJob(p)<0,"behind camera "+i);
                    p.yaw=0;
                    Shutter(point,true);Require(c.NearbyJob(p)<0,"panel through partition "+i);
                    Shutter(point,false);
                    Place(point+V.forward*1.13f);p.yaw=180;
                    Require(c.NearbyJob(p)<0,"rear contact "+i);
                }
                var door=Contract.Machine(i+9);
                Place(door-V.forward*1.8f);Require(c.FieldJob(p)==c.FirstMachine+i+9,"archive "+i);
                Shutter(door,true);Require(c.FieldJob(p)<0,"archive through wall "+i);
                Shutter(door,false);
                var local=District.Sites[i]+Contract.ArchiveOffset;
                Require(Footing.Under(local+V.up*.207f)=="metal","archive tread "+i);
                Require(Physics.Raycast(local+V.up*1.32f,V.right,2.3f),"shelves "+i);
                Require(Physics.Raycast(local+V.up*.79f,V.forward,1.7f),"safe "+i);
            }
            V bio=District.Sites[1]+Outposts.Loot(1,0);
            Place(bio-V.forward*1.9f);
            int k=c.Find(p);
            Require(k>=0&&c.map.nodes[k].kind==4,"bio sample");
            Shutter(bio,true);Require(c.Find(p)!=k,"sample through wall");Shutter(bio,false);
            V start=District.Sites[2];
            Place(start-V.forward*12);
            for(int i=0;i<8;i++){
                var a=start+new V(-30,1.38f,-6+i*4.15f);
                Require(Physics.Raycast(a,V.right,out var hit,10.57f)&&hit.collider is MeshCollider,"left bluff "+i);
                a.x=start.x+36;
                Require(Physics.Raycast(a,V.left,out hit,8.94f)&&hit.collider is MeshCollider,"right bluff "+i);
            }
            return "PASS "+n+" hand reach checks. Rear and occluded levers, lockers, shelves, footstep material, flooded cabin and mine rock faces.";
        }finally{
            wall.enabled=false;UnityEngine.Object.Destroy(test);
        }
    }
}
