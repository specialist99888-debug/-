using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using UnityEngine;
using static ShiftArt;

public sealed partial class BearArt
{
    // One articulated chain from pelvis to sole on each side. The knee is
    // tucked into the upper pelt, the ankle is visible above the rear pad.
    const float Thigh=1.678f,Shin=1.668f,HipWidth=1.113f,Sole=.604f;
    readonly Transform[] shanks=new Transform[2],feet=new Transform[2];
    readonly V[] planted=new V[2];
    readonly bool[] support=new bool[2];
    readonly Q[] plantFacing=new Q[2];
    readonly V[] braking=new V[2],previousSole=new V[2];
    readonly Q[] brakingFacing=new Q[2];
    readonly float[] lastLift=new float[2],brakeLift=new float[2];
    bool settle,starting;
    float idle;
    V lastRoot,heading,pathDir;
    bool anchored;
    float gait,weight;
    static V Y=>V.up;
    static V Z=>V.forward;

    // Small clumps continue the large angular tufts on the shoulder. Keep
    // the same random draws in the upper thigh to preserve the rest of his fur.
    Transform Haunch(int i)
    {
        float s=i*2-1;
        var g=new Geo();
        V c=new V(.104f*s,-.627f,-.21f),r=new V(1.195f,1.486f,1.254f);
        g.Ball(c,r,Shadow,13,9);
        g.Ball(new V(.211f*s,-1.067f,.024f),new V(1.047f,1.187f,1.057f),Hide,12,8);
        Ruff(g,c,r,.096f,.96f,16);
        Ruff(g,c,r,-.284f,.781f,15);
        g.Rod(-Y*.49f,-Y*Thigh,1.098f,.866f,Shadow,11);
        g.Ball(-Y*Thigh+Z*.012f,new V(.901f,.861f,.938f),Hide,12,8);
        for(int j=0;j<7;j++){
            float z=.876f-.241f*j;
            V start=new V((.49f+.226f*Mathf.Sin(3.14f*j/7))*s,-1.094f,z);
            var end=start+new V(s*(.313f+.117f*Mathf.Cos(j)),-.907f-.221f*Mathf.Cos(2*j),-.258f);
            Lock(g,start,end,new V(s*.123f,.083f,-.315f),new V(.274f*s,-.017f,.078f),j%3==0?Mane:Hide,Shadow);
        }
        var thigh=g.Make(root,"Бедро");
        thigh.localPosition=new V(HipWidth*s,3.54f,-.52f);

        g=new Geo();
        V knee=-Y*.181f,heel=-Y*Shin;
        g.Rod(knee,heel,.889f,.684f,Shadow,11);
        g.Ball(-Y*.705f-Z*.186f,new V(.976f,.979f,.886f),Hide,12,8);
        for(int j=0;j<15;j++){
            float a=j*6.2831853f/15;
            var n=new V(Mathf.Cos(a),0,Mathf.Sin(a));
            V baseLock=-Y*(.184f+.13f*Mathf.Sin(3*a))+n*.804f;
            V end=baseLock-Y*(.961f+.239f*Mathf.Sin(j*11.917f))+n*(.143f+.101f*Mathf.Cos(4*a))-Z*.105f;
            Lock(g,baseLock,end,new V(-n.z,-.119f,n.x)*.305f,n*.243f,j%5==1?Mane:Hide,j%2==0?Shadow:Pitch);
        }
        g.Ball(heel+Y*.196f,new V(.832f,.716f,.743f),Pitch,12,8);
        var shank=shanks[i]=g.Make(thigh,"Голень");
        shank.localPosition=-Y*Thigh;

        g=new Geo();
        // Five knuckles on a wide plantigrade paw, with the outside toe
        // pulled back. A flatter heel carries the weight after the landing.
        g.Ball(Z*.051f+Y*.05f,new V(.974f,.631f,1.147f),Pitch,14,9);
        g.Ball(Z*.102f-Y*.303f,new V(.934f,.297f,1.153f),Shadow,13,8);
        for(int j=0;j<5;j++){
            int q=j-2;
            float outer=q*q*.053f;
            float x=q*.384f*s;
            V toe=new V(x,-.151f,.951f-outer);
            g.Ball(toe,new V(.289f-.083f*outer,.406f,.551f),j==4?Pitch:Hide,9,6,Q.Euler(0,q*4*s,0));
            V nail=toe+new V(q*s*.024f,-.033f,.341f);
            V hook=nail+new V(q*s*.012f,-.088f,.209f);
            V tip=hook+new V(.02f*s,-.238f,.176f-outer*.37f);
            g.Rod(nail,hook,.139f,.099f,"58444d",7);
            g.Rod(hook,tip,.097f,.007f,j==3?"92766b":"816762",7);
            g.Tri(hook+Y*.082f- V.right*.046f,hook+Y*.082f+V.right*.045f,tip+Z*.008f,"ad8c7b");
        }
        feet[i]=g.Make(shank,"Задняя лапа");
        feet[i].localPosition=-Y*Shin;
        return thigh;
    }
    static V Hinge(V from,V to,V front){
        V ray=to-from;
        float d=Mathf.Clamp(ray.magnitude,.87f,Thigh+Shin-.012f);
        V along=ray.normalized;
        float reach=(Thigh*Thigh+d*d-Shin*Shin)/(.00001f+2*d);
        V bend=V.ProjectOnPlane(front,along).normalized;
        return from+along*reach+bend*Mathf.Sqrt(Mathf.Max(0,Thigh*Thigh-reach*reach));
    }
    public V HindSole(int i)=>feet[i].TransformPoint(-Y*Sole);
    public bool OnHindPaw(int i)=>support[i];
    readonly V[] forePlant=new V[2];
    readonly bool[] bearing=new bool[2];
    // The wrist stays put in world space while the chest travels over it.
    // In swing, sweep out and forward, then hit the soil at the very end.
    readonly V[] foreLast=new V[2];
    readonly float[] foreLift=new float[2],unload=new float[2];
    float stopLoad;
    readonly Q[] foreDir=new Q[2];
    public bool OnForepaw(int i)=>bearing[i]&&loaded>=1;
    public V ForeSole(int i)=>wrists[i].position-Y*.806f;
    bool HasTerrain(bool ground)=>ground&&Mathf.Abs(root.position.y-District.Height(root.position.x,root.position.z))<=.66f;
    // An acceleration ramp with a constant-speed middle. A sine over
    // the whole swing would make a paw whip past its partner in a run.
    static float Carry(float x){
        const float ramp=.247f;
        float t=Mathf.Min(x,1-x);
        float f=t<ramp?t*t/(2*ramp*(1-ramp)):(t-.5f*ramp)/(1-ramp);
        return x<.5f?f:1-f;
    }
    void FrontStride(bool ground){
        if(loaded<=0){bearing[0]=bearing[1]=false;return;}
        bool flat=!HasTerrain(ground);
        float blend=Mathf.SmoothStep(0,1,loaded);
        float heel=Mathf.Lerp(.534f,.5f,bound);
        float length=Mathf.Lerp(ProwlStride,ChargeStride,bound);
        V along=root.InverseTransformDirection(pathDir);
        along.x=Mathf.Clamp(along.x,-.52f,.52f);along.y=0;
        V travel=root.TransformDirection(along)*length*weight;
        for(int i=0;i<2;i++){
            int side=2*i-1;
            float phase=ForePhase(i);
            var centre=root.TransformPoint(new V(side*(2.017f-.096f*bound),0,2.218f+.072f*bound));
            Q yaw=root.rotation;
            float lift=0;
            V world=centre;
            if(resetStep||foreDir[i]==default||!bearing[i]&&foreLast[i]==default){
                forePlant[i]=foreLast[i]=centre;
                foreDir[i]=yaw;
                foreLift[i]=0;
            }
            // The very first plant at rest has no forward lead. If the
            // shoulder reaches the end of its arc early, roll off that pad
            // now and stretch the swing until the planned touchdown.
            if(settle||resetStep||phase<unload[i])unload[i]=0;
            if(!settle&&phase<heel&&bearing[i]&&Contract.Flat(forePlant[i]-centre)>2.05f)
                unload[i]=Mathf.Max(.001f,phase);
            float releaseAt=unload[i]>0?unload[i]:heel;
            float swing=Mathf.InverseLerp(releaseAt,1,phase);
            bool land=phase<releaseAt;
            float arc=Mathf.Sin(Mathf.PI*swing);
            if(settle){
                // Stop the moving paw first. The arm already under load
                // remains in place unless it would lock the shoulder.
                float dt=idle-.044f;
                bool plant=bearing[i]&&Contract.Flat(forePlant[i]-centre)<1.86f;
                if(plant){
                    world=forePlant[i];yaw=foreDir[i];land=true;
                }else{
                    float t=Mathf.Clamp01(dt/.219f);
                    float w=Mathf.SmoothStep(0,1,t);
                    world=V.Lerp(foreLast[i],centre,w);
                    lift=foreLift[i]*(1-w);land=t>=1;
                }
            }else if(land){
                if(bearing[i]){
                    world=forePlant[i];yaw=foreDir[i];
                }else{
                    world+=travel*(heel*.5f-phase);
                }
            }else{
                float w=Carry(swing);
                var target=centre+travel*(1-phase+heel*.5f);
                world=V.Lerp(forePlant[i],target,w)+root.right*(side*.27f*arc*weight);
                yaw=Q.Slerp(foreDir[i],yaw,w);
                lift=arc*(.737f+.25f*bound)*Mathf.Clamp01(weight*1.12f+.31f)*(.79f+.37f*swing);
            }
            if(land){
                if(!bearing[i]&&!settle&&!resetStep&&loaded>=1&&weight>.13f)Touches|=1<<i;
                forePlant[i]=world;foreDir[i]=yaw;
            }
            bearing[i]=land;
            float y=flat?0:Mathf.Clamp(District.Height(world.x,world.z)-root.position.y,-.57f,.57f);
            world.y=root.position.y+y+.806f+lift;
            if(!settle){foreLast[i]=world;foreLift[i]=lift;}
            PlantPaw(i,root.InverseTransformPoint(world),blend,true);
            Q fold=yaw*Q.Euler(-34+lift*22,side*7,-side*lift*9);
            wrists[i].rotation=Q.Slerp(wrists[i].rotation,fold,blend);
            if(blend<1){
                // Between the two stances an arc in elbow space can drive
                // the palm underground. Lift in world space, roll the wrist
                // onto its heel, then free the claws once clear.
                V at=wrists[i].position;
                float floor=root.position.y+(flat?0:Mathf.Clamp(District.Height(at.x,at.z)-root.position.y,-.57f,.57f));
                float above=at.y-floor;
                float contact=1-Progress(above,.868f,1.56f);
                Q release=Q.Slerp(wrists[i].rotation,yaw*Q.Euler(-34,side*7,0),contact);
                if(above<.846f){
                    at.y=floor+.846f;
                    PlantPaw(i,root.InverseTransformPoint(at),1,true);
                }
                wrists[i].rotation=release;
            }
        }
    }

