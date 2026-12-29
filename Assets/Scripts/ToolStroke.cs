using UnityEngine;
using V=UnityEngine.Vector3;

// Single source of time for the server, first person hands, co-op models and effects.
// A strike is committed on contact. Its return is part of the same cycle.
public static class ToolStroke {
    public const float Chop=.75f, Mine=.86f;
    public const float Impact=.54f;
    public static bool Active(int tool)=>tool==0||tool==6;
    public static float Period(int tool)=>tool==6?Mine:Chop;
    public static float Contact(int tool)=>Impact*Period(tool);
    public static float Phase(int tool,float seconds)=>Mathf.Repeat(seconds/Period(tool),1);
    public static int Count(int tool,float seconds,float at=Impact)=>Mathf.FloorToInt(seconds/Period(tool)+1-at+.00001f);
    public static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    public static float Bite(float t)=>Ease(.355f,Impact,t)*(1-Ease(.59f,.94f,t));
    public static float Lift(float t)=>Ease(0,.32f,t)*(1-Ease(.325f,Impact,t));
    public static float Slide(float t)=>Ease(0,.28f,t)*.118f-Ease(.31f,.527f,t)*.245f+Ease(.66f,.994f,t)*.127f;
    public static float Clock(Contract.Crew actor,Contract.HandPose motion){
        if(actor!=null&&actor.viewStroke>=0)return actor.viewStroke;
        if(motion.working)return motion.progress;
        return actor==null?0:actor.StrokeTime;
    }
}

public sealed partial class Contract {
    public enum SwingKind:byte { Rest, Free, Mining, Fragment }
    public static V VeinPoint=>PitOrigin+RareFace+new V(0,1.12f,-.817f);
    void StartStroke(Crew p,SwingKind kind){
        p.stroke=kind;p.cool=ToolStroke.Period(p.tool);
        p.device=p.cycling=p.scoped=false;p.actionTime=0;
    }
    void StepStroke(int id,Crew p,float dt){
        if(p.stroke==SwingKind.Rest)return;
        if(!ToolStroke.Active(p.tool)||p.Dead||p.actionTime>0||p.task>=0||Carrying(id)||Knocked(id)){
            p.stroke=SwingKind.Rest;return;
        }
        float hit=ToolStroke.Period(p.tool)-ToolStroke.Contact(p.tool);
        if(p.cool<=hit&&p.cool+dt>hit){
            if(p.stroke==SwingKind.Mining){
                if(p.tool==6&&pit.strikes<3&&FixtureAt(p)==Fixture.Geode&&p.speed<.1f){
                    if(pit.strikes==2&&!PlaceFind(PitOrigin+RareDrop,PackageKind.Crystal,GeodePrice))
                        Tell(id,"Сначала освободите место для тары");
                    else{
                        pit.strikes++;p.stroke=SwingKind.Fragment;
                        Tell(id,pit.strikes==3?"Геода в контейнере справа   /   Хрупкое":"Удар по жиле   "+pit.strikes+" / 3","pitCut");
                    }
                }
            }else if(p.stroke==SwingKind.Free&&p.tool==0)AxeBite(id,p);
        }
        if(p.cool<=0)p.stroke=SwingKind.Rest;
    }
}
