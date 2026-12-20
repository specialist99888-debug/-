using UnityEngine;
using System.IO;
using System;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using V=UnityEngine.Vector3;
using Op=Contract.ActionId;
using End=Contract.Result;

public sealed partial class Shift : MonoBehaviour
{
    const int N=Contract.Limit;
    public Contract game {get; private set;}
    public Camera eye {get; private set;}
    readonly CharacterController[] bodies=new CharacterController[N];
    readonly WorkerArt[] workers=new WorkerArt[N];
    BearArt beast;
    HandArt hands;
    Transform ship;
    Light sun;
    PineAudio sound;
    ResinNet net;
    ResinField field;
    public enum ScreenMode { Title, Connect, Waiting, Lobby, Play, Shop, Pause, Guide }
    public ScreenMode mode {get;private set;}
    ScreenMode beforeHelp;
    public int local {get;private set;}
    Contract.Crew me => game?.crew[local];
    bool client=>net!=null&&!net.IsHost;
    string alias="Лесоруб",addr="127.0.0.1",toast="",error="";
    float notice,sendAt,swipe,flare,yaw,pitch,sensitivity=2.3f,volume=.72f;
    bool running=>game!=null&&me!=null&&mode!=ScreenMode.Waiting;
    bool locked=>running&&game.live&&mode==ScreenMode.Play;
    readonly Vector4[] pools=new Vector4[12];
    readonly V up=V.up;
    int ignoreClick;
    Transform Piece(string label,Transform parent=null)
    {
        Transform t=new GameObject(label).transform;t.SetParent(parent?parent:transform,false);return t;
    }
    void Awake()
    {
        QualitySettings.vSyncCount=0; Application.targetFrameRate=100; Application.runInBackground=true;
        alias=PlayerPrefs.GetString("Worker","Лесоруб");addr=PlayerPrefs.GetString("HostIP","127.0.0.1");
        sensitivity=PlayerPrefs.GetFloat("Mouse",2.3f);volume=PlayerPrefs.GetFloat("Mix",.72f);
        AudioListener.volume=volume;
        var scene=Piece("Участок 17");
        field=new ResinField(scene);
        Structures.Camp(scene);Structures.Mill(scene);ship=Structures.Airship(scene);
        for(int i=0;i<N;i++){
            var body=Piece("Капсула "+i).gameObject.AddComponent<CharacterController>();
            body.radius=.35f;body.height=1.84f;body.center=up*.92f;body.stepOffset=.34f;body.minMoveDistance=0;
            body.skinWidth=.032f;body.enabled=false;
            bodies[i]=body;workers[i]=new WorkerArt(transform,i);
            for(int j=0;j<i;j++)Physics.IgnoreCollision(body,bodies[j],true);
        }
        beast=new BearArt(transform);
        eye=Piece("Взгляд").gameObject.AddComponent<Camera>(); eye.tag="MainCamera";
        eye.gameObject.AddComponent<AudioListener>();
        eye.fieldOfView=68;eye.nearClipPlane=.034f;eye.farClipPlane=210;eye.allowHDR=true;
        eye.clearFlags=CameraClearFlags.SolidColor;
        UniversalAdditionalCameraData settings=eye.GetUniversalAdditionalCameraData();
        settings.renderPostProcessing=true;settings.requiresDepthTexture=true;
        settings.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
        var vol=gameObject.AddComponent<Volume>();vol.isGlobal=true;vol.priority=8;
        var bloom=vol.profile.Add<Bloom>();bloom.intensity.Override(.79f);bloom.threshold.Override(.78f);bloom.scatter.Override(.86f);
        var vig=vol.profile.Add<Vignette>();vig.intensity.Override(.29f);vig.smoothness.Override(.47f);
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
        hands=new HandArt(eye.transform);
        sound=new PineAudio(transform);
        Physics.SyncTransforms();Show(ScreenMode.Title);RenderWorld(0);
    }
    void Save()
    {
        PlayerPrefs.SetString("Worker",alias);PlayerPrefs.SetString("HostIP",addr);
        PlayerPrefs.SetFloat("Mouse",sensitivity);PlayerPrefs.SetFloat("Mix",volume);
        PlayerPrefs.Save();
    }
    void OnDestroy()
    {
        net?.Dispose();sound?.Dispose();
        if(!Application.isBatchMode){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
    }
    void Show(ScreenMode next)
    {
        mode=next;
        if(!Application.isBatchMode){
            Cursor.lockState=locked?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!locked;
        }
        ignoreClick=Time.frameCount+2;
    }
    void Home(string reason="")
    {
        net?.Dispose();net=null;game=null;error=reason;
        foreach(var b in bodies)b.enabled=false;
        Show(ScreenMode.Title);
    }
    public void StartContract(int kind)
    {
        Home();Save();
        game=new Contract(field,bodies);local=0;
        notice=swipe=flare=yaw=0;pitch=-3;sendAt=0;
        game.Signal=Dispatch;
        if(kind>0){
            net=new ResinNet();
            net.Connected=(id,user)=>{
                if(net.IsHost){game.Add(id,user);sendAt=0;Dispatch(-1,user+" в бригаде","click");}
                else local=id;
            };
            net.Disconnected=id=>{if(net.IsHost)game.Remove(id);};
            net.Received=Receive;
            if(kind==2){net.Join(addr,alias);Show(ScreenMode.Waiting);return;}
            if(!net.Host(alias)){Home(net.Error);return;}
        }
        game.Add(0,ResinNet.CleanName(alias));
        game.gathering=kind==1;
        Show(game.gathering?ScreenMode.Lobby:ScreenMode.Play);
        sound.Play("dawn");
    }
    void Dispatch(int id,string message,string clip)
    {
        if(id<=0)Feedback(message,clip);
        if(net==null||!net.IsHost||id==0)return;
        using var buffer=new MemoryStream();using var w=new BinaryWriter(buffer);
        w.Write((byte)2);w.Write(message);w.Write(clip);
        if(id<0)net.Broadcast(buffer.ToArray());else net.Send(id,buffer.ToArray());
    }
    void Feedback(string text,string clip)
    {
        if(!string.IsNullOrEmpty(text)){toast=text;notice=1.6f;}
        if(!string.IsNullOrEmpty(clip))sound.Play(clip);
        if(clip=="shotgun"||clip=="rifle"){swipe=1;flare=.25f;}
        if(clip=="chop"||clip=="loot")swipe=1;
        if(clip=="flash")flare=1;
    }
    void Receive(int id,byte[] payload)
    {
        if(net.IsHost){game.ReadInput(id,payload);return;}
        try{
            using var r=new BinaryReader(new MemoryStream(payload));
            var type=r.ReadByte();
            if(type==2)Feedback(r.ReadString(),r.ReadString());
            else if(type==1){
                game.ReadSnapshot(r);
                if(mode==ScreenMode.Waiting&&me!=null)Show(game.gathering?ScreenMode.Lobby:ScreenMode.Play);
                if(mode==ScreenMode.Lobby&&!game.gathering){Show(ScreenMode.Play);sound.Play("dawn");}
            }
        } catch(Exception e) when(e is IOException||e is ArgumentException||e is FormatException||e is InvalidDataException){error="Не удалось прочитать данные бригады.";}
    }
    void Submit(Op op=Op.None,int select=-1)
    {
        float Axis(KeyCode plus,KeyCode minus)=>(Input.GetKey(plus)?1:0)-(Input.GetKey(minus)?1:0);
        float x=locked?Axis(KeyCode.D,KeyCode.A):0,z=locked?Axis(KeyCode.W,KeyCode.S):0;
        bool run=locked&&Input.GetKey(KeyCode.LeftShift);
        if(client){
            if(op!=Op.None||select!=-1||Time.unscaledTime>=sendAt){
                sendAt=Time.unscaledTime+.031f;
                net.Send(0,Contract.Command(x,z,yaw,pitch,run,select,op));
            }
        } else game.InputFor(local,x,z,yaw,pitch,run,select,op);
    }
    void OnApplicationFocus(bool focused)
    {
        if(!Application.isBatchMode&&!focused&&locked)Show(ScreenMode.Pause);
        ignoreClick=Time.frameCount+2;
    }
    void Controls()
    {
        if(Application.isBatchMode||!Application.isFocused)return;
        if(Input.GetKeyDown(KeyCode.Escape)){
            switch(mode){
                case ScreenMode.Play:Show(ScreenMode.Pause);break;
                case ScreenMode.Pause:Save();Show(ScreenMode.Play);break;
                case ScreenMode.Shop:Show(ScreenMode.Play);break;
                case ScreenMode.Guide:Show(beforeHelp);break;
                default:Home();break;
            }
        }
        if(!running||!game.live||game.gathering)return;
        if(mode==ScreenMode.Shop&&(Input.GetKeyDown(KeyCode.E)||me.Dead||!me.Near(Contract.Dock))){Show(ScreenMode.Play);return;}
        if(!locked){Submit();return;}
        if(Time.frameCount>ignoreClick&&Cursor.lockState==CursorLockMode.Locked&&Application.isFocused){
            yaw=Mathf.Repeat(yaw+Input.GetAxisRaw("Mouse X")*sensitivity+180,360)-180;
            pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*sensitivity,-84,84);
        }
        int select=-1;
        for(int i=0;i<4;i++)if(Input.GetKeyDown(KeyCode.Alpha1+i))select=i;
        float wheel=Input.mouseScrollDelta.y;
        int tools=Math.Max(1,me.weapon)+1;
        if(wheel!=0)select=(me.tool+(wheel<0?1:tools-1))%tools;
        Op op=Op.None;
        if(Input.GetKeyDown(KeyCode.E)){
            if(me.Near(Contract.Dock)&&game.Rescue(me)<0&&!me.Dead)Show(ScreenMode.Shop);
            op=Op.Use;
        }
        else if(Input.GetKeyDown(KeyCode.Space))op=Op.Jump;
        else if(Input.GetKeyDown(KeyCode.R))op=Op.Power;
        else if(Input.GetKeyDown(KeyCode.F))op=Op.Lamp;
        else if(Input.GetMouseButtonDown(1))op=Op.Flash;
        else if(Time.frameCount>ignoreClick&&(Input.GetMouseButtonDown(0)||me.tool!=1&&Input.GetMouseButton(0)&&me.cool<=0))op=Op.Attack;
        Submit(op,select);
    }
    void Update()
    {
        float dt=Mathf.Min(.08f,Time.unscaledDeltaTime);
        net?.Poll();
        if(net!=null&&(!string.IsNullOrEmpty(net.Error)||!string.IsNullOrEmpty(error)))Home(net.Error??error);
        Controls();
        if(running){
            bool ended=game.live;
            if(!client&&!(net==null&&(mode==ScreenMode.Pause||mode==ScreenMode.Guide)))game.Step(dt);
            if(net!=null&&net.IsHost&&Time.unscaledTime>=sendAt){
                net.Broadcast(game.Snapshot());sendAt=Time.unscaledTime+.05f;
            }
            if(!game.live&&(ended||Cursor.lockState!=CursorLockMode.None||mode!=ScreenMode.Play))Show(ScreenMode.Play);
        }
        RenderWorld(dt);
    }
    void RenderWorld(float dt)
    {
        float t=Time.unscaledTime, night, twilight;
        bool title=!running||game.gathering;
        flare=Mathf.MoveTowards(flare,0,dt*2.85f);swipe=Mathf.MoveTowards(swipe,0,dt*3.35f);
        notice-=dt;
        if(title){
            night=.91f;twilight=.13f;
            eye.fieldOfView=55;
            eye.transform.SetPositionAndRotation(new V(-1.3f,1.31f,-4.64f),Quaternion.Euler(-10,1,0));
            beast.root.SetPositionAndRotation(new V(4.5f,0,11.8f),Quaternion.Euler(0,196,0));
            beast.Pose(t,0,false,false);
        } else {
            eye.fieldOfView=68;
            night=game.state==End.Evacuation?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(82,98,game.time));
            twilight=game.state==End.Evacuation?.95f:Mathf.Max(Mathf.Clamp01(1-game.time/18)*.57f,Mathf.Clamp01(1-Mathf.Abs(game.time-85)/14));
            V pos=me.p+up*(me.Dead?.57f:1.62f);
            if(client&&(eye.transform.position-pos).sqrMagnitude<2.2f)pos=V.Lerp(eye.transform.position,pos,1-Mathf.Exp(-dt*26));
            eye.transform.SetPositionAndRotation(pos,Quaternion.Euler(pitch,yaw,0));
            beast.root.position=client?V.Lerp(beast.root.position,game.bear,1-Mathf.Exp(-dt*22)):game.bear;
            if(game.face.sqrMagnitude>.02f)beast.root.rotation=Quaternion.LookRotation(game.face);
            beast.Pose(t,game.stun>0?0:1,game.stun>0,game.windup>0&&game.windup<.48f);
            hands.Pose(t,me.speed,me.tool,Mathf.Sin(Mathf.PI*swipe),false);
            hands.Battery(me.charge*.01f);
        }
        beast.root.gameObject.SetActive(title||game.hunting);
        hands.root.gameObject.SetActive(!title&&!me.Dead);
        bool landing=!title&&(game.state==End.Evacuation||game.state==End.Escaped);
        ship.gameObject.SetActive(landing);
        if(landing)ship.localPosition=V.up*(Mathf.Pow(Mathf.Max(0,1-game.time/5),2)*25);
        for(int i=0;i<N;i++){
            var a=workers[i];var p=game?.crew[i];
            bool show=title?i<2:i!=local&&p!=null;
            bool was=a.root.gameObject.activeSelf;
            a.root.gameObject.SetActive(show);
            if(!show)continue;
            if(title){
                a.root.SetPositionAndRotation(i==0?new V(1.09f,0,.4f):new V(.17f,0,2.4f),Quaternion.Euler(0,i==0?219:262,0));
                a.Pose(t+i,0,i==0?0:1,false,false);
            } else {
                a.root.position=was?V.Lerp(a.root.position,p.p,1-Mathf.Exp(-dt*23)):p.p;
                a.root.rotation=Quaternion.Euler(0,p.yaw,0);
                a.Pose(t+i,p.speed,p.tool,p.Dead,p.cargo>0);
            }
        }
        for(int j=0;j<field.nodes.Count;j++){
            var node=field.nodes[j];
            bool active=title||game.hits[j]>0;
            if(node.art.gameObject.activeSelf!=active)node.art.gameObject.SetActive(active);
        }
        Structures.UpdateEquipment(title?null:game);
        sun.transform.rotation=Quaternion.Euler(43-14*twilight,132+8*night,0);
        V mist=V.Lerp(new V(.74f,.756f,.713f),new V(.146f,.211f,.386f),night);
        mist=V.Lerp(mist,new V(.762f,.614f,.786f),twilight*.8f);
        Shader.SetGlobalVector("_Mist",mist);Shader.SetGlobalFloat("_Night",night);Shader.SetGlobalFloat("_Twilight",twilight);
        Shader.SetGlobalVector("_Aim",eye.transform.forward);Shader.SetGlobalVector("_Eye",eye.transform.position);
        Shader.SetGlobalFloat("_Burst",flare*1.65f);
        Shader.SetGlobalFloat("_Torch",!title&&me.Lamp?1:0);
        Shader.SetGlobalFloat("_Grid",title||game.lampOn&&game.night?1:0);
        Shader.SetGlobalVector("_Enemy",beast.root.position+up*4.85f);
        int count=0;
        void Lamp(float x,float y,float z,float r){if(count<pools.Length)pools[count++]=new Vector4(x,y,z,r);}
        if(title||game.powered){
            float f=.6f+night*.44f+.02f*Mathf.Sin(t*6);
            Lamp(-3f,2.54f,-.95f,6*f);Lamp(-3f,2.54f,6.95f,5*f);Lamp(2.28f,1.32f,1.35f,6*f);
            Lamp(5.2f,3.8f,6.93f,6.2f*f);Lamp(-5.2f,3.8f,6.93f,5*f);
            Lamp(9,7.6f,9,4*f);
        }
        if(landing){Lamp(3.7f,.9f,-12.5f,6);Lamp(-3.7f,.9f,-12.5f,6);Lamp(0,6,-21,10);}
        if(!title){
            foreach(var p in game.crew)if(p!=null&&(p.tar>0||p.Lamp&&p!=me))Lamp(p.p.x,1.3f,p.p.z,p.tar>0?-2.9f:4);
            foreach(var n in field.nodes)if(n.kind==1&&n.art.gameObject.activeSelf&&me.Near(n.p,12))Lamp(n.p.x,1.3f,n.p.z,-4.1f);
        }
        Shader.SetGlobalVectorArray("_Lamps",pools);Shader.SetGlobalInt("_Count",count);
        sound.Tick(dt,night,title?0:me.speed,title||!game.hunting?100:Contract.Flat(me.p-game.bear),title?12:Contract.Flat(me.p-Contract.Engine),title||game.powered);
    }
}
