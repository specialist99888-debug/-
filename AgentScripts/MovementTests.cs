using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;

public static class MovementTests{
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying||AudioListener.volume!=0)throw new Exception("Silent batch Play Mode only");
        if(!AudioListener.pause||UnityEngine.Object.FindAnyObjectByType<AudioListener>(FindObjectsInactive.Include)
           ||UnityEngine.Object.FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include))
            throw new Exception("Test playback must be disconnected");
        var shift=UnityEngine.Object.FindFirstObjectByType<Shift>();
        const BindingFlags hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        var bodies=(CharacterController[])typeof(Shift).GetField("bodies",hidden).GetValue(shift);
        shift.StartContract(0);var game=shift.game;game.Add(1,"Пихта");
        var p=game.crew[1];var body=bodies[1];
        int n=0;
        void Require(bool good,string why){
            if(!good)throw new Exception("Travel #"+n+" "+why);n++;
        }
        byte[] Cmd(uint seq,float x,float z,float yaw,Op op=Op.None,int slot=-1,bool held=false)=>
            MovementWire.Wrap(Contract.Command(x,z,yaw,0,false,slot,op,held),seq);
        game.ReadInput(1,Cmd(5,0,1,80,held:true));
        game.ReadInput(1,Cmd(7,1,0,25));
        game.ReadInput(1,Cmd(6,-1,0,89,held:true));
        Require(p.strafe==1&&p.move==0&&!p.holding&&Mathf.Abs(p.yaw-25)<.01f,"ignore old walk");
        var lamp=Cmd(4,0,1,118,Op.Lamp);
        bool original=p.beam;
        game.ReadInput(1,lamp);
        Require(p.strafe==1&&p.move==0&&!p.holding&&p.beam!=original&&Mathf.Abs(p.yaw-25)<.01f,"recover late click");
        game.ReadInput(1,lamp);
        Require(p.beam!=original&&p.acceptedInput==7,"no double press");
        Require(!MovementWire.Event(Cmd(8,0,0,70))&&MovementWire.Event(lamp)&&MovementWire.Event(Cmd(8,0,0,70,slot:1)),"channel classification");
        Require(MovementWire.Later(1,uint.MaxValue)&&!MovementWire.Later(6,7),"serial wrap");
        var broken=Cmd(100,0,0,0);broken[0]=22;
        game.ReadInput(1,broken);
        Require(p.acceptedInput==7,"invalid packet did not advance");
        p.longGun=true;
        var lateEquip=MovementWire.Wrap(Contract.Command(0,0,84,0,false,3,Op.None,false,true),5);
        game.ReadInput(1,lateEquip);
        Require(p.tool==3&&!p.scoped&&p.strafe==1,"late selection overwrote released aim");
        var trigger=new TriggerFeedback();
        p.rounds=6;p.mag=4;
        Require(trigger.Pull(game,1,77,5)&&p.ShotAge==0&&!p.cycling&&p.mag==4,"client-side report changed simulation");
        var volley=new Contract.Volley{weapon=3,trigger=77};
        Require(trigger.Predicted(volley),"no report reconciliation");
        volley.trigger++;Require(!trigger.Predicted(volley),"unrelated trigger matched");
        Require(!trigger.Pull(game,1,78,5.25f),"trigger repeated during cycle");
        trigger.Animate(p,5.25f);
        Require(Mathf.Abs(p.ShotAge-.25f)<.01f,"visual clock");
        p.cycling=true;p.cool=GunTiming.Bolt-.04f;
        trigger.Animate(p,5.54f);
        Require(Mathf.Abs(p.ShotAge-.54f)<.01f,"late host shot repeated local recoil");
        p.cycling=false;p.cool=0;
        trigger.Animate(p,7);
        Require(p.ShotAge<0,"shot never finished");
        p.mag=0;Require(!trigger.Pull(game,1,79,8),"empty shot");
        p.tool=2;p.shellGun=true;p.tube=3;p.ammo=9;p.reload=.5f;
        Require(!trigger.Pull(game,1,80,9),"guessed a shell while reloading");
        p.reload=0;
        Require(trigger.Pull(game,1,81,10)&&p.ShotAge==0&&p.tube==3,"pump shot");
        trigger.Animate(p,11);trigger.Clear();
        volley.trigger=81;volley.weapon=2;
        Require(!trigger.Predicted(volley),"report history leaked to a subsequent room");
        p.cold=.7f;p.fall=3.2f;
        using(var reader=new BinaryReader(new MemoryStream(game.Snapshot()))){
            var copy=new Contract(game.map,bodies);
            reader.ReadByte();copy.ReadSnapshot(reader);
            var q=copy.crew[1];
            Require(q.acceptedInput==7&&q.fall==p.fall&&q.cold==p.cold,"prediction state snapshot");
        }
        p.cold=0;p.fall=-2;p.tool=0;p.sprint=p.scoped=false;p.move=p.strafe=0;
        var start=District.Ground(new V(.875f,0,4))+V.up*.04f;
        var travel=new GuestTravel();
        float worst=0,firstStep=0;
        foreach(int delay in new[]{2,10,15,25}){
            travel.Clear();
            float last=0;
            uint frame=0;
            for(int i=0;i<78;i++){
                if(i%2==0){
                    frame++;
                    int applied=Math.Max(0,i-delay);
                    p.p=start+V.forward*(Math.Min(applied,38)*.02f*5.25f);
                    p.acceptedInput=(uint)applied;
                }
                travel.Record((uint)i+1,i*.02f,0,i<38?1:0,0,false,false,false,false);
                var actual=p.p;
                var visual=travel.Position(game,1,body,frame,i*.02f);
                float dist=visual.z-start.z;
                float expected=Math.Min(38,i)*.02f*5.25f;
                Require(actual==p.p&&travel.Waiting<=28,"authority changed");
                Require(Mathf.Abs(dist-expected)<.24f,"delay="+delay+" f="+i+" expected="+expected+" got="+dist);
                Require(dist>=last-.09f&&dist<=last+.26f,"move discontinuity");
                worst=Mathf.Max(worst,Mathf.Abs(dist-expected));
                if(i==1){Require(dist>.06f,"first response");firstStep=dist;}
                last=dist;
            }
        }
        travel.Clear();
        var target=new GameObject("Local prediction test wall");
        try{
            target.transform.position=start+V.forward*1.6f+V.up;
            var wall=target.AddComponent<BoxCollider>();wall.size=new V(5,3,.32f);Physics.SyncTransforms();
            p.p=start;p.acceptedInput=0;
            for(int i=0;i<30;i++){
                travel.Record((uint)i+1,i*.02f,0,1,0,true,false,false,false);
                var visual=travel.Position(game,1,body,1,i*.02f);
                Require(visual.z<start.z+1.25f,"prediction through solid wall");
            }
            p.hp=0;
            Require(travel.Position(game,1,body,2,.61f)==p.p&&travel.Waiting==0&&!body.enabled,"death resets local prediction");
            Require(!travel.Changed(0,1,true,false,false),"disabled prediction should not flood the network");
        }finally{target.SetActive(false);UnityEngine.Object.Destroy(target);}
        return $"PASS {n} motion checks 40/200/300/500ms, first step at 20ms = {firstStep:F3}m, max straight path error {worst:F3}m, reordered input, reliable clicks, trigger matching, collision and death";
    }
}
