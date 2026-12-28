using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using V=UnityEngine.Vector3;

public static class RejoinTests
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying)throw new InvalidOperationException("Needs hidden Play mode");
        var s=UnityEngine.Object.FindFirstObjectByType<Shift>();
        var controllers=(CharacterController[])typeof(Shift).GetField("bodies",Hidden).GetValue(s);
        int n=0;
        void Require(bool good,string label){if(!good)throw new Exception(label+" / "+n);n++;}
        s.StartContract(0);var c=s.game;
        void Ticks(int frames){for(int i=0;i<frames;i++)c.Step(.05f);}
        var tag=Guid.NewGuid();var stranger=Guid.NewGuid();
        Require(!c.Arrive(1,"Север",tag),"first visit");
        var p=c.crew[1];
        p.hp=33;p.charge=31;p.armor=4;p.p=V.forward*7;p.yaw=77;p.pitch=14;p.charge=57;
        p.load[2]=1;p.cargo=1;p.haul=90;p.weapon=p.tool=2;p.shellGun=true;p.tube=5;p.ammo=11;
        p.acceptedInput=100;p.cool=.45f;p.strafe=p.move=1;p.task=3;p.holding=p.scoped=p.sprint=true;
        p.panel=Contract.PanelKind.Radio;
        c.Depart(1,tag);
        Require(c.crew[1]==null&&!controllers[1].enabled&&c.peak==2&&c.Alive==1,"free disconnected seat");
        Require(!c.Arrive(1,"Север",stranger)&&c.crew[1].ammo==0&&c.crew[1].cargo==0,"identical alias is not a visitor key");
        Ticks(14);
        Require(c.Arrive(3,"Север 2",tag),"find prior worker under another slot");
        var a=c.crew[3];
        Require(a==p&&a.hp==33&&a.armor==4&&a.charge==57&&a.tube==5&&a.ammo==11&&a.cargo==1&&a.haul==90,"injury ammo and cargo");
        Require(a.acceptedInput==0&&a.cool<=0&&!a.holding&&!a.scoped&&!a.sprint&&a.strafe==0&&a.move==0&&a.task==-1&&a.panel==Contract.PanelKind.None,"fresh input");
        Require(a.p==V.forward*7&&a.yaw==77&&a.pitch==14&&controllers[3].transform.position==a.p,"restore controller");
        Require(!c.Arrive(4,"Север",tag)&&c.crew[4].cargo==0,"single use claim");c.Remove(4);
        c.ReadInput(3,Contract.Command(.0f,1,77,14,false,-1,Contract.ActionId.None));
        Ticks(6);Require(p.move==1&&V.Distance(p.p,V.forward*7)>.45f,"accept new input");
        c.freight.lead=3;c.freight.mate=1;c.freight.centre=p.p+V.up*.4f;
        c.Depart(3,tag);Require(c.freight.lead==1&&c.freight.mate<0,"unhook portable cargo");
        Require(c.Arrive(2,"Второй",tag)&&!c.freight.Holds(2),"no ghost handle");
        c.Remove(1);c.crew[2].hp=0;c.Depart(2,tag);
        Require(c.Arrive(2,"Второй",tag)&&c.crew[2].Dead&&c.Alive==1,"disconnect cannot revive");
        c.crew[2].hp=51;c.Depart(2,tag);
        c.time=Contract.Length-.01f;Ticks(2);
        Require(c.Arrive(2,"Второй",tag)&&c.crew[2].hp==89&&c.crew[2].charge==100,"dawn while disconnected");
        using(var reader=new BinaryReader(new MemoryStream(c.Snapshot()))){
            var mirror=new Contract(c.map,new CharacterController[6]);reader.ReadByte();mirror.ReadSnapshot(reader);
            Require(mirror.crew[2].name=="Второй"&&mirror.crew[2].cargo==1&&mirror.crew[2].hp==89&&mirror.crew[1]==null,"seat visibility");
        }
        c.Depart(2,tag);Ticks((int)(Contract.GracePeriod*20+5));
        Require(!c.Arrive(2,"Второй",tag)&&c.crew[2].ammo==0,"expired kit");
        c.crew[2].hp=13;c.crew[2].flashes=3;c.Depart(2,tag);c.day=3;c.time=Contract.Length-.01f;Ticks(2);
        Require(c.state==Contract.Result.Evacuation&&c.Arrive(2,"Второй",tag)&&c.crew[2].hp==51&&c.crew[2].flashes==5,"last dawn");
        c.Depart(2,tag);Require(c.Arrive(2,"Второй",tag)&&c.crew[2].hp==51&&c.crew[2].flashes==5,"no infinite supplies on the airship");
        c.Depart(2,tag);c.time=Contract.Boarding-.02f;c.paid=c.boardValue=c.target;
        for(int i=0;i<6;i++)if(c.crew[i]!=null)c.crew[i].p=Contract.DeckSeat(i);
        Ticks(103);Require(c.Assessing,"flight before next contract");
        for(int i=0;i<6&&!c.Planning;i++)if(c.crew[i]!=null)c.Do(i,Contract.ActionId.Renew);
        Require(c.cycle==2&&!c.Arrive(2,"Второй",tag)&&c.crew[2].hp==100,"no crossover to next quota");
        s.StartContract(0);
        return "PASS "+n+" rejoin cases. Names, equipment, timers, movement, detached freight, cleared inputs, dawn, expiry and renewal.";
    }
}
