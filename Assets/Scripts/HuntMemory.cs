using System;
using System.IO;
using UnityEngine;

public sealed partial class Contract
{
    // Private state for the host checkpoint. Never send invisible tracks as
    // part of the movement stream. Replot paths against the restored scene.
    const int HuntMagic=0x31544e48;
    bool Fresh(BearPrint t)=>hunting&&t.life>0&&senseClock-t.born<=t.life&&
                             (uint)t.owner<Limit&&crew[t.owner]!=null;
    void WriteHuntMemory(BinaryWriter w){
        foreach(var h in horrors){
            w.Write((byte)h.species);
            w.Write(h.marked);Write(w,h.mark);
            w.Write(h.lost);w.Write(h.blocked);w.Write((sbyte)h.flank);
        }
        for(int i=0;i<Limit;i++){
            int hook=Dragged(i)&&hooks[i]!=null&&hooks[i].mode==Hunt.Recover?Array.IndexOf(horrors,hooks[i]):-1;
            w.Write((sbyte)hook);
        }
        w.Write(trailSample);w.Write(previousSight);w.Write(lookCooldown);
        int n=0;foreach(var t in tracks)if(Fresh(t))n++;
        w.Write((byte)n);
        for(int k=0;k<tracks.Length;k++){
            var t=tracks[(traceCursor+k)%tracks.Length];
            if(!Fresh(t))continue;
            w.Write((byte)t.owner);w.Write(t.born);w.Write(t.reach);w.Write(t.life);Write(w,t.spot);
        }
    }
    void ReadHuntMemory(BinaryReader r){
        foreach(var h in horrors){
            var kind=(Species)r.ReadByte();
            if(kind>Species.Mimic||h.mode!=Hunt.Dormant&&h.species!=kind)throw new InvalidDataException("Существо");
            h.species=kind;h.marked=r.ReadBoolean();h.mark=Read(r);
            h.lost=r.ReadSingle();h.blocked=r.ReadSingle();h.flank=r.ReadSByte();
            if(!(h.mark.sqrMagnitude<5000000f&&h.lost>=0&&h.lost<120&&h.blocked>=0&&h.blocked<120&&h.flank>=-1&&h.flank<=1))
                throw new InvalidDataException("След существа");
        }
        for(int i=0;i<Limit;i++){
            int k=r.ReadSByte();
            if(k< -1||k>=Limit||k>=0&&(!Dragged(i)||horrors[k].species!=Species.Drowned||horrors[k].mode!=Hunt.Recover))
                throw new InvalidDataException("Трос");
            if(k>=0)hooks[i]=horrors[k];
            else towTime[i]=0;
        }
        trailSample=r.ReadSingle();previousSight=r.ReadSingle();lookCooldown=r.ReadSingle();
        int n=r.ReadByte();
        if(n>tracks.Length||!(trailSample>=0&&trailSample<=.73f&&float.IsFinite(previousSight)&&
            float.IsFinite(lookCooldown)&&float.IsFinite(senseClock)&&float.IsFinite(lastEvidence)))
            throw new InvalidDataException("Время погони");
        for(int i=0;i<n;i++){
            var t=tracks[i]=new BearPrint{owner=r.ReadByte(),born=r.ReadSingle(),reach=r.ReadSingle(),life=r.ReadSingle(),spot=Read(r)};
            if(!((uint)t.owner<Limit&&t.born>=0&&t.born<=senseClock&&t.reach>0&&t.reach<1024&&
                t.life>0&&t.life<=60&&t.spot.sqrMagnitude<5000000f))throw new InvalidDataException("Отпечаток");
        }
        traceCursor=n%tracks.Length;
    }
}
