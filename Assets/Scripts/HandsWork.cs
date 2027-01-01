using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using UnityEngine;
using Job=Contract.Gesture;
using Item=HandProps.Item;

public sealed partial class HandArt
{
    readonly Transform[] goods=new Transform[(int)Item.Count],fill=new Transform[2];
    bool showingHands;
    Item heldItem=Item.Count;
    readonly static V Y=V.up;
    SeverCabinet carriedSet;
    float setRaise,setTurn,setWind,setReach,turnAngle;
    bool volumeKnob;
    public void Receiver(SeverFM fm,float time,float dt,float pulse,bool volume,float wind){
        bool show=fm!=null;
        if(carriedSet.root.gameObject.activeSelf!=show)carriedSet.root.gameObject.SetActive(show);
        setRaise=show?Mathf.MoveTowards(setRaise,1,dt*4.74f):0;
        if(!show){setReach=0;return;}
        volumeKnob=volume;
        setReach=Mathf.MoveTowards(setReach,fm.offer>=0?1:0,dt*5);
        setTurn=Interval(0,.35f,.64f,1,pulse);
        turnAngle=Mathf.Lerp(56,35,Smooth(.3f,.72f,pulse));setWind=wind;
        carriedSet.Readout(fm,time);
    }
    void MakeWork(){
        carriedSet=new SeverCabinet(root);
        for(int i=0;i<goods.Length;i++)goods[i]=HandProps.Create(root,(Item)i);
        dressing=new Dressing(root,goods[(int)Item.Gauze].GetComponent<MeshRenderer>().sharedMaterial);
        for(int i=0;i<2;i++){
            var g=new Geo();
            float r=i==0?.0488f:.0348f;
            g.Rod(V.zero,Y*(i==0?.093f:.109f),r,r,i==0?"!12c3a9":"!98c432",12);
            fill[i]=g.Make(tools[i==0?4:7],"Уровень колбы");
            fill[i].localPosition=i==0?new V(-.101f,.111f,0):new V(.093f,.115f,0);
        }
    }

    void Prop(Item which,V p=default,Q rotation=default,float scale=1){
        if(heldItem!=which){
            if(heldItem!=Item.Count)goods[(int)heldItem].gameObject.SetActive(false);
            if(which!=Item.Count)goods[(int)which].gameObject.SetActive(true);
            heldItem=which;
        }
        if(which==Item.Count)return;
        var model=goods[(int)which];
        model.localScale=V.one*scale;
        model.localPosition=p;
        model.localRotation=rotation==default?Q.identity:rotation;
    }

    V? viewGoal;
    V targetInCamera;
    V ProjectPoint(V anchor,float depth){
        var delta=targetInCamera+root.parent.InverseTransformVector(anchor);
        return new V(Mathf.Clamp(delta.x/Mathf.Max(.12f,delta.z),-.76f,.76f),
            Mathf.Clamp(delta.y/Mathf.Max(.12f,delta.z),-.54f,.54f),1)*depth;
    }
    public void Focus(V? point){
        viewGoal=null;
        if(!point.HasValue)return;
        V offset=root.parent.InverseTransformPoint(point.Value);
        if(offset.z<=.043f)return;
        targetInCamera=offset;
        V target=offset/offset.z;
        viewGoal=new V(Mathf.Clamp(target.x,-.54f,.56f),Mathf.Clamp(target.y,-.32f,.34f),1);
    }
    void UseTool(int slot,float beat,Contract.HandPose motion){
        if(slot==4||slot==7){
            int n=slot==4?0:1;
            fill[n].localScale=new V(1,motion.working?.09f+motion.phase*.9f:.096f,1);
        }
        if(!motion.working)return;
        if(slot!=4&&slot!=5&&slot!=7)return;
        float reach=Interval(0,.17f,.91f,1,motion.phase);
        float swing=slot==4?0:slot==5?beat*43-18:beat*4;
        Q aim=Q.AngleAxis(swing,Z)*Q.Euler(slot==5?31:slot==4?19:28,slot==5?17:slot==4?31:-9,slot==4?-11:slot==7?-18:-21);
        var tool=tools[slot];
        V rest=wrists.localPosition+wrists.localRotation*tool.localPosition;
        V target=new V(-.016f,-.027f,.799f+(slot==5?.006f:.029f)*beat);
        if(viewGoal.HasValue)target=target.z*viewGoal.Value;
        V wrist=target-aim*tips[slot];
        Q q=Q.Slerp(wrists.localRotation*tool.localRotation,aim,reach);
        wrists.localRotation=q*Q.Inverse(tool.localRotation);
        wrists.localPosition=V.Lerp(rest,wrist,reach)-wrists.localRotation*tool.localPosition;
        if(slot==5)return;
        V brace=slot==4?new V(-.143f,.09f,-.016f):new V(-.058f,.172f,-.007f);
        V hand=InView(tool.TransformPoint(brace));
        left.Hold(V.Lerp(new V(-.37f,-.61f,.274f),hand,reach),q*Q.Euler(-14,62,-93),.55f+beat*.08f,.77f);
    }

