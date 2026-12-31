using System.IO;
using UnityEngine;
using V = UnityEngine.Vector3;

public sealed partial class Contract
{
    // One potential encounter per explorer. The server alone chooses encounters,
    // advances their tell / attack / recovery windows and grants salvage.
    enum Species : byte { Watcher, Rattle, Drowned, Moth, Mimic }
    enum Hunt : byte { Dormant, Surface, Chase, Listen, Brace, Dash, Recover, Blind, Retreat, Collapse }

    sealed class Horror
    {
        public Species species;
        public Hunt mode;
        public V pos;
        public float yaw, left, impact;
        public float hp, age, attention, fear, quiet, blocked;
        public int visits,focus;
        public float investigate,revenge;
        public V noiseTarget,mark;
        public float lost,replan;
        public bool marked;
        public int flank;
        public BearPath route;
        public float Chest => species switch {
            Species.Watcher => 2.17f, Species.Rattle => .85f, Species.Drowned => 1.24f, Species.Mimic => 1.12f, _ => 1.84f };
        public V Body => pos + V.up*Chest;
        public V Facing => Quaternion.Euler(0,yaw,0)*V.forward;
        public bool Active => mode!=Hunt.Dormant && mode!=Hunt.Collapse;
        public void Set(Hunt action,float duration=0) { mode=action; left=duration; }
        public void Appear(int id,V spot,V target,float duration){
            pos=spot;yaw=Heading(target-spot);visits++;focus=id;
            hp=species switch{Species.Watcher=>110,Species.Rattle=>88,Species.Drowned=>113,Species.Mimic=>92,_=>54};
            age=quiet=fear=impact=attention=blocked=revenge=investigate=lost=replan=0;
            mark=target;marked=true;route?.Clear();
            flank=(visits+id)%2==0?1:-1;
            Set(Hunt.Surface,duration);
        }
    }

    readonly Horror[] horrors=new Horror[Limit];
    readonly System.Random encounterDice=new System.Random();
    static readonly string[] speciesNames={"Дозорный","Щелкун","Топляк","Моль","Подражатель"};
    static readonly string[] arrival={"twig","chitter","splash","rustle","lure"};
    static readonly string[] warningCry={"gasp","charge","surge","wings","decoy"};
    static readonly string[] pursuitSound={"inhale","twig","water","rustle","inhale"};
    float wildlifeClock;

    public bool MimicPosition(int index,out V mouth){
        mouth=default;
        if((uint)index>=Limit)return false;
        var h=horrors[index];
        if(!h.Active||h.species!=Species.Mimic||h.mode==Hunt.Blind||h.mode==Hunt.Retreat)return false;
        mouth=h.Body+V.up*.34f;return true;
    }

    public void InitHorrors()
    {
        wildlifeClock=lureTime=0;
        for(int i=0;i<Limit;i++){
            ClearControl(i);
            horrors[i]=new Horror{left=10+i*2.7f};
        }
    }
    bool Bog(V p)=>District.Wet(p)||District.Marsh(p)||SpillDepth(p)>.16f;
    bool Refuge(V p)=>Flat(p)<(powered?15f:8f);
    static V FlatDir(V v) { v.y=0; return v.normalized; }
    static float Heading(V dir)=>Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
    static V AtEyes(Crew p)=>Viewpoint(p.p,p.Dead);

