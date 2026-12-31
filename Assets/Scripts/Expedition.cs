using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Contract
{
    public const float Boarding=210;
    public const int DaysPerQuota=3;
    public readonly byte[] stations=new byte[6];
    public int Completed {get{int n=0;foreach(int i in stations)if(i>=2)n++;return n;}}
    public bool CanBoard=>target>0&&boardValue>=target;
    public bool ReadNote(int i)=>((looted|archiveNotes)&(1<<i))!=0;
    public static readonly string[,] Jobs={
        {"Снять блокировку ролика","Выбрать подачу в цехе 2"},
        {"Найти фото связиста","Открыть личный сейф"},
        {"Подключить щит у входа","Спустить клеть в восточной штольне"},
        {"Настроить приёмник","Передать сигнал"},
        {"Взять пробу из резервуара","Запустить анализатор"},
        {"Собрать трансформатор","Открыть затворы"}
    };
    public static readonly string[] Benefits={"Дрова дороже на 30 кр.","Посылка связиста на столе","Чёрная смола дороже на 75 кр.",
         "Пеленг каждые 8 секунд","Усиленные вспышки","Расход топлива вдвое ниже"};
    public static int JobTool(int site,int step)=>step==1? -1:site==4?7:5;
    public V Controls(int site,int step)=>site==1&&step==1?Strongbox(MarkedHouse):Outposts.Station(site,step);
    public V Approach(int site,int step)=>Controls(site,step)-V.forward*1.65f;
    public V ConsolePos(int site)=>District.Sites[site]+Controls(site,Mathf.Min(1,stations[site]));
    public int NearbyJob(Crew p){
        int site=District.Site(p.p);
        if(site<0||stations[site]>=2)return -1;
        V panel=ConsolePos(site),d=panel-p.p;
        if(HasWorkshop(site))return Front(p,panel)?site:-1;
        if(d.sqrMagnitude>3.1f*3.1f||Mathf.Abs(d.y)>=1.9f||d.z<.24f||!Facing(p,panel))return -1;
        V lever=panel+new V(.28f,1.3f,-.557f);
        return Touch(p,lever)?site:-1;
    }
    public bool CanUse(Crew p,int tool)=>p!=null&&tool>=0&&tool<ToolCount&&(tool switch {
        2=>p.shellGun,3=>p.longGun,Launcher=>p.launcher,Prod=>p.baton,_=>true});
    // The first 12 task ids after harvest are infrastructure. The rest are field lockers.
    public int FirstLocker=>hits.Length+stations.Length*2;
    public ushort looted;
    public bool Opened(int i)=>(looted & (1<<i))!=0;
    public int Locker(Crew p){
        int i=District.CampAt(p.p,2.95f);
        if(i<0||Opened(i))return -1;
        V a=District.Camps[i];
        return Mathf.Abs(a.y-p.p.y)<1.9f&&Facing(p,a)&&Touch(p,a+V.up*.918f,.32f)?i:-1;
    }
    public static readonly string[] logs={
        "У них наши голоса. На зов из леса не отвечать.",
        "Под сосной рация ловит мой голос. Я ещё не говорил.",
        "У воды слышно, как кто-то идёт в ногу с тобой.",
        "Он не моргает. Если отвернусь, он окажется ближе.",
        "Погасили фонари. Сразу перестало биться в стекло.",
        "В шахте стучало в ответ, даже когда мы перестали.",
        "Видел Саньку на том берегу. Его каска до сих пор у меня.",
        "Дошёл до посёлка. Свет горит только под водой.",
        "Вышка передаёт завтрашнюю сводку. Нас в ней нет.",
        "Дамбу закрыли изнутри. Кто открыл затворы?",
        "Взяли пробу. В ней второй пульс.",
        "Вспышка помогла один раз. Потом он закрыл глаза.",
        "Шаги за спиной стихли. В грязи остались следы босых ног.",
        "Мира назвала рейс PINE & PANIC. С тех пор не шутит.",
        "Сосны скрипят. Чем громче паника, тем ближе он.",
        "На ящике моя подпись. Я здесь впервые."
    };
    void Salvage(int id,Crew p,int locker){
        looted|=(ushort)(1<<locker);
        meds++;bool room=FlashRoom(p)>0;
        Refill(p,4,3,1);p.charge=Mathf.Min(100,p.charge+42);
        Tell(id,room?"Вспышка, бинты [H] и батарея":"Бинты [H] и батарея","loot");
        News("Запись "+(locker+1).ToString("00")+"    /    "+logs[locker],"whisper");
        if(horrors[id].mode==Hunt.Dormant)horrors[id].left=2.8f;
    }
    public float Duration(int work)=>work>=FirstTrail?FieldTime(work):work>=FirstLocker?2.45f:work<0?0:work<hits.Length?ResinField.Seconds[map.nodes[work].kind]:3.2f;
    public int WorkTool(int work)=>work>=FirstTrail?FieldTool(work):work>=FirstLocker?5:work<0?-1:work<hits.Length?ResinField.Tool[map.nodes[work].kind]:JobTool((work-hits.Length)/2,(work-hits.Length)%2);
    void BeginWork(int id,Crew p,int work){
        if(p.task==work||work<0)return;
        if(p.reload>0||p.cool>0)return;
        if(ChestReady(work)){TakeContents(id,p,work);return;}
        if(work>=FirstTrail&&Condition(p,work)!=""){Tell(id,Condition(p,work));return;}
        int need=WorkTool(work);
        if(need>=0&&need!=p.tool){
            Tell(id,"Нужен "+ResinField.Gear[need].ToLowerInvariant()+"   ["+(need+1)+"]");return;
        }
        if(work<hits.Length&&p.cargo>=p.Capacity){Tell(id,"Рюкзак полон     Сдайте груз на базе");return;}
        p.task=work;p.progress=0;p.holding=true;p.scoped=false;p.actionTime=0;
        if(need<0||Hands(id).Manual)Tell(id,"","cloth");
    }
    void Work(int id,Crew p,float dt)
    {
        int work=p.task;
        if(work<0)return;
        int site=(work-hits.Length)/2;
        bool resource=work<hits.Length;
        int required=WorkTool(work);
        bool inRange=work>=FirstAid?CanRecover(p,work):work==FreightTask?CanReachCase(id):work>=FirstTrail?FieldJob(p)==work&&Condition(p,work)=="":work>=FirstLocker?Locker(p)==work-FirstLocker:resource?hits[work]>0&&Find(p)==work:
            NearbyJob(p)==site&&stations[site]==(work-hits.Length)%2;
        if(!p.holding||!inRange||required>=0&&required!=p.tool||p.Dead||p.speed>.1f){
            p.task=-1;p.progress=0;return;
        }
        int beat=WorkStrikes(p.progress,required);
        p.progress+=dt*(resource&&p.bits?1.35f:1);
        if(p.progress<Duration(work)){
            if(required>=0&&!Hands(id).Manual&&WorkStrikes(p.progress,required)!=beat)Tell(id,"",PineAudio.ToolCue(required));
            return;
        }
        p.task=-1;p.progress=0;p.cool=.33f;
        if(work>=FirstAid){FinishRecovery(id,p,work);return;}
        if(work==FreightTask){TakeCase(id);return;}
        if(RaiseLid(id,work))return;
        if(work>=FirstTrail){FinishField(id,p,work);return;}
        if(resource){
            if(p.cargo>=p.Capacity)return;
            hits[work]=0;map.Harvest(work);
            int k=map.nodes[work].kind;
            int reward=Price(k);
            p.cargo++;p.haul+=reward;p.load[k]++;
            if(k==0){p.timber++;if(reward>30)p.premiumWood++;}
            if(k==1||k==3)p.tar++;
            Tell(id,ResinField.Names[k]+"   +"+reward+" кр.","loot");
        }else{
            stations[site]++;
            if(stations[site]==1)News(District.Names[site]+"   /   "+Jobs[site,1],"upgrade");
            else {
                cash+=200;
                News(District.Names[site]+"   +200 кр.   /   "+Benefits[site],"horn");
            }
        }
    }
    void Reload(int id,Crew p)
    {
        if(p.reload>0||p.task>=0||p.tool!=2&&p.tool!=3)return;
        if(p.Loaded>=p.MagSize||p.Stock<=p.Loaded){Tell(id,p.Stock==0?"Патронов нет":"Магазин заполнен");return;}
        p.scoped=false;p.actionTime=0;
        p.reloadStart=p.Loaded;
        p.reloadCount=Mathf.Min(p.MagSize,p.Stock)-p.reloadStart;
        // An early R queues the load behind the current extraction, with no second bolt stroke.
        p.reload=p.ReloadDuration+(p.cycling?Mathf.Max(0,p.cool-.12f):0);
    }
    void Fire(int id,Crew p)
    {
        if(p.task>=0||p.cool>0)return;
        if(p.reload>0){
            if(p.tool!=2||p.tube<=p.reloadStart)return;
            if(p.reloadStart==0){
                // From empty, cutting the load short still requires a full pump.
                if(p.tube<p.reloadCount){
                    p.reloadCount=p.tube;
                    p.reload=GunTiming.Finish+.46f;
                }
                return;
            }
            p.reload=0;
        }
        if(p.tool==1){Do(id,ActionId.Flash);return;}
        if(ToolStroke.Active(p.tool)){StartStroke(p,SwingKind.Free);return;}
        if(p.tool>3)return;
        p.actionTime=0;
        if(p.tool>=2&&p.Loaded<=0){p.cool=.32f;Reload(id,p);return;}
        if(p.tool==2){p.ammo--;p.tube--;}
        if(p.tool==3){p.rounds--;p.mag--;}
        p.cool=p.tool==2?GunTiming.Pump:GunTiming.Bolt;
        p.cycling=p.tool==2||p.tool==3;
        if(p.cycling){BearNoise(id,p.tool==3?15:11);FireRound(p,id);return;}
    }
    void AxeBite(int id,Crew p){
        if(ShootHorror(p,id)||ChopAnimal(id,p)||!hunting)return;
        V ray=Heart-AtEyes(p);
        float dist=ray.magnitude, depth=V.Dot(p.Aim,ray);
        if(depth<0||dist>6.6f||!Visible(AtEyes(p),Heart)||V.Cross(ray,p.Aim).magnitude>2.84f)return;
        if(!WeakSpot){Tell(id,"Рикошет","snap");return;}
        if(V.Cross(ray,p.Aim).magnitude>1.82f){Tell(id,"Броня","");return;}
        Cut(id,AtEyes(p),Heart,p.Aim);
        BreakHeart(id,14);
    }

    void BreakHeart(int id,float damage){
        damage=Mathf.Min(damage,Mathf.Max(0,WoundLimit-wound));
        if(damage<=0)return;
        wound+=damage;bossHP=Mathf.Max(0,bossHP-damage);
        if(bossHP<=0){
            warning=dayVisit=waveRadius=0;bearFall=BearFallDuration;stun=windup=breach=departure=0;CancelCharge();
            cash+=900;kills++;News("Панцирь разрушен   /   Трофей   +900 кр.","horn");
        }else if(!WeakSpot){
            stun=Mathf.Min(stun,.31f);
            Tell(id,"Сердце   −"+Mathf.RoundToInt(damage)+"    /    Панцирь закрылся","snap");
        }else Tell(id,"Сердце   −"+Mathf.RoundToInt(damage),"");
    }
}
