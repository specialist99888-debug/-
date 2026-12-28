using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;

public static class RescueTests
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
        void Move(int id,V v){
            var p=c.crew[id];var b=controllers[id];
            b.enabled=false;p.p=v;p.fall=0;b.transform.position=v;b.enabled=true;Physics.SyncTransforms();
        }
        void Hit(int id,float damage=150){
            typeof(Contract).GetMethod("Hurt",Hidden).Invoke(c,new object[]{c.crew[id],damage});
        }
        void Use(int seat,Op op=Op.Use,bool hold=true)=>c.InputFor(seat,0,0,0,0,false,-1,op,hold);
        var mirror=new Contract(c.map,new CharacterController[6]);
        void Sync(){
            using var r=new BinaryReader(new MemoryStream(c.Snapshot()));
            r.ReadByte();mirror.ReadSnapshot(r);Require(r.BaseStream.Position==r.BaseStream.Length,"trailing pack data");
        }
        V yard=new V(0,.04f,-5);
        var player=c.crew[0];c.Add(1,"Север");c.Add(2,"Дуб");
        var q=c.crew[1];var third=c.crew[2];
        Move(0,yard-V.forward*1.6f);Move(1,yard);Move(2,yard+V.right*1.4f);
        q.frame=true;q.premiumWood=1;q.load[0]=2;q.timber=2;q.load[1]=1;q.load[2]=2;q.load[3]=3;q.load[4]=1;
        q.tar=5;q.oddments=2;q.cargo=11;q.haul=90+130+180+870+115+460;
        int all=q.haul;q.tool=1;q.beam=true;q.charge=100;q.strafe=1;q.signal=3;
        c.freight.lead=1;c.freight.centre=q.p;
        Hit(1);
        Require(q.Dead&&!q.Lamp&&q.cargo==0&&q.haul==0&&q.tar==0&&q.timber==0&&q.oddments==0,"drop");
        Require(c.lost[0]?.Value==all&&c.lost[0].Count==11&&!c.freight.Holds(1),"keep value and release handles");
        Hit(1);Require(c.lost[1]==null,"one pack per fall");
        Sync();Require(mirror.lost[0].Value==all&&mirror.lost[0].owner==q.name&&mirror.crew[1].Dead,"replicate");
        int cash=c.cash;Use(1,Op.Diesel,false);Use(1,Op.Med,false);
        Require(c.cash==cash&&q.Dead,"no bypass through store");
        Use(1,Op.Flash,false);Use(1,Op.Flash,false);
        Require(q.flashes==2&&q.blind>0,"one ground flash per cooldown");
        Use(1,Op.CallCrew,false);Require(q.Calling&&q.callPoint==q.p,"SOS broadcast");
        var block=GameObject.CreatePrimitive(PrimitiveType.Cube);
        try{
            block.transform.position=yard+new V(0,1,-.8f);block.transform.localScale=new V(6,3,.12f);Physics.SyncTransforms();
            Require(c.Rescue(player)<0&&c.FindPack(player)<0,"no reaching through wall");
        }finally{UnityEngine.Object.DestroyImmediate(block);Physics.SyncTransforms();}
        Move(0,yard+V.up*2);Require(c.Rescue(player)<0,"no reaching through floor");
        Move(0,yard-V.forward*1.6f);
        Use(0);Use(2);Ticks(12);
        Require(q.Dead&&player.task==c.FirstAid+1&&third.task<0&&c.Helper(1)==0,"single helper");
        Require(c.Hands(0).kind==Contract.Gesture.Help&&c.WorkContact(player).HasValue,"manual hands");
        Hit(0,2);Require(player.task<0&&q.Dead,"damage interrupts");
        Use(0);Ticks(12);Use(0,Op.None,false);Ticks(1);
        Require(q.Dead&&player.task<0,"release interrupts");
        Use(0);Ticks(10);Move(0,yard-V.forward*5);Ticks(2);
        Require(q.Dead&&player.task<0,"distance interrupts");
        Move(0,yard-V.forward*1.6f);Use(0);Ticks(36);
        Require(q.hp==50&&q.move==0&&q.strafe==0&&q.down==0&&c.Helper(1)<0,"revive and clear motion");
        Ticks(10);Use(0);Use(2);Ticks(22);
        Require(player.cargo==7&&third.cargo==0&&c.lost[0]?.Count==4&&third.task==-1,"one transfer, partial");
        Require(player.haul+c.lost[0].Value==all&&player.timber==2&&player.premiumWood==1&&player.load[2]==2&&player.load[4]==1,"preserve mixed prices");
        Use(2);Ticks(21);Require(c.lost[0]==null&&third.cargo==4&&player.haul+third.haul==all,"no duplicated value");
        Require(player.tar+third.tar==5&&player.oddments+third.oddments==2,"preserve scent");
        Sync();Require(mirror.lost[0]==null&&mirror.crew[1].hp==50&&mirror.crew[2].haul==third.haul,"replicate completion");
        q.insured=true;Hit(1);Require(q.insured&&c.lost[0]==null,"no policy lost on empty inventory");
        Ticks(18);Use(2);Ticks(36);
        Require(q.hp==50,"second revive");
        q.cargo=1;q.load[2]=1;q.haul=90;Hit(1);
        Require(!q.insured&&q.cargo==1&&q.haul==90&&c.lost[0]==null,"exact insured contents");
        Ticks(710);Require(q.Dead&&!q.recalled,"manual return only");
        Use(1,Op.None);Ticks(20);Sync();Require(q.Dead&&mirror.crew[1].recall>.9f,"hold to return");
        Use(1,Op.None,false);Ticks(2);Require(q.recall==0,"can cancel");
        Use(1,Op.None);Ticks(43);
        Require(q.hp==30&&q.recalled&&q.Near(Contract.Spawn(1),.3f)&&q.cargo==1,"one emergency trip");
        Hit(1);Require(c.lost[0]?.Value==90,"unprotected second fall");
        Use(1,Op.None);Ticks(760);Require(q.Dead,"one return per shift");
        c.lost[0].seconds=.01f;Ticks(2);Require(c.lost[0]==null,"expire pack");
        c.time=Contract.Length-.01f;Ticks(2);Require(!q.recalled&&q.hp==38,"new shift");
        Hit(0);Hit(1);Hit(2);Ticks(2);Require(c.state==Contract.Result.Wiped,"total wipe");
        s.StartContract(0);c=s.game;c.Add(1,"Пихта");
        var lake=District.Lakes[1];V bed=District.Ground(lake.origin)+V.up*.04f;
        Move(0,bed-V.forward*1.65f);Move(1,bed);c.map.PhysicsNear(c.crew);Physics.SyncTransforms();
        q=c.crew[1];q.cargo=1;q.load[2]=1;q.haul=90;
        Hit(1);
        V Eye(V foot,bool down,float lean)=>(V)typeof(Contract).GetMethod("Viewpoint",BindingFlags.Static|BindingFlags.NonPublic)
            .Invoke(null,new object[]{foot,down,lean});
        Require(Eye(bed,true,0).y>lake.origin.y+.2f&&Eye(bed,false,.65f).y>lake.origin.y+.2f,"eyes above lake");
        Require(Mathf.Abs(Eye(V.zero,true,0).y-.57f)<.001f&&Mathf.Abs(Eye(V.zero,false,0).y-1.62f)<.001f,"dry eye heights");
        Require(c.lost[0]!=null&&c.lost[0].point.y>=lake.origin.y-.1f&&Contract.Flat(c.lost[0].point-q.p)>.4f,"floating pack beside casualty");
        Sync();Require(mirror.lost[0]!=null&&mirror.crew[1].Dead,"water state reaches crew");
        Use(1,Op.Flash,false);Require(q.blind>0,"flash afloat");
        Ticks(14);Use(0);Ticks(3);
        var hand=c.WorkContact(c.crew[0]);
        Require(hand.HasValue&&hand.Value.y>lake.origin.y,"dressing above water");
        Ticks(34);Require(q.hp==50,"rescue in lake");
        Ticks(12);Use(0);Ticks(22);
        Require(c.lost[0]==null&&c.crew[0].haul==90,"pack recovered in lake");
        s.StartContract(0);
        return "PASS "+n+" rescue checks. Cover, aid, dropped cargo, insurance, timers, full inventory, two simultaneous helpers, wire and defeat.";
    }
}
