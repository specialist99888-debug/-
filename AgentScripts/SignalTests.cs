using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;
using Panel=Contract.PanelKind;

public static class SignalTests
{
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying)throw new Exception("Test requires hidden Play mode");
        const BindingFlags Hidden=BindingFlags.NonPublic|BindingFlags.Instance;
        var s=UnityEngine.Object.FindFirstObjectByType<Shift>();
        var bodies=(CharacterController[])typeof(Shift).GetField("bodies",Hidden).GetValue(s);
        var render=typeof(Shift).GetMethod("RenderWorld",Hidden);
        s.StartContract(0);var c=s.game;
        int n=0;
        var p=c.crew[0];
        c.Add(1,"Напарник");var q=c.crew[1];
        var mirror=new Contract(c.map,new CharacterController[6]);
        void Draw(){render.Invoke(s,new object[]{.04f});}
        void Tick(int frames=1){for(int i=0;i<frames;i++)c.Step(.04f);}
        void Verify(bool value,string label){
            if(!value)throw new Exception(label+" / "+n+" / "+p.p+" / "+p.panel+" / "+p.pressure+" / "+p.cool);
            n++;
        }
        void Put(int id,V spot){
            var w=c.crew[id];bodies[id].enabled=false;
            w.p=spot+V.up*.11f;w.fall=w.strafe=w.move=w.yaw=w.pitch=w.speed=0;
            bodies[id].transform.position=w.p;bodies[id].enabled=true;
            c.map.PhysicsNear(c.crew);Physics.SyncTransforms();
        }
        void Do(Op op,int tool=-1)=>c.InputFor(0,0,0,p.yaw,p.pitch,false,tool,op);
        void Send(Op op,int tool=-1)=>c.ReadInput(1,Contract.Command(0,0,q.yaw,q.pitch,false,tool,op));
        void Replica(){
            using var r=new BinaryReader(new MemoryStream(c.Snapshot()));
            r.ReadByte();mirror.ReadSnapshot(r);var a=mirror.crew[0];var b=mirror.crew[1];
            Verify(Contract.Flat(mirror.Anomaly-c.Anomaly)<.05f&&Contract.Flat(mirror.Cache-c.Cache)<.05f&&
                mirror.cacheKnown==c.cacheKnown&&mirror.cacheTaken==c.cacheTaken&&mirror.panelUsed==c.panelUsed&&
                c.sampleTaken==mirror.sampleTaken,"shared world");
            Verify(a.dial==p.dial&&a.panel==p.panel&&b.fuses==q.fuses&&b.panel==q.panel&&
                Mathf.Abs(a.phase-p.phase)<.101f&&Mathf.Abs(a.pressure-p.pressure)<.251f&&
                Mathf.Abs(a.stable-p.stable)<.011f&&b.tool==q.tool&&p.oddments==a.oddments,"personal tool data");
            Verify(r.BaseStream.Position==r.BaseStream.Length,"trailing data");
        }
        Verify(c.LiveField&&!c.cacheKnown&&!c.panelUsed,"fresh session");
        Replica();Do(Op.PanelOpen);Verify(p.panel==Panel.None,"outside panel");
        Put(0,Contract.Office+V.right);Put(1,Contract.Office+V.right+V.forward*1.04f);
        p.yaw=90;Do(Op.PanelOpen);
        Verify(!Contract.AtDesk(p)&&p.panel==Panel.None,"office screen behind the player");
        p.yaw=-90;q.yaw=-135;
        Do(Op.PanelOpen);Send(Op.PanelOpen);
        Verify(p.panel==Panel.Radio&&q.panel==Panel.Radio,"independent radio tuning");Replica();
        Do(Op.PanelConfirm);Verify(!c.cacheKnown&&p.panel==Panel.Radio,"wrong radio frequency");
        float before=c.Reception(p);
        Do(Op.PanelRight);
        bool right=c.Reception(p)>before;
        for(int i=0;i<32&&c.Reception(p)<.999f;i++)Do(right?Op.PanelRight:Op.PanelLeft);
        Verify(c.Reception(p)>=.999f&&c.Reception(q)<1,"distinct dials");
        Do(Op.PanelConfirm);
        Verify(c.cacheKnown&&p.panel==Panel.None&&q.panel==Panel.None,"fix shared across workers");Replica();
        Tick(32);
        Put(0,c.Cache+V.right);Put(1,c.Cache-V.right);
        int value=c.meds;
        Do(Op.Use);Send(Op.Use);Do(Op.Use);
        Verify(c.cacheTaken&&p.cargo==1&&p.haul==Contract.CachePrice&&p.oddments==1&&q.cargo==0&&c.meds==value+1,"one cache payment");Replica();
        Tick(29);
        c.broken=true;
        Put(1,Contract.Engine-V.forward);Put(0,Contract.Engine-V.right);p.yaw=90;
        Send(Op.PanelOpen);Do(Op.PanelOpen);Send(Op.PanelConfirm);
        Verify(q.panel==Panel.Power&&p.panel==Panel.None&&c.broken,"exclusive breaker");Replica();
        Send(Op.PanelExit);Verify(q.panel==Panel.None,"exit device");
        Send(Op.PanelOpen);
        int charges=q.flashes;
        Send(Op.Flash);
        Verify(q.flashes==charges-1&&q.panel==Panel.None&&q.blind>0&&c.broken,"panic flash leaves panel without granting repair");
        Tick(86);Send(Op.PanelOpen);
        int mask=q.fuses;
        for(int m=0;m<8;m++){
            if((mask^((m&1)!=0?3:0)^((m&2)!=0?7:0)^((m&4)!=0?6:0))!=7)continue;
            for(int j=0;j<3;j++)if((m&(1<<j))!=0)Send((Op)((int)Op.Fuse1+j));
            break;
        }
        Verify(q.fuses==7,"interactive repair solution");Replica();Send(Op.PanelConfirm);
        Verify(c.powered&&!c.broken&&c.panelUsed&&q.panel==Panel.None,"device powers circuit");
        c.broken=true;Send(Op.PanelOpen);Verify(q.panel==Panel.None,"repair only once per day");
        c.broken=false;Tick(30);

        Put(0,c.Anomaly-V.forward*10);p.charge=100;
        p.yaw=180;float low=c.Strength(p);p.yaw=0;
        Verify(c.Strength(p)>low,"antenna direction");
        c.time=32;Do(Op.Attack,Contract.Finder);
        Verify(p.device&&p.phase<=0&&p.charge==94,"mistimed pulse");Replica();
        Do(Op.Attack);Verify(p.charge==94,"no pulse spam");
        V from=c.Anomaly-V.forward*6;
        V corrected=c.PhaseForce(p,from,V.forward*7+V.right*2);
        Verify(corrected.z<0&&Mathf.Abs(corrected.x-2)<.01f&&c.PhaseForce(p,from,V.back*8)==V.back*8,"repel while allowing escape");
        Tick(24);c.time=33.55f;Do(Op.Attack);
        Verify(p.phase==12&&p.charge==88&&c.PhaseForce(p,from,V.forward*6)==V.forward*6,"on-time pulse protection");
        Put(0,c.Anomaly-V.forward);q.phase=16;Put(1,c.Anomaly+V.forward);
        Tick(24);Do(Op.Use);Send(Op.Use);
        Verify(p.panel==Panel.Pressure&&q.panel==Panel.None,"one trainee controls valve");Replica();
        p.phase=.025f;Tick();
        Verify(p.panel==Panel.None&&!c.sampleTaken,"no progress when shielding expires");
        p.phase=12;Do(Op.Use);
        // The compressor calls a hunter. A teammate draws it away from the
        // valve for the duration of this run, just as on a guarded extraction.
        c.Lure(c.Anomaly+V.right*41,1);
        Do(Op.PanelLeft);Do(Op.PanelLeft);Tick(4);
        Verify(p.stable>0&&p.stable<.2f,"stability timer");Replica();
        Do(Op.PanelRight);Do(Op.PanelRight);Verify(p.stable==0,"pressure overshoot resets hold");
        for(int j=0;j<110&&!c.sampleTaken;j++){
            if(p.pressure>=58)Do(Op.PanelLeft);
            else if(p.pressure<=44)Do(Op.PanelRight);
            Tick();
        }
        Verify(c.sampleTaken&&p.cargo==2&&p.tar==1&&p.oddments==2&&p.haul==Contract.SamplePrice+Contract.CachePrice&&
            !c.LiveField&&q.phase<=0&&p.panel==Panel.None,$"stabilized sample active {c.sampleTaken} load {p.cargo} tar {p.tar} extra {p.oddments} value {p.haul} hp {p.hp} qphase {q.phase} dragged {c.Dragged(0)} knocked {c.Knocked(0)}");Replica();

        Tick(29);c.cash=1000;
        Put(0,Contract.Spawn(0));Put(1,Contract.Spawn(1));
        Put(0,Contract.Shed+V.right*1.63f);p.yaw=-90;Do(Op.Use);Verify(c.paid==0&&c.GroundValue==390&&p.oddments==0&&p.cargo==0&&p.tar==0,$"anomaly loot is cargo hp {p.hp} knocked {c.Knocked(0)} amount {c.paid} cargo {p.cargo} value {p.haul}");
        Send(Op.Attack,Contract.Launcher);Verify(q.tool!=Contract.Launcher&&c.stars[1]==null,"not issued");
        int oldCash=c.cash;
        Send(Op.FlareGun);Send(Op.Baton);Send(Op.PowerBank);
        Verify(q.launcher&&q.rockets==3&&q.baton&&q.coils==4&&q.banks==1&&c.cash==oldCash-285,"three real purchases");Tick(34);
        q.charge=8;Send(Op.UseBank);Verify(q.charge==78&&q.banks==0,"battery charge");
        Tick(32);q.beacons=1;Send(Op.Plant);Verify(q.beacons==0&&c.beacons[1]!=null,"plant at rest");
        Tick(32);Draw();Replica();Verify(mirror.beacons[1]?.seconds>175,"beacon on guest");
        Put(1,V.forward*15);Put(0,V.forward*12);
        q.pitch=24;Send(Op.Attack,Contract.Launcher);
        var star=c.stars[1];
        Verify(star!=null&&star.flight<.33f&&star.end.y<.151f&&star.end.z>16&&q.rockets==2,"impact on ground");Replica();
        Tick(2);Draw();Replica();
        Verify((star.At-mirror.stars[1].At).magnitude<.11f&&mirror.crew[1].device,"in-flight path on guest");
        Tick(6);Draw();Verify(star.Burning,"ignition");
        Tick(49);Send(Op.Attack,Contract.Prod);Send(Op.Attack);Replica();
        Verify(q.coils==3&&q.device&&mirror.crew[1].coils==3,"baton cooldown");
        Tick(33);q.pitch=-79;Send(Op.Attack,Contract.Launcher);
        var high=c.stars[1];
        Verify(high!=null&&high!=star&&high.flight>3&&high.flight<4.2f&&high.end.y<.22f&&
            high.Point(high.flight*.5f).y>21,"upward flare falls to a surface");
        Tick(40);Replica();
        Verify(!high.Burning&&(high.At-mirror.stars[1].At).magnitude<.11f,"no ignition at the apex");
        Tick(55);Verify(high.Burning,"high flare grounded");Replica();
        for(int i=0;i<6;i++){
            if(c.crew[i]==null)c.Add(i,"Сосна"+i);
            c.stars[i]=new Contract.FireStar{start=V.forward*13+V.up,end=new V(i-2,0,20),age=1,flight=.28f};
            c.beacons[i]=new Contract.Mark{at=new V(i-2,0,16),seconds=22};
        }
        Draw();Replica();
        for(int i=0;i<6;i++)Verify(mirror.stars[i].Burning&&mirror.beacons[i].seconds>21,"simultaneous field gear "+i);
        for(int i=0;i<6;i++){c.stars[i].age=12.27f;c.beacons[i].seconds=.01f;}
        Tick(2);Draw();Replica();Verify(mirror.stars[4]==null&&mirror.beacons[4]==null,"expiry removes both effects");
        c.time=Contract.Length-.01f;Tick();
        Verify(c.day==2&&!c.cacheTaken&&!c.sampleTaken&&!c.panelUsed&&!c.cacheKnown,"new field cycle");Replica();
        return "PASS "+n+" checks. Radio, shared cache, coupled fuses, phase, valve, flare arc, baton, 6 beacons and clean day reset.";
    }
}
