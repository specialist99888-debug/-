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
    static readonly string[] logs={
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
        p.hp=Mathf.Min(100,p.hp+28);p.flashes++;p.charge=Mathf.Min(100,p.charge+42);
        if(p.shellGun)p.ammo+=4;
        if(p.longGun)p.rounds+=3;
        Tell(id,"Вспышка, аптечка и батарея","loot");
        News("Запись "+(locker+1).ToString("00")+"    /    "+logs[locker],"whisper");
        if(horrors[id].mode==Hunt.Dormant)horrors[id].left=2.8f;
    }
    public float Duration(int work)=>work>=FirstLocker?2.45f:work<0?0:work<hits.Length?ResinField.Seconds[map.nodes[work].kind]:3.2f;
    public int WorkTool(int work)=>work>=FirstLocker?5:work<0?-1:work<hits.Length?ResinField.Tool[map.nodes[work].kind]:JobTool((work-hits.Length)/2,(work-hits.Length)%2);
    void BeginWork(int id,Crew p,int work){
        if(p.task==work||work<0)return;
        if(p.reload>0||p.cool>0)return;
        int need=WorkTool(work);
        if(need>=0&&need!=p.tool){
            Tell(id,"Нужен "+ResinField.Gear[need].ToLowerInvariant()+"   ["+(need+1)+"]");return;
        }
        if(work<hits.Length&&p.cargo>=p.Capacity){Tell(id,"Рюкзак полон • К терминалу");return;}
        p.task=work;p.progress=0;p.holding=true;
        Tell(id,"",p.tool==0||p.tool==6?"chop":"click");
    }
    void Work(int id,Crew p,float dt)
    {
        int work=p.task;
        if(work<0)return;
        int site=(work-hits.Length)/2;
        bool resource=work<hits.Length;
        int required=WorkTool(work);
        bool inRange=work>=FirstLocker?Locker(p)==work-FirstLocker:resource?hits[work]>0&&Find(p)==work:
            NearbyJob(p)==site&&stations[site]==(work-hits.Length)%2;
        if(!p.holding||!inRange||required>=0&&required!=p.tool||p.Dead||p.speed>.1f){
            p.task=-1;p.progress=0;return;
        }
        int beat=(int)(p.progress/.52f);
        p.progress+=dt;
        if(p.progress<Duration(work)){
            if((int)(p.progress/.52f)!=beat)Tell(id,"",p.tool==0||p.tool==6?"chop":"click");
            return;
        }
        p.task=-1;p.progress=0;p.cool=.33f;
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
        if(stun<=0){Tell(id,"Броня • Нужен свет","");return;}
        if(offset>1.82f+(p.tool==2?.92f:0)){Tell(id,"Цельтесь в сердце","");return;}
        float damage=p.tool==0?14:p.tool==2?Mathf.Lerp(58,9,Mathf.InverseLerp(6,31,depth)):p.scoped&&offset<1.12f?108:66;
        damage=Mathf.Min(damage,Mathf.Max(0,200+70*(peak-1)-wound));
        if(damage<=0)return;
        wound+=damage;bossHP=Mathf.Max(0,bossHP-damage);
        if(bossHP<=0){
            cash+=900;kills++;News("Панцирь разрушен   /   Трофей   +900 кр.","horn");
        }else Tell(id,"Сердце   −"+Mathf.RoundToInt(damage),"");
    }
    public float ward,wound,withdraw,stalk;
    public V Heart=>bear+V.up*4.74f+face*1.14f;
    void BeginHunt()
    {
        int chosen=-1;float value=float.MinValue;
        for(int i=0;i<Limit;i++){
            var p=crew[i];if(p==null||p.Dead)continue;
            float risk=p.tar*22+Mathf.Min(Flat(p.p),120)*.1f;
            if(risk>value){chosen=i;value=risk;}
        }
        if(chosen<0)return;
        prey=chosen;
        bossMax=4800+2400*(peak-1);
        bossHP=day==1?bossMax:Mathf.Min(bossMax,bossHP+180);
        if(kills>0)bossHP=0;
        V approach=Quaternion.Euler(0,(day-1)*127+crew[prey].yaw,0)*V.forward;
        bear=District.Ground(crew[prey].p+approach*46);
        face=-approach;sidestep=0;shoulder=day%2==1?1:-1;stun=scorch=windup=ward=wound=withdraw=0;rest=3;stalk=5;
        News(kills>0?"Смола ×2   /   Тихая ночь":"Хозяин вышел на охоту   /   Смола ×2","roar");
    }
    bool Expose(){
        if(ward>0||stun>0)return false;
        stun=stations[4]==2?3.7f:2.95f;ward=12.8f;wound=0;windup=0;scorch=0;rest=.8f;
        return true;
    }
    // The Host steps over low rails and pushes through trees but skirts full-height buildings.
    readonly Collider[] obstacles=new Collider[32];
    float sidestep;
    int shoulder=1;
    bool BearSpace(V at){
        int n=Physics.OverlapCapsuleNonAlloc(at+V.up*2.52f,at+V.up*5.45f,1.08f,obstacles,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)if(obstacles[i] is BoxCollider)return false;
        return true;
    }
    void Stride(V move,float dt)
    {
        if(move.sqrMagnitude<.000001f)return;
        sidestep-=dt;
        for(int i=0;i<8;i++){
            int side=(i%2==1?1:-1)*shoulder;
            float angle=((i+1)/2)*41*side;
            V next=District.Ground(bear+(i==0?move:Quaternion.Euler(0,angle,0)*move));
            if(!BearSpace(next))continue;
            if(i>0&&sidestep<=0){shoulder=side;sidestep=1.55f;}
            bear=next;return;
        }
        // A spawn or long-distance relocation may have landed inside a wall.
        if(!BearSpace(bear))bear=District.Ground(bear+move);
    }
    void StepHunt(int nearest,float dt){
        if(!hunting)return;
        if(ward>0)ward=Mathf.Max(0,ward-dt);
        if(stun>0){
            stun=Mathf.Max(0,stun-dt);
            if(stun==0){
                withdraw=wound>=90?2.7f:1;
                rest=withdraw+.7f;
                if(wound>=90)Tell(-1,"Хозяин отшатнулся • Уходите","roar");
            }
            return;
        }
        rest-=dt;stalk-=dt;
        if(withdraw>0){
            withdraw-=dt;
            Stride(-face*dt*6.4f,dt);
            return;
        }
        if(windup<=0||crew[prey]==null||crew[prey].Dead)prey=nearest;
        var victim=crew[prey];
        V diff=victim.p-bear;diff.y=0;float distance=diff.magnitude;
        if(distance>180){
            bear=District.Ground(victim.p-(Quaternion.Euler(0,victim.yaw+52,0)*V.forward)*62);
            stalk=4;windup=0;Tell(prey,"","knock");return;
        }
        if(diff.sqrMagnitude>.01f&&windup<=0)face=V.Slerp(face,diff.normalized,dt*4);
        float beam=lampOn&&Flat(bear-new V(4,0,6))<27?1.18f:0;
        foreach(var p in crew)if(p!=null&&p.Lamp){
            var ray=Heart-AtEyes(p);
            if(ray.sqrMagnitude<27*27&&V.Dot(p.Aim,ray.normalized)>.84f&&Visible(AtEyes(p),Heart))beam+=p.tool==1?1.3f:.63f;
        }
        scorch=ward>0?0:Mathf.Clamp(scorch+(beam>0?beam:-1.6f)*dt,0,4);
        if(scorch>=4&&Expose()){Tell(-1,"Свет прожёг панцирь","flash");return;}
        if(windup>0){
            windup-=dt;
            if(windup<=0){
                if(distance<7.2f&&V.Dot(face,diff.normalized)>.3f&&Visible(AtEyes(victim),Heart)){
                    victim.hp=Mathf.Max(0,victim.hp-36-(day-1)*5);victim.panic=.72f;
                    Tell(prey,victim.Dead?"Нужна помощь":"Удар Хозяина","hurt");
                }
                rest=3.45f;withdraw=.62f;
            }
        } else if(distance<5.55f&&rest<=0&&Visible(AtEyes(victim),Heart)){
            windup=1.27f;Tell(-1,"","roar");
        } else if((distance>4.65f||!Visible(AtEyes(victim),Heart))&&rest<2.6f){
            float rate=distance>37?10:4.7f+day*.69f;
            if(distance<13&&victim.Near(V.zero,10)&&powered)rate*=.69f;
            if(beam>0)rate*=ward>0?.81f:.38f;
            V move=stalk>0?V.Cross(V.up,face)*1.6f:diff.normalized*rate;
            Stride(move*dt,dt);
        }
    }
}
