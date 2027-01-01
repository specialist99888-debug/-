using UnityEngine;
using End=Contract.Result;
using K=Contract.Tackle;
using Op=Contract.ActionId;
using V=UnityEngine.Vector3;

public sealed partial class Shift
{
    // G only enters a local placement preview. Serialized input contains
    // the requested action, never a trusted placement point or a price.
    bool settingTrap;
    K menuTrap;
    bool manualShelf;
    readonly TrapArt[] installed=new TrapArt[Contract.DeviceSlots];
    readonly TrapArt[] blueprint=new TrapArt[3];
    readonly Transform[] surveyFlags=new Transform[2];
    bool TrapFocus=>game!=null&&game.ForestEnabled&&game.state==End.Live&&!game.Airborne&&me!=null&&!me.Dead&&
        me.task<0&&!game.Carrying(local)&&!game.Tunes(local)&&!game.RecoveryNear(me)&&!game.CanReachCase(local)&&
        !CargoPrompt()&&game.courier!=local&&!game.Dragged(local)&&!game.Knocked(local);
    K ShelfSelection(){
        K aimed=game.TrapChoice(me);
        if(aimed==K.Empty){manualShelf=false;menuTrap=K.Empty;}
        else if(!manualShelf||menuTrap==K.Empty)menuTrap=aimed;
        return menuTrap;
    }
    void StowPreview(){
        settingTrap=manualShelf=false;menuTrap=K.Empty;
    }
    bool GearInputs(int select,float wheel){
        bool g=Input.GetKeyDown(KeyCode.G),e=Input.GetKeyDown(KeyCode.E),r=Input.GetKeyDown(KeyCode.R);
        if(!settingTrap&&!g&&!r&&!e&&wheel==0)return false;
        if(!TrapFocus){StowPreview();return false;}
        var pocket=game.Pocket(local);
        if(settingTrap){
            if(pocket==K.Empty||select>=0||Input.GetKeyDown(KeyCode.X)||Input.GetKeyDown(KeyCode.H)||
                Input.GetKeyDown(KeyCode.B)||Input.GetKeyDown(KeyCode.Tab)){
                settingTrap=false;return false;
            }
            if(g||Input.GetMouseButtonDown(1)){
                settingTrap=false;Submit();return true;
            }
            if(e||Time.frameCount>ignoreClick&&Input.GetMouseButtonDown(0)){
                string error=game.Stakeout(local,out _,out _,yaw,pitch);
                if(error!=""){Feedback(error,"");Submit();return true;}
                Submit(Op.SetTrap);settingTrap=false;return true;
            }
            Submit(Input.GetKeyDown(KeyCode.Space)?Op.Jump:Input.GetKeyDown(KeyCode.F)?Op.Lamp:Op.None);return true;
        }
        if(me.ThroughScope)return false;
        if(game.AtRecorder(me)){
            if(e){Submit(Op.RecordTape);return true;}
            if(g||r){Submit();return true;}
            return false;
        }
        K shelf=ShelfSelection();
        if(shelf!=K.Empty){
            if(wheel!=0){
                manualShelf=true;
                menuTrap=(K)(1+((int)shelf+2+(wheel<0?1:2))%3);
                Submit();return true;
            }
            if(e||r||g){
                Op op=g?Op.ReturnTrap:(Op)((r?(int)Op.MakeBrake:(int)Op.FetchBrake)+(int)shelf-1);
                Submit(op);return true;
            }
        }
        if(e||r){
            var ready=game.FindDevice(me);
            if(ready!=null&&(r||ready.kind!=K.Brake)){
                Submit(r?Op.TakeTrap:Op.WakeTrap);return true;
            }
        }
        int side=Contract.GateAt(me.p);
        if(g&&pocket!=K.Empty&&(side<0||game.gates[side]==0)&&!game.TakesAlt(me)){
            settingTrap=true;Submit();return true;
        }
        return false;
    }
    static Transform InstallFlag(Transform parent,bool valid){
        var g=new Geo();
        string paint=valid?"!69e4bc":"!fd633e";
        for(int i=0;i<8;i++){
            Quaternion basis=Quaternion.Euler(0,45*i,0);
            g.Box(basis*new V(0,.045f,.579f),new V(.305f,.021f,.034f),paint,basis);
            g.Rod(basis*new V(0,.021f,.604f),basis*new V(0,.144f,.604f),.021f,.008f,paint,5);
        }
        if(!valid)for(int j=-1;j<=1;j+=2)g.Box(new V(0,.12f,0),new V(.076f,.027f,.98f),paint,Quaternion.Euler(0,j*45,0));
        return g.Make(parent,"Место установки");
    }
    void ShowTraps(bool title,float stamp){
        bool active=!title&&game.ForestEnabled&&!game.Airborne&&game.state==End.Live;
        if(settingTrap&&(!active||!locked||game.Pocket(local)==K.Empty||!TrapFocus))settingTrap=false;
        for(int i=0;i<installed.Length;i++){
            var model=installed[i];
            var d=active?game.woods.devices[i]:null;
            if(d==null||!d.Placed||(d.point-eye.transform.position).sqrMagnitude>106*106){model?.Show(false);continue;}
            if(model==null||model.kind!=d.kind){
                if(model!=null)RemoveRig(model.root);
                model=installed[i]=new TrapArt(transform,d.kind);
            }
            model.PlaceAt(d.point,d.bearing,d.warm,d.active,stamp,true,true,d.origin);
        }
        int index=settingTrap?(int)game.Pocket(local)-1:-1;
        for(int i=0;i<3;i++)if(i!=index)blueprint[i]?.Show(false);
        if(index<0){foreach(var flag in surveyFlags)if(flag)Active(flag,false);return;}
        string problem=game.Stakeout(local,out V point,out float angle,yaw,pitch);
        bool valid=problem=="";
        if(blueprint[index]==null){
            var art=blueprint[index]=new TrapArt(transform,(K)(index+1));
            foreach(var r in art.root.GetComponentsInChildren<Renderer>(true))r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        blueprint[index].PlaceAt(point,angle,0,0,stamp,valid);
        for(int i=0;i<2;i++){
            if(!surveyFlags[i])surveyFlags[i]=InstallFlag(transform,i==1);
            Active(surveyFlags[i],valid==(i==1));
            surveyFlags[i].SetPositionAndRotation(point,TrapArt.GroundFrame(point,angle));
        }
    }
    static void RemoveRig(Transform root){
        if(!root)return;
        Active(root,false);
        foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))Destroy(f.sharedMesh);
        Destroy(root.gameObject);
    }
    void FreeTraps(){
        foreach(var art in installed)if(art!=null)RemoveRig(art.root);
        foreach(var art in blueprint)if(art!=null)RemoveRig(art.root);
        foreach(var flag in surveyFlags)RemoveRig(flag);
    }
    bool RangerHint(ref string hint,ref string extra){
        if(!TrapFocus)return false;
        K pocket=game.Pocket(local);
        if(settingTrap&&pocket!=K.Empty){
            string reason=game.Stakeout(local,out _,out _,yaw,pitch);
            hint=reason==""?"E   Поставить   /   "+Contract.TrapName(pocket):reason;
            if(me.actionTime>0||me.cool>0||me.reload>0||me.cycling){
                hint="Дождитесь конца действия";
                extra="Затем E   Поставить    /    G   Отмена";return true;
            }
            extra=reason==""?"Повернитесь для выбора направления    G   Отмена":"Переместитесь или повернитесь    G   Отмена";
            return true;
        }
        if(game.AtRecorder(me)){TapeHint(ref hint,ref extra);return true;}
        K shelf=ShelfSelection();
        if(shelf!=K.Empty){
            int stock=game.woods.kits[(int)shelf];
            int wood=Contract.TrapTimber(shelf),steel=Contract.TrapParts(shelf);
            string price=(wood>0?wood+" дос.":"")+(wood>0&&steel>0?" + ":"")+(steel>0?steel+" дет.":"");
            string label=Contract.TrapName(shelf)+"   ×"+stock;
            hint=shelf==pocket?"G   Вернуть    /    "+label:stock>0?"E   "+(pocket==K.Empty?"Взять":"Обменять")+"    /    "+label:"R   Собрать    /    "+label;
            extra="Колесо   Выбор     R   Собрать   "+price+(pocket!=K.Empty&&pocket!=shelf?"    G   Вернуть":"");
            return true;
        }
        var device=game.FindDevice(me);
        if(device==null)return false;
        hint=device.warm>0?Contract.TrapName(device.kind)+"   /   Взводится":device.kind==K.Brake?
            "Трос    /    Сработает при контакте":"E   "+(device.kind==K.Beacon?"Дать вспышку":"Завести трещотку");
        extra=pocket==K.Empty?"R   Забрать с собой":"Подсумок занят";
        return true;
    }
    void RangerLabels(float mx,float my,bool combat){
        if(!game.ForestEnabled||game.state!=End.Live||game.Airborne||me.Dead||me.ThroughScope||game.Tunes(local))return;
        if(game.AtRanger(me)&&TrapFocus){
            bool tape=game.AtRecorder(me);
            K part=ShelfSelection();
            float x=mx-253,y=108;
            if(drawField==null)return;
            Plaque(x,y,506,75,soot,7);
            drawField.ink.Bar(x+17,y+34,211,4,strip,2);
            if(game.Rage>0)drawField.ink.Bar(x+17,y+34,2.11f*game.Rage,4,game.Rage>=55?poppy:ember,2);
            Label(x+14,y+3,238,32,"ЯРОСТЬ   "+game.Rage+" / 100",18,game.Rage>=55?Coral:Gold,0,true);
            Label(x+235,y+4,252,31,"Доски  "+game.boards+"     Детали  "+game.steel,16,Snow,2);
            string use=tape?"НА ЖИВЦА    /    Охраняйте дизель во время записи":Contract.TrapUse(part);
            Label(x+12,y+36,482,32,use,17,Teal,1);
            V q=eye.WorldToViewportPoint(tape?Contract.Recorder:Contract.RackPoint(part)+new V(.463f,.181f,0));
            if(q.z>.1f&&q.x>.08f&&q.x<.92f&&q.y>.17f&&q.y<.85f){
                float sx=q.x*W,sy=(1-q.y)*H;
                for(int s=-1;s<=1;s+=2){
                    RectFill(sx+s*48-1,sy-19,3,38,Gold,1);
                    for(int j=-1;j<=1;j+=2)RectFill(sx+(s==1?34:-48),sy+18*j-1,15,3,Gold,1);
                }
            }
        }else if(!settingTrap&&game.Pocket(local)!=K.Empty&&!game.Carrying(local)&&me.task<0&&drawField!=null){
            bool status=(me.tool==2||me.tool==3)&&(me.reload>0||me.Loaded==0);
            float left=W-(status?565:259),y=H-189;
            int side=Contract.GateAt(me.p);
            string key=side>=0&&game.gates[side]>0||game.TakesAlt(me)?"ОТОЙДИТЕ":Contract.InCamp(me)?"ЗА ОГРАДУ":"G    УСТАНОВИТЬ";
            Plaque(left,y,234,32,glass,5);Label(left+6,y+1,103,30,Contract.TrapName(game.Pocket(local)),15,Snow,1);
            Label(left+112,y+1,116,30,key,13,Gold,1,true);
        }else if(!combat&&!game.hunting&&game.day==1&&game.time<59&&me.Near(Contract.Ranger,12)&&!me.Near(Contract.Ranger,3.2f))
            TagAt(Contract.Ranger+up*2.9f,"ЛОВУШКИ",Teal,128);
    }
}