    void Gait(float dt){
        V offset=root.position-lastRoot;offset.y=0;
        float step=offset.magnitude;
        float turning=heading==V.zero?0:V.Angle(root.forward,heading);
        resetStep=!anchored||step>2.65f||turning>49;
        if(resetStep){
            anchored=true;support[0]=support[1]=bearing[0]=bearing[1]=false;
            pathDir=root.forward;step=turning=weight=0;gait=.25f;
            plantFacing[0]=plantFacing[1]=brakingFacing[0]=brakingFacing[1]=root.rotation;
            idle=.55f;settle=true;
        }
        heading=root.forward;lastRoot=root.position;
        // A planted foot stays fixed in world coordinates. Phase follows
        // travel, including backing up against a light and turning in place.
        if(step>.00045f){
            V dir=offset/step;
            pathDir=V.Dot(pathDir,dir)<-.6f?dir:V.Lerp(pathDir,dir,Mathf.Min(1,step*2.7f+dt*6)).normalized;
        }
        bool moving=step>.00045f||turning>.13f;
        if(moving&&idle>=.5f)gait=.25f;
        idle=moving?0:idle+dt;
        starting=!settle&&idle>.044f;
        settle=idle>.044f;
        float length=Mathf.Lerp(ProwlStride,ChargeStride,bound);
        float arc=turning*(length/60f);
        if(moving||settle){
            float along=moving?step/(step+arc):0;
            weight=Mathf.MoveTowards(weight,along,dt*6.66f);
        }
        if(moving)gait=Mathf.Repeat(gait+(step+arc)/length,1);
        stride=gait*6.2831853f;
    }
    void BraceFeet(bool ground){
        // Keep contact even while he twists for a swipe. Tilting the toes
        // with the thigh would otherwise send the claws through the road.
        bool flat=!ground||Mathf.Abs(root.position.y-District.Height(root.position.x,root.position.z))>.66f;
        V dir=root.InverseTransformDirection(pathDir);
        dir.x=Mathf.Clamp(dir.x,-.231f,.231f);
        dir.y=0;
        float span=Mathf.Lerp(ProwlStride,ChargeStride,bound)*.25f*weight;
        if(starting||resetStep||!settle)stopLoad=loaded;
        for(int i=0;i<2;i++){
            float s=i*2-1;
            var thigh=legs[i];var calf=shanks[i];var pad=feet[i];
            float phase=Mathf.Repeat(gait+i*.5f,1);
            bool land=phase<.5f;
            float swing=land?0:(phase-.5f)*2;
            V clampSpace=thigh.localRotation*(-Y*Shin);
            V basePoint=new V(1.346f*s,Sole,-.412f-.718f*stopLoad);
            V centre=root.TransformPoint(basePoint);
            V point=centre;
            Q facing=root.rotation;
            float liftScale=(.506f+bound*.158f)*Mathf.Clamp01(weight*1.35f+.29f);
            float lift;
            if(settle){
                // Freeze each stop at the pose from the last moving frame.
                // Land the airborne foot first, then recover the support leg.
                if(starting){
                    braking[i]=previousSole[i];
                    brakingFacing[i]=support[i]?plantFacing[i]:root.rotation;
                    brakeLift[i]=lastLift[i];
                }
                float stop=idle-(phase<.5f?.254f:.044f);
                float t=Mathf.Clamp01(stop/.21f);
                land=t<=0||t>=1;
                float mix=Mathf.SmoothStep(0,1,t);
                point=V.Lerp(braking[i],centre,mix);
                facing=Q.Slerp(brakingFacing[i],root.rotation,mix);
                float stepHeight=Mathf.Min(.174f,Contract.Flat(braking[i]-centre)*.23f);
                lift=brakeLift[i]*(1-mix)+Mathf.Sin(Mathf.PI*t)*stepHeight;
            }else if(land){
                if(support[i]){
                    point=planted[i];facing=plantFacing[i];
                }else point+=root.TransformDirection(dir)*((1-4*phase)*span);
                lift=0;
            }else{
                // Predict the touchdown instead of dragging the ankle at
                // the speed of the torso throughout the swing.
                point+=root.TransformDirection(dir)*((3-2*swing)*span);
                float progress=Carry(swing);
                point=V.Lerp(planted[i],point,progress);
                facing=Q.Slerp(plantFacing[i],facing,progress);
                lift=Mathf.Sin(Mathf.PI*swing)*liftScale;
            }
            if(land){
                if(!support[i]&&!settle&&!resetStep&&weight>.13f)Touches|=4<<i;
                planted[i]=point;plantFacing[i]=facing;
            }
            support[i]=land;lastLift[i]=lift;
            float groundHeight=flat?root.position.y:District.Height(point.x,point.z);
            point.y=Mathf.Clamp(groundHeight,root.position.y-.59f,root.position.y+.61f)+lift;
            V up=Y;
            if(!flat){
                float dx=District.Height(point.x-.684f,point.z)-District.Height(point.x+.684f,point.z);
                float dz=District.Height(point.x,point.z-.684f)-District.Height(point.x,point.z+.684f);
                up=V.RotateTowards(Y,new V(dx,1.368f,dz).normalized,.366f,0);
            }
            Q pivot=Q.Euler(0,9*s,0);
            Q rotation=Q.FromToRotation(Y,up)*facing*pivot*Q.Euler(19*lift,0,0);
            V ankle=root.InverseTransformPoint(point+rotation*Y*Sole);
            V hip=thigh.localPosition;
            hip.z+=Mathf.Clamp(clampSpace.z*.18f,-.161f,.161f);
            V reach=ankle-hip;reach.y=0;
            if(reach.sqrMagnitude>4f)hip+=reach-V.ClampMagnitude(reach,2);
            float footSpan=Contract.Flat(ankle-hip);
            float space=Mathf.Sqrt((Thigh+Shin-.021f)*(Thigh+Shin-.021f)-footSpan*footSpan);
            hip.y=Mathf.Min(hip.y,ankle.y+space);
            thigh.localPosition=hip;
            V knee=Hinge(hip,ankle,new V(.113f*s,0,1));
            thigh.localRotation=Q.FromToRotation(-Y,knee-hip)*pivot;
            calf.rotation=root.rotation*Q.FromToRotation(-Y,ankle-knee)*pivot;
            pad.rotation=rotation;
            previousSole[i]=point;
        }
    }
}
