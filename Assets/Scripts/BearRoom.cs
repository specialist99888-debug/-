using UnityEngine;
using V=UnityEngine.Vector3;

// Keep the big rig out of occupied rooms without closing a doorway, adding
// player colliders or widening the animal's path through every tree in the forest.
internal sealed class BearRoom
{
    internal readonly V center,door;
    internal readonly float x,z,top,stand;
    BearRoom(V floor,float halfWidth,float halfDepth,float height,float offset=0,float clearance=5.23f){
        center=floor;x=halfWidth;z=halfDepth;top=floor.y+height;stand=clearance;
        door=floor+new V(offset,0,-halfDepth);
    }
    static readonly BearRoom[][] places=Build();
    static BearRoom[][] Build(){
        var cells=new BearRoom[District.Sites.Length+1][];
        V At(int i,float x,float z)=>District.Sites[i]+new V(x,0,z);
        BearRoom Locker(int i)=>new(District.Sites[i]+Contract.ArchiveOffset,3.10f,3.11f,3.46f);
        cells[0]=new[]{Locker(0)};
        cells[1]=new[]{Locker(1),new BearRoom(At(1,-14,5.48f),3.97f,3.9f,6.83f),
            new BearRoom(At(1,14,12),3.97f,3.9f,6.83f),new BearRoom(At(1,0,19),3.97f,3.9f,9.86f)};
        cells[2]=new[]{Locker(2),new BearRoom(At(2,4,10.05f),22.92f,18.05f,12.97f,-4)};
        cells[3]=new[]{Locker(3),new BearRoom(At(3,-10.51f,-5.09f),4.18f,4.14f,4.54f,1.71f)};
        cells[4]=new[]{Locker(4),new BearRoom(At(4,0,2.04f),14,15.98f,6.91f)};
        cells[5]=new[]{Locker(5)};
        // The camp has narrow paths between the western gate and the porch.
        // Leave those paths open. Its doorway faces east and Siege owns it.
        cells[6]=new[]{new BearRoom(Contract.Lodge,2.81f,3.95f,3.36f,0,1.27f)};
        return cells;
    }
    internal float DistanceSq(V p){
        float a=Mathf.Max(0,Mathf.Abs(center.x-p.x)-x);
        float b=Mathf.Max(0,Mathf.Abs(center.z-p.z)-z);
        return a*a+b*b;
    }
    internal static bool Closest(V p,float within,out BearRoom room){
        room=default;
        int cell;
        if(Mathf.Abs(p.x)<30&&Mathf.Abs(p.z)<30)cell=6;
        else if((cell=District.Site(p,48))<0)return false;
        float best=within*within;
        foreach(var r in places[cell]){
            float dist=r.DistanceSq(p);
            if(dist>=best)continue;
            room=r;best=dist;
        }
        return room!=null;
    }
    internal static bool Blocked(V p,float margin){
        if(!Closest(p,5.25f+margin,out var r))return false;
        float pad=r.stand+margin;
        return r.DistanceSq(p)<pad*pad;
    }
}

public sealed partial class Contract
{
    // Only the last observed position or a fresh noise can trigger this.
    // Once the trail runs cold SearchTrail heads back to the lit camp.
    bool WatchDoor(float dt){
        if(enteringCamp||Flat(lastSeen-bear)>46||
           !BearRoom.Closest(lastSeen,.32f,out var room)||room.stand<2||
           lastSeen.y>room.top)return false;
        // Approach from outside, pause at the threshold, then sweep to
        // either side. Constant resin scent must not reset the sweep.
        float phase=Mathf.Repeat(senseClock,10);
        float sidestep=phase<3.8f?0:phase<6.9f?1:-1;
        V entrance=room.door-V.forward*(room.stand+.91f);
        V target=entrance+V.right*(sidestep*shoulder*Mathf.Min(4.6f,room.x));
        if(Flat(entrance-bear)>12)target=entrance;
        if(Flat(target-bear)<1.02f||stoppedAtCover&&Flat(target-bear)<2.8f){
            huntingMode=HuntingMode.Listening;
            Turn(room.door-bear,dt*.8f);
        }else{
            huntingMode=HuntingMode.Circling;
            WalkTo(target,Flat(entrance-bear)>12?8.1f:4.7f,dt);
        }
        return true;
    }
}
