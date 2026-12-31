using UnityEngine;
using System.IO;
using V=UnityEngine.Vector3;

public sealed partial class Contract
{
    // Crowd control belongs to the host. A snapshot only needs the condition for each local HUD.
    readonly float[] staggerTime=new float[Limit],towTime=new float[Limit],outageTime=new float[Limit];
    readonly V[] impulse=new V[Limit];
    readonly Horror[] hooks=new Horror[Limit];
    readonly Crew[] affected=new Crew[Limit];
    float lureTime;
    V decoy;
    public bool Knocked(int id)=>staggerTime[id]>0;
    public bool Dragged(int id)=>towTime[id]>0;
    public bool Dimmed(int id)=>outageTime[id]>0;
    void Stagger(int id,V direction,float duration)
    {
        var p=crew[id];
        staggerTime[id]=duration;
        impulse[id]=FlatDir(direction);
        p.task=-1;p.reload=p.progress=0;p.scoped=false;
    }

    // CharacterController.Move applies these velocities, so a tug can't clip through a pier or wall.
    public V Struggle(int id,V velocity)
    {
        if(Knocked(id))return impulse[id]*Mathf.Clamp((staggerTime[id]-.58f)*14,0,6.6f);
        if(!Dragged(id)||crew[id]==null)return velocity;
        V pos=crew[id].p;
        int basin=District.Pool(pos,.14f);
        if((basin<0&&SpillDepth(pos)<=.16f)||!ExposedToWater(crew[id]))return velocity;
        V deeper=basin<0?V.forward:FlatDir(District.Lakes[basin].origin-pos);
        var hook=hooks[id];
        if(hook!=null)deeper=FlatDir(FlatDir(hook.pos-pos)+.32f*deeper);
        return velocity*.44f+deeper*3.85f;
    }

    void ClearControl(int i)
    {
        staggerTime[i]=towTime[i]=outageTime[i]=0;hooks[i]=null;
        affected[i]=crew[i];
    }
    void TickControl(float dt)
    {
        lureTime=Mathf.Max(0,lureTime-dt);
        for(int i=0;i<Limit;i++){
            var p=crew[i];
            if(p!=affected[i]||p==null||p.Dead||state!=Result.Live)ClearControl(i);
            if(p==null||p.Dead)continue;
            if(Knocked(i))staggerTime[i]-=dt;
            if(Dimmed(i)){
                outageTime[i]-=dt;p.beam=false;
                if(p.tool==1)p.tool=0;
            }
            if(Dragged(i)){
                towTime[i]-=dt;
                var hook=hooks[i];
                if(!ExposedToWater(p)||hook==null||!hook.Active||hook.mode is Hunt.Blind or Hunt.Retreat||
                    !p.Near(hook.pos,6.1f)||!ClearReach(p.p+V.up*.94f,hook.Body))
                    towTime[i]=0;
            }
        }
    }

    // Intermittent machinery forces a fresh sound investigation. Existing enemies
    // are not teleported and an entire crew sharing one workstation draws one encounter.
    public void Attract(V source,int player)
    {
        if((uint)player>=Limit||crew[player]==null||crew[player].Dead||state!=Result.Live||gathering)return;
        BearNoise(player,10,source);
        Horror nearest=null;
        float range=49;
        foreach(var h in horrors)if(h.Active&&Flat(h.pos-source)<range){
            range=Flat(h.pos-source);nearest=h;
        }
        if(nearest==null){
            nearest=horrors[player];
            if(nearest.mode!=Hunt.Dormant)return;
            TryEncounter(player,nearest,crew[player],true);
            if(!nearest.Active)return;
        }
        if(nearest.mode is Hunt.Brace or Hunt.Dash)return;
        nearest.focus=player;
        nearest.attention=Mathf.Max(nearest.attention,7);
        nearest.noiseTarget=source;nearest.investigate=4.4f;nearest.mark=source;nearest.marked=true;nearest.lost=0;
        if(nearest.mode==Hunt.Retreat)nearest.Set(Hunt.Chase);
    }

    // Broadcast bait takes precedence over an ordinary machine sound. Firing or
    // striking the distracted animal will draw its attention back to the shooter.
    public void Lure(V source,int player)
    {
        if((uint)player>=Limit||crew[player]==null||crew[player].Dead||state!=Result.Live||gathering)return;
        decoy=source;lureTime=8;
        if(hunting&&Flat(source-bear)<85)CancelCharge();
        foreach(var h in horrors){
            if(!h.Active||h.mode==Hunt.Blind||Flat(h.pos-source)>85)continue;
            h.investigate=8;h.noiseTarget=source;h.attention=0;
            h.Set(Hunt.Chase);
        }
    }

    bool Investigate(Horror h,float playerDistance,float dt)
    {
        if(h.investigate<=0)return false;
        h.investigate=Mathf.Max(0,h.investigate-dt);
        bool distracted=lureTime>0&&h.noiseTarget==decoy;
        if(!distracted&&playerDistance<9){h.investigate=0;return false;}
        var delta=h.noiseTarget-h.pos;
        var dir=FlatDir(delta);
        h.yaw=Heading(dir);
        if(Flat(delta)>2&&SeekCreature(h,h.noiseTarget,dt*6.7f))h.Set(Hunt.Chase);
        else h.Set(Hunt.Listen);
        return true;
    }

    internal readonly struct CreatureCue {
        public readonly string arrival,step,strike;
        public readonly bool attacking,moving;
        public readonly V point;
        public CreatureCue(V where,int kind,bool ready,bool moving){
            point=where;attacking=ready;this.moving=moving;
            arrival=Contract.arrival[kind];step=pursuitSound[kind];strike=warningCry[kind];
        }
    }
    internal bool SoundOf(int index,out CreatureCue cue){
        cue=default;
        if((uint)index>=Limit)return false;
        var h=horrors[index];
        if(!h.Active||h.mode==Hunt.Blind||h.mode==Hunt.Retreat)return false;
        cue=new CreatureCue(h.Body,(int)h.species,h.mode is Hunt.Brace or Hunt.Dash,h.mode==Hunt.Chase);
        return true;
    }
    internal static bool DirectSound(Crew listener,V point)=>Visible(AtEyes(listener),point);
    public bool HorrorSound(int index,out string clip,out V where){
        bool active=SoundOf(index,out var cue);
        where=cue.point;clip=active?(cue.attacking?cue.strike:cue.arrival):"";
        return active;
    }
    void WriteControl(BinaryWriter writer)
    {
        writer.Write(bearPace);writer.Write(rushing);writer.Write(departure);writer.Write(bearFall);WriteThreat(writer);
        for(int i=0;i<Limit;i++)
            writer.Write((byte)((Knocked(i)?1:0)|(Dragged(i)?2:0)|(Dimmed(i)?4:0)));
    }
    void ReadControl(BinaryReader reader)
    {
        bearPace=reader.ReadSingle();rushing=reader.ReadBoolean();departure=reader.ReadSingle();bearFall=reader.ReadSingle();ReadThreat(reader);
        if(!(bearPace>=0&&bearPace<=1&&departure>=0&&departure<=12&&bearFall>=0&&bearFall<=BearFallDuration))
            throw new InvalidDataException("Поза Хозяина вне диапазона");
        for(int i=0;i<Limit;i++){
            int flags=reader.ReadByte();
            if(flags>7)throw new InvalidDataException("Состояние рабочего вне диапазона");
            staggerTime[i]=flags&1;towTime[i]=flags&2;outageTime[i]=flags&4;
        }
    }
}
