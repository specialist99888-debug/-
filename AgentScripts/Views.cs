using System;
using UnityEngine;
using UnityEngine.Rendering;
using System.IO;
using System.Reflection;
using System.Globalization;
using V=UnityEngine.Vector3;

// Offline inspection of the game camera. No desktop capture, input or player preferences.
public static class Views {
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying||SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)
            throw new Exception("Needs a graphical batch editor in Play mode");
        var shift=UnityEngine.Object.FindFirstObjectByType<Shift>();
        var render=typeof(Shift).GetMethod("RenderWorld",Hidden);
        var hand=(HandArt)typeof(Shift).GetField("hands",Hidden).GetValue(shift);
        var body=((CharacterController[])typeof(Shift).GetField("bodies",Hidden).GetValue(shift))[0];
        var cam=shift.eye; var before=RenderTexture.active;
        var log="";
        shift.StartContract(0); var c=shift.game;var p=c.crew[0];
        p.longGun=p.shellGun=true;
        var vol=shift.GetComponent<Volume>();
        bool prior=vol.enabled;
        void Set(object obj,string key,object value)=>obj.GetType().GetField(key,Hidden).SetValue(obj,value);
        foreach(var line in File.ReadAllLines("Logs/Views.txt")){
            var parts=line.Split('|');
            var a=parts[0].Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
            if(a.Length==0||a[0].StartsWith("#"))continue;
            float F(int i,float d=0)=>i<a.Length?float.Parse(a[i],CultureInfo.InvariantCulture):d;
            float Opt(string name,float d=0){
                if(parts.Length<2)return d;
                foreach(string opt in parts[1].Split(' ')){
                    var pair=opt.Split('=');
                    if(pair.Length==2&&pair[0]==name)return float.Parse(pair[1],CultureInfo.InvariantCulture);
                }
                return d;
            }
            int width=(int)F(8,960),height=width*9/16;
            string name=Path.GetFileName(a[0]);
            var rt=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var shot=new Texture2D(width,height,TextureFormat.RGB24,false);
            var prev=cam.targetTexture;float previousFov=cam.fieldOfView;
            try {
                cam.targetTexture=rt;cam.aspect=width/(float)height;
                var point=District.Ground(new V(F(1),0,F(2)))+V.up*F(9,.04f);
                point.y=Opt("feet",point.y);
                body.enabled=false;p.p=point;body.transform.position=p.p;body.enabled=true;
                c.map.PhysicsNear(c.crew);Physics.SyncTransforms();
                Set(shift,"yaw",p.yaw=F(3));Set(shift,"pitch",p.pitch=F(4));
                p.tool=(int)F(5);c.time=F(6,35);p.beam=F(7)>0;
                c.state=Opt("landing")>0?Contract.Result.Evacuation:Contract.Result.Live;
                c.flood=c.boosted=Opt("grid")>0;
                c.day=(int)Opt("day",c.state==Contract.Result.Evacuation?3:1);
                int page=(int)Opt("page",-1);
                if(page>=0){
                    c.cash=(int)Opt("cash",620);c.receipts=(int)Opt("receipts",Mathf.Max(0,c.cash-90));c.paid=(int)Opt("paid",810);
                    var showTablet=typeof(Shift).GetMethod("OpenTablet",Hidden);
                    showTablet.Invoke(shift,new[]{Enum.ToObject(showTablet.GetParameters()[0].ParameterType,page),(object)(int)Opt("shelf")});
                }else typeof(Shift).GetMethod("Show",Hidden).Invoke(shift,new object[]{Shift.ScreenMode.Play});
                vol.enabled=F(10)==0;
                c.keyring=(int)Opt("archive");
                c.stations[0]=2;c.stations[4]=(byte)Opt("lab");c.sawTime=F(11);p.tar=(int)F(12);c.bossHP=c.bossMax=4800;
                c.bear=District.Ground(p.p+Quaternion.Euler(0,p.yaw,0)*V.forward*Opt("beyond",16));
                c.face=Quaternion.Euler(0,p.yaw,0)*V.back;
                c.bearFall=0;c.InitHorrors();
                c.snarl=Opt("snarl");c.snarlReach=Opt("dist",5);
                c.spotted=Opt("spotted")>0;c.huntingMode=(Contract.HuntingMode)(int)Opt("hunt",2);
                ((PineAudio)typeof(Shift).GetField("sound",Hidden).GetValue(shift)).Startles=Opt("calm")==0;
                c.threat=(Contract.Threat)(int)Opt("threat");
                c.brace=Opt("brace");c.impactTime=Opt("impact");c.waveRadius=Opt("radius");
                c.dayVisit=Opt("visit");c.rushing=Opt("rush")>0;c.stun=Opt("stun");
                var blood=typeof(Shift).GetMethod("UpdateBlood",Hidden);
                blood.Invoke(shift,new object[]{.005f,true});
                int mob=(int)Opt("mob",-1);
                if(mob>=0){
                    var front=Quaternion.Euler(0,p.yaw,0)*V.forward;
                    var aim=District.Ground(p.p+front*Opt("dist",mob==5?12:5));
                    object h=((Array)typeof(Contract).GetField("horrors",Hidden).GetValue(c)).GetValue(0);
                    void Put(string name,object value){
                        var fld=h.GetType().GetField(name);
                        fld.SetValue(h,fld.FieldType.IsEnum?Enum.ToObject(fld.FieldType,value):value);
                    }
                    if(mob==5){c.face=Quaternion.Euler(0,Opt("turn"),0)*-front;c.bear=aim;c.waveOrigin=District.Ground(aim-front*2.72f);}
                    if(mob<5){Put("mode",2);Put("species",mob);Put("pos",aim);Put("yaw",Mathf.DeltaAngle(0,p.yaw+Opt("turn",180)));}
                    float age=Opt("age",-1);
                    var root=(Transform)typeof(Shift).GetField("horrorRoot",Hidden).GetValue(shift);
                    c.ShowHorrors(root,p.p,0);
                    if(age>=0){
                        for(float t=0;;t=Mathf.Min(age,t+.018f)){
                            if(mob==5){c.bossHP=0;c.bearFall=Contract.BearFallDuration-t;}
                            else {Put("mode",9);Put("left",Contract.FallDuration-t);c.ShowHorrors(root,p.p,t);}
                            blood.Invoke(shift,new object[]{.018f,false});
                            if(t>=age)break;
                        }
                    }
                }
                p.task=-1;p.reload=0;p.tube=6;p.ammo=(int)Opt("ammo",12);p.mag=5;p.rounds=15;
                p.cycling=p.device=false;p.cool=0;
                p.baton=p.launcher=true;p.rockets=3;p.coils=4;
                if(Opt("device",-1)>=0){
                    p.device=true;p.cool=(p.tool==Contract.Launcher?Contract.FlareCycle:p.tool==Contract.Prod?Contract.ProdCycle:Contract.PulseCycle)-Opt("device");
                }
                if(F(13)>0)p.reload=F(13);
                if(Opt("load",-1)>=0){
                    p.reloadStart=(int)Opt("before",0);p.reloadCount=(int)Opt("count",p.MagSize-p.reloadStart);
                    p.reload=p.ReloadDuration-Opt("load");
                    if(p.tool==2)p.tube=p.reloadStart+GunTiming.Seated(p.ReloadAge,p.reloadCount);
                    if(p.tool==3)p.mag=p.reloadStart+(p.ReloadAge>=GunTiming.Latch?p.reloadCount:0);
                }
                if(Opt("shot",-1)>=0){
                    p.cycling=true;p.cool=(p.tool==2?GunTiming.Pump:GunTiming.Bolt)-Opt("shot");
                }
                p.actionTime=0;c.courier=-1;
                if(Opt("hand")>0){
                    p.action=(Contract.Gesture)Opt("hand");
                    p.actionTime=Contract.GestureDuration(p.action)*(1-Opt("phase",.54f));
                }
                if(Opt("work",-1)>=0){
                    int kind=(int)Opt("work");
                    int node=c.map.nodes.FindIndex(item=>item.kind==kind);p.task=node;
                    p.progress=Opt("sec",c.Duration(node)*Opt("phase",.49f));
                    if(Opt("approach")!=0){
                        var loc=c.map.nodes[node].p;
                        point=District.Ground(loc-Quaternion.Euler(0,p.yaw,0)*V.forward*Opt("approach"))+V.up*.04f;
                        body.enabled=false;p.p=point;body.transform.position=p.p;body.enabled=true;
                        c.map.PhysicsNear(c.crew);Physics.SyncTransforms();
                        if(Opt("centre")>0){
                            var aim=Quaternion.LookRotation(c.WorkContact(p).Value-p.p-1.62f*V.up).eulerAngles;
                            Set(shift,"yaw",p.yaw=aim.y);Set(shift,"pitch",p.pitch=aim.x);
                        }
                    }
                }
                Array.Clear(c.stars,0,c.stars.Length);Array.Clear(c.beacons,0,c.beacons.Length);
                var heading=Quaternion.Euler(0,p.yaw,0);
                if(Opt("anomaly")>0){
                    float distance=Opt("anomaly");
                    point=District.Ground(c.Anomaly-heading*V.forward*distance)+V.up*.04f;
                    body.enabled=false;p.p=point;body.transform.position=p.p;body.enabled=true;
                    c.map.PhysicsNear(c.crew);Physics.SyncTransforms();
                }
                if(Opt("mark")>0)c.beacons[0]=new Contract.Mark{at=District.Ground(point+heading*new V(-1.3f,0,Opt("mark"))),seconds=124};
                if(Opt("star")>0)c.stars[0]=new Contract.FireStar{start=point+V.up*1.6f,
                    end=District.Ground(point+heading*new V(1.34f,0,Opt("star")))+V.up*.09f,age=Opt("flight",4),flight=.41f};
                c.freight.Place((int)Opt("day",1));
                if(c.crew[1]!=null)c.Remove(1);
                Array.Clear(c.lost,0,c.lost.Length);
                p.hp=100;
                if(Opt("soak")>0){
                    c.Add(1,"Север");
                    c.crew[1].p=District.Ground(p.p+heading*new V(.37f,0,2.1f))+V.up*.04f;
                    c.crew[1].yaw=p.yaw+170;
                    typeof(Contract).GetMethod("Hurt",Hidden).Invoke(c,new object[]{p,110f});
                }
                if(Opt("aid")>0){
                    c.Add(1,"Север");
                    var q=c.crew[1];q.p=District.Ground(p.p+heading*new V(-.28f,0,Opt("aid")))+V.up*.04f;
                    q.yaw=p.yaw+Opt("angle");q.cargo=2;q.haul=180;q.load[2]=2;
                    typeof(Contract).GetMethod("Hurt",Hidden).Invoke(c,new object[]{q,110f});
                    if(Opt("help")>0){p.task=c.FirstAid+1;p.progress=Opt("help")*Contract.AidTime;}
                }
                int lift=(int)Opt("haul");
                if(lift>0){
                    c.freight.lead=0;c.freight.lift=1;c.freight.bearing=Opt("turn",p.yaw);
                    c.freight.centre=p.p+V.up*.912f+c.freight.Forward*1.008f;
                    c.freight.noise=7;
                    if(lift==1)typeof(Contract).GetMethod("FreightTick",Hidden).Invoke(c,new object[]{.001f});
                    if(lift==2){
                        c.Add(1,"Сосна");c.freight.mate=1;
                        c.crew[1].p=p.p+c.freight.Across*1.72f;
                        c.crew[1].yaw=p.yaw;
                        c.freight.centre=p.p+V.up*.974f+c.freight.Across*.86f;
                    }
                }
                for(int i=0;i<60;i++)c.map.Render(p.p,c.hits,.04f);
                for(int i=0;i<Opt("warm",6);i++)render.Invoke(shift,new object[]{.04f});
                Set(hand,"swap",0f);
                render.Invoke(shift,new object[]{0f});
                if(Opt("pilot",-1)>=0){
                    var npc=typeof(Shift).GetField("passenger",Hidden).GetValue(shift);
                    npc.GetType().GetMethod("Pose").Invoke(npc,new object[]{Opt("pilot"),.05f,cam.transform.position,page>=0});
                }
                if(Opt("fire",-1)>=0){
                    var impact=typeof(Shift).GetMethod("UpdateImpacts",Hidden);
                    impact.Invoke(shift,new object[]{.005f,true});
                    p.ammo=12;p.tube=6;p.rounds=15;p.mag=5;
                    c.Do(0,Contract.ActionId.Attack);
                    float age=Opt("fire");
                    for(float t=0;;t+=.009f){
                        p.cool=(p.tool==2?GunTiming.Pump:GunTiming.Bolt)-t;
                        render.Invoke(shift,new object[]{.009f});
                        if(t>=age)break;
                    }
                }
                Canvas.ForceUpdateCanvases();
                if(page>=0)foreach(var layer in shift.GetComponentsInChildren<TabletInk>())
                    log+="mesh="+layer.canvasRenderer.GetMesh()?.vertexCount+" ";
                if(Opt("fov")>0)cam.fieldOfView=Opt("fov");
                cam.Render();RenderTexture.active=rt;
                shot.ReadPixels(new Rect(0,0,width,height),0,0);shot.Apply();
                int bright=0,glare=0,magenta=0;
                var pixels=shot.GetPixels32();
                foreach(var dot in pixels)if(dot.r>228&&dot.b>228&&dot.g<32)magenta++;
                if(magenta>15)throw new Exception("Invalid shader in "+name+" "+magenta+"px");
                for(int y=0;y<height*.72f;y++)for(int x=width/2;x<width;x++){
                    var px=pixels[y*width+x];if(px.r>238&&px.g>238&&px.b>238)bright++;
                    if(px.r>249&&px.g>249&&px.b>249)glare++;
                }
                log+=name+" "+bright+"/"+glare+"  ";
                File.WriteAllBytes("Logs/"+name+".png",shot.EncodeToPNG());
            } finally {
                vol.enabled=prior;cam.fieldOfView=previousFov;cam.targetTexture=prev;cam.ResetAspect();RenderTexture.active=before;
                RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(shot);
            }
        }
        return log;
    }
}
