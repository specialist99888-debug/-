#if RESIN_TEST_DRIVER && !UNITY_EDITOR
using System;
using System.IO;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

// Built only for local, hidden render checks. Never uses the OS screen or capture APIs.
public sealed partial class Shift
{
    string[] viewRows;
    int viewIndex,viewFrame;
    string viewOutput,viewName;
    int pageShot=-1,viewKind,menuTier;
    float menuBack,proofAt;
    Camera uiShot;
    RenderTexture temporalTarget;
    // Each line can switch device features in place, keeping the same URP
    // asset, camera, driver and process. The final pose is identical for
    // stills and moving views so trails are visible next to a still sample.
    bool cycling;
    float pan,yawAtEnd;
    int vendorFrames;
    void SwitchGPU(string[] data){
        if(!cycling)return;
        var q=savedPicture.Copy();
        q.filter=(PineFilter)int.Parse(data[11]);
        q.precision=int.Parse(data[12]);
        q.sharpness=int.Parse(data[13]);
        q.effects=data[14]=="1";
        q.latency=int.Parse(data[15]);
        q.aa=q.effects?1:0;
        q.scale=int.Parse(data[16]);
        ApplyPicture(q);
        if(gpu.Retry||gpu.Active!=PineGPU.Choose(q.filter,gpu.Spatial,gpu.Fsr,gpu.Dlss,gpu.Stp))
            throw new Exception("Unavailable filter selected");
        if(gpu.Vendor)vendorFrames+=18;
        Debug.Log($"SWITCH {data[0]} requested={q.filter} active={gpu.Active} mode={q.precision} queue={QualitySettings.maxQueuedFrames}");
    }
    bool ViewInit(){
        viewOutput=Option("-resinShots");
        if(!Application.isBatchMode||!Directory.Exists(viewOutput))return false;
        if(!AudioListener.pause||AudioListener.volume!=0||!PineAudio.Silent||!NoAudioObjects()){
            Debug.LogError("Unattended test refused an active mixer");Application.Quit(3);return true;
        }
        viewRows=File.ReadAllLines(Path.Combine(viewOutput,"Views.txt"));
        Debug.Log($"VIEW {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceName} {Screen.width} x {Screen.height}");
        if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null){
            Debug.LogError("No graphics device for render probe");Application.Quit(3);return true;
        }
        alias="Пихта";invitation="";
        AudioListener.volume=0;
        Application.targetFrameRate=60;
        cycling=Option("-gpuMode")=="cycle";
        if(cycling)gpu.Pacing.hiddenTest=true;
        if(Option("-aircheck")=="yes")StartRadioCheck();
        else if(Option("-samples")!="")PrepareBench();
        else if(Option("-reel")=="yes")ReelBegin();
        else if(cycling||gpu.Temporal||picture.aa==3){
            int w=int.Parse(Option("-shotWidth")),h=int.Parse(Option("-shotHeight"));
            temporalTarget=new RenderTexture(w,h,24,TestFormat,RenderTextureReadWrite.Linear);
            temporalTarget.Create();eye.enabled=false;
            eye.targetTexture=temporalTarget;eye.aspect=(float)w/h;
        }
        return true;
    }
    // Real deposits and rigs at a fixed point of the simulation timeline.
    // 1 first person, 2/3 lateral checks, 4 crew from behind, 5 frontal.
    void ToolPreview(ref V point,float beat,int camera){
        bool external=camera>1;
        if(!external&&game.crew[1]!=null)game.Remove(1);
        if(external&&game.crew[1]==null)game.Add(1,"Сосна");
        var actor=external?game.crew[1]:me;
        int n=field.nodes.FindIndex(node=>node.kind==(me.tool==0?0:3));
        V site=field.nodes[n].p;
        V feet=District.Ground(site-V.forward*(me.tool==0?1.688f:camera>5?1.55f:2.022f))+up*.045f;
        V spot=field.HarvestPoint(n,feet);
        void AimAt(V from,V to,out float h,out float tilt){
            var v=to-from;
            h=Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg;
            tilt=-Mathf.Atan2(v.y,Contract.Flat(v))*Mathf.Rad2Deg;
        }
        actor.tool=me.tool;actor.p=feet;actor.task=n;actor.progress=ToolStroke.Period(actor.tool)*beat;
        AimAt(feet+up*1.62f,spot,out actor.yaw,out actor.pitch);
        if(external){
            var b=bodies[1];b.enabled=false;b.transform.position=feet;b.enabled=true;
            point=feet+(camera switch{2 or 6=>new V(-2.33f,0,.49f),3 or 7=>new V(2.33f,0,.49f),4=>new V(.952f,.291f,-1.741f),_=>new V(1.235f,.08f,2.185f)});
            AimAt(point+up*1.62f,feet+new V(0,1.116f,.479f),out yaw,out pitch);
            me.task=-1;me.progress=0;viewKind=1;
        }else{point=feet;yaw=actor.yaw;pitch=actor.pitch;}
        me.yaw=yaw;me.pitch=pitch;
        var body=bodies[0];body.enabled=false;body.transform.position=point;me.p=point;body.enabled=true;
        field.PhysicsNear(game.crew);Physics.SyncTransforms();
    }
    void ViewSetup(string line){
        string[] fields=line.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
        float F(int n,float fallback=0f)=>fields.Length>n?float.Parse(fields[n],CultureInfo.InvariantCulture):fallback;
        viewName=Path.GetFileName(fields[0]);viewKind=(int)F(22);
        if(viewKind==8||viewKind==9)proofAt=F(23);
        if(pictureOpen)ClosePicture(false);
        SwitchGPU(fields);pan=F(17);yawAtEnd=F(3);
        pageShot=fields[1]=="picture"?(int)F(2):-1;
        if(fields[1]=="cinema"){
            Home();viewKind=6;opening=stageClock=ReadyAt;menuTier=0;menuBack=0;
            proofAt=F(2,1.3f);checkPhase=0;
            UseChoice(Choice.Watch);
            return;
        }
        if(fields[1]=="film"){
            Home();UpdateImpacts(.01f,true);
            game=new Contract(field,bodies);local=0;game.Add(0,"Пихта");Show(ScreenMode.Play);
            take=viewName.Split('_')[0];portraitFrame=int.Parse(Option("-shotWidth"))<int.Parse(Option("-shotHeight"));
            viewKind=5;proofAt=F(2,.5f);NewTrack();return;
        }else if(fields[1]=="watch"){
            Home();viewKind=4;opening=Mathf.Min(ReadyAt,F(2,ReadyAt));stageClock=F(2,ReadyAt);
            menuTier=(int)F(3);menuBack=F(4);
            markMenu=(Choice)(int)F(5);menuGrow=1;question=(Dialog)(int)F(6);
            if(F(7)>0)error="Бригада не отвечает. Проверьте код комнаты.";
            for(int i=0;i<53;i++)field.Render(Vector3.zero,null,.04f);
        }else if(fields[1]=="menu"||pageShot>=0){
            Home();connectionTab=pageShot<0?(int)F(2,-1):-1;if(connectionTab>=0){
                viewKind=7;int example=connectionTab;
                connectionTab=example==1||example==4?1:0;
                if(example==3){
                    InitContract();net=new NorthSession(3);game.gathering=true;
                    game.Add(0,"Лесоруб");game.Add(1,"Север");game.Add(2,"Кедр");
                    Show(ScreenMode.Lobby);
                }else {
                    if(example==4){
                        book=new FlightBook(Path.Combine(viewOutput,"example"));
                        if(book.Entries.Count==0){
                            book.Store(new FlightBook.Record(Guid.NewGuid().ToString("N"),"QA22TEST",Guid.NewGuid().ToString("N"),"Пихта",3,2,185,2,new byte[]{1}));
                            book.Store(new FlightBook.Record(Guid.NewGuid().ToString("N"),"","","Лесоруб",1,1,7,1,new byte[]{1}));
                            book.Flush();
                        }
                    }else book=null;
                    directory=new NorthSession(example);Show(ScreenMode.Connect);
                }
            }
            for(int i=0;i<53;i++)field.Render(Vector3.zero,null,.04f);
        }else{
            int flightShot=(int)F(18);
            if(!running||flightShot!=0||F(20)>0||game.Airborne||game.state!=Contract.Result.Live)StartContract(0);
            me.shellGun=me.longGun=true;me.mag=5;me.tube=6;me.ammo=12;me.rounds=15;
            var body=bodies[0];
            var point=District.Ground(new V(F(1),0,F(2)))+up*F(9,.04f);
            if(flightShot!=0){
                game.state=Contract.Result.Evacuation;game.day=3;
                if(flightShot==2||flightShot==3){
                    game.flight=flightShot==2?Contract.FlightPhase.Chart:Contract.FlightPhase.Receipt;
                    if(game.Planning){game.day=1;game.state=Contract.Result.Live;}
                    point=new V(F(1),game.Altitude+F(9),F(2));game.clearances=1;
                }
                game.boardCount=flightShot==2?0:4;game.boardValue=flightShot==3?2335:flightShot==2?0:965;
                game.paid=Mathf.Min(game.target,game.boardValue);game.serviceBonus=flightShot==3?298:0;
                for(int k=0;k<8;k++){
                    var b=game.crates[k];b.kind=(Contract.PackageKind)(k%6);b.centre=Contract.Shelf(k);
                    b.bearing=90;b.stored=true;b.value=100+k*9;
                }
                if(flightShot==4){
                    var b=game.crates[0];b.stored=false;b.lead=0;b.bearing=F(3);
                    b.centre=point+V.up*.93f+Quaternion.Euler(0,F(3),0)*V.forward*.85f;
                }
                if(F(19)>0)OpenTablet((TabletScreen.Page)((int)F(19)-1));
            }
            if(F(21)!=0)point.y=F(21);
            if(viewKind==2)me.shellGun=me.longGun=false;
            if(viewKind==3){me.hp=57;me.stamina=82;me.charge=38;me.armor=1;me.cargo=3;me.haul=340;}
            if(viewKind==2||viewKind==3)Show(ScreenMode.Play);
            body.enabled=false;body.transform.position=me.p=point;body.enabled=true;
            game.map.PhysicsNear(game.crew);Physics.SyncTransforms();
            yaw=me.yaw=F(3)-pan*17;pitch=me.pitch=F(4);
            me.tool=(int)F(5);game.time=F(6);me.beam=F(7)>0;
            int works=(int)F(20);
            if(works>=8&&works<=13){
                game.stations[1]=(byte)(works==8?0:1);
                int target=works==10?1:works==11?2:0;
                game.PreviewHut(target);
                if(works>8)game.drawers=2;
                if(works==9){game.tide.digit=3;game.tide.accepted=1;}
                if(works==10){
                    game.tide.accepted=2;game.stations[1]=2;
                    game.PlaceFind(Contract.Wharf+Contract.Strongbox(1)+new V(0,1.242f,-.049f),Contract.PackageKind.Post,game.CaseReward);
                }
                if(works>=11)game.perks|=2;
                if(works>=12){
                    game.tide.winch=true;game.tide.haul=works==12?1.49f:3;game.tide.running=works==12;game.tide.delivered=works==13;
                    if(works==13)game.PlaceFind(Contract.Wharf+Contract.BoatTag,Contract.PackageKind.Diving,game.SalvagePay);
                }
            }
            else if(works>=4&&works<=7){
                game.stations[2]=(byte)(works==4?0:2);game.pit.bottom=works>=5;
                game.pit.core=works==6;game.pit.open=works>=6;game.pit.bridged=works==4?1:3;
                game.pit.shield=works>=6?3:0;game.pit.strikes=works==6?3:0;
                Outposts.SyncCage(game);
            }
            else if(works>0&&works<=3){
                game.stations[0]=(byte)(works>1?2:0);
                game.mill.pin=works==1?0:game.PinGoal;game.mill.gear=2;
                game.mill.load=works==2?.44f:0;game.mill.detent=works==2?1:0;
                game.mill.power=works==2;game.mill.rpm=works==2?.87f:0;game.mill.heat=works==2?.67f:0;
                game.drawers=works>1?(byte)1:(byte)0;
                for(int j=0;j<(works==2?1:works==3?3:0);j++)game.PlaceFind(Contract.Outfeed(j),Contract.PackageKind.Timber,game.MillPay(j));
            }
            if(F(24)>0)ToolPreview(ref point,F(23),(int)F(24));
            else {me.task=-1;me.progress=0;if(game.crew[1]!=null)game.Remove(1);}
            me.action=(Contract.Gesture)(int)F(26);
            me.actionTime=F(26)>0?Contract.GestureDuration(me.action)*(1-F(23)):0;
            if(me.Dressing){game.meds=1;me.hp=F(23)>=Contract.TieAt?91:49;}
            if(F(28)>0){
                game.PreviewChest((int)F(28),(int)F(29),(int)F(30));
                notice=0;
            }
            int loadtest=(int)F(27);
            if(loadtest!=0){
                foreach(var crate in game.crates)crate.Clear();
                if(loadtest==1){
                    for(int i=0;i<Contract.Slots;i++){
                        var box=game.crates[i];box.kind=(Contract.PackageKind)(i%11);
                        box.stored=true;box.value=100+i*31;box.bearing=90;box.centre=Contract.Shelf(i);
                    }
                }else if(loadtest==2||loadtest==3){
                    bool pair=loadtest==3;
                    var box=game.crates[0];box.kind=Contract.PackageKind.Cell;
                    box.lead=0;box.value=1050;box.bearing=pair?-90:yaw;
                    if(pair){box.mate=1;game.Add(1,"Пихта");game.crew[1].p=point+V.forward*1.94f;game.crew[1].yaw=180;}
                    float drop=Mathf.SmoothStep(0,.166f,Mathf.InverseLerp(2,26,pitch));
                    box.centre=point+V.up*(pair?.943f:.912f-drop)+Quaternion.Euler(0,yaw,0)*V.forward*(pair?.97f:1.008f-drop*.39f);
                }
            }
            int aircheck=(int)F(25);
            knobTest=aircheck==7||aircheck==8?aircheck:0;
            if(aircheck>0){
                var fm=game.fm;
                fm.Dock();fm.started=fm.power=aircheck!=1;fm.air=16;fm.dial=SeverFM.North;
                if(aircheck==2||aircheck==3||aircheck>=6){
                    fm.owner=0;fm.pose=SeverFM.Position.Hands;fm.point=point+V.up;
                    if(aircheck==3)fm.dial=SeverFM.Grove;
                    if(aircheck==6)fm.dial=954;
                    if(aircheck>=7){
                        lastSet=fm;seenHolder=0;displayedTune=fm.serial;
                        setPulse=1;turnVolume=aircheck==8;
                    }
                }
                if(aircheck==4){fm.owner=-1;fm.pose=SeverFM.Position.Rest;fm.point=point+new V(0,.085f,1.5f);}
                if(aircheck==5||aircheck==9){
                    game.Add(1,"Север");fm.owner=aircheck==5?1:0;fm.pose=SeverFM.Position.Hands;
                    fm.offer=1-fm.owner;fm.offerTime=3;
                    game.crew[1].p=point+V.forward*1.82f;game.crew[1].yaw=178;
                }
                Show(ScreenMode.Play);
            }
            game.bossHP=game.bossMax=4800;
            var ahead=Quaternion.Euler(0,yaw,0)*V.forward;
            if(F(31)>0){
                game.weatherId=(int)F(32);
                if(F(31)>1){
                    V origin=District.Ground(point+ahead*F(31))+V.up*.078f;
                    game.stars[0]=new Contract.FireStar{start=point+V.up*1.6f,end=origin,flight=.28f,age=.28f+F(33,2.1f)};
                }else game.stars[0]=null;
            }
            game.bear=District.Ground(point+ahead*F(10,18));game.face=-ahead;
            game.InitHorrors();
            if(F(34)>0)game.PlaceThreat((int)F(34)-1,(int)F(35),F(36),District.Ground(point+ahead*F(37,6)),-ahead);
            for(int i=0;i<60;i++)field.Render(point,game.hits,.04f);
        }
        for(int i=0;i<7;i++)RenderWorld(.04f);
    }
    int checkPhase,knobTest;
    // Drive the shipping menu and decoder. Capture an advancing frame, or
    // verify both seek and pause at the requested time before taking the shot.
    bool FilmReady(){
        if(!filming||Time.realtimeSinceStartup-filmStart>19)throw new Exception("Briefing did not play "+error+" phase "+checkPhase);
        if(!projector||!projector.isPrepared||!projector.texture||projector.frame<1)return false;
        if(projector.width!=1920||projector.height!=1080||Math.Abs(projector.length-64)>.06)
            throw new Exception("Wrong briefing file "+projector.width+" / "+projector.length);
        double time=projector.time;
        if(checkPhase==0){
            if(time<.4)return false;
            if(proofAt<2){showControls=0;return time>=proofAt;}
            if(!projector.canSetTime)throw new Exception("Briefing is not seekable");
            SetFilmPause(true);projector.time=proofAt;checkPhase=1;
            return false;
        }
        if(Math.Abs(projector.frame/30d-proofAt)>.13||Math.Abs(time-proofAt)>.13)return false;
        if(checkPhase++<6)return false;
        if(!filmPaused||projector.isPlaying)throw new Exception("Briefing did not pause");
        return true;
    }
    void ViewTick(){
        try{
            if(checkingRadio){RadioCheck();return;}
            if(benchTarget){BenchTick();return;}
            if(reel){ReelTick();return;}
            if(viewIndex>=viewRows.Length){
                if(viewFrame++==0){
                    if(temporalTarget){
                        eye.targetTexture=null;temporalTarget.Release();Destroy(temporalTarget);
                        if(gpu.Retry||gpu.Completed<(cycling?vendorFrames:gpu.Vendor?18*viewIndex:0))throw new Exception("Temporal frames missing");
                    }
                    Debug.Log("VIEW DONE "+viewIndex+" temporal="+gpu.Completed);Application.Quit(0);
                }
                return;
            }
            if(viewFrame==0)ViewSetup(viewRows[viewIndex]);
            if(pan!=0)yaw=me.yaw=yawAtEnd-(17-viewFrame)*pan;
            if(knobTest>0){setPulse=.50f;turnVolume=knobTest==8;}
            if(viewKind==5)Direct(proofAt,true);else RenderWorld(.018f);
            if(viewKind==8||viewKind==9){
                // Exercise the real key poses independently of render frame rate.
                V focus=viewKind==8?eye.transform.position:V.zero;
                for(int n=0;n<11;n++)passenger.Pose(proofAt,.12f,focus,false);
            }
            if(viewKind==1||viewKind==8||viewKind==9)hands.root.gameObject.SetActive(false);
            if(temporalTarget)eye.Render();
            if(++viewFrame<18)return;
            if(viewKind==6&&!FilmReady())return;
            var filespec=Path.Combine(viewOutput,viewName);
            Measure(filespec);
            if(viewKind==6){
                Debug.Log($"BRIEFING display={projector.width}x{projector.height} frame={projector.frame} time={projector.time} paused={filmPaused}");
                StopFilm();
                if(filming||filmPaused||mode!=ScreenMode.Title||projector.isPlaying)throw new Exception("Failed to return to title");
            }
            viewIndex++;viewFrame=0;
        }catch(Exception e){
            if(checkingRadio)EndRadioCheck();
            if(reel)ReelFinish();Debug.LogException(e);viewIndex=viewRows.Length;viewFrame=1;Application.Quit(2);
        }
    }
    // URP takes the intermediate format from the target texture. Keep a
    // floating-point colour buffer through bloom, then resolve to sRGB for PNG.
    static RenderTextureFormat TestFormat=>SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGB111110Float)?
        RenderTextureFormat.RGB111110Float:RenderTextureFormat.ARGBHalf;
    static void CopyForDisplay(RenderTexture source,RenderTexture destination){
        bool wasWrite=GL.sRGBWrite;
        try{
            GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
            Graphics.Blit(source,destination);
        }finally{GL.sRGBWrite=wasWrite;}
    }
    void DrawBoard(RenderTexture colour,RenderTexture source){
        bool hud=viewKind==2||viewKind==3||viewKind==4||viewKind==6||viewKind==7;
        if(viewKind==4||viewKind==6)PaintWatch(colour.width,colour.height,menuTier,menuBack);
        else if(viewKind==7)PaintRooms(colour.width,colour.height,false);
        else if(hud)PaintField(colour.width,colour.height);
        else OpenPicture(pageShot==5?0:pageShot);
        var surface=hud?overlay.canvas:board.canvas;
        if(!uiShot){
            uiShot=Piece("Проверка экрана").gameObject.AddComponent<Camera>();
            uiShot.enabled=false;uiShot.orthographic=true;
            uiShot.clearFlags=CameraClearFlags.SolidColor;uiShot.cullingMask=1<<5;
            uiShot.allowHDR=false;uiShot.allowMSAA=false;
            var data=UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(uiShot);
            data.requiresColorTexture=data.requiresDepthTexture=data.renderPostProcessing=data.renderShadows=false;
        }
        var scene=new GameObject("Кадр из игры",typeof(RectTransform),typeof(CanvasRenderer),typeof(UnityEngine.UI.RawImage)){layer=5};
        scene.transform.SetParent(surface.transform,false);
        scene.transform.SetAsFirstSibling();
        var backdrop=scene.GetComponent<UnityEngine.UI.RawImage>();
        backdrop.texture=source;
        var bounds=backdrop.rectTransform;
        bounds.anchorMin=Vector2.zero;bounds.anchorMax=Vector2.one;
        bounds.offsetMin=bounds.offsetMax=Vector2.zero;
        float scale=rendererCopy.renderScale;
        var filter=rendererCopy.upscalingFilter;
        try{
            rendererCopy.upscalingFilter=UnityEngine.Rendering.Universal.UpscalingFilterSelection.Linear;
            rendererCopy.renderScale=1;
            uiShot.targetTexture=colour;
            surface.renderMode=RenderMode.ScreenSpaceCamera;
            surface.worldCamera=uiShot;surface.planeDistance=1;
            if(pageShot==5)confirmUntil=Time.realtimeSinceStartup+DisplaySeconds;
            if(!hud){board.Resize(colour.width,colour.height);board.Draw();}
            Canvas.ForceUpdateCanvases();uiShot.Render();
        }finally{
            rendererCopy.upscalingFilter=filter;
            rendererCopy.renderScale=scale;
            scene.SetActive(false);Destroy(scene);
            uiShot.targetTexture=null;
            surface.renderMode=RenderMode.ScreenSpaceOverlay;
            if(hud)surface.enabled=false;else ClosePicture(false);
        }
    }
    void Measure(string path){
        int w=int.Parse(Option("-shotWidth")),h=int.Parse(Option("-shotHeight"));
        var hdr=temporalTarget?temporalTarget:RenderTexture.GetTemporary(w,h,24,TestFormat,RenderTextureReadWrite.Linear);
        bool drawUI=pageShot>=0||viewKind==2||viewKind==3||viewKind==4||viewKind==6||viewKind==7;
        var rt=RenderTexture.GetTemporary(w,h,drawUI?24:0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        var before=RenderTexture.active;var prev=eye.targetTexture;
        var shot=new Texture2D(w,h,TextureFormat.RGB24,false);
        try{
            if(!temporalTarget){eye.targetTexture=hdr;eye.aspect=(float)w/h;eye.Render();}
            if(!drawUI)CopyForDisplay(hdr,rt);
            else DrawBoard(rt,hdr);
            RenderTexture.active=rt;
            shot.ReadPixels(new Rect(0,0,w,h),0,0);shot.Apply();
            var px=shot.GetRawTextureData<byte>();int bright=0,white=0,magenta=0;
            long total=0;
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int j=3*(y*w+x);byte r=px[j],g=px[j+1],b=px[j+2];total+=r+g+b;
                if(r>230&&b>230&&g<25)magenta++;
                if(y>=h*.72f||x<w/2)continue;
                if(r>238&&g>238&&b>238)bright++;
                if(r>249&&g>249&&b>249)white++;
            }
            float mean=total/(float)(3*w*h);
            File.WriteAllBytes(path+".png",shot.EncodeToPNG());
            Debug.Log($"MEASURE {viewName} white={white} bright={bright} missing={magenta} mean={mean:0.0} size={w}x{h}");
            if(magenta>15||mean<2||white>w*h*.0003f||bright>w*h*.0012f)
                throw new Exception("Invalid or clipped image "+viewName);
        }finally{
            RenderTexture.active=before;
            if(!temporalTarget){eye.targetTexture=prev;eye.ResetAspect();RenderTexture.ReleaseTemporary(hdr);}
            RenderTexture.ReleaseTemporary(rt);Destroy(shot);
        }
    }
}
public sealed partial class Contract {
    internal void PlaceThreat(int type,int action,float seconds,V at,V faceDir){
        var h=horrors[0];
        h.species=(Species)type;
        h.pos=at;h.yaw=Heading(faceDir);h.hp=100;h.focus=0;
        h.Set((Hunt)action,seconds);
    }
    public void PreviewHut(int target){for(int seed=0;seed<256;seed++){routeSeed=seed;if(MarkedHouse==target)break;}}
}
#endif
