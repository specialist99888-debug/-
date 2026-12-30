using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public sealed partial class Shift
{
    Transform freightRoot,freightLamp;
    readonly Transform[] chutes=new Transform[3];
    float freightSmoke,freightTick,caseStep;
    int formerLead=-1;
    Contract lastContract;
    void MakeFreight(Transform scene){
        freightRoot=FreightArt.Build(scene,out freightLamp);
        for(int i=0;i<3;i++){
            chutes[i]=FreightArt.Chute(scene,i+1);
            chutes[i].position=Contract.Manifest.DropSite(i+1);
        }
    }
    void ShowFreight(bool title,float t,float dt){
        if(title||!game.freight.Available){
            Active(freightRoot,false);foreach(var canopy in chutes)Active(canopy,false);
            lastContract=null;return;
        }
        var m=game.freight;
        var source=Contract.Manifest.DropSite(m.day);
        bool inRange=me.Near(m.centre,185);
        bool original=me.Near(source,170);
        for(int i=0;i<chutes.Length;i++)Active(chutes[i],original&&m.day==i+1);
        bool reset=game!=lastContract||!freightRoot.gameObject.activeSelf;
        lastContract=game;
        Active(freightRoot,inRange);
        if(!inRange)return;
        float speed=m.lead>=0?game.crew[m.lead].speed:0;
        float pitch=0,roll=0;
        V centre=m.centre;
        if(m.lead>=0){
            float sway=Mathf.Sin(t*7.7f);
            centre.y+=sway*.029f*speed;
            roll=sway*speed*2.7f;pitch=1.5f*Mathf.Cos(5.8f*t)*speed;
            if(m.Tandem){
                V d=game.crew[m.mate].p-game.crew[m.lead].p;
                roll+=Mathf.Clamp(Mathf.Atan2(d.y,Contract.Flat(d))*Mathf.Rad2Deg,-24,24);
            }
            if(speed>.19f&&(caseStep-=dt)<=0){
                caseStep=m.Tandem?.91f:1.28f;sound.At("cloth",centre,.85f);
            }
        }else{
            float fall=m.bump/.34f;
            centre.y+=.063f*fall*Mathf.Abs(Mathf.Sin(fall*5.45f));
            pitch=fall*5*Mathf.Sin(7*fall);
        }
        var q=Q.Euler(pitch,m.bearing,roll);
        if(!reset&&(freightRoot.position-centre).sqrMagnitude<(m.Holds(local)?.287f:10)){
            float a=1-Mathf.Exp(-dt*(m.lead<0?23:client?26:41));
            centre=V.Lerp(freightRoot.position,centre,a);
            q=Q.Slerp(freightRoot.rotation,q,1-Mathf.Exp(-dt*20));
        }
        freightRoot.SetPositionAndRotation(centre,q);
        Active(freightLamp,Mathf.Repeat(t,1.4f)<.62f);
        if(!reset&&m.lead!=formerLead)sound.At(m.lead<0?"wood":"latch",m.centre,.8f);
        formerLead=m.lead;
        if(m.lead<0){
            if((freightTick-=dt)<=0){
                freightTick=3.45f;
                if(me.Near(m.centre,43))sound.At("bell",m.centre,.19f);
            }
            if((freightSmoke-=dt)<=0){
                freightSmoke=.139f;
                V sourceVent=centre+q*new V(.465f,.482f,.156f);
                V wind=new V(.41f+.16f*Mathf.Cos(3*t),1.68f+.31f*Mathf.Sin(2*t),.17f*Mathf.Sin(4*t));
                SmokeAt(sourceVent,wind,new Color(.51f,.024f,.017f,.72f),1.58f,4.59f);
            }
        }
        if(m.Holds(local)||me.task==game.FreightTask)hands.SetCaseGrip(Handle(local,-1),Handle(local,1));
    }
    V Handle(int owner,int hand){
        var m=game.freight;
        bool pair=m.Tandem||m.lead>=0&&m.lead!=owner;
        int side=owner==m.lead?-1:1;
        V localGrip=FreightArt.Grip(pair,side,hand);
        if(pair&&!m.Tandem&&V.Dot(game.crew[owner].p-m.centre,freightRoot.right)<0)
            localGrip=FreightArt.Grip(true,-1,hand);
        return freightRoot.TransformPoint(localGrip);
    }
}

public sealed partial class HandArt
{
    V leftHandle,rightHandle;
    public void SetCaseGrip(V left,V right){leftHandle=left;rightHandle=right;}
    // Hands actually straddle the bar in world space. Keep the glove on its
    // top surface so the underside and the far fingertips are occluded.
    Q CaseBasis(){
        V across=root.InverseTransformVector(rightHandle-leftHandle);
        V up=root.InverseTransformVector(V.up);
        V forward=V.Cross(across,up);
        return forward.sqrMagnitude>.0001f?Q.LookRotation(forward,up):Q.identity;
    }
    V CasePalm(V world,float grip,V rest,Q basis){
        V local=root.InverseTransformPoint(world);
        if(local.z<=.007f)return rest;
        V aimed=local+basis*new V(0,.063f,-.023f);
        return V.Lerp(rest,aimed,grip);
    }
}
