using System;
using System.Reflection;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;

// A complete server cold start. Keep the first returning worker in their seat,
// park the others, then receive one teammate under a fresh connection.
public static class ReturnTests
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying)throw new InvalidOperationException("Needs hidden Play mode");
        var s=UnityEngine.Object.FindFirstObjectByType<Shift>();
        var controllers=(CharacterController[])typeof(Shift).GetField("bodies",Hidden).GetValue(s);
        int n=0;
        void Require(bool good,string label){if(!good)throw new Exception(label+" / "+n);n++;}
        s.StartContract(0);var c=s.game;
        var keys=new Guid[Contract.Limit];keys[0]=Guid.NewGuid();keys[1]=Guid.NewGuid();
        void Ticks(int frames){for(int i=0;i<frames;i++)c.Step(.05f);}
        void Hit(int id)=>typeof(Contract).GetMethod("Hurt",Hidden).Invoke(c,new object[]{c.crew[id],150f});
        void Resume(byte[] data){
            var restored=new Guid[Contract.Limit];
            c=new Contract(c.map,controllers);
            c.ReadJournal(data,restored);
            Require(keys[0]==restored[0]&&keys[1]==restored[1]&&c.gathering,"seat ownership");
        }
        void JoinBuddy(){
            c.Depart(1,keys[1]);
            Require(c.Arrive(1,"Север",keys[1]),"return buddy");
            c.gathering=false;
        }
        void Walk(int id){
            var p=c.crew[id];V start=p.p;
            Require(controllers[id].enabled&&controllers[id].transform.position==p.p,"controller at recovered position");
            c.InputFor(id,0,1,0,0,false,-1,Op.None);
            Ticks(6);
            Require(p.p.z-start.z>.45f,"can walk after return");
            c.InputFor(id,0,0,0,0,false,-1,Op.None);
        }
        try{
            c.Add(1,"Север");Ticks(5);
            c.crew[0].cargo=1;c.crew[0].load[2]=1;c.crew[0].haul=90;
            Hit(0);
            byte[] wounded=c.Journal(keys);
            Resume(wounded);
            Require(c.crew[0].Dead&&!controllers[0].enabled,"keep injury on cold start");
            JoinBuddy();
            Require(c.Rescue(c.crew[1])==0&&c.lost[0]?.Value==90,"can reach and recover");
            c.InputFor(1,0,0,90,15,false,-1,Op.Use,true);
            for(int i=0;i<42&&c.crew[0].Dead;i++)Ticks(1);
            Require(c.crew[0].hp==50,"recovery completed");
            Require(controllers[0].enabled,"aid granted 50 hp but movement controller still disabled after cold start");
            Walk(0);
            Resume(wounded);JoinBuddy();
            c.time=Contract.Length-.01f;Ticks(1);
            Require(c.day==2&&c.crew[0].hp==38,"first dawn");Walk(0);
            Resume(wounded);JoinBuddy();
            c.day=3;c.time=Contract.Length-.01f;Ticks(1);
            Require(c.state==Contract.Result.Evacuation&&c.crew[0].hp==38,"final dawn");Walk(0);
            Resume(wounded);JoinBuddy();c.crew[0].down=Contract.RecallWait;
            c.InputFor(0,0,0,0,0,false,-1,Op.None,true);Ticks(42);
            Require(c.crew[0].recalled&&c.crew[0].hp==30,"return alone");Walk(0);

            Resume(wounded);
            c.Depart(0,keys[0]);c.gathering=false;
            Require(c.Arrive(3,"Юг",keys[0])&&c.crew[3].Dead&&!controllers[3].enabled,"no standing capsule on seat change");
            c.time=Contract.Length-.01f;Ticks(1);Walk(3);
            var pair=c.crates[3];pair.lead=1;pair.mate=3;pair.value=790;pair.centre=c.crew[3].p+V.up*.78f;
            Hit(1);
            Require(pair.lead==3&&pair.mate<0&&!controllers[1].enabled,"drop grip and body immediately on fall");
            Hit(3);
            Require(pair.lead<0&&pair.value==790,"no ghost crate on wipe");

            // Disconnect during transit. The save is taken while the crew member
            // is away and the lift can move again before this identity returns.
            Resume(wounded);JoinBuddy();c.time=Contract.Length-.01f;Ticks(1);
            c.stations[2]=2;
            var pit=c.pit;
            pit.moving=true;pit.travel=.34f;pit.riders=2;
            c.crew[1].p=Contract.CageAt(pit.Height)+V.up*.045f+V.right*.2f;
            c.lost[0].point=Contract.CageAt(pit.Height)+V.left*.82f;
            c.freight.centre=Contract.CageAt(pit.Height)+V.forward*.8f+V.up*.395f;
            c.Depart(1,keys[1]);Ticks(12);
            var moving=c.Journal(keys);
            Resume(moving);c.gathering=false;
            Require(c.Arrive(4,"Север",keys[1]),"return to moving lift");
            Require(c.Riding(4)&&c.AtCage(c.crew[4])&&Mathf.Abs(c.crew[4].p.y-Contract.CageAt(c.pit.Height).y)<.1f,"transfer to current lift height");
            Ticks(18);
            Require(c.Riding(4)&&c.AtCage(c.crew[4]),"lift keeps passenger");
            c.Depart(4,keys[1]);Ticks(110);
            Require(!c.pit.moving&&c.pit.bottom&&c.Arrive(1,"Север",keys[1]),"return after arrival");
            Require(!c.Riding(1)&&c.AtCage(c.crew[1])&&controllers[1].transform.position==c.crew[1].p,"no floating over shaft");
            float floor=Contract.CageAt(-Contract.SeamDepth).y;
            Require(c.lost[0].Value==90&&Mathf.Abs(c.lost[0].point.y-floor)<.02f,"pack arrives on cabin floor");
            Require(Mathf.Abs(c.freight.centre.y-floor-.395f)<.02f,"delivery rides the cabin");
            Require(c.FindPack(c.crew[1])==0,"cargo accessible after reconnect");
            return "PASS "+n+" cold start checks. Movement after aid, dawn and recall, cargo, seat changes and lift reconnect.";
        }finally{s.StartContract(0);}
    }
}
