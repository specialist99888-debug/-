using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Contract
{
    public const float Boarding=210;
    public const int Required=3;
    public readonly byte[] stations=new byte[6];
    public int Completed {get{int n=0;foreach(int i in stations)if(i>=2)n++;return n;}}
    public bool CanBoard=>paid>=target&&Completed>=Required;
    public static readonly string[,] Jobs={
        {"Сменить предохранитель","Запустить дисковую пилу"},
        {"Подключить батарею","Включить фонари причала"},
        {"Подать питание на лебёдку","Поднять вагонетку"},
        {"Настроить приёмник","Передать сигнал"},
        {"Взять пробу из резервуара","Запустить анализатор"},
        {"Собрать трансформатор","Открыть затворы"}
    };
    public static readonly string[] Benefits={"Дрова дороже на 30 кр.","Зарядка в посёлке","Чёрная смола дороже на 75 кр.",
         "Пеленг каждые 8 секунд","Усиленные вспышки","Расход топлива вдвое ниже"};
    public static int JobTool(int site,int step)=>step==1? -1:site==4?7:5;
    public V ConsolePos(int site)=>District.Sites[site]+Outposts.Station(site,Mathf.Min(1,stations[site]));
    public int NearbyJob(Crew p){
        int site=District.Site(p.p);
        if(site<0||stations[site]>=2)return -1;
        V d=ConsolePos(site)-p.p;
        return d.sqrMagnitude<3.3f*3.3f&&Mathf.Abs(d.y)<1.9f?site:-1;
    }
    public bool CanUse(Crew p,int tool)=>tool>=0&&tool<8&&(tool==2?p.shellGun:tool==3?p.longGun:true);
    // The first 12 task ids after harvest are infrastructure. The rest are field lockers.
    public int FirstLocker=>hits.Length+stations.Length*2;
    public ushort looted;
    public bool Opened(int i)=>(looted & (1<<i))!=0;
    public int Locker(Crew p){
        int i=District.CampAt(p.p,2.95f);
        return i>=0&&!Opened(i)&&Mathf.Abs(District.Camps[i].y-p.p.y)<1.9f?i:-1;
    }
    public static readonly string[] logs={
        "У них наши голоса. На зов из леса не отвечать.",
        "В эфире опять шестеро. К рассвету нас осталось трое.",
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
        "Это уже третья ночь. Мы всё ещё видим тот же костёр.",
        "Провода перерезаны, а в трубке кто-то дышит.",
        "На ящике моя подпись. Я здесь впервые."
    };
    void Salvage(int id,Crew p,int locker){
        looted|=(ushort)(1<<locker);
        meds++;p.flashes++;p.charge=Mathf.Min(100,p.charge+42);
        if(p.shellGun)p.ammo+=4;
        if(p.longGun)p.rounds+=3;
        Tell(id,"Вспышка, бинты [H] и батарея","loot");
        News("Запись "+(locker+1).ToString("00")+"    /    "+logs[locker],"whisper");
        if(horrors[id].mode==Hunt.Dormant)horrors[id].left=2.8f;
    }
    public float Duration(int work)=>work>=FirstTrail?FieldTime(work):work>=FirstLocker?2.45f:work<0?0:work<hits.Length?ResinField.Seconds[map.nodes[work].kind]:3.2f;
    public int WorkTool(int work)=>work>=FirstTrail?FieldTool(work):work>=FirstLocker?5:work<0?-1:work<hits.Length?ResinField.Tool[map.nodes[work].kind]:JobTool((work-hits.Length)/2,(work-hits.Length)%2);
    void BeginWork(int id,Crew p,int work){
        if(p.task==work||work<0)return;
        if(p.reload>0||p.cool>0)return;
        if(work>=FirstTrail&&Condition(p,work)!=""){Tell(id,Condition(p,work));return;}
        int need=WorkTool(work);
        if(need>=0&&need!=p.tool){
            Tell(id,"Нужен "+ResinField.Gear[need].ToLowerInvariant()+"   ["+(need+1)+"]");return;
        }
        if(work<hits.Length&&p.cargo>=p.Capacity){Tell(id,"Рюкзак полон • К терминалу");return;}
        p.task=work;p.progress=0;p.holding=true;
        Tell(id,"",PineAudio.ToolCue(need));
    }
    void Work(int id,Crew p,float dt)
    {
        int work=p.task;
        if(work<0)return;
        int site=(work-hits.Length)/2;
        bool resource=work<hits.Length;
        int required=WorkTool(work);
        bool inRange=work>=FirstTrail?FieldJob(p)==work&&Condition(p,work)=="":work>=FirstLocker?Locker(p)==work-FirstLocker:resource?hits[work]>0&&Find(p)==work:
            NearbyJob(p)==site&&stations[site]==(work-hits.Length)%2;
        if(!p.holding||!inRange||required>=0&&required!=p.tool||p.Dead||p.speed>.1f){
            p.task=-1;p.progress=0;return;
        }
        int beat=(int)(p.progress/.52f);
        p.progress+=dt;
        if(p.progress<Duration(work)){
            if(required>=0&&(int)(p.progress/.52f)!=beat)Tell(id,"",PineAudio.ToolCue(required));
            return;
        }
        p.task=-1;p.progress=0;p.cool=.33f;
        if(work>=FirstTrail){FinishField(id,p,work);return;}
        if(work>=FirstLocker){Salvage(id,p,work-FirstLocker);return;}
        if(resource){
            if(p.cargo>=p.Capacity)return;
            hits[work]=0;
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
        p.scoped=false;p.reload=p.tool==2?2.45f:1.75f;Tell(id,"Перезарядка","click");
    }
    void Fire(int id,Crew p)
    {
        if(p.task>=0||p.reload>0||p.cool>0)return;
        if(p.tool==1){Do(id,ActionId.Flash);return;}
        if(p.tool>3)return;
        if(p.tool>=2&&p.Loaded<=0){p.cool=.32f;Reload(id,p);return;}
        if(p.tool==2){p.ammo--;p.tube--;}
        if(p.tool==3){p.rounds--;p.mag--;}
        p.cool=p.tool==0?.52f:p.tool==2?.86f:1.37f;
        Tell(id,"",p.tool==0?"chop":p.tool==2?"shotgun":"rifle");
        if(p.tool==3)map.CoverShot(AtEyes(p),p.Aim);
        if(ShootHorror(p,id)||!hunting)return;
        V ray=Heart-AtEyes(p);
        float dist=ray.magnitude, depth=V.Dot(p.Aim,ray);
        if(depth<0||dist>(p.tool==0?6.6f:p.tool==2?31:155)||!Visible(AtEyes(p),Heart))return;
        float offset=V.Cross(ray,p.Aim).magnitude;
        if(offset>(p.tool==2?3+depth*.042f:2.84f))return;
        if(stun<=0){Tell(id,"Рикошет","snap");return;}
        if(offset>1.82f+(p.tool==2?.92f:0)){Tell(id,"Броня","");return;}
        float damage=p.tool==0?14:p.tool==2?Mathf.Lerp(58,9,Mathf.InverseLerp(6,31,depth)):p.scoped&&offset<1.12f?108:66;
        if(p.tool==3&&calibrated)damage+=18;
        damage=Mathf.Min(damage,Mathf.Max(0,200+70*(peak-1)-wound));
        if(damage<=0)return;
        wound+=damage;bossHP=Mathf.Max(0,bossHP-damage);
        if(bossHP<=0){
            cash+=900;kills++;News("Панцирь разрушен   /   Трофей   +900 кр.","horn");
        }else Tell(id,"Сердце   −"+Mathf.RoundToInt(damage),"");
    }
}
