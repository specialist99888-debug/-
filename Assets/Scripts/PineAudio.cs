using System;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

// The bank holds recorded variations. One-shot emitters live in world space even if their
// owner moves. No listener transforms, simulation random numbers or network events are written.
public sealed class PineAudio : IDisposable
{
    const int N = Contract.Limit;
    readonly System.Random random = new();
    // Every recording in a bank is used before the next shuffle. Slot 0
    // contains the previous round's last recording when the bank runs out.
    sealed class Takes
    {
        public readonly List<AudioClip> bank=new();
        int remaining=-1;
        public AudioClip Next(System.Random dice){
            bool repeat=remaining==0&&bank.Count>1;
            if(remaining<=0)remaining=bank.Count;
            int k=dice.Next(repeat?1:0,remaining);
            int i=--remaining;
            (bank[i],bank[k])=(bank[k],bank[i]);
            return bank[i];
        }
    }
    readonly Dictionary<string,Takes> clips = new();
    readonly float[] blastLevel=new float[20];
    readonly bool[] leftSole=new bool[N];
    readonly AudioSource[] voices = new AudioSource[20];
    readonly Transform group;
    readonly AudioSource day, nightForest, rain, engine, blade, rip, winding, crane, station, falls, creek, radio, intercom;
    readonly V[] previous = new V[N];
    readonly float[] stride = new float[N], reloadAge = new float[N], cooldown = new float[N], call = new float[N];
    readonly int[] lastTask = new int[N], lastBeat = new int[N], lastArc=new int[N];
    readonly bool[] fragment=new bool[N];
    readonly bool[] tracking = new bool[N];
    Contract world;
    Contract.Crew listener;
    bool fieldUpdated, stalking;
    public bool Startles=true;
    float sniffDelay,pulseDelay,dialDelay;
    int lastDial,lastFuses,lastPressure;
    Contract.PanelKind previousPanel;
    int nextVoice;
    V oldBear;
    float wetness, pressure, bearStep, growl, breath, owl=14, thunder=24, roarDelay, urgency;
    float Vary(float low,float high) => Mathf.Lerp(low,high,(float)random.NextDouble());

    public PineAudio(Transform parent)
    {
        group = new GameObject("Blackpine Audio").transform;
        group.SetParent(parent,false);
        foreach (var clip in Resources.LoadAll<AudioClip>("FieldAudio")) {
            int split = clip.name.LastIndexOf('_');
            string id = split>0 ? clip.name.Substring(0,split) : clip.name;
            if(!clips.TryGetValue(id,out var takes))clips.Add(id,takes=new Takes());
            takes.bank.Add(clip);
        }
        for (int i=0;i<voices.Length;i++) voices[i]=Source("Emitter "+i);
        intercom=Source("Мира    Бортовая связь");intercom.priority=32;intercom.volume=.84f;
        day=Loop("day"); nightForest=Loop("night"); rain=Loop("rain");
        V saw = District.Sites[0]+new V(-6,1.7f,1.6f);
        engine=Loop("engine",23,Contract.Engine+V.up*.8f);
        blade=Loop("blade",68,saw); rip=Loop("rip",94,saw);
        crane=Loop("engine",28,Contract.Wharf+Contract.DockMotor+V.up);
        winding=Loop("generator",29,Contract.CageAt(2.8f));
        station=Loop("generator",25,Contract.Machine(4)+V.up);
        falls=Loop("dam",67,District.Sites[5]+V.forward*7);
        creek=Loop("stream",21,Contract.Machine(1));
        radio=Loop("radio",15,Contract.Machine(3)+V.up);
    }

