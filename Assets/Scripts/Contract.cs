using System;
using UnityEngine;
using V = UnityEngine.Vector3;

public sealed partial class Contract
{
    public const float Dusk=96, Length=150;
    public const int Limit=6;
    public static readonly V Dock=new(-3,0,2), Engine=new(3,0,2), Pier=new(0,0,-13);
    public enum Result:byte { Live, Evacuation, Escaped, Wiped, Defaulted }
    public enum ActionId:byte { None, Use, Attack, Flash, Lamp, Jump, Power, Deposit, Gun, Rifle, Ammo, Cells, Flood, Backpack, Diesel, Med, Servo }
    public static readonly int[] Costs={0,0,0,0,0,0,0,0,150,310,45,45,180,120,55,50,175};
    public static readonly string[] Items={"","","","","","","","Внести в счёт долга","Дробовик   /   12 патронов","Карабин   /   36 патронов","Боезапас   +18","Вспышки   +3","Прожектор   /   4 кВт","Рюкзак   +3 ячейки","Полный бак","Аптечка   +60 здоровья","Модуль питания   /   8 кВт"};
    public class Crew
    {
        public string name;
        public V p;
        public float yaw,pitch,speed,stamina=100,hp=100,charge=100,cool,blind,cold,fall,panic;
        public int tool,weapon,ammo,flashes=3,cargo,haul,timber,tar;
        public bool beam,pack;
        public float strafe,move;
        public bool sprint;
        public V Aim=>Quaternion.Euler(pitch,yaw,0)*V.forward;
        public int Capacity=>pack?8:5;
        public bool Lamp=>hp>0 && (beam||tool==1)&&charge>0;
        public bool Dead=>hp<=0;
        public bool Near(V x,float radius=3.1f)=>Flat(p-x)<radius;
    }
    public Crew[] crew=new Crew[Limit];
    public int cash=90, target=900, paid, day=1, peak=1, kills;
    public Result state;
    public bool gathering,flood,charging=true,boosted;
    public float time,fuel=100,windup,rest,stun,scorch,bossHP,bossMax;
    public V bear,face;
    public int prey;
    public bool night=>time>=Dusk&&state==Result.Live;
    public bool live=>state==Result.Live||state==Result.Evacuation;
    public bool hunting=>night && bossHP>0;
    public bool powered=>fuel>0;
    public bool lampOn=>powered&&flood&&(!charging||boosted);
    public bool charger=>powered&&(charging||boosted);
    public readonly ResinField map;
    public byte[] hits;
    public Action<int,string,string> Signal;
    public string bulletin="";
    public float news;
    readonly CharacterController[] bodies;
    public Contract(ResinField field, CharacterController[] actors)
    {
        map=field; bodies=actors;
        hits=new byte[map.nodes.Count];
        ResetLoot();
    }
    void ResetLoot(){for(int i=0;i<hits.Length;i++)hits[i]=(byte)map.nodes[i].Hits;}
    public static float Flat(V d)=>Mathf.Sqrt(d.x*d.x+d.z*d.z);
    public void Add(int i,string user)
    {
        if(crew[i]!=null)return;
        crew[i]=new Crew{name=user,p=new V((i%3)*1.24f,.18f,-6-(i/3)*1.34f)};
        int count=0; foreach(var p in crew)if(p!=null)count++;
        if(state==Result.Live)peak=Mathf.Max(peak,count);
        target=900+(peak-1)*380;
        var body=bodies[i]; body.enabled=false;body.transform.position=crew[i].p;body.enabled=true;
    }
    public void Remove(int i){
        crew[i]=null;bodies[i].enabled=false;
        if(gathering){
            peak=Array.FindAll(crew,p=>p!=null).Length;
            target=900+(peak-1)*380;
        }
    }
    public void Tell(int id,string message,string clip="click")=>Signal?.Invoke(id,message,clip);
    void News(string s,string clip){bulletin=s;news=4.2f;Tell(-1,"",clip);}
    public int Find(Crew p)
    {
        int found=-1;float best=3.5f;
        for(int i=0;i<hits.Length;i++){
            if(hits[i]==0)continue;
            var d=map.nodes[i].p-p.p;d.y=0;
            float dist=d.magnitude;
            float dot=V.Dot(Quaternion.Euler(0,p.yaw,0)*V.forward,d.normalized);
            if(dist>2.95f||dot<.21f&&dist>1.54f)continue;
            float score=dist+.56f*(1-dot);
            if(score<best){best=score;found=i;}
        }
        return found;
    }
    public int Rescue(Crew p){ for(int i=0;i<Limit;i++)if(crew[i]!=null&&crew[i]!=p&&crew[i].Dead&&p.Near(crew[i].p,2.4f))return i;return -1; }
    public int Price(int kind)=>ResinField.Prices[kind]*((kind==1||kind==3)&&night?2:1);
    public bool Own(Crew p,ActionId op)=>op switch{
        ActionId.Gun=>p.weapon>=2, ActionId.Rifle=>p.weapon>=3, ActionId.Flood=>flood, ActionId.Servo=>boosted,
        ActionId.Backpack=>p.pack, ActionId.Med=>p.hp>=100, ActionId.Diesel=>fuel>=99,
        ActionId.Deposit=>paid>=target, _=>false};
    public void Do(int id,ActionId op)
    {
        var p=crew[id];
        if(gathering||!live||p==null||p.Dead||op==ActionId.None)return;
        if(op>=ActionId.Deposit){
            if(!p.Near(Dock)||op>ActionId.Servo||Own(p,op))return;
            int cost=op==ActionId.Deposit?Mathf.Min(cash,target-paid):Costs[(int)op];
            if(cash<cost||cost==0){Tell(id,"Не хватает кредитов");return;}
            if(op==ActionId.Ammo&&p.weapon==0){Tell(id,"Сначала купите оружие");return;}
            cash-=cost;
            switch(op){
                case ActionId.Deposit:paid+=cost;News("Взнос принят   +"+cost+" кр.","sale");return;
                case ActionId.Gun:p.weapon=p.tool=2;p.ammo+=12;break;
                case ActionId.Rifle:p.weapon=p.tool=3;p.ammo+=36;break;
                case ActionId.Ammo:p.ammo+=18;break;
                case ActionId.Cells:p.flashes+=3;break;
                case ActionId.Flood:flood=true;charging=false;break;
                case ActionId.Backpack:p.pack=true;break;
                case ActionId.Diesel:fuel=100;break;
                case ActionId.Med:p.hp=Mathf.Min(100,p.hp+60);break;
                case ActionId.Servo:boosted=true;break;
            }
            Tell(id,"Покупка получена","upgrade");return;
        }
        if(op==ActionId.Jump){if(bodies[id].isGrounded&&p.stamina>10){p.fall=5.6f;p.stamina-=10;}return;}
        if(op==ActionId.Lamp){
            if(p.tool==1){p.beam=false;p.tool=0;}
            else p.beam=!p.beam;
            Tell(id,p.charge<=0?"Нужна зарядка у генератора":"");return;
        }
        if(op==ActionId.Power&&p.Near(Engine)){
            if(!flood||boosted){Tell(id,boosted?"Обе линии уже запитаны":"Купите прожектор в терминале");return;}
            charging=!charging;News(charging?"Сеть   /   Зарядка":"Сеть   /   Прожектор","click");return;
        }
        if(op==ActionId.Use){
            int who=Rescue(p);
            if(who>=0){crew[who].hp=50;News(crew[who].name+" снова в строю","upgrade");return;}
            if(state==Result.Evacuation && p.Near(Pier,4.6f)){
                if(paid>=target){state=Result.Escaped;News("Бригада на борту","win");}
                else Tell(id,"Закройте долг у терминала");
                return;
            }
            if(p.Near(Dock)){
                if(p.cargo>0){cash+=p.haul;Tell(id,"Груз принят   +"+p.haul+" кр.","sale");p.cargo=p.haul=p.timber=p.tar=0;}
                return;
            }
            if(p.Near(Engine)){
                if(fuel>=99){Tell(id,"Бак заполнен");return;}
                if(p.timber==0){Tell(id,"Нужны дрова или топливо из терминала");return;}
                p.timber--;p.haul-=30;p.cargo--;fuel=Mathf.Min(100,fuel+58);Tell(id,"Топливо   +58%","upgrade");return;
            }
        }
        var ray=bear+V.up*4.65f-(p.p+V.up*1.6f);
        float dist=ray.magnitude, aim=V.Dot(ray.normalized,p.Aim);
        if(op==ActionId.Flash){
            if(p.blind>0)return;
            if(p.flashes==0){Tell(id,"Нет вспышек");return;}
            p.flashes--;p.blind=2.3f;
            bool hit=hunting&&dist<24&&aim>.59f;
            if(hit)Expose();
            Tell(id,hit?"Панцирь раскрыт • Огонь!":"Вспышка","flash");return;
        }
        if(p.cool>0)return;
        if(op==ActionId.Use||op==ActionId.Attack&&p.tool==0){
            int slot=Find(p);
            if(slot>=0){
                if(p.cargo>=p.Capacity){Tell(id,"Рюкзак полон • К терминалу");return;}
                p.cool=.4f;
                if(--hits[slot]>0){Tell(id,"Ещё один удар","chop");return;}
                int k=map.nodes[slot].kind;
                p.haul+=Price(k);p.cargo++;
                if(k==0)p.timber++;
                if(k==1||k==3)p.tar++;
                Tell(id,ResinField.Names[k]+"   +"+Price(k)+" кр.","loot");return;
            }
        }
        if(op!=ActionId.Attack)return;
        if(p.tool==1){Do(id,ActionId.Flash);return;}
        if(p.tool>=2&&p.ammo<=0){p.cool=.4f;Tell(id,"Патроны закончились");return;}
        if(p.tool>=2)p.ammo--;
        p.cool=p.tool==0?.46f:p.tool==2?.74f:.19f;
        Tell(id,"",p.tool==0?"chop":p.tool==2?"shotgun":"rifle");
        if(!hunting||dist>(p.tool==0?7:p.tool==2?29:56)||aim<0||V.Cross(ray,p.Aim).magnitude>(p.tool==2?3.9f:3.14f))return;
        if(stun<=0){Tell(id,"Сначала ослепите Хозяина","");return;}
        bossHP-=p.tool==0?22:p.tool==2?52:24;
        if(bossHP<=0){
            cash+=180; kills++;News("Хозяин отступил   /   Коготь продан за 180 кр.","horn");
        }
        else Tell(id,"Попадание!","");
    }
    void Expose(){stun=4.3f;windup=0;scorch=0;rest=.8f;}
    public void Step(float dt)
    {
        if(!live||gathering)return;
        if(!Array.Exists(crew,p=>p!=null&&!p.Dead)){state=Result.Wiped;Tell(-1,"","loss");return;}
        news-=dt;
        bool before=night;
        time+=dt;
        if(state==Result.Evacuation){
            if(time>=90){state=Result.Defaulted;Tell(-1,"","loss");return;}
        } else if(!before&&night){
            bear=new V(0,0,32);face=V.back;stun=scorch=windup=0;rest=3;
            bossHP=bossMax=136+(day-1)*54+(peak-1)*58;
            News("Хозяин вышел на охоту   /   Смола ×2","roar");
        } else if(time>=Length){
            time=0;
            if(day==3){state=Result.Evacuation;News("Дирижабль у причала   /   90 секунд до отлёта","horn");}
            else {day++;ResetLoot();News("Рассвет   /   Новая партия ресурсов","dawn");}
            foreach(var p in crew)if(p!=null){p.hp=Mathf.Min(100,p.hp+38);p.charge=100;p.flashes+=2;}
        }
        if(powered&&night){
            fuel=Mathf.Max(0,fuel-dt*(lampOn?1.38f:.76f));
            if(!powered)News("Генератор заглох   /   Нужны дрова","horn");
        }
        int nearest=-1;float best=float.MaxValue;
        for(int i=0;i<Limit;i++){
            var p=crew[i]; if(p==null)continue;
            p.cool-=dt;p.blind-=dt;p.panic-=dt;
            if(p.Dead){p.speed=0;continue;}
            var body=bodies[i];
            bool running=p.sprint&&p.stamina>1&&p.cold<=0;
            Vector3 axis=V.ClampMagnitude(new V(p.strafe,0,p.move),1);
            p.speed=axis.magnitude*(running?1:.66f);
            p.stamina=Mathf.Clamp(p.stamina+dt*(running&&p.speed>0?-14:12),0,100);
            if(p.stamina<2)p.cold=1.6f;else p.cold-=dt;
            if(body.isGrounded&&p.fall<0)p.fall=-2;else p.fall-=19*dt;
            var vel=Quaternion.Euler(0,p.yaw,0)*axis*(running?7.15f:4.7f)*(1-.035f*p.cargo);
            var dst=p.p+vel*dt;
            dst.x=Mathf.Clamp(dst.x,-39,39);dst.z=Mathf.Clamp(dst.z,-30,61);
            body.Move(dst-p.p+V.up*p.fall*dt);p.p=body.transform.position;
            bool docked=charger&&p.Near(Engine,7.5f);
            p.charge=Mathf.Clamp(p.charge+dt*((docked?16:0)-(p.Lamp?3:0)),0,100);
            if(p.charge==0){
                p.beam=false;
                if(p.tool==1)p.tool=0;
            }
            float score=Flat(p.p-bear)-p.tar*5+(p.Near(V.zero,10)&&powered?5:0);
            if(score<best){nearest=i;best=score;}
        }
        if(nearest<0){state=Result.Wiped;Tell(-1,"","loss");return;}
        if(!hunting)return;
        stun-=dt;rest-=dt;
        if(stun>0)return;
        float beam=lampOn&&Flat(bear-new V(4,0,6))<24?1.15f:0;
        foreach(var p in crew)if(p!=null&&p.Lamp){
            var ray=bear+V.up*3.1f-p.p;
            if(ray.sqrMagnitude<24*24&&V.Dot(p.Aim,ray.normalized)>.84f)beam+=p.tool==1?1.3f:.65f;
        }
        scorch=Mathf.Clamp(scorch+(beam>0?beam:-1.3f)*dt,0,4);
        if(scorch>=4){Expose();Tell(-1,"Свет прожёг панцирь","flash");return;}
        if(windup<=0||crew[prey]==null)prey=nearest;
        var victim=crew[prey];
        V diff=victim.p-bear;diff.y=0;float distance=diff.magnitude;
        face=V.Slerp(face,diff.normalized,dt*4);
        if(windup>0){
            windup-=dt;
            if(windup<=0){
                if(distance<6.9f&&V.Dot(face,diff.normalized)>.3f){
                    victim.hp=Mathf.Max(0,victim.hp-32-(day-1)*4);victim.panic=.72f;
                    Tell(prey,victim.Dead?"Нужна помощь":"Удар Хозяина","hurt");
                }
                rest=3.1f;bear-=face*3.5f;
            }
        } else if(distance<5.15f&&rest<=0){
            windup=1.18f;Tell(-1,"","roar");
        } else if(distance>4.5f&&rest<2.6f){
            float rate=3.8f+day*.78f;
            if(distance<12&&victim.Near(V.zero,10)&&powered)rate*=.62f;
            bear+=diff.normalized*(rate*dt*(beam>0?.4f:1));
        }
    }
}
