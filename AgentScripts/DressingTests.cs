using System;
using UnityEngine;
using System.Reflection;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;
using Job=Contract.Gesture;
public static class DressingTests
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Run(){
        var t=new SiteTrial("Dressing");var c=t.c;
        var a=c.crew[0];var b=c.crew[1];
        var hand=(HandArt)typeof(Shift).GetField("hands",Hidden).GetValue(t.scene);
        var mesh=hand.root.Find("Марлевый бинт").GetComponent<MeshFilter>();
        var spanner=hand.root.Find("Carry Spanner");
        var radio=hand.root.Find("Carry Radio");
        var roll=hand.root.Find("Carry Gauze");
        void Pose(float phase,Job kind){
            hand.Pose(1,0,5,0,false,a,new Contract.HandPose(kind,phase));
        }
        try{
            a.hp=55;b.hp=36;c.meds=1;
            t.Send(1,Op.Bandage);t.Send(0,Op.Bandage);
            t.Check(b.Dressing&&!a.Dressing&&c.meds==1&&c.FreeDressings==0,"reservation");
            var snapshot=t.Replica();
            t.Check(snapshot.crew[1].Dressing&&snapshot.FreeDressings==0,"replicate");
            b.flashes=1;b.blind=0;t.Send(1,Op.Flash);
            t.Check(!b.Dressing&&b.hp==36&&c.FreeDressings==1,"panic flash");
            t.Send(0,Op.Bandage);t.Send(0,Op.Bandage);
            int before=a.tool;
            c.InputFor(0,0,0,30,1,true,5,Op.Attack);
            t.Check(a.Dressing&&a.tool==before&&a.hp==55,"both hands busy");
            t.Tick(39);t.Check(a.hp==55&&a.Dressing,"early heal");
            t.Tick(3);t.Check(a.hp==97&&a.Dressing&&c.meds==0,"one tight bandage");
            t.Tick(18);t.Check(a.hp==97&&!a.Dressing&&!mesh.gameObject.activeSelf,"heal complete");
            a.hp=88;c.meds=1;t.Send(0,Op.Bandage);t.Tick(51);
            t.Check(a.hp==100&&c.meds==0,"overheal");
            for(int i=0;i<=120;i++){
                float phase=i/120f;Pose(phase,Job.Wrap);
                t.Check(roll.gameObject.activeSelf==(phase<.779f),"spool release");
                if(i>21){
                    t.Check(mesh.gameObject.activeSelf&&!radio.gameObject.activeSelf,"cloth active");
                    foreach(var vertex in mesh.sharedMesh.vertices)
                        if(!(vertex.sqrMagnitude<2.1f&&vertex.z>.2f))throw new Exception("loose gauze");
                }
            }
            Pose(.48f,Job.Search);t.Check(!mesh.gameObject.activeSelf&&!roll.gameObject.activeSelf,"no medical item when searching");
            Pose(.46f,Job.Beacon);t.Check(radio.gameObject.activeSelf,"actual transmitter");
            Pose(.45f,Job.Turn);t.Check(!radio.gameObject.activeSelf,"control dial");
            Pose(.65f,Job.Repair);t.Check(spanner.gameObject.activeSelf&&!radio.gameObject.activeSelf,"wrench");
            var target=District.Sites[0]+Outposts.Station(0,0);
            t.Move(0,target-V.forward*1.83f,0,12);
            t.Send(0,Op.Use,5);
            t.Check(c.Hands(0).kind==Job.Repair&&c.WorkContact(a).HasValue,"mill pin");
            t.Check(t.Replica().Hands(0).kind==Job.Repair,"remote pin");
            t.Wait(.72f);
            t.Move(0,District.Sites[2]+Outposts.Approach(2,0),0,17);
            t.Send(0,Op.Use,5);
            t.Check(c.Hands(0).kind==Job.Turn&&c.WorkContact(a).HasValue,"selector");
            t.Wait(.45f);t.Send(0,Op.AltUse,5);
            t.Check(c.Hands(0).kind==Job.Repair&&c.WorkContact(a).HasValue,"fuse contacts");
            t.Wait(1);a.banks=1;a.charge=7;t.Send(0,Op.UseBank);
            t.Check(t.Replica().Hands(0).kind==Job.CellSwap,"cell swap");
            return "PASS "+t.checks+" checks. Dressing, crew reservation, cancellation, spanner and panel contacts.";
        }finally{t.scene.StartContract(0);}
    }
}