    AudioSource Source(string name)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(group,false);
        var source = obj.AddComponent<AudioSource>();
        source.playOnAwake=false;
        source.dopplerLevel=0;
        source.rolloffMode=AudioRolloffMode.Linear;
        return source;
    }

    AudioClip Next(string id)=>clips.TryGetValue(id,out var takes)?takes.Next(random):null;

    AudioSource Loop(string id,float range=0,V point=default)
    {
        var a=Source(id);
        a.clip=Next(id); a.loop=true; a.volume=0;
        if (range>0) {
            a.spatialBlend=1; a.minDistance=3; a.maxDistance=range;
            a.transform.position=point;
        }
        if (!a.clip) Debug.LogWarning("Нет звука FieldAudio/"+id);
        return a;
    }

    // Headless checks never start a live emitter. A deliberate file export
    // can opt in only after Unity has switched to the offline renderer.
    internal static bool OfflineExport;
    static bool Silent=>Application.isBatchMode&&!OfflineExport;
    static void Fade(AudioSource a,float gain,float dt,float rate=2)
    {
        if (Silent||!a.clip) return;
        a.volume=Mathf.MoveTowards(a.volume,gain,dt*rate);
        if (a.volume<.0005f) { if (a.isPlaying) a.Pause(); }
        else if (!a.isPlaying) a.Play();
    }

    void Machine(AudioSource a,float gain,float dt)
    {
        // Cull before playing and smoothly close the last metres of the attenuation curve.
        if (listener==null) gain=0;
        else {
            float ratio=(a.transform.position-listener.p).sqrMagnitude/(a.maxDistance*a.maxDistance);
            gain*=Mathf.Clamp01(1-ratio);
        }
        Fade(a,gain,dt);
    }

    static float Level(string id) => id switch {
        "shotgun" => .77f, "rifle" => .835f, "roar" => .94f, "crash" or "hurt" => .78f,
        "saw" or "poweroff" or "flash" => .7f,
        "click" => .18f, "loot" or "sale" or "upgrade" => .36f,
        "bell" or "dawn" or "win" or "loss" or "horn" => .33f,
        "whisper" or "screech" or "lure" => .51f,
        "pant" or "breath" => .19f, "cloth" => .085f, "owl" => .26f,
        "grass" => .236f, "mud" => .26f, "metal" => .275f, "water" => .394f, "wood" => .217f,
        "notice" => .66f, "bellow" => .82f, "maul" => .79f, "tread" => .63f, "sniff" => .53f,
        "launch" => .77f, "spark" => .63f, "pulse" or "lockon" or "pip" => .36f,
        "stride" => .66f, "snap" => .41f, "thunder" => .32f,
        "arcWood" => .391f,"arcPick" => .434f,"chop" => .73f, "pick" => .639f,"wrench" => .49f, "tap" or "sample" => .55f,
        _ => .51f
    };

    static float Radius(string id) => id switch {
        "shotgun" or "rifle" => 125, "ricochet" => 172, "roar" or "bellow" => 98, "saw" => 84, "thunder" => 190,
        "notice" or "launch" => 64, "tread" or "fell" or "growl" or "stride" or "crash" or "owl" or "poweroff" => 58,
        "sniff" => 30, "pulse" or "lockon" => 12,
        "grass" or "mud" or "metal" or "water" or "wood" => 17,
        "arcWood" or "arcPick" => 15, "chop" or "pick" => 27, _ => 40
    };

    void Emit(string id, V? origin=null, float gain=1,float balance=0)
    {
        if (id=="knock") id="snap";
        if (Silent || !group || string.IsNullOrEmpty(id) || gain<=0) return;
        float range=Radius(id);
        if (origin.HasValue && listener!=null && (listener.p-origin.Value).sqrMagnitude>range*range) return;
        var clip=Next(id);
        if (!clip) return;
        // A low-priority step should never steal the tail of a nearby gunshot.
        int slot=nextVoice;
        for (int i=0;i<voices.Length;i++) {
            int j=(nextVoice+i)%voices.Length;
            if (!voices[j].isPlaying) { slot=j; break; }
            if (voices[j].volume<voices[slot].volume) slot=j;
        }
        var a=voices[slot];
        float level=Mathf.Clamp01(gain*Level(id));
        if (a.isPlaying && a.volume>level) return;
        nextVoice=(slot+1)%voices.Length;
        a.Stop();
        a.clip=clip; a.volume=level;
        bool shot=id is "shotgun" or "rifle";
        blastLevel[slot]=shot?level:0;
        a.panStereo=balance;
        a.pitch=(id=="lure" || id=="dawn" || id=="sale" || id=="win") ? 1 :
            shot?Vary(.967f,1.029f):id is "growl" or "bellow" or "tread" or "maul" ? Vary(.836f,.963f) : Vary(.924f,1.066f);
        a.spatialBlend=origin.HasValue ? 1 : 0;
        if (origin.HasValue) {
            a.minDistance=3; a.maxDistance=range;
            a.transform.position=origin.Value;
        }
        a.Play();
    }

    public static string ToolCue(int tool) => tool switch {
        0=>"chop",4=>"tap",5=>"wrench",6=>"pick",7=>"sample",_=>"click"
    };

    public void At(string id,V position,float volume=1f) => Emit(id,position,volume);

    AudioSource titleSound;
    public void TitleSound(string id,float volume){
        if(Silent)return;
        if(!titleSound)titleSound=Source("Вступление");
        var clip=Next(id);if(clip)titleSound.PlayOneShot(clip,volume*Level(id));
    }
    public void EndTitleSound(){if(titleSound)titleSound.Stop();}
    public void MuteScene(bool muted){
        if(Silent||!group)return;
        foreach(var s in group.GetComponentsInChildren<AudioSource>())s.mute=muted;
    }
    public void HushPilot(){if(intercom&&!Silent)intercom.Stop();}
    void Pilot(string id){
        if(Silent)return;
        var line=Next(id);
        if(!line)return;
        if(intercom.isPlaying){
            if(id=="miraBox"||intercom.clip==line)return;
            if(id=="miraDone"&&intercom.clip.name.StartsWith("mira10"))return;
        }
        intercom.Stop();intercom.clip=line;intercom.Play();
    }
    public bool Echoing;
    public void Play(string id)
    {
        if(id.StartsWith("mira",StringComparison.Ordinal)){Pilot(id);return;}
        if(id=="lure"&&Echoing)return;
        if((id=="notice"||id=="maul")&&world!=null&&world.BearVisible){
            urgency=id=="maul"?2.45f:1.55f;
            if(id=="maul"&&!Startles)Emit("hurt",null,.76f);
            else At(id,world.Heart,Startles?1:.64f);
            return;
        }
        if((id=="stride"||id=="growl")&&world!=null&&world.BearVisible){
            At(id,id=="growl"?world.Heart:world.bear,1.08f);return;
        }
        if (id=="roar" && world!=null) {
            if (roarDelay>0 || world.kills>0) return;
            roarDelay=1.5f; growl=Vary(6,10); urgency=2;
            At(random.Next(5)==0?"roar":"bellow",world.Heart);
            return;
        }
        if (id=="crash" && world!=null && world.BearVisible && listener!=null && listener.Near(world.bear,65)) {
            At(id,world.bear);
            return;
        }
        if (id=="snap" && world!=null && world.BearVisible && listener!=null && (listener.tool==2 || listener.tool==3)) {
            At("ricochet",world.Heart);
            return;
        }

        if (id=="hurt"||id=="screech"||id=="lure") urgency=2.4f;
        if (world!=null && listener!=null && (id=="screech" || id=="splash" || id=="lure")) {
            // Attack tells can arrive between snapshots. Prefer a matching live emitter,
            // falling back to the immediate warning if the client doesn't see it yet.
            int nearest=-1;
            float range=36;
            V point=default;
            for (int i=0;i<N;i++) {
                if (!world.HorrorSound(i,out string clip,out V pos) || clip!=id) continue;
                float d=Contract.Flat(pos-listener.p);
                if (d>=range) continue;
                nearest=i; range=d; point=pos;
            }
            if (nearest>=0) {
                At(id,point);
                call[nearest]=Vary(2.4f,5);
                return;
            }
        }
        Emit(id);
    }

    public static string Ground(V p)=>Footing.Under(p);

    void Workers(int local)
    {
        for (int i=0;i<N;i++) {
            var p=world.crew[i];
            if (p==null || p.Dead) { tracking[i]=false; continue; }
            bool mine=i==local;
            int beat=Contract.WorkStrikes(p.progress,p.tool);
            bool shaft=ToolStroke.Active(p.tool);
            bool swing=shaft&&(p.stroke!=Contract.SwingKind.Rest||p.task>=0&&world.WorkTool(p.task)==p.tool&&!world.Hands(i).Manual);
            float seconds=p.viewStroke>=0?p.viewStroke:p.task>=0?p.progress:p.StrokeTime;
            int arcs=swing?ToolStroke.Count(p.tool,seconds,.329f):0;
            bool seam=p.stroke==Contract.SwingKind.Fragment;
            V? where=mine ? null : p.p+V.up;
            if (tracking[i]) {
                // Step the actual displacement. Pushing against a wall or jumping makes no loop.
                float moved=Contract.Flat(p.p-previous[i]);
                if (moved<4 && p.speed>.12f && p.fall<=0 && p.fall>=-3.1f)
                    stride[i]+=moved;
                bool running=p.speed>.76f;
                if (stride[i]>(running?2.65f:District.Depth(p.p)>.19f?1.46f:2.12f)) {
                    stride[i]=Vary(.025f,.314f);
                    leftSole[i]=!leftSole[i];
                    if (mine || p.Near(listener.p,17)) {
                        float weight=(mine?(running?1f:.79f):.61f)*Vary(.91f,1.061f);
                        Emit(Ground(p.p),mine?null:p.p,weight,!mine?0:leftSole[i]?-.086f:.086f);
                        if(mine&&random.Next(running?4:6)==0)Emit("cloth",null,running?.86f:.59f);
                    }
                }
                if(arcs>0&&(p.task!=lastTask[i]||arcs>lastArc[i]))
                    Emit(p.tool==0?"arcWood":"arcPick",where,mine?1:.72f);
                if (!mine) {
                    if(seam&&!fragment[i])Emit("pick",Contract.VeinPoint,.75f);
                    if (p.task>=0 && (lastTask[i]!=p.task || beat!=lastBeat[i])) {
                        int required=world.WorkTool(p.task);
                        if(required>=0&&!world.Hands(i).Manual&&beat>0)Emit(ToolCue(required),where,.73f);
                        else if(lastTask[i]!=p.task)Emit("cloth",where,.6f);
                    }
                }
                if(p.device&&p.cool>cooldown[i]+.14f){
                    string sound=p.tool==Contract.Prod?"spark":p.tool==Contract.Launcher?"launch":p.phase>0?"lockon":"pulse";
                    Emit(sound,where,mine?1:.79f);
                }
                if(p.device&&p.tool==Contract.Launcher){
                    float age=Contract.DeviceAge(p),before=Contract.FlareCycle-cooldown[i];
                    if(before<.58f&&age>=.58f)Emit("release",where,.65f);
                    if(before<1.23f&&age>=1.23f&&p.rockets>0)Emit("shell",where,.86f);
                    if(before<1.61f&&age>=1.61f)Emit("latch",where,.79f);
                }
                if(p.reload>0&&(p.tool==2||p.tool==3)){
                    float now=p.ReloadAge;
                    float last=reloadAge[i]<=now?reloadAge[i]:-.01f;
                    bool Pass(float t)=>last<t&&now>=t;
                    if(Pass(.06f))Emit("cloth",where,1.67f);
                    if(p.tool==2){
                        for(int k=0;k<p.reloadCount;k++)
                            if(Pass(GunTiming.Reach+GunTiming.Insert*k+GunTiming.Seat-.08f))Emit("shell",where,.94f);
                        if(p.reloadStart==0&&Pass(p.ReloadDuration-.66f))Emit("pump",where,.95f);
                    }else{
                        if(Pass(.372f))Emit("release",where,.82f);
                        if(Pass(.86f))Emit("cloth",where,1.62f);
                        if(Pass(1.34f))Emit("lock",where,.96f);
                        if(Pass(1.833f))Emit("latch",where,.92f);
                    }
                }
            }
            previous[i]=p.p; cooldown[i]=p.cool; reloadAge[i]=p.reload>0?p.ReloadAge:-.01f;
            fragment[i]=seam; lastArc[i]=arcs;lastBeat[i]=beat;lastTask[i]=p.task; tracking[i]=true;
        }
    }

    float Predators(float dt)
    {
        float nearest=100;
        for (int i=0;i<N;i++) {
            if (!world.HorrorSound(i,out string id,out V pos)) { call[i]=0; continue; }
            float distance=Contract.Flat(pos-listener.p);
            nearest=Mathf.Min(nearest,distance);
            call[i]-=dt;
            if (distance<36 && call[i]<=0) {
                if ((id!="lure"||!Echoing)&&(urgency<=0 || id!="lure" && id!="screech" && id!="splash")) At(id,pos,.87f);
                call[i]=Vary(2.24f,5);
            }
        }
        if (!world.BearVisible || world.bearFall>0) { stalking=false; return nearest; }
        float travel=Contract.Flat(world.bear-oldBear);
        if (!stalking) { bearStep=1.5f; growl=Vary(3.2f,7); }
        else if (world.bearPace>0 && travel<8 && world.stun<=0) {
            bearStep-=travel;
            if (bearStep<=0) {
                At(random.Next(4)==0?"stride":"tread",world.bear,world.rushing ? 1.08f : .82f);
                if (random.Next(4)==0) At("snap",world.bear,.73f);
                bearStep=world.rushing ? Vary(3.5f,4.2f) : Vary(2.48f,3.46f);
            }
        }
        sniffDelay-=dt;
        bool listening=world.huntingMode==Contract.HuntingMode.Listening&&world.hunting;
        if(listening&&sniffDelay<=0&&world.stun<=0){
            At("sniff",world.Heart);sniffDelay=Vary(4,7);
        }
        if ((growl-=dt)<=0 && world.departure<=0 && world.stun<=0&&!listening) {
            At("growl",world.Heart,world.rushing ? 1 : .79f);
            growl=Vary(6,13);
        }
        stalking=true;
        oldBear=world.bear;
        return Mathf.Min(nearest,Contract.Flat(oldBear-listener.p));
    }

    void Instruments(float dt){
        pulseDelay-=dt;dialDelay-=dt;
        var p=listener;
        if(!p.Dead&&p.panel==Contract.PanelKind.None&&p.tool==Contract.Finder&&world.LiveField&&!p.device&&p.charge>0){
            float strength=world.Strength(p);
            if(pulseDelay<=0&&strength>.07f){
                Emit("pip",null,.43f+.41f*strength);
                pulseDelay=Mathf.Lerp(1.74f,.235f,strength);
            }
        }
        if(previousPanel==p.panel&&p.panel!=Contract.PanelKind.None){
            if(p.panel==Contract.PanelKind.Radio&&p.dial!=lastDial){
                if(world.Reception(p)>=.999f)Emit("lockon");
                else if(dialDelay<=0){Emit("dial",null,.62f);dialDelay=.086f;}
            }else if(p.panel==Contract.PanelKind.Power&&p.fuses!=lastFuses)
                Emit(p.fuses==7?"lockon":"fuse");
            else if(p.panel==Contract.PanelKind.Pressure&&Mathf.Abs(lastPressure-p.pressure)>5)
                Emit("fuse",null,.59f);
        }
        lastDial=p.dial;lastFuses=p.fuses;lastPressure=Mathf.RoundToInt(p.pressure);previousPanel=p.panel;
    }

    public void Field(Contract game,int local,float dt)
    {
        if (world!=game) {
            Array.Clear(tracking,0,N); Array.Clear(stride,0,N);
            Array.Clear(call,0,N); stalking=false; breath=roarDelay=sniffDelay=pulseDelay=0;
            previousPanel=Contract.PanelKind.None;
        }
        world=game;
        listener=world.crew[local];
        if (!world.live || listener==null) return;
        fieldUpdated=true;
        Workers(local);Instruments(dt);
        float distance=Predators(dt);
        pressure=Mathf.MoveTowards(pressure,Mathf.Max(urgency>0 ? .98f : 0,Mathf.InverseLerp(30,8,distance)),dt*1.7f);
        bool spent=listener.stamina<22;
        breath-=dt;
        if (breath<=0 && !listener.Dead && (spent || pressure>.74f)) {
            Emit(spent?"pant":"breath",null,spent ? 1.1f : .82f);
            breath=spent ? Vary(3.2f,4.6f) : Vary(6,11);
        }
    }

    public static float ShotEnvelope(float age)=>Mathf.SmoothStep(1f,.33f,Mathf.InverseLerp(.163f,.823f,age));
    public void Weather(float dt,float wet,float wading) => wetness=Mathf.Clamp01(wet);

    public void Tick(float dt,float night,float speed,float bearDistance,float generatorDistance,bool powered)
    {
        if (!group || dt<=0) return;
        dt=Mathf.Min(dt,.25f);
        night=Mathf.Clamp01(night);
        roarDelay-=dt;
        urgency-=dt;
        if (!fieldUpdated) {
            listener=null; world=null;
            pressure=Mathf.MoveTowards(pressure,0,dt);
        }
        fieldUpdated=false;
        // The recordings include more than two seconds of reverberation.
        // Taper their tails so a follow-up shot never hides the pump or a growl.
        if(!Silent)for(int j=0;j<voices.Length;j++){
            if(blastLevel[j]<=0)continue;
            var a=voices[j];
            if(!a.isPlaying){blastLevel[j]=0;continue;}
            a.volume=blastLevel[j]*ShotEnvelope(a.time);
        }
        // Leave space for the attack cue. Never try to mask a nearby saw or a running motor.
        float bed=(listener==null ? .51f : 1)*(1-.83f*pressure);
        if(world!=null&&world.Airborne)bed*=.19f;
        if(!Silent&&intercom.isPlaying)bed*=.53f;
        Fade(day,.121f*(1-night)*bed*(1-.64f*wetness),dt,.16f);
        Fade(nightForest,.094f*night*bed*(1-.54f*wetness),dt,.16f);
        Fade(rain,.14f*wetness*bed,dt,.13f);
        bool motor=world!=null&&world.mill.power;
        bool cutting=world!=null&&(world.sawTime>0||motor&&world.mill.gear==world.MillTarget);
        if(!Silent&&blade)blade.pitch=motor?.78f+world.mill.gear*.12f:1;
        Machine(engine,powered ? .179f : 0,dt);
        Machine(blade,cutting?.35f:motor?.26f:0,dt);
        Machine(rip,cutting ? .62f : 0,dt);
        bool lowering=world!=null&&world.pit.moving;
        if(!Silent&&winding&&lowering)winding.pitch=.56f+.28f*Mathf.Sin(world.pit.travel*Mathf.PI);
        if(!Silent&&crane)crane.pitch=world!=null&&world.tide.Stage==1?.68f:1.28f;
        Machine(crane,world!=null&&world.tide.running?.264f:0,dt);
        Machine(winding,lowering?.327f:0,dt);
        Machine(falls,.21f,dt);
        Machine(creek,.157f,dt);
        Machine(station,world!=null && world.stations[4]==2 ? .154f : 0,dt);
        Machine(radio,world!=null && world.stations[3]==2 ? .091f : 0,dt);
        if (listener==null || world.Airborne || pressure>.38f) return;
        if (night>.53f && (owl-=dt)<=0) {
            At("owl",listener.p+new V(Vary(-21,21),8,Vary(-18,18)));
            owl=Vary(23,51);
        }
        if (wetness>.53f && (thunder-=dt)<=0) {
            At("thunder",listener.p+new V(Vary(-55,55),28,Vary(-45,45)));
            thunder=Vary(34,68);
        }
    }

    public void Dispose()
    {
        if (!group) return;
        if (Application.isPlaying) UnityEngine.Object.Destroy(group.gameObject);
        else UnityEngine.Object.DestroyImmediate(group.gameObject);
    }
}
