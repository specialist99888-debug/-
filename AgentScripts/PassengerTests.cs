using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;

public static class PassengerTests
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Run(){
        var t=new SiteTrial("Passenger",1);
        int checks=0;var bad=new List<string>();
        void Test(bool ok,string detail){checks++;if(!ok)bad.Add(detail);}
        var c=t.c;
        Guid[] passes=new Guid[6];
        for(int i=0;i<6;i++)passes[i]=Guid.NewGuid();
        void Start(){
            t.Begin(1);c=t.c;
            typeof(Contract).GetField("PersistentParty",Hidden).SetValue(c,true);
            c.day=3;c.state=Contract.Result.Evacuation;c.time=Contract.Landing+5;
        }
        void Enter(int seat,bool boarded,bool insurance=false){
            Test(!c.Arrive(seat,"Гость "+seat,passes[seat]),"first entrance");
            var p=c.crew[seat];
            p.p=boarded?Contract.DeckSeat(seat):Contract.Spawn(seat);
            p.shellGun=p.pack=true;p.tool=p.weapon=2;p.tube=4;p.ammo=13;p.insured=insurance;
            p.timber=p.cargo=p.load[0]=1;p.haul=30;p.flashes=0;
            p.hp=39;p.charge=3;p.stamina=67;
        }
        void Launch(){
            c.paid=c.boardValue=c.target;c.time=Contract.Boarding-.02f;
            c.crew[0].p=Contract.DeckSeat(0);
            t.Wait(Contract.Landing+.21f);
            Test(c.Assessing&&c.live,"finish invoice");
        }
        void Renew(){
            c.Do(0,Op.Renew);
            for(int i=1;i<6&&!c.Planning;i++)if(c.crew[i]!=null)c.Do(i,Op.Renew);
            Test(c.Planning&&c.cycle==2&&c.Alive>0,"renewal");
        }
        void Land(){
            c.Do(0,Op.Launch);
            for(int i=1;i<6&&c.Planning;i++)if(c.crew[i]!=null)c.Do(i,Op.Launch);
            t.Wait(Contract.Landing+.17f);t.Draw();
            Test(!c.Airborne&&c.live&&c.day==1&&c.cycle==2,"land on next cycle");
        }
        void Equipment(int i,bool shouldHave,string where){
            var p=c.crew[i];
            Test(p!=null&&!p.Dead&&p.pack==shouldHave&&p.shellGun==shouldHave&&
                p.tube==(shouldHave?4:0)&&p.ammo==(shouldHave?13:0),where+" lost or free kit");
            Test(p.cargo==0&&p.haul==0&&p.timber==0&&!p.insured,where+" baggage or insurance");
        }
        Start();
        Enter(1,true);Enter(2,false);Enter(3,false,true);Enter(4,true);Enter(5,true);
        for(int i=1;i<5;i++)c.Depart(i,passes[i]);
        Launch();
        Test(c.passengers==2&&c.Aboard==2&&c.Alive==2,"offline vote weight");
        Test(c.Arrive(1,"Палуба",passes[1]),"return on board");
        Equipment(1,true,"receipt");Equipment(5,true,"online");
        c.Arrive(2,"Опоздал",passes[2]);Equipment(2,false,"missed flight");
        c.Arrive(3,"Полис",passes[3]);Equipment(3,true,"insurance");
        c.Depart(5,passes[5]);c.Depart(1,passes[1]);Renew();
        Test(c.Arrive(4,"До расчёта",passes[4]),"kit crosses renewal");
        Equipment(4,true,"during renewal");
        Test(c.crew[4].hp==100&&c.crew[4].charge==100&&c.crew[4].flashes==2&&c.OnDeck(c.crew[4]),"restored on chart");
        Land();
        foreach(int i in new[]{1,5}){
            Test(c.Arrive(i,"Поздний",passes[i]),"identity crosses renewal "+i);
            Equipment(i,true,"landing "+i);
            Test(V.Distance(c.crew[i].p,Contract.Spawn(i))<.32f,"spawned instead of falling from ship");
        }
        Start();Enter(1,true);Enter(2,false,true);
        c.Depart(1,passes[1]);c.Depart(2,passes[2]);Launch();Renew();
        var copy=new Contract(c.map,new CharacterController[6]);var read=new Guid[6];
        copy.ReadJournal(c.Journal(passes),read);c=copy;
        foreach(int i in new[]{1,2}){
            Test(read[i]==passes[i]&&c.Arrive(i,"Снова",read[i]),"ticket crosses checkpoint "+i);
            Equipment(i,true,"ticket "+i);
            Test(c.OnDeck(c.crew[i]),"spawn on ship at checkpoint "+i);
        }
        Start();Enter(1,true);c.crew[1].hp=0;c.Depart(1,passes[1]);Launch();
        c.Arrive(1,"Опоздание",passes[1]);
        Test(c.OnDeck(c.crew[1])&&c.Alive==2,"no deadlock on board");Equipment(1,false,"fallen");
        Start();Enter(1,true);Launch();Renew();c.Depart(1,passes[1]);Land();c.Arrive(1,"Посадка",passes[1]);
        Test(c.crew[1].p.y<1&&Contract.Flat(c.crew[1].p)<13,"descent while disconnected");
        Equipment(1,true,"late descent");
        t.Begin(1);
        if(bad.Count>0)throw new Exception(bad.Count+" of "+checks+"   "+string.Join(" / ",bad));
        return "PASS "+checks+" checks. Six seats, insured absence, landing, ticketed renewal, no phantom votes.";
    }
}
