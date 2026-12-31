using System;
using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Contract
{
    // Eighteen real, shared inhabitants. A worker only attracts new groups
    // when the old territory is out of everybody's sight. The RNG belongs to
    // the contract, so other encounters and reconnects never reroll a herd.
    readonly float[] wildDamage=new float[HabitatCount];
    float Forage(float min,float max){
        woods.random=unchecked(woods.random*1664525+1013904223);
        return Mathf.Lerp(min,max,((uint)woods.random>>8)*(1f/16777216));
    }
    static V Arc(float yaw)=>Quaternion.Euler(0,yaw,0)*V.forward;
    static float DistanceXZ(V a,V b){a.y=b.y;return (a-b).sqrMagnitude;}
    static bool Bird(Animal a)=>a.kind==Breed.Raven;
    bool WildGround(V at,Breed kind,float air,float margin=0){
        float r=kind==Breed.Raven?.204f:kind==Breed.Boar?.428f:.447f;
        if(SquareRange(at)>District.Limit-2||SquareRange(at)<15||
            at.z<0&&at.z> -34&&Mathf.Abs(at.x)<8||District.Site(at,29)>=0||District.CampAt(at,9)>=0)return false;
        if(District.Depth(at)>.12f||SpillDepth(at)>.15f)return false;
        float top=kind==Breed.Raven?.33f:kind==Breed.Boar?.585f:1.32f;
        int n=Physics.OverlapCapsuleNonAlloc(at+V.up*(r+.062f+air),at+V.up*(top+air),
            r+margin,obstacles,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        if(n==obstacles.Length)return false;
        for(int i=0;i<n;i++)if(!(obstacles[i] is CharacterController)&&!map.IsTerrain(obstacles[i]))return false;
        return true;
    }
    float NearestWalker(V p,out Crew closest){
        closest=null;float d=float.MaxValue;
        foreach(var worker in crew){
            if(worker==null||worker.Dead)continue;
            float sq=DistanceXZ(p,worker.p);
            if(sq>=d)continue;
            closest=worker;d=sq;
        }
        return Mathf.Sqrt(d);
    }
    bool Nest(Animal a,Breed breed,V spot,bool edge){
        spot=District.Ground(spot);
        if(!WildGround(spot,breed,0,.29f)||District.Road(spot)<(edge?-.15f:.35f))return false;
        foreach(var p in crew){
            if(p==null||p.Dead)continue;
            float d=DistanceXZ(p.p,spot);
            if(d<(edge?16*16:31*31)||!edge&&d<45*45&&V.Dot(FlatDir(spot-p.p),p.Aim)>.35f)return false;
        }
        foreach(var other in woods.den)
            if(a!=other&&other.Draw&&DistanceXZ(spot,other.p)<(breed==Breed.Raven?1.08f:4.8f))return false;
        if(hunting&&DistanceXZ(spot,bear)<35*35)return false;
        a.kind=breed;a.p=a.home=spot;a.course=spot;a.mode=Temper.Graze;
        a.yaw=Forage(-180,180);a.speed=a.air=0;a.vital=a.Life;
        a.turn=Forage(.07f,.42f);a.left=Forage(2.4f,7.3f);a.sound=Forage(12,40);
        a.serial=(a.serial+1)&255;woodsDirty=true;
        return true;
    }
    void Populate(){
        var g=woods;
        int group=g.pack%6;
        int living=0;
        foreach(var p in crew)if(p!=null&&!p.Dead)living++;
        if(living==0)return;
        // First sight of animals is just past the camp fence. Later groups
        // seed the less occupied side of the territory, including split crews.
        var leader=crew[0];
        int which=group%living;
        foreach(var p in crew)if(p!=null&&!p.Dead&&which--==0){leader=p;break;}
        bool opening=g.pack<3&&day==1&&time<12&&Flat(leader.p)<14;
        g.pack=g.pack>=999999?6:g.pack+1;
        V anchor=opening?(group==0?new V(-9,0,26):group==1?new V(24,0,9):new V(-24,0,-12)):default;
        bool picked=opening;
        for(int j=0;j<3;j++){
            Animal a=g.den[group*3+j];
            if(a.Draw){
                if(a.Alive&&NearestWalker(a.p,out _) >97){a.kind=Breed.None;woodsDirty=true;}
                else{
                    if(a.Alive&&!picked){anchor=a.home;picked=true;}
                    continue;
                }
            }
            if(a.mode==Temper.Gone&&a.left>0)continue;
            Breed breed=group%3==1?Breed.Raven:group%3==2?Breed.Boar:j==0?Breed.Stag:Breed.Hind;
            for(int trial=0;trial<14;trial++){
                V point=picked?anchor+Arc(Forage(-180,180))*Forage(j==0?0:1,breed==Breed.Raven?4.7f:6.9f):
                    leader.p+Arc(Forage(-180,180))*Forage(38,54);
                if(!Nest(a,breed,point,opening))continue;
                if(!picked){anchor=a.home;picked=true;}
                break;
            }
        }
    }
    void Rustle(Animal a,bool danger){
        var g=woods;
        if(g.alarmDelay>0||!danger&&a.sound>0)return;
        a.sound=Forage(13,31);
        g.alarmDelay=danger?1.84f:4.65f;
        AtWood(Bird(a)?(danger?ForestCue.Flock:ForestCue.Raven):
            a.Deer?(danger?ForestCue.Hooves:ForestCue.Stag):danger?ForestCue.Boar:ForestCue.Sow,
            a.p+V.up*a.Shoulder);
    }
    void Bolt(Animal a,V from,bool loud){
        if(!a.Alive||a.mode==Temper.Rush)return;
        V direction=FlatDir(a.p-from);
        if(direction.sqrMagnitude<.1f)direction=Arc(Forage(0,360));
        a.course=a.p+Arc(Heading(direction)+Forage(-24,24))*Forage(22,34);
        if(a.mode!=Temper.Flee){
            a.mode=Temper.Flee;a.turn=.38f;
            if(loud)Rustle(a,true);
            woodsDirty=true;
        }
        a.left=Forage(3.2f,4.4f);
    }
    void Scatter(V from,float radius,Animal except=null){
        if(!ForestEnabled)return;
        foreach(var a in woods.den)
            if(a!=except&&a.Alive&&DistanceXZ(a.p,from)<radius*radius)Bolt(a,from,true);
    }
    void WatchGrove(Animal a){
        if(a.mode==Temper.Rush||a.mode==Temper.Alert&&a.vital<a.Life&&a.kind==Breed.Boar)return;
        V threat=default;bool danger=false,alert=false;
        if(hunting&&DistanceXZ(a.p,bear)<35*35){
            threat=bear;danger=true;
        }else{
            float distance=NearestWalker(a.p,out var worker);
            if(distance<24){
                threat=worker.p;
                bool audible=worker.speed>.8f||worker.cool>.06f;
                bool close=distance<(Bird(a)?6.8f:8.1f);
                danger=close||audible&&distance<19||distance<12&&worker.speed>.4f&&
                    ClearReach(AtEyes(worker),a.p+V.up*a.Shoulder);
                alert=!danger&&distance<17&&ClearReach(AtEyes(worker),a.p+V.up*a.Shoulder);
            }
            foreach(var h in horrors)if(h.Active&&DistanceXZ(a.p,h.pos)<15*15){
                threat=h.pos;danger=true;break;
            }
        }
        if(danger){
            if(a.mode!=Temper.Flee||a.turn<=0){
                Bolt(a,threat,true);a.turn=.58f;
            }
        }else if(alert&&a.mode!=Temper.Flee){
            if(a.mode!=Temper.Alert)Rustle(a,false);
            a.mode=Temper.Alert;a.course=threat;a.left=1.6f;
        }else if(a.mode==Temper.Graze&&a.sound<=0)Rustle(a,false);
    }
    void ChangeGait(Animal a){
        if(a.mode==Temper.Alert&&a.kind==Breed.Boar&&a.vital<a.Life){
            // A boar telegraphs its retaliation, then commits to a line
            // rather than tracking the victim through a sidestep or a wall.
            V heading=FlatDir(a.course-a.p);
            a.mode=Temper.Rush;a.yaw=Heading(heading);a.left=1.26f;
            a.course=a.p+heading*10.4f;AtWood(ForestCue.Boar,a.p);woodsDirty=true;return;
        }
        if(a.mode==Temper.Rush){
            a.mode=Temper.Walk;Bolt(a,a.p-a.Forward*2,false);return;
        }
        if(a.mode==Temper.Graze){
            a.mode=Temper.Walk;a.left=Forage(2.6f,5.1f);
            a.course=Flat(a.p-a.home)>14?a.home:a.p+Arc(Forage(-180,180))*Forage(2,7);
            return;
        }
        if(a.mode==Temper.Flee&&Flat(a.home-a.p)>21)a.home=District.Ground(a.p);
        a.mode=Temper.Graze;a.left=Forage(2.4f,8.5f);a.course=a.p;
    }
    void RunWild(Animal a,float dt){
        bool dart=a.mode==Temper.Flee,ram=a.mode==Temper.Rush;
        float speed=dart?(Bird(a)?9.1f:a.Deer?8.23f:6.7f):ram?8.6f:a.mode==Temper.Walk?(Bird(a)?.55f:1.02f):0;
        if(a.mode!=Temper.Graze&&!ram){
            float target=Heading(a.course-a.p);
            a.yaw=Mathf.DeltaAngle(0,Mathf.MoveTowardsAngle(a.yaw,target,(dart?496:128)*dt));
            speed*=Mathf.Clamp01(1.34f-Mathf.Abs(Mathf.DeltaAngle(target,a.yaw))*.012f);
        }
        a.speed=Mathf.MoveTowards(a.speed,speed,(ram?35:dart?23:9)*dt);
        if(Bird(a)){
            a.air=Mathf.MoveTowards(a.air,dart?5.4f:0,dt*(dart?4.43f:2.81f));
            a.p.y=District.Height(a.p.x,a.p.z)+a.air;
        }
        if(a.speed<=.001f)return;
        int steps=Mathf.Max(1,Mathf.CeilToInt(dt*a.speed/.32f));
        for(int j=0;j<steps;j++){
            float stride=a.speed*dt/steps;
            bool advanced=false;
            for(int k=0;k<(ram?1:7);k++){
                int sign=(a.serial&1)==0?1:-1;
                float angle=k==0?0:((k+1)/2)*(k%2==1?sign:-sign)*41f;
                V dir=Arc(a.yaw+angle);
                V ground=District.Ground(a.p+dir*stride);
                if(Mathf.Abs(a.p.y-a.air-ground.y)>.12f+stride*.61f||!WildGround(ground,a.kind,a.air))continue;
                if(k!=0){
                    a.yaw=Mathf.DeltaAngle(0,a.yaw+angle);
                    a.course=ground+dir*(dart?14:3);a.turn=.48f;
                }
                a.p=ground+V.up*a.air;advanced=true;
                break;
            }
            if(!advanced){
                a.speed=0;
                if(ram)ChangeGait(a);
                else{a.mode=Temper.Graze;a.left=.35f;a.turn=0;}
                return;
            }
            if(ram){
                foreach(var worker in crew){
                    if(worker==null||worker.Dead||V.Distance(worker.p,a.p)>1.24f||
                        !ClearReach(a.p+V.up*.51f,worker.p+V.up*.76f))continue;
                    Hurt(worker,19);worker.panic=Mathf.Max(worker.panic,.54f);
                    ChangeGait(a);a.speed=0;return;
                }
            }
        }
        if(a.mode==Temper.Walk&&Flat(a.course-a.p)<.37f)a.left=0;
    }
    public const float CollapseTime=.92f;
    void StepWildlife(float dt){
        if(!ForestEnabled||state!=Result.Live)return;
        var g=woods;
        g.roll-=dt;g.heartbeat-=dt;g.alarmDelay=Mathf.Max(0,g.alarmDelay-dt);
        if(g.roll<=0){Populate();g.roll=g.pack<6?.32f:1.14f;}
        bool think=g.heartbeat<=0;
        if(think)g.heartbeat=.19f;
        foreach(var a in g.den){
            if(a.kind==Breed.None)continue;
            a.left=Mathf.Max(0,a.left-dt);
            if(a.mode==Temper.Gone)continue;
            if(a.mode==Temper.Falling){
                a.air=Mathf.Max(0,a.air-dt*10.6f);a.p.y=District.Height(a.p.x,a.p.z)+a.air;
                if(a.left<=0){a.mode=Temper.Resting;a.left=92;woodsDirty=true;}
                continue;
            }
            if(a.mode==Temper.Resting){
                if(a.left<=0){a.mode=Temper.Gone;a.left=235;woodsDirty=true;}
                continue;
            }
            a.turn=Mathf.Max(0,a.turn-dt);a.sound=Mathf.Max(0,a.sound-dt);
            if(think)WatchGrove(a);
            if(a.left<=0)ChangeGait(a);
            RunWild(a,dt);
        }
    }
    static V WildBody(Animal a,int part){
        if(Bird(a))return a.p+V.up*.221f+a.Forward*(part==0?.14f:-.042f);
        if(part==0){
            bool low=a.mode==Temper.Graze;
            float y=a.Deer?(low?.52f:1.518f):low?.276f:.48f;
            return a.p+V.up*y+a.Forward*(a.Deer?(low?1.015f:.817f):.73f);
        }
        return a.p+V.up*(a.Shoulder-.052f)+a.Forward*(part==1?.261f:-.288f);
    }
    int WildContact(V origin,V dir,ref float depth,ref Hit hit,out bool head,float reach=0){
        int mark=-1;head=false;
        if(!ForestEnabled||state!=Result.Live)return mark;
        for(int i=0;i<woods.den.Length;i++){
            var a=woods.den[i];
            if(!a.Alive||(origin-a.p).sqrMagnitude>(depth+2)*(depth+2))continue;
            for(int part=0;part<(Bird(a)?2:3);part++){
                V centre=WildBody(a,part);
                float r=Bird(a)?.177f:part==0?.238f:a.Deer?.35f:.39f;
                if(!Sphere(origin,dir,centre,r+reach,depth,out var d)||!Visible(origin,centre))continue;
                mark=i;depth=d;head=part==0;
                V point=origin+dir*d;
                hit=new Hit(Contact.Blood,point,(point-centre).normalized);
                if(hit.normal.sqrMagnitude<.95f)hit.normal=-dir;
            }
        }
        return mark;
    }
    void HarmAnimal(int id,int mark,float damage){
        var a=woods.den[mark];
        if(!a.Alive||damage<=0)return;
        a.vital=Mathf.Max(0,a.vital-damage);
        var hunter=crew[id];
        if(a.vital<=0){
            a.mode=Temper.Falling;a.left=CollapseTime;a.speed=0;
            ForestLoss(id,a.p,a.kind);
        }else if(a.kind==Breed.Boar&&a.mode!=Temper.Rush&&Flat(a.p-hunter.p)<21){
            a.mode=Temper.Alert;a.course=hunter.p;a.left=1.09f;a.speed=0;
            AtWood(ForestCue.Sow,a.p);
        }else Bolt(a,hunter.p,true);
        woodsDirty=true;
    }
    bool ChopAnimal(int id,Crew p){
        float dist=2.48f;Hit impact=default;
        int target=WildContact(AtEyes(p),p.Aim,ref dist,ref impact,out _,.16f);
        if(target<0)return false;
        Cut(id,AtEyes(p),impact.point,p.Aim);HarmAnimal(id,target,47);
        Scatter(impact.point,17,woods.den[target]);return true;
    }
    public static int TrophyPrice(Animal a)=>a.kind switch{
        Breed.Stag=>97,Breed.Hind=>70,Breed.Raven=>22,_=>115};
    public static string TrophyLabel(Animal a)=>a.kind switch{
        Breed.Stag=>"Олений рог",Breed.Hind=>"Шкура",Breed.Raven=>"Маховые перья",_=>"Клыки кабана"};
    public Animal TrophyAt(Crew p){
        if(!ForestEnabled||p.task>=0||p.reload>0||p.cycling||p.actionTime>0||p.stroke!=SwingKind.Rest)return null;
        Animal best=null;float nearest=2.61f;
        foreach(var a in woods.den){
            if(a.mode!=Temper.Resting||!a.Draw)continue;
            V d=a.p+V.up*.2f-AtEyes(p);
            if(Flat(d)>=nearest||Mathf.Abs(a.p.y-p.p.y)>1.65f||V.Dot(d.normalized,p.Aim)<.52f||!Touch(p,a.p+V.up*.19f))continue;
            nearest=Flat(d);best=a;
        }
        return best;
    }
    bool GatherTrophy(int id,Crew p){
        if(Carrying(id)||Dragged(id)||RecoveryNear(p)||CanReachCase(id))return false;
        Animal a=TrophyAt(p);if(a==null)return false;
        if(p.cargo>=p.Capacity){Tell(id,"Для трофея нужна одна ячейка");return true;}
        a.mode=Temper.Gone;a.left=235;woodsDirty=true;
        p.cargo++;p.haul+=TrophyPrice(a);p.oddments++;
        PlayHands(p,Gesture.Search);
        Tell(id,TrophyLabel(a)+"    /    "+TrophyPrice(a)+" кр.","");
        AtWood(ForestCue.Fold,a.p);return true;
    }
}
