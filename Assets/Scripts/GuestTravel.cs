using UnityEngine;
using V=UnityEngine.Vector3;

// Guest-side visual prediction. Replay only the unacknowledged input window
// against the same local collisions and travel speeds as the server. No predicted
// position, item, damage or interaction result is sent back to the owner.
public sealed class GuestTravel
{
    const int Capacity=64;
    public const float Window=.52f;
    struct Sample{
        public float at,x,z,yaw;
        public bool run,aim,held,jump;
        public uint serial;
    }
    readonly Sample[] pending=new Sample[Capacity];
    readonly Contract.Crew[] nearby=new Contract.Crew[Contract.Limit];
    int first,count;
    uint lastSnapshot;
    bool valid,wasDeck;
    float fall,advanced;
    Sample current;
    public int Waiting=>count;
    public bool Changed(float x,float z,bool sprint,bool aim,bool hold)=>
        x!=current.x||z!=current.z||sprint!=current.run||aim!=current.aim||hold!=current.held;
    public void Record(uint serial,float time,float x,float z,float yaw,bool sprint,bool aim,bool hold,bool jump){
        if(count==Capacity){first=(first+1)%Capacity;count--;}
        current=new Sample{serial=serial,at=time,x=x,z=z,yaw=yaw,run=sprint,aim=aim,held=hold,jump=jump};
        pending[(first+count++)%Capacity]=current;
    }
    public void Clear(){
        first=count=0;valid=false;current=default;nearby[0]=null;
    }
    public V Position(Contract game,int slot,CharacterController body,uint frame,float now){
        var p=game.crew[slot];
        bool deck=game.Airborne&&!game.Transit&&game.OnDeck(p);
        if(valid&&wasDeck!=deck)Clear();
        wasDeck=deck;
        if(!game.live||game.gathering||p.Dead||p.panel!=Contract.PanelKind.None||game.Knocked(slot)||game.Dragged(slot)||game.Portage(slot)||game.Riding(slot)||game.Airborne&&!deck){
            if(body.enabled)body.enabled=false;
            // While another simulation drives this body, keep the last button
            // state for rate limiting, but discard all movement for replay.
            first=count=0;valid=false;nearby[0]=null;
            return p.p;
        }
        if(!valid||lastSnapshot!=frame){
            valid=true;lastSnapshot=frame;
            nearby[0]=p;
            if(!deck)game.map.PhysicsNear(nearby);
            while(count>0&&!MovementWire.Later(pending[first].serial,p.acceptedInput)){
                first=(first+1)%Capacity;count--;
            }
            body.enabled=false;
            body.transform.position=p.p;
            body.enabled=true;
            fall=p.fall;
            // Do not simulate across a long main-thread pause or a lost link.
            advanced=Mathf.Max(now-Window,count>0?pending[first].at:now);
        }
        if(now<=advanced)return body.transform.position;
        // A step can span a packet boundary. Keep the old direction up to the
        // new input's timestamp. The jump edge is consumed exactly once per replay.
        if(count==0){
            if(now-current.at<.08f)Move(game,p,slot,body,current,Mathf.Min(now-advanced,.05f),false);
        }else{
            float from=Mathf.Max(advanced,now-Window);
            for(int i=0;i<count;i++){
                var input=pending[(first+i)%Capacity];
                float end=i+1<count?pending[(first+i+1)%Capacity].at:now;
                float start=Mathf.Max(input.at,from);
                if(end<=start)continue;
                Move(game,p,slot,body,input,Mathf.Min(.08f,end-start),input.jump&&input.at>=from);
            }
        }
        advanced=now;
        return body.transform.position;
    }
    void Move(Contract game,Contract.Crew p,int id,CharacterController body,Sample input,float dt,bool jump){
        var position=body.transform.position;
        if(wasDeck){
            V drive=Quaternion.Euler(0,input.yaw,0)*V.ClampMagnitude(new V(input.x,0,input.z),1);
            fall=body.isGrounded?-2:Mathf.Max(-10,fall-19*dt);
            body.Move((drive*3.3f+V.up*fall)*dt);
            return;
        }
        float water=game.WalkWater(position);
        bool scope=input.aim&&p.tool==3&&p.reload<=0&&p.actionTime<=0&&p.task<0&&game.courier!=id;
        bool sprint=Contract.CanSprint(input.run,p,scope,water);
        V axis=V.ClampMagnitude(new V(input.x,0,input.z),1);
        V velocity=Contract.OnFoot(p,axis,input.yaw,sprint,scope);
        velocity=Contract.ThroughWater(position,velocity,water)*game.SapPace(id);
        if(game.courier==id)velocity*=.67f;
        velocity=game.PhaseForce(p,position,velocity);
        if(jump&&p.stamina>10&&(body.isGrounded||Mathf.Abs(fall+2)<.01f))fall=5.6f;
        fall=body.isGrounded&&fall<0?-2:fall-19*dt;
        V move=velocity*dt;
        move.y=fall*dt;
        move.x=Mathf.Clamp(position.x+move.x,-District.Limit,District.Limit)-position.x;
        move.z=Mathf.Clamp(position.z+move.z,-District.Limit,District.Limit)-position.z;
        body.Move(move);
    }
}

public sealed partial class Contract
{
    internal static bool CanSprint(bool wants,Crew p,bool scoped,float depth)=>
        wants&&!p.Dressing&&p.stamina>1&&p.cold<=0&&!scoped&&p.reload<=0&&depth<.28f;
    internal static V OnFoot(Crew p,V axis,float yaw,bool running,bool scope)=>
        Quaternion.Euler(0,yaw,0)*axis*(running?8.7f:5.25f)*(p.frame?1:1-.019f*p.cargo)*(scope?.46f:1f)*
        (p.Dressing?.64f:p.reload>0?.79f:1f)*(axis.z<0&&(p.tool==2||p.tool==3)&&p.cycling?.87f:1f);
    internal static V ThroughWater(V at,V velocity,float water)=>
        water>.08f?velocity*(District.Marsh(at)?.53f:Mathf.Lerp(.91f,.49f,water)):velocity;
}
