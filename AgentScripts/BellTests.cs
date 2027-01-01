using System;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;

public static class BellTests
{
    public static string Run(){
        var t=new SiteTrial("На живца",1);
        var c=t.c;
        int howls=0,spins=0,maximum=0,frame=0;
        void Aim(int id,float x=4.15f,float z=0){
            float turn=Mathf.Atan2(z,Contract.Recorder.x-x)*Mathf.Rad2Deg;
            t.Move(id,new V(x,0,Contract.Recorder.z+z),90+turn,-13);
            t.Check(c.AtRecorder(c.crew[id]),"aimed at recorder "+id);
        }
        void Begin(int count){
            t.Begin(count);c=t.c;c.time=40;c.fuel=60;
            c.ForestSound=(q,v)=>{if(q==Contract.ForestCue.Rage)howls++;if(q==Contract.ForestCue.Needle)spins++;};
            Aim(0);
        }
        void Press(int id){t.Send(id,Op.RecordTape);}
        void Start(){
            Begin(1);
            Press(0);t.Check(c.FieldTape.Votes==1&&!c.Recording&&c.fuel==60&&!c.SafeToRest,"first consent");
            Press(0);t.Check(!c.Recording,"no instant repeat");
            t.Wait(1.05f);Press(0);
            t.Check(c.Recording&&c.Warning&&c.fuel==48&&!c.SafeToRest,"start");
            t.Check(c.FieldTape.day==c.day,"one attempt");
        }
        void Mirror(){
            var remote=t.Replica();
            using var r=new BinaryReader(new MemoryStream(c.ForestFrame()));
            frame=Mathf.Max(frame,(int)r.BaseStream.Length);
            t.Check(r.ReadByte()==7&&frame<=2048,"world frame");
            remote.ReadForestFrame(r);
            var save=c.Journal();maximum=Mathf.Max(maximum,save.Length);
            var copy=new Contract(c.map,new CharacterController[Contract.Limit]);copy.ReadJournal(save);
            var a=c.FieldTape;
            t.Check(copy.FieldTape.Votes==0&&copy.FieldTape.ballot==0,"no restored consent");
            t.Check(remote.FieldTape.consent==a.consent&&remote.FieldTape.ballot==a.ballot,"live consent");
            foreach(var game in new[]{remote,copy}){
                var b=game.FieldTape;
                t.Check(b.live==a.live&&b.track==a.track&&b.lost==a.lost&&a.roar==b.roar&&a.value==b.value&&a.day==b.day,"tape roundtrip");
            }
        }
        try{
            Begin(3);
            t.Move(0,new V(4.09f,0,Contract.Recorder.z),90,15);
            t.Check(!c.AtRecorder(c.crew[0]),"lower shelf");Press(0);t.Check(!c.FieldTape.Busy,"reject fake target");
            Aim(0,4,.59f);Aim(1,3.98f,-.35f);
            Press(0);Press(2);
            t.Check(c.FieldTape.Votes==1&&!c.Recording&&c.fuel==60,"no distant vote");
            Mirror();
            t.Wait(1.15f);Press(0);
            t.Check(!c.FieldTape.Busy&&c.fuel==60,"withdraw");
            t.Wait(.25f);Press(1);c.Remove(1);
            t.Check(!c.FieldTape.Busy&&c.fuel==60,"remove vote");
            Begin(2);Aim(1,3.42f,-.41f);
            Press(0);Press(1);Press(1);
            t.Check(c.Recording&&c.fuel==48&&c.Warning&&c.FieldTape.Votes==0,"wire consent charged once");
            t.Wait(.64f);Mirror();
            c.Remove(1);t.Wait(8.36f);
            t.Check(c.hunting&&c.Recording&&c.TrailHunt,"survives voter loss");
            // The daytime raid used to discard the gate's recovery window
            // every frame. This also defeated the arc lamp and tripwires.
            var delay=typeof(Contract).GetField("raidDelay",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            delay.SetValue(c,1f);
            t.Tick(3);t.Check((float)delay.GetValue(c)>.77f,"daytime siege retains cooldown");
            c.broken=true;t.Tick(2);
            t.Check(!c.Recording&&c.FieldTape.value==0&&c.FieldTape.day==c.day,"broken generator");
            Mirror();
            Start();c.fuel=0;t.Wait(5.36f);Mirror();t.Check(c.Recording&&c.FieldTape.lost>5,"brownout grace");
            c.fuel=28;t.Tick(2);t.Check(c.FieldTape.lost==0,"power restored");
            t.Move(0,District.Ground(new V(0,0,48)));
            t.Wait(6.23f);t.Check(!c.Recording&&c.FieldTape.value==0,"abandonment");
            Begin(1);c.time=Contract.Dusk-82;Press(0);t.Check(!c.FieldTape.Busy,"dusk");
            c.time=40;c.fuel=10;Press(0);t.Check(!c.FieldTape.Busy,"fuel");
            c.fuel=60;Press(0);t.Wait(23);
            t.Check(!c.FieldTape.Busy&&c.fuel==60&&c.SafeToRest,"ballot expires");
            Start();
            for(int i=0;i<4;i++){c.gates[i]=3;c.open[i]=false;}
            int seen=0;bool impact=false,siege=false;
            for(int j=0;j<1610&&c.Recording;j++){
                t.Tick(1);
                if(c.breach>0)siege=true;
                if(c.Recording&&c.TrailHunt&&c.FieldTape.roar)
                    t.Check(c.dayVisit>1||c.FieldTape.value>0,"losing sight does not stop a powered take");
                if(c.FieldTape.roar)impact=true;
                if(c.threat==Contract.Threat.Howl&&c.brace>0)seen++;
                if(j%63==0)Mirror();
            }
            int value=c.FieldTape.value;
            t.Check(impact&&seen>25&&howls>0&&spins>=2&&value==c.TapePay,"real roar "+seen+" "+howls+" "+spins+" "+value+" track "+c.FieldTape.track+" "+c.bulletin+" bear "+c.bear);
            t.Check(c.FieldTape.track==Contract.SpoolTime&&c.paid==0&&c.Packed==0&&c.cash==90,"unclaimed film");
            Mirror();
            for(int i=Contract.Slots;i<c.crates.Length;i++)c.crates[i].value=60;
            Press(0);t.Check(c.FieldTape.value==value&&c.HeldBale(0)==null,"no capacity");
            for(int i=Contract.Slots;i<c.crates.Length;i++)c.crates[i].Clear();
            Press(0);Press(0);
            t.Check(c.FieldTape.value==0&&c.HeldBale(0)?.value==value&&c.MovingValue==value&&c.paid==0,"one claim");
            Mirror();
            t.Move(0,Contract.Shed+V.right*1.94f,-90);
            t.Send(0,Op.Use);t.Check(c.GroundValue==value&&c.paid==0,"stage at warehouse");Mirror();
            Aim(0);t.Wait(.89f);Press(0);
            t.Check(!c.FieldTape.Busy&&c.GroundValue==value,"no reissue");
            return $"PASS {t.checks} checks {t.steps} ticks. Siege {siege}, howl warning {seen} ticks, cargo {value}, {maximum} B save, {frame} B forest.";
        }finally{t.Begin(1);}
    }
}
