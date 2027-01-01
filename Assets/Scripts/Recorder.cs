using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Contract
{
    // One company field recorder. Every state belongs to this flight.
    // Only the living crew may consent, only the server stamps a tape.
    public const float SpoolTime=16, RecordingRange=30, RecorderFuel=12, RecordingWindow=52;
    public const float PollTime=22, Dropout=6;
    public static V Recorder=>Ranger+new V(.01f,2.067f,-1.187f);
    public sealed class Spool
    {
        public int day,consent,value;
        public float ballot,track,lost;
        public bool live,roar;
        public bool Busy=>live||ballot>0;
        public bool Signed(int id)=>(uint)id<Limit&&(consent&(1<<id))!=0;
        public int Votes{
            get{int n=0;for(int i=0;i<Limit;i++)if(Signed(i))n++;return n;}
        }
        public void Close(){consent=0;ballot=0;}
        public void Remove(int slot){
            consent&=~(1<<slot);if(consent==0)Close();
        }
        public void Reset(){Close();track=lost=0;day=value=0;live=roar=false;}
        public void Write(BinaryWriter w,bool save){
            w.Write((byte)day);w.Write((ushort)value);w.Write(live);w.Write(roar);
            w.Write(track);w.Write(lost);
            // Connection slots are reassigned on loading a campaign. Never
            // restore a vote to another player after a shutdown.
            if(!save){w.Write((byte)consent);w.Write(ballot);}
        }
        public void Read(BinaryReader r,bool save){
            Reset();day=r.ReadByte();value=r.ReadUInt16();live=r.ReadBoolean();roar=r.ReadBoolean();
            track=ForestNumber(r,SpoolTime);lost=ForestNumber(r,Dropout);
            if(!save){consent=r.ReadByte();ballot=ForestNumber(r,PollTime);}
            if(day>DaysPerQuota||value>685||consent>=1<<Limit||(consent==0)!=(ballot==0)||
                live&&(day==0||value!=0||ballot!=0)||value!=0&&(day==0||!roar||track<SpoolTime))
                throw new InvalidDataException("Запись у поста");
        }
    }

    public Spool FieldTape=>woods.tape;
    public bool Recording=>ForestEnabled&&FieldTape.live;
    public bool HeardAtPost=>TrailHunt&&hunting&&Flat(bear-Recorder)<=RecordingRange;
    public int TapePay=>330+40*day+Mathf.Min(4,peak-1)*25+Rage/2;

    public bool AtRecorder(Crew p){
        if(!AtRanger(p))return false;
        V a=p.Aim,eye=AtEyes(p);
        if(a.x<=.18f)return false;
        V hit=eye+a*((Recorder.x-eye.x)/a.x);
        return Mathf.Abs(hit.z-Recorder.z)<.614f&&Mathf.Abs(hit.y-Recorder.y)<.395f;
    }
    public string RecorderBlock(){
        if(!ForestEnabled||state!=Result.Live||Airborne||gathering)return "Пост закрыт";
        if(FieldTape.live)return "Идёт запись";
        if(FieldTape.value>0)return "Запись готова";
        if(FieldTape.day==day)return "Одна запись за смену";
        if(kills>0)return "Хозяин повержен";
        if(time<5)return "Подождите у стойки";
        if(night||time>Dusk-100)return "Доступно днём до сумерек";
        if(Warning||BearVisible)return "Дождитесь конца погони";
        if(broken)return "Сначала почините дизель";
        if(fuel<=RecorderFuel)return "Долейте топливо   /   Для запуска нужно больше 12";
        return "";
    }
    void CollectTape(int id,Crew p){
        for(int k=Slots;k<crates.Length;k++){
            var b=crates[k];if(b.value!=0)continue;
            b.Clear();b.kind=PackageKind.Survey;b.value=FieldTape.value;
            TakeBale(id,b);
            if(b.lead!=id){b.Clear();return;}
            AtWood(ForestCue.Fold,Recorder);
            FieldTape.value=0;woodsDirty=true;
            Tell(id,"Радиокейс с записью   /   Кладите под навес","");
            return;
        }
        Tell(id,"Сначала освободите место для находок");
    }
    void RecordAction(int id,Crew p){
        if(!AtRecorder(p))return;
        if(FieldTape.value>0){CollectTape(id,p);return;}
        string why=RecorderBlock();
        if(why!=""){Tell(id,why,"");return;}
        var a=FieldTape;
        PruneBallot();
        if(a.Signed(id)&&Majority>1){
            a.Remove(id);woodsDirty=true;
            Tell(id,"Вы отозвали голос","");return;
        }
        if(a.Signed(id)&&PollTime-a.ballot<.62f)return;
        PlayHands(p,Gesture.Press);
        AtWood(ForestCue.Press,Recorder);woodsDirty=true;ClearRest();
        // Solo takes two deliberate presses. A crew needs separate votes
        // at the actual switch and cannot start by simply losing a member.
        if(!a.Signed(id)){
            if(a.consent==0)a.ballot=PollTime;
            a.consent|=1<<id;
            if(Majority==1){Tell(id,"Ещё раз E   /   Вызвать Хозяина","");return;}
            if(a.Votes<Majority){
                News("На живца   /   Голосуйте у поста егеря   "+a.Votes+" / "+Majority,"click");return;
            }
        }
        if(a.Votes<Majority)return;
        a.Close();a.day=day;a.live=true;a.roar=false;a.track=a.lost=0;
        fuel-=RecorderFuel;prey=id;warning=TrailWarning;
        AtWood(ForestCue.Toll,Ranger+V.up*3.1f);
        News("На живца   /   Хозяин услышал колокол","click");
    }
    void PruneBallot(){
        var a=FieldTape;
        int previous=a.consent;
        for(int i=0;i<Limit;i++)
            if(a.Signed(i)&&(crew[i]==null||crew[i].Dead||!InCamp(crew[i])))a.Remove(i);
        if(a.consent!=previous)woodsDirty=true;
    }
    void RecordingFailed(string reason){
        FieldTape.live=false;FieldTape.lost=0;woodsDirty=true;
        if(dayVisit>0)dayVisit=Mathf.Min(dayVisit,6.6f);
        Tell(-1,"На живца   /   "+reason,"");
        News("Плёнка испорчена   /   "+reason,"poweroff");
    }
    bool HearingGuard(){
        for(int i=0;i<Limit;i++)if(crew[i]!=null&&!crew[i].Dead&&Flat(crew[i].p-Recorder)<=34)return true;
        return false;
    }
    void RecorderStep(float dt){
        if(!ForestEnabled)return;
        var a=FieldTape;
        if(a.ballot>0){
            PruneBallot();
            if((a.ballot-=dt)<=0||RecorderBlock()!=""){a.Close();woodsDirty=true;}
        }
        if(!a.live)return;
        if(state!=Result.Live||a.day!=day||night||(!TrailHunt&&!Warning)||kills>0){
            RecordingFailed("Сигнал потерян");return;
        }
        if(broken){RecordingFailed("Дизель разбит");return;}
        bool guard=HearingGuard();
        if(!guard||!powered){
            a.lost+=dt;
            if(a.lost>=Dropout)RecordingFailed(guard?"Нет питания":"Пост оставлен");
            return;
        }
        a.lost=0;
        if(!HeardAtPost)return;
        a.track=Mathf.Min(SpoolTime,a.track+dt);
        if(!a.roar||a.track<SpoolTime)return;
        a.value=TapePay;a.live=false;woodsDirty=true;
        dayVisit=Mathf.Min(dayVisit,5.75f);
        AtWood(ForestCue.Needle,Recorder);
        News("Готово   /   Заберите запись на посту за "+a.value+" кр.","bell");
    }
    // He roars at the bell even when every worker is behind cover. The
    // ordinary howl wind-up still applies. Blinding him interrupts the take.
    bool AnswerBell(){
        if(!Recording||FieldTape.roar||FieldTape.track<3||!HeardAtPost||rest>0||breach>0||feint>0)return false;
        face=FlatDir(Recorder-bear);stalk=0;assault=-1;
        lastWasHowl=true;specials++;threat=Threat.Howl;brace=HowlWindup;
        specialDelay=Cooldown;nextCharge=brace+3.45f;
        AtWood(ForestCue.Snort,bear+V.up*3);
        ResetPath();return true;
    }
}
