using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;

public static class StashTests
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Run(){
        var t=new SiteTrial("Зимовье");
        var c=t.c;var p=c.crew[0];var g=c.crew[1];
        var bodies=(CharacterController[])typeof(Contract).GetField("bodies",Hidden).GetValue(c);
        var send=typeof(Contract).GetMethod("LidFrame",Hidden);
        var apply=typeof(Contract).GetMethod("ReadSeals",Hidden);
        void Copies(int work,bool opened,Func<Contract,bool> taken,bool empty){
            var snapshot=t.Replica();
            var payload=(byte[])send.Invoke(c,null);
            using var r=new BinaryReader(new MemoryStream(payload));
            t.Check(payload.Length==12&&r.ReadByte()==5,"seal frame");
            apply.Invoke(snapshot,new object[]{r});
            t.Check(r.BaseStream.Position==payload.Length&&snapshot.ChestReady(work)==opened&&taken(snapshot)==empty,"client copy "+work);
            var saved=new Contract(c.map,bodies);saved.ReadJournal(c.Journal());
            t.Check(saved.ChestReady(work)==opened&&taken(saved)==empty,"journal "+work);
        }
        void Approach(V target,float high=0){
            c.InitHorrors();
            var floor=target+V.up*high-V.forward*1.67f;
            t.Move(0,floor-V.right*.42f,14,30);
            t.Move(1,floor+V.right*.42f,-14,30);
            t.Wait(.36f);
        }
        void Race(int work,Func<Contract,bool> taken,Func<int> reward,int amount){
            int tool=Mathf.Max(0,c.WorkTool(work)),before=reward();
            t.Check(c.IsChest(work)&&!c.ChestReady(work)&&!taken(c),"sealed");
            t.Send(0,Op.Use,tool,0,true);t.Wait(.29f);t.Send(0,Op.None);t.Tick(1);
            t.Check(p.task<0&&!c.ChestReady(work)&&reward()==before,"aborted");
            Copies(work,false,taken,false);
            t.Send(1,Op.Use,tool,0,true);t.Send(0,Op.Use,tool,0,true);
            t.Check(g.task==work&&p.task==work,"both working "+work+" / "+g.task);
            t.Wait(c.Duration(work)+.57f);t.Draw();
            t.Check(p.task<0&&g.task<0&&c.ChestReady(work)&&!taken(c)&&reward()==before,"visible stock, no claim");
            Copies(work,true,taken,false);
            g.yaw=180;t.Send(1,Op.Use,0);t.Check(!taken(c),"can't collect behind back");
            g.yaw=-14;t.Send(1,Op.Use,0);t.Send(0,Op.Use,tool);
            t.Wait(.45f);t.Draw();t.Send(1,Op.Use,0);
            t.Check(taken(c)&&c.ChestReady(work)&&reward()==before+amount,"exactly one award");
            Copies(work,true,taken,true);
        }
        Approach(District.Camps[0]);
        Race(c.FirstLocker,x=>x.Opened(0),()=>c.meds,1);
        Approach(Trails.At(0));
        Race(c.FirstTrail,x=>x.Searched(0),()=>c.steel,2);
        Approach(Trails.At(6));
        Race(c.FirstTrail+6,x=>x.Searched(6),()=>c.meds,1);
        c.keyring|=1;t.Draw();
        Approach(Contract.Machine(15),.195f);
        Race(c.FirstMachine+15,x=>x.Emptied(0),()=>c.boards,1);
        for(int i=0;i<Trails.Points.Length;i++)
            t.Check(c.IsChest(c.FirstTrail+i)==(i%7 is 0 or 1 or 4 or 6),"wrong container "+i);
        t.Check(!c.IsChest(-1)&&!c.IsChest(c.FirstMachine)&&!c.IsChest(c.FirstAid),"other jobs");
        return $"PASS {t.checks} cache checks, {t.steps} steps. Competing players, partial opening, interrupted jobs, client, save and second interaction.";
    }
}
