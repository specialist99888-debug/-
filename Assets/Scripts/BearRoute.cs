using System;
using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Contract
{
    // One bounded, reusable local search for the host. Walls, tree trunks,
    // cargo, gates and the cabin roof are checked against the actual scene.
    // The paw line clears stumps and shallow curbs, not a waist-high crate.
    const float BodyRadius=1.12f;
    readonly Collider[] obstacles=new Collider[32];
    readonly BearPath course=new();
    float replan,waitForPath;
    bool stoppedAtCover;
    V lastFoot;

    bool BearSpace(V at,float margin=0){
        if(departure<=0&&(Mathf.Abs(at.x)>District.Limit+1||Mathf.Abs(at.z)>District.Limit+1))return false;
        if(BearRoom.Blocked(at,margin))return false;
        float radius=BodyRadius+margin;
        // A newly built gate may not yet have been drawn on this host tick.
        if(Mathf.Abs(at.x)<14&&Mathf.Abs(at.z)<14){
            float along=radius+.17f,across=4+radius;
            if(Mathf.Abs(at.x)<across&&(
                gates[0]!=0&&!open[0]&&Mathf.Abs(at.z-11.74f)<along&&!(departure>0&&wayOut==0)||
                gates[2]!=0&&!open[2]&&Mathf.Abs(at.z+11.74f)<along&&!(departure>0&&wayOut==2)))return false;
            if(Mathf.Abs(at.z)<across&&(
                gates[1]!=0&&!open[1]&&Mathf.Abs(at.x-11.74f)<along&&!(departure>0&&wayOut==1)||
                gates[3]!=0&&!open[3]&&Mathf.Abs(at.x+11.74f)<along&&!(departure>0&&wayOut==3)))return false;
        }
        int n=Physics.OverlapCapsuleNonAlloc(at+V.up*1.89f,at+V.up*5.7f,radius,obstacles,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++){
            // The ground follows District.Height. Props in the second mesh stand solid.
            // A worker is prey, never a pathfinding wall.
            if(obstacles[i] is CharacterController||map.IsTerrain(obstacles[i]))continue;
            return false;
        }
        return true;
    }

    bool ClearRun(V from,V to,float padding=.05f){
        float dist=Flat(to-from);
        int n=Mathf.Max(1,Mathf.CeilToInt(dist/.56f));
        for(int i=1;i<=n;i++)
            if(!BearSpace(Footing(V.Lerp(from,to,(float)i/n)),padding))return false;
        return true;
    }

    // Nodes are centred on the animal so there is no snapping to a navmesh
    // and no gap between a streamed collision tile and a precomputed route.
    sealed class BearPath
    {
        const int Half=23,Width=Half*2+1,Size=Width*Width,Start=Size/2;
        readonly float Cell;
        readonly Horror animal;
        // Small creatures share the bounded search and corner checks. They use
        // their own footprint and a finer grid, and allocate a map only on demand.
        public BearPath(Horror guest=null){animal=guest;Cell=guest==null?1.24f:.69f;}
        V Position(Contract c)=>animal==null?c.bear:animal.pos;
        V Floor(Contract c,V p)=>animal==null?c.Footing(p):District.Ground(p);
        bool Clear(Contract c,V p,float margin)=>animal==null?c.BearSpace(p,margin):c.CreatureSpace(animal,p,margin);
        readonly V[] points=new V[Size];
        readonly byte[] state=new byte[Size];
        readonly float[] cost=new float[Size],f=new float[Size];
        readonly int[] parent=new int[Size],heap=new int[Size+1],slot=new int[Size];
        readonly V[] waypoints=new V[Size];
        V origin;
        int heapCount,count;
        public V goal;
        public bool Active=>count>0;

        public void Clear(){count=0;}
        void Queue(int id){
            int k=slot[id];
            if(k==0)k=++heapCount;
            while(k>1&&f[id]<f[heap[k/2]]){
                heap[k]=heap[k/2];
                slot[heap[k]]=k;
                k/=2;
            }
            heap[k]=id;slot[id]=k;
        }
        int Pop(){
            int id=heap[1],last=heap[heapCount--],k=1;
            while(2*k<=heapCount){
                int j=2*k;
                if(j<heapCount&&f[heap[j+1]]<f[heap[j]])j++;
                if(f[last]<=f[heap[j]])break;
                heap[k]=heap[j];slot[heap[k]]=k;k=j;
            }
            heap[k]=last;slot[last]=k;slot[id]=0;
            return id;
        }
        bool Open(Contract c,int i){
            if(state[i]!=0)return state[i]!=1;
            V p=origin+new V((i%Width-Half)*Cell,0,(i/Width-Half)*Cell);
            points[i]=Floor(c,p);
            state[i]=(byte)(Clear(c,points[i],.096f)?2:1);
            return state[i]==2;
        }
        public bool Plot(Contract c,V end){
            origin=Position(c);goal=end;heapCount=count=0;
            Array.Clear(state,0,Size);Array.Clear(slot,0,Size);
            points[Start]=origin;cost[Start]=f[Start]=0;
            int closest=Start;
            float best=Flat(goal-origin);
            Queue(Start);
            // Bound failed searches for inaccessible targets (e.g. behind
            // an office desk). Remember the best reachable approach instead.
            int budget=animal==null?630:230;
            while(heapCount>0&&budget-->0){
                int i=Pop();state[i]=3;
                V here=points[i];
                float left=Flat(goal-here);
                if(left<best-.03f){closest=i;best=left;}
                if(left<Cell*.74f)break;
                int x=i%Width,z=i/Width;
                if(x==0||x==Width-1||z==0||z==Width-1)continue;
                for(int v=-1;v<=1;v++)for(int u=-1;u<=1;u++){
                    int j=i+u+v*Width;
                    if(state[j]==3||!Open(c,j))continue;
                    bool diagonal=u!=0&&v!=0;
                    if(diagonal&&(!Open(c,i+u)||!Open(c,i+v*Width)))continue;
                    V next=points[j];
                    float rise=Mathf.Abs(next.y-here.y);
                    float path=cost[i]+Cell*(diagonal?1.414214f:1)+rise*.4f+Mathf.Max(0,rise-1.11f);
                    if(slot[j]>0&&path>=cost[j])continue;
                    if(animal!=null&&rise>.66f||!Clear(c,Floor(c,(here+next)*.5f),.055f))continue;
                    float water=District.Depth(next);
                    if(water>.55f&&animal?.species!=Species.Drowned)path+=Mathf.Min(1.7f,water*.6f);
                    if(slot[j]>0&&path>=cost[j])continue;
                    parent[j]=i;cost[j]=path;f[j]=path+Flat(next-goal)*1.12f;
                    Queue(j);
                }
            }
            for(int i=closest;i!=Start;i=parent[i])waypoints[count++]=points[i];
            return Active;
        }
        public bool Next(Contract c,out V step){
            V position=Position(c);
            while(count>0&&Flat(position-waypoints[count-1])<(animal==null?.31f:.23f))count--;
            if(count==0){step=default;return false;}
            // String-pull only a handful of nodes. Check the full shoulder
            // width when trimming a bend to avoid cutting a corner at speed.
            for(int k=Math.Max(0,count-6);k<count-1;k++){
                if(animal==null?c.ClearRun(position,waypoints[k]):c.CreatureRun(animal,waypoints[k],.032f)){count=k+1;break;}
            }
            step=waypoints[count-1];
            return true;
        }
    }

    void ResetPath(){
        course.Clear();replan=waitForPath=0;lastFoot=bear;stoppedAtCover=false;
    }

    void Turn(V dir,float dt){
        if(dir.sqrMagnitude<.001f)return;
        float heading=Mathf.MoveTowardsAngle(Heading(face),Heading(dir),dt*185);
        face=Quaternion.Euler(0,heading,0)*V.forward;
    }

    void WalkTo(V destination,float speed,float dt,bool backing=false)
    {
        if(speed<=0||dt<=0)return;
        float distance=Flat(destination-bear);
        if(distance<.08f){ResetPath();return;}
        if(Flat(lastFoot-bear)>2.1f)ResetPath();
        replan-=dt;waitForPath-=dt;
        if(Flat(destination-course.goal)>8.4f||replan<=0&&Flat(destination-course.goal)>2.25f)
            ResetPath();
        V steer=destination,dir=FlatDir(destination-bear);
        if(course.Active&&!course.Next(this,out steer))ResetPath();
        if(!course.Active){
            if(waitForPath>0){Turn(dir,dt);return;}
            steer=destination;
            V probe=bear+dir*Mathf.Min(distance,3.8f);
            if(!ClearRun(bear,probe)){
                replan=.84f;
                if(!course.Plot(this,destination)||!course.Next(this,out steer)){
                    if(BearSpace(bear)){
                        stoppedAtCover=true;waitForPath=.63f;
                        if(!backing)Turn(dir,dt);
                        return;
                    }
                    // If a wall was built around him, walk out toward free
                    // ground. Never snap to a waypoint on the other side.
                    steer=destination;
                    for(int i=0;i<16;i++){
                        V escape=Quaternion.Euler(0,((i&1)==0?1:-1)*((i+1)/2)*22.5f,0)*dir;
                        if(!BearSpace(Footing(bear+escape*2.7f)))continue;
                        steer=bear+escape*2.7f;break;
                    }
                }
            }
        }
        V heading=FlatDir(steer-bear);
        float step=Mathf.Min(speed*dt,Flat(steer-bear));
        if(!backing){
            Turn(heading,dt);
            if(departure<=0)step*=Mathf.Lerp(.48f,1,Mathf.InverseLerp(-.16f,.74f,V.Dot(heading,face)));
        }
        V next=Footing(bear+heading*step);
        // Keep travel speed continuous along the climb. The jump over a
        // locked gate at dawn already has its own vertical trajectory.
        if(departure<=0&&(next-bear).sqrMagnitude>step*step*1.04f){
            step*=Mathf.Clamp01(step/(next-bear).magnitude);
            next=Footing(bear+heading*step);
        }
        if(!BearSpace(next)&&BearSpace(bear)){
            stoppedAtCover=true;course.Clear();waitForPath=0;
            return;
        }
        stoppedAtCover=false;
        bear=lastFoot=next;bearPace=Mathf.Clamp01(step/(dt*8));
    }
}
