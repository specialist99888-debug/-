using UnityEngine;
using System.IO;
using System;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;
using Page=TabletScreen.Page;
using End=Contract.Result;

public sealed partial class Shift : MonoBehaviour
{
    const int N=Contract.Limit;
    public Contract game {get; private set;}
    public Camera eye {get; private set;}
    readonly CharacterController[] bodies=new CharacterController[N];
    readonly WorkerArt[] workers=new WorkerArt[N];
    BearArt beast;
    Mira passenger;
    HandArt hands;
    Transform ship,horrorRoot;
    readonly ChestArt[] lockerLids=new ChestArt[District.Camps.Length];
    Light sun;
    PineAudio sound;
    NorthSession net;
    readonly GuestTravel travel=new();
    CrewVoice voice;
    bool voiceMenu;
    ResinField field;
    public enum ScreenMode { Title, Connect, Waiting, Lobby, Play, Tablet, Pause, Guide, Workshop }
    public ScreenMode mode {get;private set;}
    ScreenMode beforeHelp;
    public int local {get;private set;}
    Contract.Crew me => game?.crew[local];
    bool client=>net!=null;
    string alias="Лесоруб",toast="",error="";
    float holster;
    float notice,sendAt,flare,yaw,pitch,sensitivity=2.3f,volume=.72f;
    bool running=>game!=null&&me!=null&&mode!=ScreenMode.Waiting;
    bool locked=>running&&game.live&&mode==ScreenMode.Play;
    readonly Vector4[] pools=new Vector4[12];
    readonly V up=V.up;
    int ignoreClick;
    Transform Piece(string label,Transform parent=null)
    {
        Transform t=new GameObject(label).transform;t.SetParent(parent?parent:transform,false);return t;
    }
    CharacterController NewBody(int i){
        var body=Piece("Капсула "+i).gameObject.AddComponent<CharacterController>();
        body.slopeLimit=56;body.radius=.35f;body.height=1.84f;body.center=up*.92f;body.stepOffset=.34f;body.minMoveDistance=0;
        body.skinWidth=.032f;body.enabled=false;
        return body;
    }
    void Awake()
    {
        useGUILayout=false;
#if PINE_WORKER
        OpenWorld();
#else
        RestoreDisplay();
        Application.runInBackground=true;
        alias=PlayerPrefs.GetString("Worker","Лесоруб");
        sensitivity=PlayerPrefs.GetFloat("Mouse",2.3f);volume=PlayerPrefs.GetFloat("Mix",.72f);
        if(PineAudio.Silent){
            AudioListener.volume=0;
            AudioListener.pause=true;
        }else AudioListener.volume=volume;
        var scene=Piece("Участок 17");
        field=new ResinField(scene);
        Structures.Camp(scene);ship=Structures.Airship(scene);passenger=new Mira(ship);
        for(int i=0;i<District.Sites.Length;i++){
            var district=Piece(District.Names[i],scene);
            district.position=District.Sites[i];Outposts.Build(i,district);
        }
        for(int i=0;i<lockerLids.Length;i++){
            var clearing=Piece("Стоянка "+(i+1),scene);
            clearing.position=District.Camps[i];
            lockerLids[i]=LostArt.Build(clearing,i);
        }
        BuildDetail(scene);MakeFreight(scene);MakeSignals(scene);MakePort(scene);
        fieldSet=new SeverCabinet(scene);
        horrorRoot=Piece("Лесные твари");
        for(int i=0;i<N;i++){
            var body=NewBody(i);
            bodies[i]=body;workers[i]=new WorkerArt(transform,i);
            for(int j=0;j<i;j++)Physics.IgnoreCollision(body,bodies[j],true);
        }
        beast=new BearArt(transform);
        eye=Piece("Взгляд").gameObject.AddComponent<Camera>(); eye.tag="MainCamera";
        if(!PineAudio.Silent)eye.gameObject.AddComponent<AudioListener>();
        eye.fieldOfView=68;eye.nearClipPlane=.034f;eye.farClipPlane=210;eye.allowHDR=true;
        eye.clearFlags=CameraClearFlags.SolidColor;
        UniversalAdditionalCameraData settings=eye.GetUniversalAdditionalCameraData();
        settings.stopNaN=true;settings.renderPostProcessing=true;settings.requiresDepthTexture=true;
        var ink=Piece("Контур",eye.transform);
        var mesh=new Mesh{name="Экран"};
        mesh.vertices=new V[]{new(-1,-1,1),new(-1,1,1),new(1,1,1),new(1,-1,1)};
        mesh.triangles=new[]{0,1,2,2,3,0};
        mesh.bounds=new Bounds(V.forward,V.one*8);
        ink.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=ink.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=new Material(Resources.Load<Shader>("Ink"));
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        sun=Piece("Солнце").gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.2f;
        sun.shadows=LightShadows.Hard;sun.shadowBias=.32f;sun.shadowNormalBias=.32f;
        RenderSettings.sun=sun;
        viewGrip=Piece("Хват",eye.transform);
        hands=new HandArt(viewGrip);
        InitImpacts();PrepareWeather(settings);field.AttachCamera(eye);InitPicture();
        sound=new PineAudio(transform);
        sound.Startles=PlayerPrefs.GetInt("Startles",1)!=0;
        sound.Music=Mathf.Clamp01(PlayerPrefs.GetFloat("Music",.78f));
        field.Timber=at=>sound.At("fell",at,1.08f);
        Physics.SyncTransforms();OpenSlots();Show(ScreenMode.Title);
        opening=Application.isBatchMode?ReadyAt:0;
#if RESIN_TEST_DRIVER && !UNITY_EDITOR
        if(ViewInit()||ProbeInit())return;
#endif
        RenderWorld(0);
#endif
    }
    void Save()
    {
        if(Application.isBatchMode)return;
        PlayerPrefs.SetString("Worker",alias);
        PlayerPrefs.SetInt("Startles",sound.Startles?1:0);
        PlayerPrefs.SetFloat("Music",sound.Music);
        PlayerPrefs.SetFloat("Mouse",sensitivity);PlayerPrefs.SetFloat("Mix",volume);
        PlayerPrefs.Save();
    }
    void OnDestroy()
    {
#if PINE_WORKER
        workerPipe?.Dispose();return;
#else
#if RESIN_TEST_DRIVER && !UNITY_EDITOR
        EndOfflineMix();
#endif
        directory?.Dispose();voice?.Dispose();net?.Dispose();sound?.Dispose();
        if(Confirming)RevertDisplay();
        if(board!=null&&board.canvas)Destroy(board.canvas.gameObject);
        if(overlay!=null&&overlay.canvas)Destroy(overlay.canvas.gameObject);
        field?.ReleaseForest();ReleasePicture();FreeFauna();FreeTraps();if(briar!=null)RemoveRig(briar.root);
        particles.Release();tracks?.Release();if(clodMesh)Destroy(clodMesh);
        if(showerMesh)Destroy(showerMesh);if(rainGlass)Destroy(rainGlass);
        if(survey)Destroy(survey);if(scope)Destroy(scope);if(fade)Destroy(fade);
        if(!Application.isBatchMode){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}

#endif
    }
    void Show(ScreenMode next)
    {
        StowPreview();
        if(next!=mode)setPress=-1;
        if(pictureOpen&&next!=mode)ClosePicture(false);
        typing=0;routePress=allText=false;
        if(next==ScreenMode.Title&&viewGrip)viewGrip.localScale=V.one;
        if(filming)StopFilm();
        if(next==ScreenMode.Title||next==ScreenMode.Waiting)WatchReset();
        if(next!=ScreenMode.Title){opening=ReadyAt;sound?.EndTitleSound();}
        mode=next;SetFramePolicy();
        if(!Application.isBatchMode){
            Cursor.lockState=locked?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!locked;
        }
        ignoreClick=Time.frameCount+2;
    }
    void Home(string reason="")
    {
        if(!leavingSolo)SoloSave();
        leavingSolo=false;sound?.HushPilot();pilotGreeted=0;RememberRoom();recovering=false;
        directory?.Dispose();directory=null;flightId=null;archived=writeFailure=snapshotFailure=false;lastSaved=0;
        travel.Clear();trigger.Clear();voice?.Dispose();voice=null;voiceMenu=false;sound.Echoing=false;
        net?.Dispose();net=null;game=null;error=reason??"";
        foreach(var b in bodies)b.enabled=false;
        Show(ScreenMode.Title);
    }
    void DepartFromShip(int kind,bool resume=false){
        StartContract(kind,resume);
        if(game==null||client||game.LoadedCampaign)return;
        game.OpenBridge(savedRoutes,savedNotes);
        game.instructions=savedTips;
        EnterPhase();
    }
    public void StartContract(int kind,bool resume=false)
    {
        if(kind>0){OpenDirectory(resume);return;}
        if(resume&&book?.LatestSolo!=null){ResumeRun(book.LatestSolo);return;}
        InitContract();
        if(resume){
            try{soloSlot.Restore(game);}
            catch(Exception){Home("Не удалось открыть сохранение. Можно начать новую смену.");return;}
        }
        flightId=Guid.NewGuid().ToString("N");
        game.OnRenewed=SaveQuota;
        lastCycle=game.cycle;
        game.Add(0,ResinNet.CleanName(alias));
        game.gathering=false;
        Show(ScreenMode.Play);
        sound.Play("dawn");
    }
    void InitContract(){
        Home();Save();copiedUntil=0;
        game=new Contract(field,bodies);local=0;
        seenPhase=Contract.FlightPhase.Forest;
        lastCycle=game.cycle;
        nextSoloSave=0;
        // Reset the previous world's solid gates, hatches and flight deck
        // before any player or first simulation tick touches the yard.
        UpdateDetail(true,0);
        ship.gameObject.SetActive(false);
        Physics.SyncTransforms();
        notice=flare=yaw=0;pitch=-3;sendAt=0;
        game.Signal=Dispatch;game.Shot=Fired;
        game.ForestSound=(cue,at)=>sound.At("pine"+cue,at);
    }
    void Dispatch(int id,string message,string clip)
    {
        if(id<=0)Feedback(message,clip);
    }
    void Feedback(string text,string clip)
    {
        if(!string.IsNullOrEmpty(text)){toast=text;notice=1.6f;dangerToast=clip=="hurt"||clip=="maul"||clip=="poweroff";}
        if(clip=="saw")sound.At("saw",Contract.Machine(0));
        else if(clip=="boatWind"||clip=="boatLand"||clip=="boatWake")sound.At(clip=="boatWind"?"lock":clip=="boatLand"?"crash":"splash",Contract.Wharf+Contract.BoatTag);
        else if(clip=="damPump"||clip=="damBell")sound.At(clip=="damPump"?"lock":"bell",Contract.Selector);
        else if(clip=="damFlood"||clip=="damHook")sound.At(clip=="damFlood"?"poweroff":"splash",Contract.ChannelEnd);
        else if(clip=="pitCut"){sound.At(PineAudio.ToolCue(6),Contract.VeinPoint);}
        else if(clip=="pitSnap"||clip=="pitDark")sound.At(clip=="pitSnap"?"knock":"poweroff",Contract.PitOrigin+Contract.CoreDock);
        else if(clip=="millSnap"||clip=="millBrake"||clip=="millDrop"||clip=="millKnock")
            sound.At(clip=="millSnap"?"knock":clip=="millBrake"?"poweroff":clip=="millDrop"?"crash":"latch",Contract.Machine(0));
        else if(clip=="poweroff"&&text=="")sound.At(clip,Contract.Engine);
        else if(!string.IsNullOrEmpty(clip))sound.Play(clip);
        if(clip=="flash")flare=1;
    }
    void Receive(int id,byte[] payload)
    {
        try{
            using var r=new BinaryReader(new MemoryStream(payload));
            var type=r.ReadByte();
            if(type==8)game.ForestNote(r);
            else if(type==7)game.ReadForestFrame(r);
            else if(type==6)game.ReadFieldFrame(r);
            else if(type==5){
                if(payload.Length!=12)throw new InvalidDataException();
                game.ReadSeals(r);
            }else if(type==4){
                game.fm.Read(r);
#if RESIN_TEST_DRIVER && !UNITY_EDITOR
                if(probing)NoteReceiver();
#endif
                if(r.BaseStream.Position!=payload.Length)throw new InvalidDataException();
            }
            else if(type==3)Fired(Contract.Volley.Decode(r));
            else if(type==2)Feedback(r.ReadString(),r.ReadString());
            else if(type==1){
                game.ReadSnapshot(r);
                if(r.BaseStream.Position!=payload.Length)throw new InvalidDataException();
                if(mode==ScreenMode.Waiting&&me!=null){
                    lastCycle=game.cycle;yaw=me.yaw;pitch=me.pitch;returnUntil=0;
                    Show(game.gathering?ScreenMode.Lobby:ScreenMode.Play);
                    if(recovering){recovering=false;Feedback("Связь восстановлена","bell");}
                }
                if(mode==ScreenMode.Lobby&&!game.gathering){voiceMenu=false;Show(ScreenMode.Play);sound.Play("dawn");}
            }
        } catch(Exception e) when(e is IOException||e is ArgumentException||e is FormatException||e is InvalidDataException){error="Не удалось прочитать данные бригады.";}
    }
    void Submit(Op op=Op.None,int select=-1)
    {
        float Axis(KeyCode plus,KeyCode minus)=>(Input.GetKey(plus)?1:0)-(Input.GetKey(minus)?1:0);
        bool active=locked&&me.panel==Contract.PanelKind.None&&Application.isFocused&&!Input.GetKey(KeyCode.M)&&!Input.GetKey(KeyCode.J);
        float x=active?Axis(KeyCode.D,KeyCode.A):0,z=active?Axis(KeyCode.W,KeyCode.S):0;
        bool run=active&&Input.GetKey(KeyCode.LeftShift);
        bool held=active&&(me.Dead?Input.GetKey(KeyCode.R):Input.GetKey(KeyCode.E)||Input.GetMouseButton(0));
        bool aim=active&&!settingTrap&&Input.GetMouseButton(1);
        if(client){
            if(op!=Op.None||select!=-1||Time.unscaledTime>=sendAt||travel.Changed(x,z,run,aim,held)){
                sendAt=Time.unscaledTime+.0195f;
                net.Send(Contract.Command(x,z,yaw,pitch,run,select,op,held,aim));
                if(op==Op.Attack&&!game.Carrying(local)&&!game.OnDeck(me)&&(select<0||select==me.tool)&&trigger.Pull(game,local,net.InputSequence,Time.unscaledTime))
                    FlashBarrel(local,me.tool,eye.transform.position,Quaternion.Euler(pitch,yaw,0)*V.forward);
                travel.Record(net.InputSequence,Time.unscaledTime,x,z,yaw,run,aim,held,op==Op.Jump);
            }
        } else game.InputFor(local,x,z,yaw,pitch,run,select,op,held,aim);
    }
    void OnApplicationFocus(bool focused)
    {
        if(!focused){voice?.StopCapture();if(filming)SetFilmPause(true);}
        if(!Application.isBatchMode&&!focused&&locked)Show(ScreenMode.Pause);
        ignoreClick=Time.frameCount+2;
    }
    void Controls()
    {
        if(Application.isBatchMode||net?.Closing==true)return;
        if(leavingSolo){
            if(Input.GetKeyDown(KeyCode.Escape))leavingSolo=false;
            return;
        }
        if(pictureOpen){
            UpdatePictureUI();
            if(running&&game.live&&!game.gathering)Submit();
            return;
        }
        if(!Application.isFocused){if(running&&game.live&&!game.gathering)Submit();return;}
        if(Input.GetKeyDown(KeyCode.F11))ToggleDisplay();
        if(MainDeck){WatchInput();return;}
        if(mode==ScreenMode.Connect&&!Input.GetKeyDown(KeyCode.Escape)){HandleTyping();return;}
        if(voiceMenu){if(Input.GetKeyDown(KeyCode.Escape))voiceMenu=false;if(running&&!game.gathering)Submit();return;}
        if(running&&mode==ScreenMode.Tablet&&game.live){TabletInput();return;}
        if(running&&locked&&game.live&&me.panel!=Contract.PanelKind.None){PanelControls();return;}
        if(locked&&settingTrap&&Input.GetKeyDown(KeyCode.Escape)){StowPreview();Submit();return;}
        if(Input.GetKeyDown(KeyCode.Escape)){
            switch(mode){
                case ScreenMode.Play:SoloSave();net?.Command("save");Show(ScreenMode.Pause);break;
                case ScreenMode.Pause:Save();Show(ScreenMode.Play);break;
                case ScreenMode.Workshop:Show(ScreenMode.Play);break;
                case ScreenMode.Guide:Show(beforeHelp);break;
                case ScreenMode.Lobby:ExitRun();break;
                default:Home();break;
            }
        }
        if(!running||!game.live||game.gathering)return;
        if(mode==ScreenMode.Workshop&&(Input.GetKeyDown(KeyCode.B)||me.Dead||!Contract.InCamp(me)&&!game.AtCabinBench(me))){Show(ScreenMode.Play);return;}
        if(game.Transit){Submit();return;}
        if(locked&&!me.Dead&&Input.GetKeyDown(KeyCode.Tab)){OpenTablet(game.Airborne?Page.Flight:Page.Debt);return;}
        if(!locked||Input.GetKey(KeyCode.M)||Input.GetKey(KeyCode.J)){Submit();return;}
        if(Time.frameCount>ignoreClick&&Cursor.lockState==CursorLockMode.Locked&&Application.isFocused){
            float gain=me.scoped?sensitivity*.32f:sensitivity;
            yaw=Mathf.Repeat(yaw+Input.GetAxisRaw("Mouse X")*gain+180,360)-180;
            pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*gain,-84,84);
        }
        if(me.Dead){
            Submit(Input.GetKeyDown(KeyCode.Z)||Input.GetMouseButtonDown(2)?Op.CallCrew:
                Input.GetKeyDown(KeyCode.X)?Op.Flash:Op.None);
            return;
        }
        int select=-1;
        for(int i=0;i<9;i++)if(Input.GetKeyDown(KeyCode.Alpha1+i))select=i;
        if(Input.GetKeyDown(KeyCode.Alpha0))select=Contract.Launcher;
        if(Input.GetKeyDown(KeyCode.Y))select=Contract.Prod;
        if(select>=0&&!game.CanUse(me,select)){
            Feedback("Сначала купите в магазине    "+ResinField.Gear[select],"click");select=-1;
        }
        float wheel=Input.mouseScrollDelta.y;
        if(settingTrap){if(GearInputs(select,wheel))return;}
        else if(SetInputs(select,wheel)||GearInputs(select,wheel))return;
        if(wheel!=0&&game.mill.power&&!game.Carrying(local)&&game.FixtureAt(me)==Contract.Fixture.MillDriver){
            Submit(wheel>0?Op.Use:Op.AltUse);return;
        }
        if(wheel!=0){
            select=me.tool;
            do select=(select+(wheel<0?1:Contract.ToolCount-1))%Contract.ToolCount;while(!game.CanUse(me,select));
        }
        if(Input.GetKeyDown(KeyCode.B)&&!me.Dead&&!game.Carrying(local)){
            if(Contract.InCamp(me)||game.AtCabinBench(me))Show(ScreenMode.Workshop);
            else Feedback(game.Planning?"Подойдите к бортовому верстаку":"Верстак находится в лагере","click");
            Submit();return;
        }
        Op op=Op.None;
        if(Input.GetKeyDown(KeyCode.E)){
            if(!me.Dead&&!game.RecoveryNear(me)&&!game.Carrying(local)){
                if(CargoPrompt()){Submit(Op.Use);return;}
                if(game.AtCabinBench(me)){Show(ScreenMode.Workshop);Submit();return;}
                if(game.AtLocker(me)){OpenTablet(Page.Goods);return;}
                if(game.AtShipLog(me)){OpenTablet(Page.Stories);return;}
                if(game.AtCounter(me)&&game.Planning){
                    int row=Structures.DisplayOffer(eye.transform.position-up*game.Altitude,eye.transform.forward);
                    OpenTablet(Page.Shop,row<0?3:row/Contract.Rows);
                    if(mode==ScreenMode.Tablet)tablet.Focus(row);
                    return;
                }
                if(game.AtFlight(me)){OpenTablet(Page.Flight);return;}
                if(Contract.AtDesk(me)){OpenTablet(Page.Goods);return;}
            }
            if(Contract.AtBench(me)&&!game.RecoveryNear(me)&&!me.Dead&&!game.Carrying(local)&&!game.CanReachCase(local)){Show(ScreenMode.Workshop);Submit();return;}
            op=Op.Use;
        }
        else if(Input.GetKeyDown(KeyCode.I))op=Op.PanelOpen;
        else if(Input.GetKeyDown(KeyCode.G))op=game.Portage(local)?Op.DropCase:game.courier==local?Op.ReturnCell:game.TakesAlt(me)?Op.Brake:Op.GateLever;
        else if(Input.GetKeyDown(KeyCode.Z)||Input.GetMouseButtonDown(2))op=Op.CallCrew;
        else if(Input.GetKeyDown(KeyCode.H))op=Op.Bandage;
        else if(Input.GetKeyDown(KeyCode.K))op=Op.Plant;
        else if(Input.GetKeyDown(KeyCode.L))op=Op.UseBank;
        else if(Input.GetKeyDown(KeyCode.T))op=Op.Radio;
        else if(Input.GetKeyDown(KeyCode.Space))op=Op.Jump;
        else if(Input.GetKeyDown(KeyCode.Q))op=Op.SignalPing;
        else if(Input.GetKeyDown(KeyCode.R))op=game.freight.Holds(local)?Op.BreakSeal:game.CanSellBag(me)?Op.Sell:game.TakesAlt(me)?Op.AltUse:Op.Reload;
        else if(Input.GetKeyDown(KeyCode.N)&&Contract.AtEngine(me))op=Op.Power;
        else if(Input.GetKeyDown(KeyCode.F))op=Op.Lamp;
        else if(Input.GetKeyDown(KeyCode.X)||me.tool!=3&&Input.GetMouseButtonDown(1))op=Op.Flash;
        else if(Time.frameCount>ignoreClick&&(Input.GetMouseButtonDown(0)||me.tool==0&&me.task<0&&Input.GetMouseButton(0)&&me.cool<=0))op=Op.Attack;
        Submit(op,select);
    }
    void Update()
    {
#if PINE_WORKER
        WorldTick();
#else
#if RESIN_TEST_DRIVER && !UNITY_EDITOR
        if(viewRows!=null){ViewTick();return;}
#endif
        float dt=Mathf.Min(.08f,Time.unscaledDeltaTime);
        PictureTick();NetworkTick();
        if(MainDeck)TitleBeat(dt);
        if(net!=null&&net.Ready&&voice==null&&running)voice=new CrewVoice(net,game,transform);
        Controls();
        if(voice!=null){
            voice.Tick(!voiceMenu&&(mode==ScreenMode.Lobby||locked||mode==ScreenMode.Tablet));
            sound.Echoing=voice.Echoing;
            if(!game.live)voiceMenu=false;
        }
#if RESIN_TEST_DRIVER && !UNITY_EDITOR
        if(probing)ProbeTick();
#endif
        if(running){
            bool ended=game.live;
            if(!client&&mode!=ScreenMode.Pause&&mode!=ScreenMode.Guide)game.Step(dt);
            CheckCycle();CheckFlights();FinishQuota();
            if(!game.live&&(ended||Cursor.lockState!=CursorLockMode.None||mode!=ScreenMode.Play))Show(ScreenMode.Play);
        }
#if RESIN_TEST_DRIVER && !UNITY_EDITOR
        if(probing){WatchProbe(dt);return;}
#endif
        RenderWorld(dt);
#endif
    }
    // The server simulates hits. Clients interpolate between snapshots,
    // with an upper bound just before each unconfirmed impact.
    readonly int[] viewJob=new int[N];
    readonly float[] viewSource=new float[N];
    void ViewStrokes(float dt){
        for(int i=0;i<N;i++){
            var p=game.crew[i];
            if(p==null)continue;
            if(!ToolStroke.Active(p.tool)||p.Dead||p.task<0&&p.stroke==Contract.SwingKind.Rest){
                p.viewStroke=-1;continue;
            }
            float now=p.task>=0?p.progress:p.StrokeTime;
            if(p.task!=viewJob[i]||now<viewSource[i]||p.viewStroke<0)p.viewStroke=now;
            else{
                float next=ToolStroke.Period(p.tool)*(ToolStroke.Count(p.tool,now)+ToolStroke.Impact);
                float rate=p.task>=0&&p.task<game.hits.Length&&p.bits?1.35f:1;
                float cap=Mathf.Max(now,Mathf.Min(now+.055f*rate,next-.002f));
                p.viewStroke=Mathf.Clamp(p.viewStroke+dt*rate,now,cap);
            }
            viewJob[i]=p.task;viewSource[i]=now;
        }
    }
    void RenderWorld(float dt)
    {
        float t=Time.unscaledTime, night, twilight;
        bool title=!running||game.gathering;
        if(!title&&client)ViewStrokes(dt);
        ShowFreight(title,t,dt);ShowBales(title,t,dt);ShowPacks(title,t);
        flare=Mathf.MoveTowards(flare,0,dt*2.85f);
        notice-=dt;
        if(title){
            WatchCamera(t,out night,out twilight);
        } else {
            if(client)trigger.Animate(me,Time.unscaledTime);
            eye.fieldOfView=Mathf.MoveTowards(eye.fieldOfView,me.ThroughScope?23:picture.fov,dt*320);
            // Keep the hand, muzzle and shell origin in the same camera space.
            float frame=Mathf.Tan(eye.fieldOfView*Mathf.Deg2Rad*.5f)/Mathf.Tan(34*Mathf.Deg2Rad);
            if(!Mathf.Approximately(viewGrip.localScale.x,frame))viewGrip.localScale=new V(frame,frame,1);
            night=game.state==End.Evacuation?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(Contract.Dusk-40,Contract.Dusk+2,game.time));
            twilight=game.state==End.Evacuation?.95f:Mathf.Max(Mathf.Clamp01(1-game.time/18)*.57f,Mathf.Clamp01(1-Mathf.Abs(game.time-(Contract.Dusk-33))/30));
            if(game.day>1||game.state==End.Evacuation||game.state==End.Escaped){
                float dawn=Mathf.SmoothStep(0,1,Mathf.Clamp01(game.time/17));
                night=Mathf.Max(night,1-dawn);
                if(game.time<17)twilight*=dawn;
            }
            if(game.Airborne){night=0;twilight=.36f;}
            lowered=Mathf.MoveTowards(lowered,game.Knocked(local)?.65f:0,dt*1.95f);
            V feet=client?travel.Position(game,local,bodies[local],net.Frame,Time.unscaledTime):me.p;
            V pos=Contract.Viewpoint(feet,me.Dead,lowered);
            if(client&&(eye.transform.position-pos).sqrMagnitude<2.2f)pos=V.Lerp(eye.transform.position,pos,1-Mathf.Exp(-dt*39));
            eye.transform.SetPositionAndRotation(pos,Quaternion.Euler(pitch,yaw,0));
            beast.root.position=client&&beast.root.gameObject.activeSelf?V.Lerp(beast.root.position,game.bear,1-Mathf.Exp(-dt*22)):game.bear;
            if(game.face.sqrMagnitude>.02f){
                var facing=Quaternion.LookRotation(game.face);
                beast.root.rotation=client&&beast.root.gameObject.activeSelf?
                    Quaternion.Slerp(beast.root.rotation,facing,1-Mathf.Exp(-dt*26)):facing;
            }
            if(game.bearFall>0)beast.Fall(Contract.BearFallDuration-game.bearFall);
            else beast.Pose(t,game.bearPace,game.WeakSpot,(game.windup>0&&game.windup<.48f)||(game.breach>0&&game.breach<.48f),game.rushing,game,sound.Startles);
            FieldSounds(dt);
            hands.Receiver(game.Tunes(local)?game.fm:null,t,dt,setPulse,turnVolume,
                setPress<0?0:Mathf.Clamp01((Time.unscaledTime-setPress)/.32f));
            hands.Focus(game.WorkContact(me));
            hands.Pose(t,me.speed,me.tool,me.task>=0?Contract.WorkBeat(me.progress,me.tool):me.tool>=Contract.Finder?Contract.DeviceMotion(me):me.tool==2||me.tool==3?GunTiming.Recoil(me.ShotAge,me.tool):0,false,me,game.Hands(local));
            if(me.tool==Contract.Finder)hands.Tune(game.FinderLevel(me));
            hands.Battery(me.charge*.01f);
            bool busy=me.actionTime>0||me.task>=0||me.reload>0||me.cool>0||me.ThroughScope||game.Carrying(local);
            float lowerTool=!busy&&me.tool!=2&&me.tool!=3&&game.FixtureAt(me)!=Contract.Fixture.None?.34f:0;
            // The plan hangs above a desk. Let the axe and pry tools fall
            // below the marked exit while the player looks up to read it.
            if(!busy&&me.Near(game.ServiceDesk(2),4.3f)){
                V plan=game.ServiceDesk(2)+new V(.33f,2.29f,.449f);
                V sight=plan-eye.transform.position;
                if(sight.z>0&&V.Dot(sight.normalized,eye.transform.forward)>.81f)lowerTool=.69f;
            }
            if(!busy&&(settingTrap||game.AtRanger(me)))lowerTool=.82f;
            if(me.actionTime>0&&me.action==Contract.Gesture.Boards)holster=0;
            holster=Mathf.MoveTowards(holster,game.OnDeck(me)&&!game.Portage(local)&&!game.Tunes(local)?1:lowerTool,dt*4);
            hands.root.localPosition=V.down*(holster*.37f);
            hands.root.localRotation=Quaternion.Euler(33*holster,0,0);
        }
        beast.root.gameObject.SetActive(title||game.BearVisible);
        beast.GuardRoom(!title&&game.BearVisible);
        ShowShockwave(title);
        ShowBriar(title);
        hands.root.gameObject.SetActive(!title&&mode!=ScreenMode.Tablet&&holster<1&&!me.Dead&&!me.ThroughScope);
        DrawTablet(title,t,dt);LensEffects();
        bool landing=!title&&(game.Airborne||game.state==End.Evacuation||game.state==End.Escaped);
        if(landing&&!ship.gameObject.activeSelf)passenger.OpenLedger();
        ship.gameObject.SetActive(landing);
        if(landing){
            ship.localPosition=V.up*game.Altitude;
            Active(holdDoor,game.Airborne);Active(shipRamp,!game.Airborne);
            passenger.Pose(t,dt,eye.transform.position,mode==ScreenMode.Tablet&&game.AtCounter(me));
        }
        for(int i=0;i<N;i++){
            var a=workers[i];var p=game?.crew[i];
            bool show=title?i<2:i!=local&&p!=null;
            bool was=a.root.gameObject.activeSelf;
            a.root.gameObject.SetActive(show);
            if(!show)continue;
            a.Speak(!title&&voice!=null?voice.Level(i):0);
            if(title){
                WatchWorker(a,i,t);
            } else {
                V anchor=p.Dead?Contract.Seated(p.p):p.p;
                a.root.position=was&&(a.root.position-anchor).sqrMagnitude<9?
                    V.Lerp(a.root.position,anchor,1-Mathf.Exp(-dt*23)):anchor;
                if(game.Portage(i)){
                    V dir=(game.HeldBale(i)?.centre??freightRoot.position)-a.root.position;dir.y=0;
                    if(dir.sqrMagnitude>.02f)a.root.rotation=Quaternion.Slerp(a.root.rotation,Quaternion.LookRotation(dir),1-Mathf.Exp(-dt*12f));
                }else{
                    var turn=Quaternion.Euler(0,p.yaw,0);
                    a.root.rotation=client&&was?Quaternion.Slerp(a.root.rotation,turn,1-Mathf.Exp(-dt*30)):turn;
                }
                a.Focus(ToolStroke.Active(p.tool)?game.WorkContact(p):null);
                a.Act(p.task>=0?Contract.WorkBeat(p.progress,p.tool):p.tool>=Contract.Finder?Contract.DeviceMotion(p):p.cycling?GunTiming.Recoil(p.ShotAge,p.tool):p.cool>0&&(p.tool==0||p.tool==6)?Mathf.Min(1,p.cool*2):0);
                a.Pose(t+i,p.speed,p.tool,p.Dead,p.cargo>0,p,game.Hands(i));
                if(!p.Dead&&(game.freight.Holds(i)||p.task==game.FreightTask))
                    a.CaseGrip(Handle(i,-1),Handle(i,1));
                else if(!p.Dead&&game.HeldBale(i) is { } held)a.CaseGrip(Lug(held,i,-1),Lug(held,i,1));
            }
        }
        ShowSet(title,t,dt);
        ShowWildlife(title,t,dt);
        ShowTraps(title,t);
        UpdateDetail(title,dt);
        UpdateImpacts(dt,title);
        field.Render(eye.transform.position,title?null:game.hits,dt);
        if(horrorRoot.gameObject.activeSelf==title)horrorRoot.gameObject.SetActive(!title);
        if(!title)game.ShowHorrors(horrorRoot,eye.transform.position,t);
        for(int i=0;i<6;i++){
            int completed=title?0:game.stations[i];float work=0;
            if(!title&&completed<2)foreach(var p in game.crew){
                if(p!=null&&p.task==game.hits.Length+2*i+completed)
                    work=Mathf.Max(work,Contract.LeverPhase(p.progress/game.Duration(p.task)));
            }
            Outposts.UpdateStation(i,completed,work);
        }
        Outposts.AnimateWorks(title?null:game,eye.transform.position,dt);
        float rain=title?.37f:game.Airborne?0:game.Precipitation;
        float haze=title?0:Mathf.Max(rain*.65f,District.Pool(me.p,.24f)>=0?1:0);
        if(!title&&!game.Airborne&&game.weatherId==2)
            haze=Mathf.Max(haze,Mathf.SmoothStep(1,0,Mathf.InverseLerp(2,31,me.p.y)));
        float shelter=SetRoofs(eye.transform.position);
        Shader.SetGlobalFloat("_Rain",rain);
        Shader.SetGlobalFloat("_Haze",haze);
        Shader.SetGlobalFloat("_Optics",!title&&me.ThroughScope?1:0);
        Shader.SetGlobalFloat("_Powered",title||game.powered?1:0);
        Structures.UpdateEquipment(title?null:game);
        // The highlight on a ripple, the sky disc and shadows share this axis.
        float arc=title?.5f:Mathf.Clamp01(game.time/Contract.Dusk);
        float altitude=Mathf.Sin(arc*Mathf.PI);
        float height=Mathf.Lerp(34+20*altitude-11*twilight,40,night);
        float heading=Mathf.Lerp(131+arc*48,140,night);
        sun.transform.rotation=Quaternion.Euler(height,heading,0);
        V mist=V.Lerp(new V(.375f,.505f,.615f),new V(.051f,.096f,.191f),night);
        mist=V.Lerp(mist,new V(.797f,.501f,.579f),twilight*.92f);
        mist=V.Lerp(mist,new V(.275f,.398f,.455f)*(1-night*.72f),rain*.59f);
        Shader.SetGlobalVector("_Mist",mist);Shader.SetGlobalFloat("_Night",night);Shader.SetGlobalFloat("_Twilight",twilight);
        Shader.SetGlobalVector("_Aim",eye.transform.forward);Shader.SetGlobalVector("_Eye",eye.transform.position);
        Shader.SetGlobalFloat("_Burst",flare*1.65f);
        Shader.SetGlobalFloat("_Throw",!title&&me.lens?42:29);
        Shader.SetGlobalFloat("_Torch",!title&&me.Lamp&&!game.Dimmed(local)?1:0);
        Shader.SetGlobalVector("_SearchOrigin",title?workers[1].TorchLens:Contract.LampOrigin);
        if(title){
            V aim=workers[1].TorchAxis;
            Shader.SetGlobalVector("_SearchBeam",new Vector4(aim.x,aim.y,aim.z,11.38f));
        }else Shader.SetGlobalVector("_SearchBeam",game.SearchCone(out _));
        Shader.SetGlobalVector("_Enemy",beast.root.position+up*4.85f);
        Shader.SetGlobalFloat("_BendBear",beast.root.gameObject.activeSelf?1:0);
        int count=0;
        void Lamp(float x,float y,float z,float r){if(count<pools.Length)pools[count++]=new Vector4(x,y,z,r);}
        if(title){
            Lamp(-1.715f,2.21f,-.59f,3.45f);Lamp(.52f,1.78f,-1.89f,3.98f);
            Lamp(2.71f,5.17f,8.48f,2.94f);
        }
        if(!title&&game.hunting&&game.threat!=Contract.Threat.None&&me.Near(game.bear,38)){
            bool howl=game.threat==Contract.Threat.Howl;
            for(int i=0;i<(howl?1:2);i++){
                V a=(howl?beast.Throat:beast.Paw(i))+game.face*.3f;
                float gain=game.brace>0?Mathf.Clamp01((game.AttackDuration-game.brace)*1.8f):game.impactTime;
                Lamp(a.x,a.y,a.z,(howl?3.56f:2.87f)*gain);
            }
        }
        ShowSignals(title,t,dt,ref count);
        if(!title&&game.SurgeLight>.01f&&me.Near(V.zero,42)){
            for(int i=0;i<4;i++){
                V a=Quaternion.Euler(0,90*i,0)*new V(-4.27f,3.115f,11.534f);
                Lamp(a.x,a.y,a.z,-14.5f*game.SurgeLight);
            }
        }
        if(landing){
            float lift=ship.position.y;
            Lamp(-1.72f,lift+5.58f,-25.99f-Contract.Cabin,3.8f);Lamp(1.72f,lift+5.58f,-25.99f-Contract.Cabin,3.8f);
            Lamp(0,lift+6.84f,-22,5.87f);Lamp(0,lift+6.42f,-26.86f,5.42f);Lamp(-.675f,lift+5.33f,-27.76f-Contract.Cabin,2.92f);Lamp(1.59f,lift+5.82f,-27.42f-Contract.Cabin,2.6f);
            Lamp(3.7f,lift+.9f,-12.5f,6);Lamp(-3.7f,lift+.9f,-12.5f,6);
        }
        if(!title&&me.Near(Contract.Shed,24))Lamp(-4.67f,2.52f,-5.56f,4.62f);
        if(title||game.powered&&me.Near(Contract.Engine,35)){
            float f=.6f+night*.44f+.02f*Mathf.Sin(t*6);
            Lamp(-6.32f,2.45f,-1.97f,5.27f*f);Lamp(Contract.Bench.x,2.43f,.47f,5.12f*f);Lamp(2.28f,2.31f,-1.57f,5.22f*f);
            Lamp(4.55f,2.56f,.92f,4.55f*f);Lamp(Contract.Lodge.x,2.44f,Contract.Lodge.z,4.49f*f);
            Lamp(5.2f,3.8f,6.93f,6.2f*f);Lamp(-2.14f,3.8f,8.66f,5*f);
            Lamp(9,7.6f,9,4*f);
        }
        for(int k=0;k<lockerLids.Length;k++){
            lockerLids[k].Show(!title&&game.EmergencyOpen(k),!title&&game.Opened(k),dt);
        }
        if(!title){
            if(game.freight.Available&&game.freight.lead<0&&me.Near(game.freight.centre,24)){
                var c=game.freight.centre;Lamp(c.x+.36f,c.y+.69f,c.z,2.4f+.37f*Mathf.Sin(t*5));
            }
            int nearCache=District.CampAt(me.p,35);
            if(nearCache>=0&&!game.EmergencyOpen(nearCache)){
                var c=District.Camps[nearCache];Lamp(c.x-.46f,c.y+1.05f,c.z+.127f,4.7f);
            }
            int post=District.Site(me.p,72);
            if(post>=0){
                V site=District.Sites[post];
                bool on=post==1?game.PierOn:game.stations[post]==2;
                V store=site+Contract.ArchiveOffset;
                if(me.Near(store,14)){
                    Lamp(store.x,store.y+3.04f,store.z-3.68f,4.91f);
                    if(game.Unlocked(post))Lamp(store.x,store.y+2.931f,store.z+.23f,6.21f);
                }
                if(post==0){
                    Lamp(site.x-6.02f,site.y+3.89f,site.z-.24f,game.mill.power?9.8f:7.8f);
                    Lamp(site.x+1.84f,site.y+2.55f,site.z+.36f,6.41f);
                }
                if(post==1){
                    Lamp(site.x+3.683f,site.y+2.555f,site.z-12.219f,6.079f);
                    if(on)for(int j=0;j<5;j++){
                        V lamp=site+new V(j==2?1.54f:-1.54f,4,-24+8.46f*j);
                        if(me.Near(lamp,12))Lamp(lamp.x,lamp.y,lamp.z,8.48f);
                    }
                    Lamp(site.x-4.1f,site.y+2.55f,site.z-2.27f,game.tide.running?7.46f:3.895f);
                    void PierLamp(float x,float z){
                        V a=site+Outposts.PierLight(x,z);
                        if(me.Near(a,14))Lamp(a.x,a.y,a.z,on?7.3f:5.74f);
                    }
                    PierLamp(-14,5.48f);PierLamp(14,12);PierLamp(0,19);
                }
                // Limited shader budget. Pick only nearby practicals in the galleries
                // and use the panel indicators as the two other pools of light.
                if(post==2&&me.p.y<site.y-1){
                    if(!game.pit.core){
                        Lamp(site.x+14.55f,site.y-3.23f,site.z+7.61f,-8.21f);
                        Lamp(site.x+11.22f,site.y-2.71f,site.z+2.42f,5.64f);
                        Lamp(site.x+12.96f,site.y-2.31f,site.z+13.82f,7.81f);
                    }
                    Lamp(site.x+17.1f,site.y-3.51f,site.z+1.35f,game.pit.core?-3.31f:5.72f);
                }
                else if(post==2&&!game.pit.core){
                    for(int i=0;i<7;i++){
                        V lamp=site+new V(-3.466f,2.339f,-7.56f+5.23f*i);
                        if(me.Near(lamp,10.38f))Lamp(lamp.x,lamp.y,lamp.z,on?7.34f:5.48f);
                    }
                    if(me.p.x>site.x+1&&me.p.z>site.z+7)
                        for(int i=0;i<4;i+=2)Lamp(site.x+5.94f+i*4.123f,site.y+4.697f,site.z+17.236f,on?9.32f:7.82f);
                }
                if(post==4){
                    Lamp(site.x,site.y+3.42f,site.z-10.63f,on?-9.63f:-6.72f);
                    Lamp(site.x,site.y+2.55f,site.z+15.99f,on?-8.65f:-6.031f);
                    for(int i=-1;i<=1;i+=2){
                        Lamp(site.x+i*10.367f,site.y+2.717f,site.z+1.6f,on?-8.69f:-6.36f);
                        if(me.p.z<site.z-5)Lamp(site.x+i*3.54f,site.y+3.36f,site.z-22,5.86f);
                    }
                }
                V lit=site+Outposts.Accent(post);
                if(post!=2||!game.pit.core&&me.p.y>site.y-1)Lamp(lit.x,lit.y,lit.z,post==4?(on?-15:-10.51f):on?13:7);
                if(post!=1&&(post!=2||!game.pit.core&&me.p.y>site.y-1))for(int i=0;i<2;i++){
                    var a=site+Outposts.Station(post,i);Lamp(a.x,a.y+2,a.z-.44f,game.stations[post]>i?-4.3f:4.7f);
                }
            }
            foreach(var p in game.crew)if(p!=null&&me.Near(p.p,24)&&(p.tar>0||p.Lamp&&p!=me))Lamp(p.p.x,p.p.y+1.3f,p.p.z,p.tar>0?-2.9f:4);
            foreach(var n in field.nodes)if(n.kind==1&&me.Near(n.p,12)&&n.art&&n.art.gameObject.activeSelf)Lamp(n.p.x,n.p.y+1.3f,n.p.z,-4.1f);
        }
        Shader.SetGlobalVectorArray("_Lamps",pools);Shader.SetGlobalInt("_Count",count);
        WeatherFront(title,rain,dt);
        sound.InMenu=mode==ScreenMode.Title&&!Curtain&&!filming;
        sound.Shelter=Mathf.Clamp01(shelter);
        sound.PausedFM=!client&&(mode==ScreenMode.Pause||mode==ScreenMode.Guide);
        sound.Talking=false;
        if(voice!=null)for(int i=0;i<N;i++)if(voice.Speaking(i)){sound.Talking=true;break;}
        sound.Weather(dt,rain*(1-.79f*shelter),!title&&game.WalkWater(me.p)>.09f?me.speed:0);
        sound.Tick(dt,night,title?0:me.speed,title||!game.hunting?100:Contract.Flat(me.p-game.bear),title?12:Contract.Flat(me.p-Contract.Engine),title||game.powered);
    }
}
