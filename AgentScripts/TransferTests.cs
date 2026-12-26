using System;
using System.Reflection;
using UnityEngine;
using V=UnityEngine.Vector3;

public static class TransferTests
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying)throw new Exception("Batch Play mode only");
        var shift=UnityEngine.Object.FindFirstObjectByType<Shift>();
        object Read(string field)=>typeof(Shift).GetField(field,Hidden).GetValue(shift);
        var projects=(Transform[])Read("projects");
        var boards=(Transform)Read("cutBoards");
        var art=(HandArt)Read("hands");
        var worker=((Array)Read("workers")).GetValue(1);
        var companion=(Transform)worker.GetType().GetField("root").GetValue(worker);
        var held=art.root.Find("Carry Battery");
        var planks=art.root.Find("Carry Boards");
        var draw=typeof(Shift).GetMethod("RenderWorld",Hidden);
        var bodies=(CharacterController[])Read("bodies");
        shift.StartContract(0);var game=shift.game;game.Add(1,"Сосна");
        game.stations[1]=game.stations[0]=2;
        int n=0;
        void Require(bool good,string label){
            if(!good)throw new Exception(label+" local="+game.crew[0].task+" guest="+game.crew[1]?.task+" courier="+game.courier);
            n++;
        }
        void Place(int k,int m){
            var p=game.crew[k];
            p.p=Contract.Machine(m)+V.right*(k==0?-.44f:.44f)-V.forward*1.67f+V.up*.04f;
            p.cool=p.fall=p.speed=0;
            var body=bodies[k];body.enabled=false;body.transform.position=p.p;body.enabled=true;
            game.map.PhysicsNear(game.crew);Physics.SyncTransforms();
        }
        void Frame(int count=1){
            for(int i=0;i<count;i++){
                game.Step(.02f);
                draw.Invoke(shift,new object[]{.02f});
            }
        }
        bool GuestHolds(string id){
            foreach(var t in companion.GetComponentsInChildren<Transform>())
                if(t.name=="Carry "+id)return true;
            return false;
        }
        void Use(int k)=>game.InputFor(k,0,0,0,18,false,-1,Contract.ActionId.Use,true);
        void Cancel(int k){game.InputFor(k,0,0,0,18,false,-1,Contract.ActionId.None,false);Frame();}
        bool On(Transform t)=>t.gameObject.activeInHierarchy;
        Place(0,1);Place(1,1);Frame(2);
        Require(On(projects[1])&&!On(projects[7])&&!On(held),"initial placement");
        Use(0);Use(1);Frame(5);
        Require(game.crew[0].task==game.FirstMachine+1&&game.crew[1].task<0,"simultaneous pickup");
        Require(On(projects[1])&&!On(held)&&!GuestHolds("Battery"),"early grip");
        Frame(12);
        Require(!On(projects[1])&&On(held)&&!GuestHolds("Battery"),"duplicate in first person");
        Cancel(0);
        Require(On(projects[1])&&!On(held),"interrupted pickup");
        Use(1);Frame(18);
        Require(!On(projects[1])&&!On(held)&&GuestHolds("Battery"),"duplicate on guest");
        Frame(36);
        Require(game.courier==1&&!On(projects[1])&&GuestHolds("Battery"),"carry");
        game.Do(1,Contract.ActionId.ReturnCell);Frame(2);
        Require(game.courier<0&&On(projects[1])&&!GuestHolds("Battery"),"return");
        Use(0);Frame(52);
        Require(game.courier==0&&On(held)&&!On(projects[1]),"local carry");
        Place(0,7);Use(0);Frame(21);
        Require(On(held)&&!On(projects[7]),"early install");
        Frame(14);
        Require(!On(held)&&On(projects[7]),"socket latch");
        Cancel(0);
        Require(On(held)&&!On(projects[7])&&game.courier==0,"interrupted install");
        Use(0);Frame(43);
        Require(!On(held)&&On(projects[7])&&!On(projects[1])&&game.Perk(1)&&game.courier<0,"final install");
        Place(0,8);Place(1,8);game.sawReady=true;Frame(2);
        int stock=game.boards;
        Require(On(boards)&&!On(planks),"no boards on conveyor");
        Use(1);Use(0);Frame(16);
        Require(!On(boards)&&!On(planks)&&GuestHolds("Boards")&&game.crew[0].task<0,"duplicate boards");
        Cancel(1);
        Require(On(boards)&&!GuestHolds("Boards"),"interrupted bundle");
        Use(0);Frame(14);
        Require(!On(boards)&&On(planks),"local boards");
        Frame(33);
        Require(!On(planks)&&!On(boards)&&game.boards==stock+5,"double reward");
        shift.StartContract(0);
        return "PASS "+n+" handover checks     two players, cancellation, carry, return, socket, boards";
    }
}
