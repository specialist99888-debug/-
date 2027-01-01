using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Shift
{
    void BearAlert(float mx){
        if(me.Dead)return;
        float progress=0;
        string label=null;Color ink=Coral;
        bool handsFull=game.Carrying(local);
        bool ready=me.flashes>0&&me.blind<=0&&game.courier!=local;
        if(game.Warning){
            label=game.Recording?"НА ЖИВЦА   /   К защите дизеля":game.prey==local?"ВАШ СЛЕД   /   Погасите фонарь и укройтесь":"СЛЕД   /   "+(game.crew[game.prey]?.name??"Бригада");
            progress=1-game.warning/Contract.TrailWarning;ink=Gold;
        }else if(game.hunting&&me.Near(game.bear,38)){
            float range=Contract.Flat(me.p-game.waveOrigin);
            if(game.waveRadius>0&&range<=Contract.WaveEnd&&range>game.waveRadius&&game.WaveReaches(me,game.waveOrigin)){
                label=handsFull?"G   Бросьте груз и прыгайте":"ПРОБЕЛ   /   Перепрыгните волну";
                progress=game.waveRadius/Mathf.Max(.1f,range);
            }else if(game.woods.tell>0&&game.InSwipe(me)){
                bool swipe=game.woods.move==Contract.Instinct.Sweep;
                label=swipe?"ВЗМАХ   /   Отступите":"КОРНИ   /   В сторону или прыжок";
                progress=1-game.woods.tell/game.TellLength;
            }else if(game.woods.resin[local]>0){
                label=ready?"СМОЛА   /   X   Сбросить вспышкой":"СМОЛА   /   Движение замедлено";
                progress=game.woods.resin[local]/3.22f;
            }else if(!game.HeartInView(me)){
                return;
            }else if(game.ChargingUp&&me.Near(game.bear,25)){
                ready&=game.FlashOnTarget(me)&&game.CanBlind;
                label=game.Recording&&!game.FieldTape.roar&&game.threat==Contract.Threat.Howl?
                   "РЁВ   /   За укрытие, дайте записать":game.threat==Contract.Threat.Howl?
                   (game.InSearchlight&&ready?"РЁВ   /   X   Спасти прожектор":ready?"РЁВ   /   X   Вспышка или укрытие":"РЁВ   /   За укрытие"):
                   (handsFull?"ТОПОТ   /   G   Освободите руки":"ТОПОТ   /   Прыгните перед волной");
                progress=1-game.brace/game.AttackDuration;
            }else if(game.rushing){
                label="РЫВОК   /   В сторону";
                progress=1-game.ChargeReady/.93f;
            }else if(game.windup>0&&me.Near(game.bear,10)){
                label="ЗАМАХ   /   Назад";
                progress=1-game.windup/1.27f;
            }else if(game.WeakSpot){
                ink=Gold;label="СЕРДЦЕ ОТКРЫТО   /   "+Mathf.CeilToInt(game.bossHP)+" ОЗ";
                progress=Mathf.Min(game.stun/game.ExposureTime,1-game.wound/game.WoundLimit);
            }else if(game.woods.brake>0){
                ink=Gold;label=ready?"ТРОС   /   X   Вспышка в грудь":"ТРОС   /   Светите в грудь";
                progress=game.woods.brake/5.7f;
            }else if(game.ward>0&&me.Near(game.bear,25)){
                ink=Dim;label="ПАНЦИРЬ   /   Ещё "+Mathf.CeilToInt(game.ward)+" с";
                progress=game.ward/game.WardPeriod;
            }else if(game.scorch>.04f){
                ink=Gold;label="ДЕРЖИТЕ ЛУЧ НА ГРУДИ";progress=game.scorch*.25f;
            }else if(game.withdraw<=0&&me.Near(game.bear,24)&&ready&&game.CanBlind&&game.FlashOnTarget(me)){
                ink=Snow;label="X   Вспышка в грудь";progress=0;
            }
        }
        if(label==null)return;
        RectFill(mx-206,60,412,39,Ink,6);Label(mx-203,60,406,33,label,16,ink,1);
        if(progress>0)Meter(mx-194,93,388,4,progress,ink);
    }

    // One dynamic mesh for the entire travelling break in the ground. All
    // positions are sampled from the host radius, even if a snapshot was lost.
    Mesh breakMesh;
    const int Arcs=128,StrideArc=10;
    readonly V[] fracture=new V[Arcs*StrideArc];
    Transform brokenGround;
    static float Pebble(int seed)=>Mathf.Repeat(Mathf.Sin(19.316f*seed+17.92f)*3476.923f,1);
    void InitBreak(){
        var triangles=new int[Arcs*12];
        int[] arc={0,1,2,2,3,0,4,5,6,7,8,9};
        var colors=new Color32[fracture.Length];var normals=new V[fracture.Length];
        for(int i=0;i<Arcs;i++){
            int b=i*StrideArc;

            for(int j=0;j<12;j++)triangles[i*12+j]=b+arc[j];
            for(int j=0;j<StrideArc;j++){
                colors[b+j]=Geo.C(j<4?(Pebble(i+8)>.76f?"!ffb967":Pebble(i+3)<.24f?"7b261c":"!ed662b"):j<7?"60352a":i%3==0?"!fb8c33":"b16941");
                normals[b+j]=V.up;
            }
        }
        var stub=new Geo();
        stub.Tri(V.zero,V.forward,V.right,"6c5043");
        brokenGround=stub.Make(transform,"Разлом почвы");
        var holder=brokenGround.GetComponent<MeshFilter>();
        Destroy(holder.sharedMesh);
        breakMesh=new Mesh{name="Земля и щепа"};
        breakMesh.MarkDynamic();breakMesh.vertices=fracture;breakMesh.normals=normals;
        breakMesh.colors32=colors;breakMesh.triangles=triangles;
        holder.sharedMesh=breakMesh;
        brokenGround.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    static V BreakFoot(V p){
        p=District.Ground(p);
        if(District.Site(p,33)==1)p.y=Mathf.Max(p.y,District.Sites[1].y+.273f);
        return p;
    }
    void ShowShockwave(bool title){
        if(title||!game.hunting||game.waveRadius<=0||!me.Near(game.waveOrigin,60)){
            if(brokenGround&&brokenGround.gameObject.activeSelf)brokenGround.gameObject.SetActive(false);
            return;
        }
        if(!brokenGround)InitBreak();
        brokenGround.gameObject.SetActive(true);
        float r=game.waveRadius;
        float power=Mathf.Clamp01((Contract.WaveEnd-r)*.55f);
        V center=game.waveOrigin;
        V Rim(int i){
            float angle=(i%Arcs)*2*Mathf.PI/Arcs;
            float jagged=r+(Pebble(i%Arcs)-.5f)*Mathf.Min(.37f,r*.044f);
            return BreakFoot(center+new V(Mathf.Cos(angle),0,Mathf.Sin(angle))*jagged)+V.up*.047f;
        }
        V a=Rim(0);
        for(int i=0;i<Arcs;i++){
            V b=Rim(i+1);
            V side=(b-a).normalized;
            V outwards=new V(side.z,0,-side.x);
            int k=i*StrideArc;
            float t=Pebble(i);
            V mid=V.Lerp(a,b,.38f);
            V crest=V.up*(.032f+.13f*t*t)*power;
            fracture[k]=a;fracture[k+1]=b;
            fracture[k+2]=b+crest-outwards*(.041f+.095f*t);
            fracture[k+3]=a+crest-outwards*(.041f+.095f*t);
            fracture[k+4]=a-outwards*(.022f+.182f*t);
            fracture[k+5]=V.Lerp(a,b,.38f+t*.55f)-outwards*.18f;
            fracture[k+6]=mid+V.up*(.054f+.44f*t*t)*power-outwards*(.21f+1.04f*t);
            float f=Mathf.Repeat(r*.37f+t*4,1);
            V rock=mid+V.up*(4*f*(1-f)*(.53f+t*.71f))*power-outwards*(.2f+1.93f*f);
            float piece=(.048f+t*.08f)*power;
            fracture[k+7]=rock-side*piece;
            fracture[k+8]=rock+side*piece;
            fracture[k+9]=rock+V.up*piece*1.6f+outwards*piece;
            a=b;
        }
        breakMesh.vertices=fracture;
        breakMesh.bounds=new Bounds(center,new V(35,25,35));
    }
}
