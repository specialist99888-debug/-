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
    void MakeWork(){
        for(int i=0;i<goods.Length;i++)goods[i]=HandProps.Create(root,(Item)i);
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
        var delta=targetInCamera+root.parent.InverseTransformDirection(anchor);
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
        if(slot==0||slot==6){
            if(beat<=0||!viewGoal.HasValue)return;
            // Put the cutting edge on the work surface at the peak of the stroke.
            // Only the wrist moves. The camera, reticle and player aim stay fixed.
            V tip=InView(Muzzle);
            V contact=viewGoal.Value*(slot==0?.624f:.763f);
            wrists.localPosition+=(contact-tip)*Smooth(.06f,.995f,beat);
            return;
        }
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
        V lp=new V(-.27f,-.59f,.44f),rp=new V(.278f,-.59f,.44f);
        Q l=Q.Euler(-11,27,6),r=Q.Euler(-11,-27,-6);
        float curl=.22f,pinch=.28f,other=.26f,point=0;
        Item item=Item.Count;
        float itemScale=1;
        V pos=default;Q rot=Q.identity;
        switch(motion.kind){
            case Job.Freight:{
                float grip=Smooth(0,.69f,t);
                lp=CasePalm(leftHandle,grip,lp);rp=CasePalm(rightHandle,grip,rp);
                l=Q.Euler(12,21,-137);r=Q.Euler(12,-21,137);
                curl=other=.16f+.64f*Smooth(.49f,.95f,t);pinch=.28f+.47f*grip;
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
            case Job.Beacon:case Job.Turn:{
                float turn=Mathf.Sin(t*17)*f,lockIn=Smooth(.61f,.72f,t);
                item=Item.Radio;pos=new V(-.101f,-.138f-.55f*(1-f),.507f);
                rot=Q.Euler(-6+lockIn*6,18,-6+turn);
                lp=pos+rot*new V(-.081f,-.027f,-.003f);l=rot*Q.Euler(-12,48,-94);
                float tune=Interval(.12f,.29f,.75f,.91f,t);
                rp=V.Lerp(rp,pos+rot*new V(.121f,.09f,-.021f),tune);
                r=rot*Q.Euler(-33,-62,32+42*turn);curl=.49f;other=.71f;pinch=.68f;
                break;
            }
            case Job.Wrap:case Job.Help:{
                float wind=t*15;
                bool wrap=motion.kind==Job.Wrap;
                V centre=new V(-.151f,-.137f,.566f);
                lp=V.Lerp(lp,wrap?centre+X*.092f:new V(-.17f,-.21f+.12f*t,.77f-.31f*t),f);
                l=wrap?Q.Euler(-7,76,-62):Q.Euler(12,21,5);
                rp=V.Lerp(rp,wrap?centre+new V(.207f+.023f*t,.089f*Mathf.Cos(wind),-.043f+.062f*Mathf.Sin(wind)):
                    new V(.15f,-.26f+.18f*t,.756f-.31f*t),f);
                r=wrap?Q.Euler(3,-41,21+Mathf.Sin(wind)*40):Q.Euler(13,-22,-9);
                item=Item.Gauze;pos=rp+(wrap?new V(-.093f,.043f,-.029f):r*new V(0,.034f,.069f));
                rot=r*Q.Euler(0,0,wrap?wind*57:0);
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
                if(t>.618f){item=Item.Gauze;pos=rp+new V(-.038f,.043f,.061f);rot=r;}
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
                if(motion.kind==Job.Repair){
                    lp=V.Lerp(lp,new V(-.129f,-.156f,.641f),f);l=Q.Euler(-24,17,-56);
                    r=Q.Euler(-9,-34,41*Mathf.Sin(22*t));
                }
                break;
            }
        }
        Prop(motion.Gripping?item:Item.Count,pos,rot,itemScale);
        left.Hold(lp,l,other,pinch);right.Hold(rp,r,curl,pinch,point);
    }
}