    void ActHands(float time,float pace,Contract.HandPose motion){
        float t=motion.phase;
        root.localScale=V.one*.398f;
        float approach=Smooth(0,.26f,t),outro=Smooth(.74f,1,t);
        float f=approach*(1-outro);
        float bob=.008f*Mathf.Sin(2.28f*time)+.014f*pace*Mathf.Sin(9*time);
        if(motion.kind==Job.Wrap){WrapHands(t,bob);return;}
        V lp=new V(-.27f,-.59f,.44f),rp=new V(.278f,-.59f,.44f);
        Q l=Q.Euler(-11,27,6),r=Q.Euler(-11,-27,-6);
        float curl=.22f,pinch=.28f,other=.26f,point=0;
        Item item=Item.Count;
        float itemScale=1;
        V pos=default;Q rot=Q.identity;
        switch(motion.kind){
            case Job.Broadcast:{
                float lift=Smooth(0,1,setRaise);
                float lean=Mathf.Sin(time*1.76f);
                pos=new V(.051f+.012f*pace*Mathf.Sin(6*time)+.13f*setWind-.043f*setReach,
                    -.211f+bob*.62f-.338f*(1-lift)+.044f*setTurn+.09f*setWind+.034f*setReach,.615f-.088f*setWind+.17f*setReach);
                rot=Q.Euler(-17+7*(1-lift)+setTurn*2,9+lean*1.7f+setTurn*5,1.3f*lean+10*setWind);
                carriedSet.root.localPosition=pos;
                carriedSet.root.localRotation=rot;
                lp=pos+rot*new V(-.209f,-.034f,-.019f);
                // Pivot the grip about the centre of the ribbed dial so the
                // fingertips stay on the rim throughout the twist.
                Q roll=Q.AngleAxis(turnAngle-45,V.forward);
                V knob=new V(volumeKnob?.05f:.126f,-.032f,-.095f)+roll*new V(.068f,-.017f,-.058f);
                rp=pos+rot*(V.Lerp(new V(.209f,-.034f,-.019f),knob,setTurn)-V.forward*(setTurn*(1-setTurn)*.175f));
                l=rot*Q.Euler(-9,-12,96);
                r=rot*Q.Slerp(Q.Euler(-9,-6,-96),Q.AngleAxis(turnAngle,V.forward)*Q.Euler(-90,0,0),setTurn);
                curl=.56f-.11f*setTurn;other=.59f;pinch=.72f-.2f*setTurn;point=setTurn*.18f;
                break;
            }
            case Job.Freight:{
                float grip=Smooth(0,.69f,t);
                root.localScale=V.one*.95f;
                var basis=CaseBasis();
                lp=CasePalm(leftHandle,grip,lp,basis);rp=CasePalm(rightHandle,grip,rp,basis);
                l=basis*Q.Euler(5,3,-4);r=basis*Q.Euler(5,-3,4);
                curl=other=.16f+.687f*Smooth(.49f,.95f,t);pinch=.31f+.46f*grip;
                break;
            }
            case Job.Carry:case Job.Lift:case Job.Install:case Job.Feed:
            case Job.Fuel:case Job.Boards:case Job.Give:{
                bool take=motion.kind==Job.Lift||motion.kind==Job.Boards;
                bool dock=motion.kind==Job.Install,carry=motion.kind==Job.Carry;
                bool both=motion.kind==Job.Lift||dock||carry;
                item=both?Item.Battery:motion.kind==Job.Give?Item.Parcel:
                    motion.kind==Job.Boards?Item.Boards:Item.Firewood;
                float gripTime=Contract.HandPose.PickUp,release=Contract.HandPose.SetDown;
                float action=Smooth(take?gripTime:.085f,dock?release:.88f,t);
                float forward=carry?0:take?1-action:action;
                float raise=carry?1:dock?1-outro:motion.kind==Job.Lift?approach:f;
                pos=new V(.009f*Mathf.Sin(3*time),-.243f+bob-(1-raise)*.48f+forward*.057f,.575f+.274f*forward);
                rot=Q.Euler(-4+forward*11,Mathf.Sin(time*4)*pace*3,Mathf.Sin(6*time)*pace*3);
                float grip=take?Smooth(0,gripTime,t):dock?1-Smooth(release,1,t):1;
                if((take||dock)&&viewGoal.HasValue){
                    // Project the real grip into the near camera rig. Match apparent size at transfer.
                    const float depth=.868f;
                    V start=ProjectPoint(V.zero,depth);
                    float mix=take?1-action:action;
                    pos=V.Lerp(pos,start,mix)+Y*(.052f*Mathf.Sin(action*Mathf.PI));
                    if(both||item==Item.Boards){
                        float size=both?Contract.BatteryScale:HandProps.BoardScale;
                        float scale=Mathf.Clamp(size*depth/targetInCamera.z,.48f,both?1.58f:2.28f);
                        itemScale=Mathf.Lerp(1,scale,mix);
                        rot=Q.Slerp(rot,Q.Inverse(root.rotation),mix);
                    }
                }
                bool bundle=item==Item.Boards;
                float spread=bundle?.181f:.248f;
                V inset=bundle?new V(0,-.055f,-.048f):new V(0,.012f,-.066f);
                lp=V.Lerp(lp,pos+rot*(inset-X*spread)*itemScale,grip);
                rp=V.Lerp(rp,pos+rot*(inset+X*spread)*itemScale,grip);
                l=rot*Q.Euler(-9,33,-111);r=rot*Q.Euler(-9,-33,111);
                if(bundle){l=rot*Q.Euler(-14,28,-142);r=rot*Q.Euler(-14,-28,142);}
                curl=other=.23f+.51f*grip;pinch=.25f+.44f*grip;
                break;
            }
            case Job.Stake:{
                // Both palms cradle the folded feet. Let go before the tool
                // leaves the body, then spread the thumbs on the follow-through.
                float age=t*Contract.GestureDuration(Job.Boards);
                float lift=Smooth(0,Contract.ThrowStart,age);
                float cast=Smooth(.08f,.323f,age);
                float open=Smooth(.203f,.303f,age);
                float back=Smooth(.351f,.675f,age);
                V cradle=new V(.196f+.054f*open,-.433f+.242f*lift-.076f*cast,.451f+.382f*cast);
                lp=V.Lerp(new V(-cradle.x,cradle.y,cradle.z),lp,back);
                rp=V.Lerp(cradle,rp,back);
                l=Q.Euler(-33+35*cast,21-22*open,-109+47*open);
                r=Q.Euler(-33+35*cast,-21+22*open,109-47*open);
                curl=other=.682f-.558f*open;pinch=.648f-.431f*open;break;
            }
            case Job.Wheel:{
                float angle=-18+186*Smooth(.17f,.82f,t);
                V centre=new V(0,-.078f,.73f);
                V handle=Q.AngleAxis(angle,Z)*X;
                lp=V.Lerp(lp,viewGoal.HasValue?ProjectPoint(-handle*.49f,.73f):centre-handle*.196f,f);
                rp=V.Lerp(rp,viewGoal.HasValue?ProjectPoint(handle*.49f,.73f):centre+handle*.196f,f);
                l=Q.AngleAxis(angle,Z)*Q.Euler(-17,41,-84);
                r=Q.AngleAxis(angle,Z)*Q.Euler(-17,-41,84);
                curl=other=.25f+.54f*f;pinch=.7f;break;
            }
            case Job.Repair:{
                // Clamp the sliding jaw around the fastener, then pivot about
                // the bolt rather than around the camera or the grip.
                item=Item.Spanner;
                float engage=Interval(0,.209f,.732f,1,t);
                float turn=Smooth(.19f,.705f,t);
                V bolt=viewGoal.HasValue?viewGoal.Value*.862f:new V(-.024f,-.029f,.832f);
                rot=Q.AngleAxis(62-53*turn,Z)*Q.Euler(17,-4,0);
                pos=V.Lerp(new V(.295f,-.652f,.392f),bolt-rot*new V(-.015f,.354f,0),engage);
                EquipmentModels.Articulate(goods[(int)item].GetChild(0),5,.27f*engage,0);
                rp=pos+rot*new V(.055f,-.007f,-.02f);
                r=rot*Q.Euler(-2,-24,-89);
                lp=V.Lerp(lp,bolt+new V(-.203f,-.062f,-.079f),engage);
                l=Q.Euler(-6,21,-45);curl=.79f;pinch=.64f;other=.29f;break;
            }
            case Job.Turn:{
                float move=Smooth(.21f,.76f,t);
                V dial=viewGoal.HasValue?viewGoal.Value*.742f:new V(-.046f,-.052f,.792f);
                r=Q.AngleAxis(-32+64*move,Z)*Q.Euler(11,-15,14);
                rp=V.Lerp(rp,dial-r*new V(-.016f,-.026f,.069f),f);
                curl=.22f+.35f*f;pinch=.66f;point=.26f;break;
            }
            case Job.Sample:case Job.PlantMark:case Job.CellSwap:{
                bool swap=motion.kind==Job.CellSwap, lift=motion.kind==Job.Sample;
                item=swap?Item.Cell:lift?Item.Sample:Item.Marker;
                float fit=Smooth(.34f,.723f,t),put=lift?1-fit:fit;
                pos=new V(.094f-put*.046f,-.122f-(1-f)*.51f-(swap?0:put*.126f),.51f+.261f*put);
                rot=Q.Euler(-9+24*put,-14,swap?12-22*fit:-9);
                rp=pos+rot*new V(.077f,.011f,.006f);
                r=rot*Q.Euler(-3,6,-91);
                curl=.68f;pinch=.73f;
                if(swap||lift){
                    lp=V.Lerp(lp,pos+rot*new V(-.081f,-.039f,.007f),f);
                    l=rot*Q.Euler(-12,-7,91);other=.57f;
                }
                if(!lift&&t>.75f)item=Item.Count;
                break;
            }
            case Job.Beacon:{
                float turn=Mathf.Sin(t*17)*f,lockIn=Smooth(.61f,.72f,t);
                item=Item.Radio;pos=new V(-.101f,-.138f-.55f*(1-f),.507f);
                rot=Q.Euler(-6+lockIn*6,18,-6+turn);
                lp=pos+rot*new V(-.081f,-.027f,-.003f);l=rot*Q.Euler(-12,48,-94);
                float tune=Interval(.12f,.29f,.75f,.91f,t);
                rp=V.Lerp(rp,pos+rot*new V(.121f,.09f,-.021f),tune);
                r=rot*Q.Euler(-33,-62,32+42*turn);curl=.49f;other=.71f;pinch=.68f;
                break;
            }
            case Job.Help:{
                lp=V.Lerp(lp,new V(-.17f,-.21f+.12f*t,.77f-.31f*t),f);
                l=Q.Euler(12,21,5);
                rp=V.Lerp(rp,new V(.15f,-.26f+.18f*t,.756f-.31f*t),f);
                r=Q.Euler(13,-22,-9);
                item=Item.Gauze;pos=rp+r*new V(0,-.045f,.021f);rot=r;
                curl=.65f;other=.12f+.5f*t;pinch=.71f;
                break;
            }
            case Job.Unlock:{
                item=Item.Card;
                rp=V.Lerp(rp,new V(.113f+Mathf.Lerp(-.082f,.186f,Smooth(.32f,.76f,t)),-.105f,.647f),f);
                r=Q.Euler(-24,-31,22);
                pos=rp+new V(-.047f,.067f,.054f);rot=Q.Euler(0,6,9);
                curl=.53f;pinch=.67f;break;
            }
            case Job.Search:{
                float lift=Smooth(.22f,.62f,t);
                lp=V.Lerp(lp,new V(-.164f,-.256f+.28f*lift,.74f-.12f*lift),f);
                rp=V.Lerp(rp,new V(.131f,-.237f+.082f*lift,.73f-.13f*Smooth(.67f,.81f,t)),f);
                l=Q.Euler(-23*lift,31,-84);r=Q.Euler(11-41*lift,-31,43);
                other=.22f+.47f*lift;pinch=.69f;curl=.15f+.51f*Smooth(.44f,.67f,t);
                break;
            }
            case Job.Flare:{
                item=Item.Flare;rp=V.Lerp(rp,new V(.174f,-.162f,.479f+.21f*t),f);
                r=Q.Euler(-7,-53,87);pos=rp+new V(-.043f,.037f,.05f);rot=Q.Euler(16,6,14);
                curl=.77f;pinch=.55f;break;
            }
            default:{
                bool lever=motion.kind==Job.Pull;
                float push=Smooth(.26f,.54f,t),press=Interval(.31f,.42f,.63f,.73f,t);
                rp=V.Lerp(rp,new V(.046f+.036f*Mathf.Sin(t*6),lever?.024f-.224f*push:-.065f,
                    lever?.792f-.23f*push:.578f+.161f*press),f);
                if(viewGoal.HasValue)rp=V.Lerp(new V(.282f,-.59f,.44f),viewGoal.Value*.704f+new V(.032f,-.029f,-.061f),f);
                r=Q.Euler(-12+22*push,-14,lever?72:-12);
                curl=.18f+.53f*push;pinch=.32f+.4f*push;point=lever?0:1;
                break;
            }
        }
        Prop(motion.Gripping?item:Item.Count,pos,rot,itemScale);
        left.Hold(lp,l,other,pinch);right.Hold(rp,r,curl,pinch,point);
    }
}