    // Rays originate inside the worker capsule and stop at the silhouette.
    // Avoid seeing or shooting through the mine walls and the camp's buildings.
    static bool Visible(V from,V to)
    {
        V delta=to-from;
        float len=delta.magnitude;
        return len<.15f||!Physics.Raycast(from,delta/len,len-.1f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
    }
    static bool Looking(Crew p,Horror h,float threshold)
    {
        var eye=AtEyes(p);
        return V.Dot(p.Aim,(h.Body-eye).normalized)>=threshold&&Visible(eye,h.Body);
    }
    static bool InRange(Crew p,Horror h,float distance)
    {
        return (p.p-h.pos).sqrMagnitude<distance*distance&&Visible(AtEyes(p),h.Body);
    }
    static bool TooCloseToWall(V floor,float elevation)
    {
        return Physics.CheckSphere(floor+V.up*elevation,.29f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
    }

    Species SpeciesFor(Crew p,Horror h)
    {
        if(p.Near(Machine(0),41)&&(!night||mill.power))return Species.Rattle;
        if(Bog(p.p))return Species.Drowned;
        for(int s=0;s<District.Sites.Length;s++){
            if(!p.Near(District.Sites[s],82))continue;
            if(s==4)return Species.Moth;
            if(s==2)return Species.Rattle;
            if(s==3)return Species.Mimic;
            if(h.visits==0)return Species.Watcher;
            return h.species==Species.Watcher?Species.Rattle:Species.Watcher;
        }
        // The first encounter outside the fence teaches the gaze mechanic.
        if(h.visits==0)return Species.Watcher;
        if(Flat(p.p)>135&&h.species!=Species.Mimic&&encounterDice.Next(4)==0)return Species.Mimic;
        if(p.Lamp&&encounterDice.Next(3)==0)return Species.Moth;
        return h.species==Species.Watcher?Species.Rattle:Species.Watcher;
    }

    void TryEncounter(int id,Horror h,Crew p,bool machinery=false,bool mimic=false)
    {
        h.left=2;
        // A quiet hand feed should not start a fight just because someone
        // stayed in the shed. Existing pursuers and night hunts keep going.
        if(!night&&!machinery&&p.Near(Machine(0),41)&&p.cool<=.05f&&!p.sprint)return;
        if(!night&&p.Near(Wharf,34)&&!Bog(p.p)&&!machinery)return;
        if(Riding(id)||p.Near(PitOrigin,39)&&(p.p.y<PitOrigin.y-1||!night&&!machinery&&!pit.core))return;
        if(Flat(p.p)<29 || (hunting&&p.Near(bear,28)))return;
        int nearby=0;
        for(int i=0;i<Limit;i++){
            Horror other=horrors[i];
            if(i!=id&&other.Active&&p.Near(other.pos,48))nearby++;
        }
        if(nearby>=(night&&peak>=3?2:1)){h.left=12+id;return;}
        h.species=mimic?Species.Mimic:machinery&&!Bog(p.p)?Species.Rattle:SpeciesFor(p,h);
        bool water=h.species==Species.Drowned;
        for(int k=0;k<20;k++){
            // Prefer a blind spot or the far side of a trunk. The amphibian can
            // break the surface in view, land creatures must approach on foot.
            float bearing=p.yaw+((k+id)%2==0?1:-1)*encounterDice.Next(47,k<8?111:172);
            float reach=water?encounterDice.Next(7,15):encounterDice.Next(13,25);
            V where=p.p+Quaternion.Euler(0,bearing,0)*V.forward*reach;
            if(Flat(where)<20||Mathf.Abs(where.x)>1198||Mathf.Abs(where.z)>1198)continue;
            V spot=District.Ground(where);
            if(water!=Bog(spot))continue;
            if(Mathf.Abs(spot.y-p.p.y)>7||TooCloseToWall(spot,.8f)||TooCloseToWall(spot,h.Chest))continue;
            bool clear=true;
            V anchor=spot+V.up*h.Chest;
            foreach(var ally in crew){
                if(ally==null||ally.Dead)continue;
                if(ally.Near(spot,6.6f)||!water&&ally.Near(spot,40)&&
                   V.Dot(ally.Aim,(anchor-AtEyes(ally)).normalized)>.55f&&ClearReach(AtEyes(ally),anchor)){
                    clear=false;break;
                }
            }
            if(!clear||!CreatureSpace(h,spot,.069f))continue;
            if(k<4&&!water&&ClearReach(AtEyes(p),anchor))continue;
            h.Appear(id,spot,p.p,water?1.35f:1.04f);
            return;
        }
    }

    void Hide(Horror h)
    {
        h.Set(Hunt.Dormant,night?encounterDice.Next(25,41):encounterDice.Next(33,65));
        h.impact=0;
    }

    void Harm(int id,Crew p,Horror h)
    {
        float loss=h.species switch { Species.Watcher=>26,Species.Rattle=>23,Species.Drowned=>18,Species.Mimic=>28,_=>9 };
        Hurt(p,loss+(night?4:0));
        p.panic=.62f;
        if(h.species==Species.Drowned){
            p.stamina=Mathf.Max(0,p.stamina-38);
            hooks[id]=h;towTime[id]=2.6f;
            p.task=-1;p.progress=0;
        }
        if(h.species==Species.Rattle)Stagger(id,h.Facing,1.12f);
        if(h.species==Species.Moth){
            p.charge=Mathf.Max(0,p.charge-42);
            outageTime[id]=7.5f;p.beam=false;if(p.tool==1)p.tool=0;
        }
        Tell(id,p.Dead?"Нужна помощь":speciesNames[(int)h.species]+"   −"+(int)(loss+(night?4:0))+" ОЗ","hurt");
        h.revenge=0;h.Set(Hunt.Recover,2.95f);
    }

    bool Noisy(Crew p)=>p.speed>.8f||p.cool>.05f||p.reload>0||p.task>=0||
        mill.power&&p.Near(Machine(0),6.4f);

    // A teammate can draw attention away by sprinting or lighting a lamp.
    // Once the wind-up starts, the strike stays committed to its bearing.
    int PickVictim(Horror h)
    {
        int result=ValidFocus(h)?h.focus:-1;
        if(result>=0&&(h.investigate>0||h.revenge>0)||h.mode!=Hunt.Chase&&h.mode!=Hunt.Listen&&h.mode!=Hunt.Surface)return result;
        float best=35;
        for(int i=0;i<Limit;i++){
            Crew candidate=crew[i];
            if(candidate==null||candidate.Dead||Refuge(candidate.p))continue;
            float d=Flat(candidate.p-h.pos);
            if(d>32)continue;
            if(h.species==Species.Rattle&&(!Noisy(candidate)||i!=h.focus&&d>(candidate.sprint?24:13)))continue;
            if(h.species==Species.Drowned&&!ExposedToWater(candidate))continue;
            if(h.species==Species.Moth&&!UnderLamp(candidate))continue;
            if(i==h.focus)d-=3;
            if(d>=best)continue;
            if(i!=h.focus&&h.species!=Species.Rattle&&!ClearReach(AtEyes(candidate),h.Body))continue;
            result=i;best=d;
        }
        return result;
    }

    // The charge has a front edge, not a damage sphere. A worker can slip
    // sideways or behind it, and a second worker in the lane can take the hit.
    int InPath(Horror h){
        V axis=h.Facing;
        float width=h.species==Species.Rattle?1.25f:1.06f;
        int first=-1;float near=2.35f;
        for(int i=0;i<Limit;i++){
            Crew q=crew[i];
            if(q==null||q.Dead||Refuge(q.p))continue;
            V to=q.p-h.pos;
            float forward=V.Dot(axis,to);
            if(forward<-.18f||forward>=near||Mathf.Abs(to.x*axis.z-to.z*axis.x)>width)continue;
            if(!InRange(q,h,2.35f))continue;
            first=i;near=forward;
        }
        return first;
    }

    bool Repelled(Horror h,Crew target,float dt)
    {
        if(h.species==Species.Watcher&&h.revenge<=0){
            bool seen=false,lit=false;
            foreach(var p in crew){
                if(p==null||p.Dead||!p.Near(h.pos,34)||!Looking(p,h,.81f))continue;
                seen=true;
                if(p.Lamp&&p.Near(h.pos,p.lens?40:24)&&V.Dot(p.Aim,(h.Body-AtEyes(p)).normalized)>.93f)lit=true;
            }
            if(seen){
                h.fear+=dt*(lit?5:1);
                if(h.fear>=7.5f)h.Set(Hunt.Retreat,2.35f);
                else h.Set(Hunt.Listen);
                return true;
            }
            h.fear=Mathf.Max(0,h.fear-2*dt);
        }
        if(h.species==Species.Rattle&&h.mode!=Hunt.Dash){
            // A gunshot, active tool or sprint gives away a position. Walking is quiet.
            h.attention=Noisy(target)?Mathf.Max(h.attention,1.3f):Mathf.Max(0,h.attention-dt);
            if(h.attention<=0&&h.mode!=Hunt.Brace){
                h.quiet+=dt;
                if(h.quiet>5.5f)h.Set(Hunt.Retreat,2);
                else h.Set(Hunt.Listen);
                return true;
            }
        }
        if(h.species==Species.Drowned&&!ExposedToWater(target)){
            h.Set(Hunt.Retreat,1.4f);
            return true;
        }
        if(h.species==Species.Moth&&!UnderLamp(target)){
            h.quiet+=dt;
            if(h.quiet>2.65f)h.Set(Hunt.Retreat,1.9f);
            else h.Set(Hunt.Listen);
            return true;
        }
        h.quiet=0;
        return false;
    }

    bool ValidFocus(Horror h)=>(uint)h.focus<Limit&&crew[h.focus]!=null&&!crew[h.focus].Dead;

    // The slot determines where another encounter may start. Once a creature
    // appears it lives in the world, even if its first witness goes offline.
    void LoseContact(Horror h){
        h.focus=-1;h.revenge=h.attention=h.replan=0;h.route?.Clear();
    }
    void ForgetExplorer(int slot){
        foreach(var h in horrors)if(h.focus==slot)LoseContact(h);
        for(int i=0;i<tracks.Length;i++)if(tracks[i].owner==slot)tracks[i]=default;
        if(seenId==slot){seenId=-1;velocity=V.zero;previousSight=-2;}
        if(prey==slot){
            spotted=false;decisionTime=lookCooldown=feint=0;
            // Keep the last known point. Neither a new connection in that
            // seat nor a distant replacement is an observed target.
            if(windup>0){windup=0;rest=Mathf.Max(rest,.84f);}
        }
    }
    void FinishDash(Horror h,float dt){
        int hit=InPath(h);
        if(hit>=0){h.focus=hit;Harm(hit,crew[hit],h);}
        else if(h.left<=0||!Advance(h,h.Facing,dt*14,true))h.Set(Hunt.Recover,2.7f);
    }
    void LostContact(Horror h,float dt){
        if(h.mode==Hunt.Brace){
            if(h.left<=0){
                if(h.species is Species.Rattle or Species.Mimic)h.Set(Hunt.Dash,.65f);
                else h.Set(Hunt.Recover,1.8f);
            }
            return;
        }
        if(h.mode==Hunt.Dash){FinishDash(h,dt);return;}
        if(h.mode is Hunt.Blind or Hunt.Recover or Hunt.Surface){
            if(h.left>0)return;
            if(h.mode==Hunt.Blind){h.Set(Hunt.Retreat,2.2f);return;}
            h.Set(Hunt.Listen);
        }
        if(Investigate(h,float.PositiveInfinity,dt))return;
        h.lost+=dt;
        if(h.lost>2.65f||h.age>46){h.Set(Hunt.Retreat,2.1f);return;}
        h.Set(Hunt.Listen);
        if(h.marked&&h.species!=Species.Mimic&&Flat(h.pos-h.mark)>1.12f&&SeekCreature(h,h.mark,2.7f*dt))
            h.Set(Hunt.Chase);
    }
    void TickHorror(int id,float dt)
    {
        Horror h=horrors[id];
        Crew p=crew[id];
        h.revenge=Mathf.Max(0,h.revenge-dt);h.replan=Mathf.Max(0,h.replan-dt);
        h.left-=dt;h.impact=Mathf.Max(0,h.impact-dt);
        if(state!=Result.Live){if(h.mode!=Hunt.Dormant)Hide(h);return;}
        if(h.mode==Hunt.Dormant){if(h.left<=0&&p!=null&&!p.Dead)TryEncounter(id,h,p);return;}
        if(h.mode==Hunt.Collapse){if(h.left<=0)Hide(h);return;}
        h.age+=dt;
        if(h.mode==Hunt.Retreat){
            if(h.left<=0){Hide(h);return;}
            V away=ValidFocus(h)?FlatDir(h.pos-crew[h.focus].p):h.marked?FlatDir(h.pos-h.mark):-h.Facing;
            if(h.species!=Species.Drowned)Advance(h,away,dt*7.9f);
            return;
        }
        if(h.focus!=-1&&!ValidFocus(h))LoseContact(h);
        int choice=PickVictim(h);
        if(choice<0){LostContact(h,dt);return;}
        if(choice!=h.focus){h.route?.Clear();h.marked=false;h.lost=h.replan=h.quiet=0;}
        id=h.focus=choice;
        p=crew[id];
        V delta=p.p-h.pos;
        float dist=Flat(delta);
        if(dist>58){LoseContact(h);LostContact(h,dt);return;}
        V dir=FlatDir(delta);
        if(Refuge(p.p)||Refuge(h.pos)||h.age>46||h.blocked>2.5f){
            h.Set(Hunt.Retreat,2.1f);return;
        }
        if(h.mode==Hunt.Blind||h.mode==Hunt.Surface||h.mode==Hunt.Recover){
            if(h.left>0)return;
            if(h.mode==Hunt.Blind){h.Set(Hunt.Retreat,2.2f);return;}
            h.Set(Hunt.Chase);
        }
        if(DrawnToFlare(h,dt)||Investigate(h,dist,dt))return;
        if(Repelled(h,p,dt))return;
        if(h.species==Species.Mimic&&h.mode!=Hunt.Brace&&h.mode!=Hunt.Dash){
            // A false distress call. The stationary "worker" waits for a rescuer.
            bool canSee=ClearReach(AtEyes(p),h.Body);
            bool hears=Noisy(p)&&dist<(p.sprint?24:13);
            if(canSee||hears){
                h.marked=true;h.mark=p.p;
                h.yaw=Mathf.MoveTowardsAngle(h.yaw,Heading(dir),dt*143);
                h.yaw=Mathf.DeltaAngle(0,h.yaw);
            }
            if(p.Lamp&&Looking(p,h,.96f)&&dist<(p.lens?39:23)){
                h.fear+=dt;
                if(h.fear>=1.15f){h.Set(Hunt.Retreat,3.2f);return;}
            } else h.fear=Mathf.Max(0,h.fear-dt*1.4f);
            if(h.revenge<=0&&(dist>7.7f||!canSee&&!hears)){
                if(h.age>15)h.Set(Hunt.Retreat,3.2f);
                else h.Set(Hunt.Listen);
                return;
            }
        }
        if(h.mode==Hunt.Dash){FinishDash(h,dt);return;}
        if(h.mode==Hunt.Brace){
            if(h.left>0)return;
            if(h.species==Species.Rattle||h.species==Species.Mimic){h.Set(Hunt.Dash,.65f);return;}
            float reach=h.species==Species.Drowned?4.7f:3.98f;
            bool onLine=h.species!=Species.Drowned||
                Mathf.Abs(delta.x*h.Facing.z-delta.z*h.Facing.x)<1.02f&&ClearReach(p.p+V.up*.94f,h.Body);
            if(onLine&&InRange(p,h,reach)&&V.Dot(dir,h.Facing)>.25f)Harm(id,p,h);
            else h.Set(Hunt.Recover,1.8f);
            return;
        }
        if(!TrackCreature(h,p,dist,dt,out var goal))return;
        h.Set(Hunt.Chase);
        float start=h.species switch{Species.Rattle=>8.3f,Species.Mimic=>7.8f,Species.Drowned=>3.55f,_=>2.93f};
        if(h.lost<=0&&InRange(p,h,start)){
            h.route?.Clear();
            h.yaw=Heading(dir);
            h.Set(Hunt.Brace,h.species==Species.Mimic?.68f:h.species==Species.Rattle?.93f:h.revenge>0?.46f:1.04f);
            Tell(id,"",warningCry[(int)h.species]);
            return;
        }
        float pace=h.species switch{ Species.Watcher=>h.revenge>0?7.2f:5.3f, Species.Rattle=>5.7f,Species.Drowned=>3.55f,_=>6.25f };
        if(SeekCreature(h,goal,pace*(night?1.11f:1)*dt))h.blocked=0;
        else{h.blocked+=dt;h.Set(Hunt.Listen);}
    }

    public void StepHorrors(float dt)
    {
        if(!live||gathering)return;
        // Bound physics queries under long frames and keep server movement independent of FPS.
        wildlifeClock=Mathf.Min(.25f,wildlifeClock+dt);
        while(wildlifeClock>=.05f){
            TickControl(.05f);
            for(int i=0;i<Limit;i++)TickHorror(i,.05f);
            wildlifeClock-=.05f;
        }
    }

    public void FlashHorrors(Crew p)
    {
        foreach(var h in horrors)
            if(h.Active&&p.Near(h.pos,24)&&Looking(p,h,.57f)){
                h.Set(Hunt.Blind,stations[4]==2?5.5f:3.8f);
                h.investigate=h.revenge=0;
                for(int i=0;i<Limit;i++)if(hooks[i]==h)towTime[i]=0;
            }
    }

    public bool ShootHorror(Crew shooter,int id)
    {
        if(shooter.tool==2||shooter.tool==3)return FireRound(shooter,id);
        if(shooter.tool!=0)return false;
        Horror nearest=null;
        float range=3.5f;
        V eye=AtEyes(shooter),aim=shooter.Aim;
        foreach(var h in horrors){
            if(!h.Active)continue;
            for(int j=0;j<3;j++){
                V a=Vital(h,j);
                V d=a-eye;
                float z=V.Dot(d,aim),r=RadiusOf(h,j)+.58f;
                if(z<=0||z>=range||(d-z*aim).sqrMagnitude>r*r||!Visible(eye,a))continue;
                nearest=h;range=z;break;
            }
        }
        if(nearest==null)return false;
        float damage=nearest.mode==Hunt.Blind?31:nearest.species switch{
            Species.Drowned=>11,Species.Moth=>18,Species.Watcher=>24,_=>31};
        Wound(shooter,id,nearest,damage);
        Cut(id,eye,nearest.Body-aim*.187f,aim);
        return true;
    }

    void Wound(Crew shooter,int id,Horror nearest,float damage){
        int tool=shooter.tool;
        nearest.investigate=0;
        nearest.hp-=damage;nearest.impact=.22f;
        if(nearest.hp<=0){
            nearest.Set(Hunt.Collapse,FallDuration);
            int reward=nearest.species==Species.Moth?20:35;
            cash+=reward;
            Tell(id,speciesNames[(int)nearest.species]+"   +"+reward+" кр.","loot");
        } else {
            if(nearest.mode!=Hunt.Blind){
                nearest.focus=id;nearest.fear=0;nearest.revenge=4.2f;
                nearest.attention=3.2f;nearest.mark=shooter.p;nearest.marked=true;nearest.lost=0;nearest.route?.Clear();
                if(tool!=0)nearest.Set(Hunt.Recover,.73f);
                else if(nearest.mode!=Hunt.Brace&&nearest.mode!=Hunt.Dash&&
                        (nearest.mode!=Hunt.Recover||nearest.left<.65f)){
                    // A point-blank blow breaks the gaze lock and provokes a real counter.
                    // Further swings do not interrupt an attack committed to its bearing.
                    nearest.yaw=Heading(shooter.p-nearest.pos);
                    if(nearest.species==Species.Watcher){
                        nearest.Set(Hunt.Brace,.36f);Tell(id,"","gasp");
                    } else nearest.Set(Hunt.Chase);
                }
            }
            Tell(id,speciesNames[(int)nearest.species]+"   −"+Mathf.RoundToInt(damage),"");
        }
    }

    public string Danger(Crew p)
    {
        if(p==null||p.Dead)return "";
        Horror near=null;float best=26;
        foreach(var h in horrors){
            if(!h.Active||h.mode==Hunt.Retreat)continue;
            float d=Flat(h.pos-p.p);
            if(d<best){best=d;near=h;}
        }
        if(near==null)return "";
        if(near.mode==Hunt.Blind)return "Свет оглушил тварь";
        return speciesNames[(int)near.species];
    }

    public void WriteHorrors(BinaryWriter w)
    {
        foreach(var h in horrors){
            w.Write((byte)h.mode);
            if(h.mode==Hunt.Dormant)continue;
            w.Write((byte)h.species);
            w.Write(h.pos.x);w.Write(h.pos.y);w.Write(h.pos.z);
            w.Write(h.yaw);w.Write(h.left);w.Write(h.impact);
        }
        WriteControl(w);
    }

    public void ReadHorrors(BinaryReader r)
    {
        foreach(var h in horrors){
            h.mode=(Hunt)r.ReadByte();
            if(h.mode==Hunt.Dormant)continue;
            h.species=(Species)r.ReadByte();
            h.pos=new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            h.yaw=r.ReadSingle();h.left=r.ReadSingle();h.impact=r.ReadSingle();
            if(h.mode>Hunt.Collapse||h.species>Species.Mimic||!(h.pos.sqrMagnitude<5000000f)||
               !(Mathf.Abs(h.yaw)<=360 && Mathf.Abs(h.left)<300&&h.impact>=0&&h.impact<=1))
                throw new InvalidDataException("Состояние существа вне диапазона");
        }
        ReadControl(r);
    }
}
