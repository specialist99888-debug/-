using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using Op=Contract.ActionId;

public sealed partial class Shift
{
    SeverCabinet fieldSet;
    float setPress=-1;
    SeverFM lastSet;
    uint displayedTune;
    float setPulse;
    int setDial;
    bool turnVolume;
    int seenHolder=-1;
    bool SetInputs(int select,float wheel){
        var fm=game.fm;
        bool held=game.Tunes(local),take=Input.GetKeyDown(KeyCode.E);
        if(!held){
            setPress=-1;
            if(take&&(game.CanAcceptSet(local)||game.SeesSet(local))){Submit(Op.TakeFM);return true;}
            if(Input.GetKeyDown(KeyCode.R)&&game.SeesSet(local)){Submit(Op.PowerFM);return true;}
            return false;
        }
        Op op=Op.None;
        // The map and focus changes can swallow KeyUp. Never queue a throw.
        if(setPress>=0&&!Input.GetKey(KeyCode.G)&&!Input.GetKeyUp(KeyCode.G))setPress=-1;
        if(Input.GetKeyDown(KeyCode.G))setPress=Time.unscaledTime;
        if(Input.GetKeyUp(KeyCode.G)&&setPress>=0){
            op=Time.unscaledTime-setPress>.32f?Op.ThrowFM:Op.PlaceFM;
            setPress=-1;
        }else if(select>=0){Submit(Op.None,select);setPress=-1;return true;}
        else if(Time.frameCount>ignoreClick&&Input.GetMouseButtonDown(0))op=Op.PowerFM;
        else if(Time.frameCount>ignoreClick&&Input.GetMouseButtonDown(1))op=Op.VolumeFM;
        else if(take)op=Op.OfferFM;
        else if(Input.GetKeyDown(KeyCode.R))op=Op.SeekFM;
        else if(wheel!=0)op=wheel>0?Op.UpFM:Op.DownFM;
        else if(Input.GetKeyDown(KeyCode.Space))op=Op.Jump;
        else if(Input.GetKeyDown(KeyCode.Q))op=Op.SignalPing;
        else if(Input.GetKeyDown(KeyCode.F))op=Op.Lamp;
        else if(Input.GetKeyDown(KeyCode.X))op=Op.Flash;
        else if(Input.GetKeyDown(KeyCode.Z)||Input.GetMouseButtonDown(2))op=Op.CallCrew;
        Submit(op);return true;
    }
    void ShowSet(bool title,float t,float dt){
        if(fieldSet==null)return;
        var model=fieldSet.root;
        SeverFM fm=title?null:game.fm;
        if(fm==null||game.Airborne){
            Active(model,false);seenHolder=-1;lastSet=null;setPress=-1;return;
        }
        bool here=lastSet==fm;
        if(!here){seenHolder=-1;setPulse=0;displayedTune=fm.serial;lastSet=fm;}
        else if(client&&fm.started&&game.live)fm.air+=dt;
        if(displayedTune!=fm.serial){
            if(seenHolder==local&&fm.owner==local&&fm.offer<0){
                // The left knob is a combined power switch and volume pot.
                turnVolume=setDial==fm.dial;
                setPulse=1;
            }
            displayedTune=fm.serial;
        }
        setDial=fm.dial;
        setPulse=Mathf.MoveTowards(setPulse,0,dt*2.85f);
        if(mode!=ScreenMode.Play||fm.owner!=local)setPress=-1;
        var p=fm.owner>=0?game.crew[fm.owner]:null;
        V anchor=p==null?fm.point:p.p;
        bool visible=fm.owner!=local&&(fm.owner<0||p!=null&&!p.Dead)&&
            (anchor-eye.transform.position).sqrMagnitude<68*68;
        bool slide=visible&&here&&model.gameObject.activeSelf&&seenHolder==fm.owner;
        seenHolder=fm.owner;
        Active(model,visible);
        if(!visible)return;
        V point=fm.point;
        Q rotation=Q.FromToRotation(V.up,fm.normal)*Q.Euler(0,fm.yaw,0);
        if(p!=null){
            Transform holder=workers[fm.owner].root;
            float reach=fm.offer>=0?.16f:0;
            point=holder.TransformPoint(new V(.02f,1.022f+.011f*Mathf.Sin(3*t)+reach,.41f+reach));
            rotation=holder.rotation*Q.Euler(-14,0,0);
            workers[fm.owner].CaseGrip(point+rotation*new V(-.19f,-.028f,0),point+rotation*new V(.19f,-.028f,0));
        }else{
            if(fm.pose==SeverFM.Position.Float){
                point.y+=.018f*Mathf.Sin(t*2.7f);
                rotation*=Q.Euler(4*Mathf.Sin(t*2.5f),0,3*Mathf.Cos(t*3));
            }
            if(fm.Flying)rotation*=Q.Euler(0,0,Mathf.Clamp(fm.velocity.y*1.6f,-13,13));
        }
        if(slide&&client&&(model.position-point).sqrMagnitude<3&&p==null){
            float blend=1-Mathf.Exp(-dt*29);
            point=V.Lerp(model.position,point,blend);rotation=Q.Slerp(model.rotation,rotation,blend);
        }
        model.SetPositionAndRotation(point,rotation);fieldSet.Readout(fm,t);
    }
    bool SetHint(ref string hint,ref string extra){
        if(game.Tunes(local)){
            int friend=game.OfferTarget(local);
            if(friend>=0)hint=(game.fm.offer==friend?"Предложено    ":"E   Передать    ")+game.crew[friend].name;
            return true;
        }
        if(game.CanAcceptSet(local)){
            hint="E   Принять приёмник";
            extra="Передаёт   "+game.crew[game.fm.owner].name;
            return true;
        }
        if(!game.SeesSet(local))return false;
        var fm=game.fm;
        hint="E   Взять приёмник     /     "+(fm.power?fm.Station:"СЕВЕР 17");
        extra=fm.power?"R   Выключить      "+fm.FrequencyLabel+" МГц     /     Громкость "+fm.level+" из 3":
            "R   Включить на месте      /      Медведь слышит музыку";
        return true;
    }
    void SetHud(){
        var fm=game.fm;var ink=drawField.ink;
        float x=W-416,y=H-162;
        Plaque(x,y,392,138,glass,9);
        float reception=game.Reception();
        var shade=fm.power?reception>.53f?ice:ember:chalk;
        ink.Box(x+13,y+12,38,38,soot,6);
        for(int j=0;j<4;j++)ink.Bar(x+20+7*j,y+36-j*5,4,7+j*5,
            fm.power&&reception>j*.22f?shade:edge,1);
        Label(x+62,y+7,157,31,fm.Station,23,shade,0,true);
        Label(x+208,y+9,105,24,fm.FrequencyLabel+" МГц",17,vellum,2,true);
        for(int i=0;i<3;i++)ink.Bar(x+328+17*i,y+15,13,11,i<fm.level&&fm.power?ember:strip,2);
        var track=fm.Programme(out float seconds);
        string now=!fm.power?"ЛКМ    Включить":reception<.13f?"R    Найти станцию":track.title;
        Label(x+62,y+31,316,26,now,17,vellum);
        for(int j=0;j<=60;j++){
            float pos=x+15+j*6;
            ink.Bar(pos,y+60,1.5f,j%5==0?11:5,edge,.4f);
        }
        ink.Bar(x+22,y+60,3,11,ice,1);ink.Bar(x+279,y+60,3,11,ice,1);
        ink.Bar(x+14+(fm.dial-SeverFM.Low)*1.8f,y+56,4,18,ember,1);
        if(setPress>=0){
            bool toss=Time.unscaledTime-setPress>.32f;
            Label(x+17,y+75,359,32,toss?"Отпустите G, чтобы бросить":"Отпустите G, чтобы поставить",18,ember,1,true);
            ink.Bar(x+18,y+112,356*Mathf.Clamp01((Time.unscaledTime-setPress)/.32f),6,toss?ember:ice,3);
        }else{
            Label(x+14,y+78,368,24,"ЛКМ   Питание      ПКМ   Громкость      R   Поиск",16,vellum,1);
            Label(x+14,y+104,368,23,"Колесо   Частота     G   Поставить     Зажать G   Бросить",14,chalk,1);
        }
    }
}
