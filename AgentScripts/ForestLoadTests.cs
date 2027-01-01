using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using V=UnityEngine.Vector3;

public static class ForestLoadTests
{
    const BindingFlags Hidden=BindingFlags.NonPublic|BindingFlags.Instance;
    public static string Run(){
        var t=new SiteTrial("Нагрузка рейса",6);var c=t.c;
        try{
            Guid[] ids=Enumerable.Range(0,6).Select(i=>Guid.NewGuid()).ToArray();
            int snapshot=0,forest=0,journal=0;
            void Checkpoint(int present){
                var live=t.Replica();
                byte[] snapshotBytes=c.Snapshot(),world=c.ForestFrame(),data=c.Journal(ids);
                journal=Math.Max(data.Length,journal);
                snapshot=Math.Max(snapshotBytes.Length,snapshot);
                forest=Math.Max(world.Length,forest);
                t.Check(journal<20000&&forest<=2048&&snapshot<=16384,"dedicated pipe budget");
                using(var r=new BinaryReader(new MemoryStream(world))){
                    t.Check(r.ReadByte()==7,"event");live.ReadForestFrame(r);
                }
                var seats=new Guid[6];
                var copy=new Contract(c.map,new CharacterController[6]);copy.ReadJournal(data,seats);
                t.Check(ids.SequenceEqual(seats),"tickets");
                foreach(var test in new[]{live,copy}){
                    t.Check(test.FieldTape.live&&test.FieldTape.track==9.3125f&&test.FieldTape.roar,"hunt restored");
                    t.Check(test.woods.move==Contract.Instinct.Roots&&test.Rage==100&&test.woods.tell==1.82f,"skill");
                    t.Check(test.crates.Length==30&&test.crates.All(tag=>tag.value==752),"freight");
                    t.Check(test.crew.Count(x=>x!=null)==present,"remote seats");
                    for(int i=0;i<18;i++){
                        var a=test.woods.den[i];
                        t.Check(a.Alive&&a.serial==i+1&&V.Distance(a.p,c.woods.den[i].p)<.035f,"fauna "+i);
                    }
                    for(int i=0;i<9;i++){
                        var d=test.woods.devices[i];
                        t.Check(d.Placed&&d.warm==.81f&&d.origin==c.woods.devices[i].origin,"arming "+i);
                    }
                }
                for(int seat=present;seat<6;seat++)
                    t.Check(copy.Arrive(seat,"Гость",ids[seat])&&copy.crew[seat].longGun,"resume "+seat);
                if(present==6){
                    for(int k=0;k<world.Length-1;k+=35){
                        var original=live.woods;
                        bool failed=false;
                        try{
                            using var cut=new BinaryReader(new MemoryStream(world,0,k+1,false));
                            cut.ReadByte();live.ReadForestFrame(cut);
                        }catch(Exception e)when(e is InvalidDataException||e is EndOfStreamException){failed=true;}
                        t.Check(failed&&live.woods==original,"incomplete event published "+k);
                    }
                    using var restored=new BinaryReader(new MemoryStream(world));restored.ReadByte();live.ReadForestFrame(restored);
                    t.Check(live.FieldTape.roar&&live.woods.den[17].serial==18,"recovered after cut");
                }
            }
            c.gathering=false;c.day=2;c.time=141;c.dayVisit=19;c.bossHP=c.bossMax=16800;
            c.FieldTape.day=2;c.FieldTape.live=true;c.FieldTape.track=9.3125f;c.FieldTape.roar=true;
            c.bear=District.Ground(V.forward*18);
            c.woods.rage=100;c.woods.north=c.bear;c.woods.target=c.crew[0].p;
            c.woods.move=Contract.Instinct.Roots;c.woods.tell=1.82f;
            for(int i=0;i<c.crates.Length;i++){
                var box=c.crates[i];box.kind=(Contract.PackageKind)(i%11);box.value=752;
                box.centre=District.Ground(new V(55+i*1.16f,0,-34))+V.up*.317f;box.bearing=i*11;
            }
            for(int i=0;i<18;i++){
                var a=c.woods.den[i];
                a.kind=(Contract.Breed)(1+i%4);a.mode=Contract.Temper.Flee;a.serial=i+1;a.vital=a.Life;
                a.p=a.home=a.course=District.Ground(District.Sites[i%6]+V.right*(18+i));
                a.left=2;a.turn=.4f;a.yaw=144;a.air=a.kind==Contract.Breed.Raven?5:0;a.speed=11;
            }
            for(int i=0;i<9;i++){
                var d=c.woods.devices[i];d.kind=(Contract.Tackle)(1+i%3);d.warm=.81f;
                d.point=District.Ground(new V(i*9,0,18));d.origin=d.point+V.back*2;
            }
            var monsters=(Array)typeof(Contract).GetField("horrors",Hidden).GetValue(c);
            for(int i=0;i<6;i++){
                var p=c.crew[i];p.longGun=p.shellGun=true;p.tube=6;p.mag=5;
                p.name="Смотритель"+(i+1);p.callDelay=3.1f;p.callPoint=V.forward*12;
                c.woods.pocket[i]=(Contract.Tackle)(1+i%3);
                var h=monsters.GetValue(i);
                h.GetType().GetMethod("Appear").Invoke(h,new object[]{i,c.bear+V.right*i,p.p,0f});
            }
            var print=typeof(Contract).GetMethod("LeavePrint",Hidden);
            for(int i=0;i<162;i++)print.Invoke(c,new object[]{i%6,c.bear+V.right*(i%9),28f,4.2f});
            Checkpoint(6);
            for(int i=5;i>0;i--){c.Depart(i,ids[i]);Checkpoint(i);}
            return $"PASS {t.checks} checks. 6 seats, 18 animals, 6 monsters, 30 crates, 162 prints, 9 devices, 5 absentees. Forest {forest}/2048, snapshot {snapshot}/16384, journal {journal}/20000 bytes.";
        }finally{t.Begin(1);}
    }
}
