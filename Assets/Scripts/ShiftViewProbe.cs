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
    int pageShot=-1;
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
        viewRows=File.ReadAllLines(Path.Combine(viewOutput,"Views.txt"));
        Debug.Log($"VIEW {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceName} {Screen.width} x {Screen.height}");
        if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null){
            Debug.LogError("No graphics device for render probe");Application.Quit(3);return true;
        }
        alias="Пихта";publicEndpoint=relayHost=addr="";
        AudioListener.volume=0;
        Application.targetFrameRate=60;
        cycling=Option("-gpuMode")=="cycle";
        if(cycling)gpu.Pacing.hiddenTest=true;
        if(Option("-samples")!="")PrepareBench();
        else if(Option("-reel")=="yes")ReelBegin();
        else if(cycling||gpu.Temporal||picture.aa==3){
            int w=int.Parse(Option("-shotWidth")),h=int.Parse(Option("-shotHeight"));
            temporalTarget=new RenderTexture(w,h,24,TestFormat,RenderTextureReadWrite.Linear);
            temporalTarget.Create();eye.enabled=false;
            eye.targetTexture=temporalTarget;eye.aspect=(float)w/h;
        }
        return true;
    }
    void ViewSetup(string line){
        string[] fields=line.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
        float F(int n,float fallback=0f)=>fields.Length>n?float.Parse(fields[n],CultureInfo.InvariantCulture):fallback;
        viewName=Path.GetFileName(fields[0]);
        if(pictureOpen)ClosePicture(false);
        SwitchGPU(fields);pan=F(17);yawAtEnd=F(3);
        pageShot=fields[1]=="picture"?(int)F(2):-1;
        if(fields[1]=="menu"||pageShot>=0){
            Home();connectionTab=pageShot<0?(int)F(2,-1):-1;if(connectionTab>=0)Show(ScreenMode.Connect);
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
            game.bossHP=game.bossMax=4800;
            var ahead=Quaternion.Euler(0,yaw,0)*V.forward;
            game.bear=District.Ground(point+ahead*F(10,18));game.face=-ahead;
            game.InitHorrors();
            for(int i=0;i<60;i++)field.Render(point,game.hits,.04f);
        }
        for(int i=0;i<7;i++)RenderWorld(.04f);
    }
    void ViewTick(){
        try{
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
            RenderWorld(.018f);
            if(temporalTarget)eye.Render();
            if(++viewFrame<18)return;
            var filespec=Path.Combine(viewOutput,viewName);
            Measure(filespec);
            viewIndex++;viewFrame=0;
        }catch(Exception e){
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
        if(pageShot<0)return;
        OpenPicture(pageShot==5?0:pageShot);
        if(!uiShot){
            uiShot=Piece("Проверка экрана").gameObject.AddComponent<Camera>();
            uiShot.enabled=false;uiShot.orthographic=true;
            uiShot.clearFlags=CameraClearFlags.SolidColor;uiShot.cullingMask=1<<5;
            uiShot.allowHDR=false;uiShot.allowMSAA=false;
            var data=UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(uiShot);
            data.requiresColorTexture=data.requiresDepthTexture=data.renderPostProcessing=data.renderShadows=false;
        }
        var scene=new GameObject("Кадр из игры",typeof(RectTransform),typeof(CanvasRenderer),typeof(UnityEngine.UI.RawImage)){layer=5};
        scene.transform.SetParent(board.canvas.transform,false);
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
            board.canvas.renderMode=RenderMode.ScreenSpaceCamera;
            board.canvas.worldCamera=uiShot;board.canvas.planeDistance=1;
            if(pageShot==5)confirmUntil=Time.realtimeSinceStartup+DisplaySeconds;
            board.Resize(colour.width,colour.height);
            board.Draw();Canvas.ForceUpdateCanvases();uiShot.Render();
        }finally{
            rendererCopy.upscalingFilter=filter;
            rendererCopy.renderScale=scale;
            scene.SetActive(false);Destroy(scene);
            uiShot.targetTexture=null;
            board.canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            ClosePicture(false);
        }
    }
    void Measure(string path){
        int w=int.Parse(Option("-shotWidth")),h=int.Parse(Option("-shotHeight"));
        var hdr=temporalTarget?temporalTarget:RenderTexture.GetTemporary(w,h,24,TestFormat,RenderTextureReadWrite.Linear);
        var rt=RenderTexture.GetTemporary(w,h,pageShot>=0?24:0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        var before=RenderTexture.active;var prev=eye.targetTexture;
        var shot=new Texture2D(w,h,TextureFormat.RGB24,false);
        try{
            if(!temporalTarget){eye.targetTexture=hdr;eye.aspect=(float)w/h;eye.Render();}
            if(pageShot<0)CopyForDisplay(hdr,rt);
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
    public void PreviewHut(int target){for(int seed=0;seed<256;seed++){routeSeed=seed;if(MarkedHouse==target)break;}}
}
#endif
