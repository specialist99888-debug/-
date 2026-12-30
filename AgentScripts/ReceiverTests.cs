using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;
using Place=SeverFM.Position;

public static class ReceiverTests
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Run(){
        var t=new SiteTrial("Север FM");var c=t.c;var p=c.crew[0];var fm=c.fm;
        var body=(CharacterController[])typeof(Contract).GetField("bodies",Hidden).GetValue(c);
        void Aim(int id,V position){
            var player=c.crew[id];
            Vector3 a=Quaternion.LookRotation(position-player.p-V.up*1.62f).eulerAngles;
            player.yaw=Mathf.DeltaAngle(0,a.y);player.pitch=Mathf.DeltaAngle(0,a.x);
        }
        void Copy(){
            var replica=t.Replica();var x=replica.fm;
            var bytes=(byte[])typeof(SeverFM).GetMethod("Frame",Hidden).Invoke(fm,null);
            using var r=new BinaryReader(new MemoryStream(bytes));
            t.Check(r.ReadByte()==4&&bytes.Length<80,"event type or size");
            typeof(SeverFM).GetMethod("Read",Hidden).Invoke(x,new object[]{r});
            t.Check(r.BaseStream.Position==bytes.Length&&x.pose==fm.pose&&x.owner==fm.owner&&x.power==fm.power&&x.point==fm.point&&x.velocity==fm.velocity&&x.serial==fm.serial&&x.air==fm.air&&x.dial==fm.dial,"receiver frame");
        }
        t.Check(fm.owner<0&&fm.point==SeverFM.Shelf&&!fm.power&&!fm.started,"initial shelf");
        t.Send(1,Op.TakeFM);t.Check(fm.owner<0,"remote grab");
        t.Move(0,new V(SeverFM.Shelf.x,.12f,-.21f),0,4);
        Aim(0,fm.point);
        t.Check(c.SeesSet(0),"visible at the workbench");
        t.Send(0,Op.TakeFM);
        t.Check(c.Tunes(0)&&fm.power&&fm.started&&c.Carrying(0)&&c.Hands(0).kind==Contract.Gesture.Broadcast,"take");
        t.Send(1,Op.TakeFM);t.Check(!c.Tunes(1),"concurrent grab");
        t.Wait(.2f);Copy();
        t.Check(fm.Programme(out var at).id=="north"&&at>.1f&&at<.35f,"station id");
        t.Send(0,Op.SeekFM);t.Check(fm.Frequency==SeverFM.Grove&&fm.Programme(out _).id=="lanterns","second station");
        t.Wait(.18f);t.Send(0,Op.VolumeFM);t.Check(fm.level==3,"volume");
        for(int i=0;i<7;i++){t.Wait(.11f);t.Send(0,Op.UpFM);}
        t.Check(c.Reception()==0,"detuned hiss");
        t.Send(0,Op.SeekFM);t.Wait(.16f);t.Send(0,Op.SeekFM);
        t.Check(c.Reception()>.8f,"seek station");
        t.Wait(.14f);var air=fm.air;
        t.Send(0,Op.PowerFM);t.Wait(1.7f);
        t.Check(!fm.power&&fm.air>air+1.6,"station keeps broadcasting");
        t.Send(0,Op.PowerFM);t.Check(fm.power,"switch on");
        t.Move(0,new V(.5f,.05f,-5));t.Move(1,new V(.5f,.05f,-3.15f),180,14);
        t.Send(0,Op.OfferFM);t.Check(c.CanAcceptSet(1)&&fm.owner==0,"hand-off consent");
        t.Send(1,Op.TakeFM);t.Check(fm.owner==1&&fm.power&&fm.offer<0&&!c.Carrying(0),"accepted offer");
        t.Wait(.22f);t.Draw();Copy();
        t.Send(1,Op.PlaceFM);t.Check(fm.Flying&&fm.power&&fm.owner<0,"release");
        t.Wait(.85f);t.Check(fm.pose==Place.Rest&&Mathf.Abs(fm.point.y-SeverFM.Radius)<.21f,"grounded "+fm.point);
        Aim(0,fm.point);t.Check(c.SeesSet(0),"pickup after drop "+fm.point);t.Send(0,Op.TakeFM);
        t.Check(c.Tunes(0),"new owner");
        p.yaw=90;p.pitch=-8;t.Send(0,Op.ThrowFM);t.Tick(4);
        t.Check(fm.Flying&&fm.velocity.x>5&&fm.power,"throw");Copy();
        var flight=c.Journal();
        var same=new Contract(c.map,body);same.ReadJournal(flight);
        t.Check(same.fm.Flying&&same.fm.velocity==fm.velocity&&same.fm.power&&same.fm.air==fm.air,"save mid-flight");
        t.Wait(2.5f);Copy();
        t.Check(fm.pose==Place.Rest&&fm.point.x>3&&fm.point.x<12&&fm.power,"throw landed "+fm.point);
        t.Move(1,new V(fm.point.x-1.08f,fm.point.y-SeverFM.Radius,fm.point.z),90,55);
        Aim(1,fm.point);t.Send(1,Op.TakeFM);t.Check(fm.owner==1,"remote ownership");
        c.Remove(1);t.Wait(1);t.Check(fm.owner<0&&fm.power&&fm.pose==Place.Rest,"leave releases set");
        var save=c.Journal();
        // Recreate the exact 0.10 trailer after removing the optional FM section.
        int ext=BitConverter.ToInt32(new byte[]{0x53,0x46,0x4d,0x31},0);
        int m=Enumerable.Range(0,save.Length-4).Last(i=>BitConverter.ToInt32(save,i)==ext);
        var old=save.Take(m).Concat(save.Skip(save.Length-4)).ToArray();
        var before=new Contract(c.map,body);before.ReadJournal(old);
        t.Check(!before.fm.power&&before.fm.pose==Place.Shelf&&before.day==c.day,"original journal");
        foreach(var song in SeverFM.Pines.Concat(SeverFM.Songs)){
            var clip=Resources.Load<AudioClip>("SeverFM/"+song.id);
            t.Check(clip&&clip.channels==1&&Math.Abs(clip.length-song.ms*.001f)<.12f&&clip.loadType==AudioClipLoadType.Streaming,"stream "+song.id+" "+(clip?clip.length.ToString():"missing"));
        }
        // A searching bear may investigate the cabinet, but it should not
        // discard a visible target or cancel a pounce at the player's feet.
        var think=typeof(Contract).GetMethod("TickSet",Hidden);
        var follow=typeof(Contract).GetMethod("FollowSpeaker",Hidden);
        void Think(float dt)=>think.Invoke(c,new object[]{dt});
        bool Lure()=> (bool)follow.Invoke(c,new object[]{.04f});
        c.time=Contract.Dusk+1;c.bossHP=c.bossMax=4800;
        fm.owner=-1;fm.pose=Place.Rest;fm.normal=V.up;fm.power=fm.started=true;
        fm.level=3;fm.dial=SeverFM.North;fm.point=new V(.5f,.14f,-5);
        c.bear=new V(.5f,.05f,-7.3f);c.face=V.forward;c.spotted=true;
        Think(1.7f);t.Check(!Lure()&&fm.power,"ignore speaker while tracking player");
        c.spotted=false;c.rushing=true;Think(1.7f);
        t.Check(!Lure()&&fm.power,"finish charge");
        c.rushing=false;c.windup=.42f;Think(1.7f);
        t.Check(!Lure(),"finish attack");
        c.windup=0;Think(1.7f);
        t.Check(Lure()&&fm.Flying&&!fm.power&&fm.velocity.y>1.5f,"bear swats unattended set");
        fm.power=true;fm.pose=Place.Rest;Think(1.7f);
        t.Check(!Lure()&&fm.power,"cooldown against repeated bait");
        float weak=c.Reception();
        c.stations[3]=2;
        t.Check(c.Reception()>weak&&c.Reception()<=1,"tower restores weak signal");
        fm.pose=Place.Float;
        t.Check(c.Reception()<.74f,"water interferes with aerial");
        fm.pose=Place.Rest;c.stations[3]=0;fm.level=1;
        c.bear=fm.point+V.left*16;Think(30);
        t.Check(!Lure(),"minimum volume does not pull from outside hearing radius");
        double clock=0;
        foreach(var list in new[]{SeverFM.Songs,SeverFM.Pines}){
            fm.dial=list==SeverFM.Songs?SeverFM.North:SeverFM.Grove;
            clock=0;
            foreach(var song in list){
                fm.air=clock+.001;var played=fm.Programme(out float offset);
                t.Check(played.id==song.id&&Mathf.Abs(offset-.001f)<.0001f,"track edge "+song.id);
                clock+=song.ms*.001;
            }
            fm.air=clock*2200+.014;
            t.Check(fm.Programme(out var wrapped).id==list[0].id&&Math.Abs(wrapped-.014f)<.0001f,"long-running playlist");
        }
        foreach(var id in new[]{"softly","canopy"}){
            var clip=Resources.Load<AudioClip>("SeverFM/"+id);
            t.Check(clip&&clip.channels==2&&clip.length>18&&clip.loadType==AudioClipLoadType.Streaming,"stereo layer "+id);
        }
        for(int kind=0;kind<4;kind++){
            var signal=(float[])typeof(PineAudio).GetMethod("Mechanical",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{kind});
            double power=signal.Sum(x=>(double)x*x)/signal.Length;
            t.Check(power>.000001&&power<.065&&signal.All(v=>Math.Abs(v)<.95f),"mechanical signal "+kind);
        }
        return $"PASS {t.checks} receiver checks, {t.steps} simulation steps. Dial, consent, throw, quit, previous saves, predator behaviour, 2 stations, 9 tracks.";
    }
}
