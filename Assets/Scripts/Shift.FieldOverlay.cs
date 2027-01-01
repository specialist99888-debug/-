using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class Shift
{
    // One atlas, a single dynamic mesh and a pool of labels. HUD geometry
    // stays at display resolution when the 3D camera runs at a lower scale.
    sealed class FieldOverlay
    {
        public readonly Canvas canvas;
        public readonly PinePaper ink;
        public readonly List<Text> labels=new(60);
        readonly Font heavy,normal;
        int used;
        public FieldOverlay(Font display,Font text){
            heavy=display;normal=text;
            var surface=new GameObject("Полевой комплект",typeof(RectTransform),typeof(Canvas)){layer=5};
            canvas=surface.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=8;
            ink=Child<PinePaper>("Приборы бригады");
            ink.Sheet(Resources.Load<Texture2D>("ForestTools"));
        }
        T Child<T>(string name) where T:Graphic {
            var node=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(T)){layer=5};
            var rect=(RectTransform)node.transform;
            rect.SetParent(canvas.transform,false);
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);
            var view=node.GetComponent<T>();view.raycastTarget=false;return view;
        }
        RawImage emblem,back,screen;
        readonly List<RawImage> photos=new();
        readonly Dictionary<string,Texture2D> scenes=new();
        int photoCount;
        public void Photo(string scene,float x,float y,float width,float height){
            if(!scenes.TryGetValue(scene,out var tex))scenes[scene]=tex=Resources.Load<Texture2D>("Route"+scene);
            if(!tex)return;
            if(photos.Count==photoCount)photos.Add(Child<RawImage>("Вид участка"));
            var p=photos[photoCount++];p.enabled=true;p.texture=tex;
            p.rectTransform.anchoredPosition=new Vector2(x,-y);
            p.rectTransform.sizeDelta=new Vector2(width,height);
            float ratio=(width/height)*tex.height/tex.width;
            float u=Mathf.Min(1,ratio),v=Mathf.Min(1,1/ratio);
            p.uvRect=new Rect((1-u)*.5f,(1-v)*.5f,u,v);
        }
        public void Emblem(float x,float y,float width,float alpha){
            if(!emblem){emblem=Child<RawImage>("PINE & PANIC");emblem.texture=Resources.Load<Texture2D>("PineTitle");}
            emblem.enabled=true;
            emblem.rectTransform.anchoredPosition=new Vector2(x,-y);
            emblem.rectTransform.sizeDelta=new Vector2(width,width*(2f/3));
            emblem.color=new Color(1,1,1,alpha);
        }
        public void Cinema(Texture film,float w,float h){
            if(!back){
                back=Child<RawImage>("Затемнение");back.color=Color.black;
                screen=Child<RawImage>("Инструктаж");
                screen.transform.SetAsFirstSibling();back.transform.SetAsFirstSibling();
            }
            back.enabled=true;back.rectTransform.sizeDelta=new Vector2(w,h);
            if(!film)return;
            screen.enabled=true;screen.texture=film;
            float size=Mathf.Min(w/film.width,h/film.height);
            var extent=new Vector2(film.width,film.height)*size;
            screen.rectTransform.sizeDelta=extent;
            screen.rectTransform.anchoredPosition=new Vector2((w-extent.x)*.5f,(extent.y-h)*.5f);
        }
        public void Begin(float scale,float w,float h){
            canvas.enabled=true;canvas.scaleFactor=scale;
            ink.rectTransform.sizeDelta=new Vector2(w,h);
            if(emblem)emblem.enabled=false;
            if(back){back.enabled=false;screen.enabled=false;screen.texture=null;}
            used=0;photoCount=0;ink.Begin();
        }
        public void Write(float x,float y,float w,float h,string s,int size,Color32 fg,int align,bool display){
            if(w<2||string.IsNullOrEmpty(s))return;
            if(used==labels.Count){
                var item=Child<Text>("Шкала");
                item.supportRichText=false;
                item.horizontalOverflow=HorizontalWrapMode.Overflow;
                item.verticalOverflow=VerticalWrapMode.Overflow;
                labels.Add(item);
            }
            Text t=labels[used++];
            if(!t.gameObject.activeSelf)t.gameObject.SetActive(true);
            t.font=display?heavy:normal;
            t.fontStyle=display?FontStyle.Normal:FontStyle.Bold;
            t.alignment=align==1?TextAnchor.MiddleCenter:align==2?TextAnchor.MiddleRight:TextAnchor.MiddleLeft;
            t.color=fg;
            var r=t.rectTransform;r.sizeDelta=new Vector2(w,h);
            r.anchoredPosition=new Vector2(x,-y);
            t.fontSize=size;
            t.text=s;
            if(s.Length*size*.97f>w){
                float actual=t.preferredWidth;
                if(actual>w)t.fontSize=Mathf.Max(11,Mathf.FloorToInt(size*(w-1)/actual));
            }
        }
        public void End(){
            for(int i=used;i<labels.Count;i++)if(labels[i].gameObject.activeSelf)labels[i].gameObject.SetActive(false);
            for(int i=photoCount;i<photos.Count;i++)if(photos[i].enabled)photos[i].enabled=false;
            ink.Finish();
        }
    }

    FieldOverlay overlay,drawField;
    void LateUpdate(){
#if !PINE_WORKER
#if RESIN_TEST_DRIVER && !UNITY_EDITOR
        if(viewRows!=null||probing)return;
#endif
        if(MainDeck){PaintWatch(Screen.width,Screen.height,SavedTier,SeatTime);return;}
        if(!pictureOpen&&!voiceMenu&&(mode==ScreenMode.Connect||mode==ScreenMode.Lobby&&running)){PaintRooms(Screen.width,Screen.height);return;}
        bool play=running&&mode==ScreenMode.Play&&!pictureOpen&&!voiceMenu&&game!=null&&game.live&&!game.gathering&&me!=null;
        if(!play||me.panel!=Contract.PanelKind.None||me.ThroughScope||game.Airborne||
           Input.GetKey(KeyCode.J)||Input.GetKey(KeyCode.M)){
            if(overlay!=null&&overlay.canvas.enabled)overlay.canvas.enabled=false;
            return;
        }
        PaintField(Screen.width,Screen.height);
#endif
    }
    void PaintField(int width,int height){
        if(overlay==null){EnsureFonts();overlay=new FieldOverlay(heavy,bold);}
        float scale=Mathf.Min(height/900f,width/1320f);
        W=width/scale;H=height/scale;
        overlay.Begin(scale,W,H);
        drawField=overlay;
        try{
            Hud();if(picture.showFPS)DisplayRate();
        }finally{drawField=null;overlay.End();}
    }
    static readonly Color32 soot=new(16,21,24,237),vellum=new(255,239,205,255),
        glass=new(19,25,29,220),strip=new(56,58,56,232),bronze=new(185,141,83,245),
        ember=new(255,159,38,255),sunset=new(233,92,32,255),reed=new(166,217,104,255),
        poppy=new(255,93,76,255),ice=new(104,233,200,255),edge=new(121,117,101,220),
        chalk=new(205,211,198,255),under=new(6,7,10,165);
    void Stamp(int n,float x,float y,float w,float alpha=1){
        drawField?.ink.Badge(n,x,y,w,w,new Color(1,1,1,alpha));
    }
    void Plaque(float x,float y,float w,float h,Color32 body,float cut=6){
        var b=drawField.ink;
        b.Box(x,y+3,w,h,under,cut);
        b.Box(x,y,w,h,body,cut);
        b.Box(x+cut,y,w-2*cut,1.3f,new Color32(239,227,196,45),0);
    }
    static readonly string[] beltKeys={"1","2","3","4","5","6","7","8","9","0","Y"};
    void Belt(bool carrying){
        var b=drawField.ink;
        if(game.Portage(local)||carrying){
            Plaque(W-188,H-63,164,43,soot);
            Stamp(15,W-175,H-57,31);
            Label(W-137,H-60,106,38,"X   ×"+me.flashes,18,vellum,1);
            return;
        }
        float spacing=Mathf.Min(61f,(W-550)/Contract.ToolCount);
        float start=W-spacing*Contract.ToolCount-20,y=H-102;
        var gesture=game.Hands(local);
        bool hands=gesture.Manual;
        float right=W-24;
        bool hot=me.tool==2||me.tool==3;
        string tool=hands?carrying?"Ящик 17":game.courier==local?"Батарея":game.HeldBale(local) is {} bale?Contract.PackageName(bale.kind):gesture.kind switch{
            Contract.Gesture.Stake=>"Установка",Contract.Gesture.Repair=>"Ключ",Contract.Gesture.Wrap=>"Перевязка",Contract.Gesture.Turn=>"Регулятор",
            Contract.Gesture.Sample=>"Проба",Contract.Gesture.PlantMark=>"Маяк",Contract.Gesture.CellSwap=>"Аккумулятор",
            Contract.Gesture.Beacon=>"Рация",Contract.Gesture.Help=>"Помощь",Contract.Gesture.Search=>"Осмотр",_=>"Работа"
        }:ResinField.Gear[me.tool];
        string count=hands?"":hot?me.Loaded+" / "+(me.Stock-me.Loaded):me.tool==Contract.Launcher?"×"+me.rockets:me.tool==Contract.Prod?"×"+me.coils:"";
        float w=spacing*Contract.ToolCount-5;
        Plaque(start+1,y-45,w,34,glass);
        Stamp(18,start+8,y-43,29);
        Label(start+41,y-45,65,33,me.cargo+" / "+me.Capacity,19,me.cargo>=me.Capacity?ember:vellum,0,true);
        Stamp(19,start+106,y-40,23);
        Label(start+135,y-45,79,33,me.haul+" кр.",17,vellum);
        b.Bar(start+215,y-38,1.6f,19,edge,4);
        Label(start+230,y-45,160,33,tool,18,ember);
        if(count!="")Label(start+398,y-45,72,33,count,19,hot&&me.Loaded==0?poppy:vellum,2,true);
        else if(me.armor>0||me.banks>0||me.beacons>0){
            int symbol=me.armor>0?22:me.banks>0?21:23;
            Stamp(symbol,start+411,y-40,23);
            Label(start+441,y-45,63,33,symbol==22?"×"+me.armor:symbol==21?"L  ×"+me.banks:"K  ×"+me.beacons,16,ice);
        }
        b.Bar(right-93,y-38,1.6f,19,edge,4);
        Stamp(15,right-86,y-43,30);
        Label(right-53,y-45,47,33,"X  "+me.flashes,18,me.flashes>0?vellum:poppy,1,true);
        for(int i=0;i<Contract.ToolCount;i++){
            bool can=game.CanUse(me,i),active=!hands&&me.tool==i;
            float x=start+i*spacing+1,top=y-(active?5:0),width=spacing-5;
            float pad=active?2.55f:1.15f;
            b.Box(x,top+3,width,76,under,6);
            b.Box(x,top,width,76,active?ember:can?edge:new Color32(112,111,104,144),6);
            b.Box(x+pad,top+pad,width-pad*2,76-2*pad,active?new Color32(83,49,26,255):soot,5);
            if(active){
                b.Bar(x+5,top+4,width-14,4,ember,4);
                b.Triangle(x+width/2-5,top+7,x+width/2+5,top+7,x+width/2,top+12,ember);
            }
            float side=active?width-9:width-10;
            Stamp(i,x+(width-side)*.5f,top+(active?31:28)-side*.5f,side,can?1:.34f);
            if(!can)Stamp(11,x+width-24,top+29,22);
            b.Box(x+3,top+53,width-6,20,active?ember:new Color32(7,12,16,132),4);
            Label(x,top+52,width,21,beltKeys[i],16,active?soot:can?vellum:edge,1,true);
        }
    }
    void Vitals(){
        var b=drawField.ink;
        float x=23,y=H-138;
        Plaque(x,y,250,114,glass,9);
        if(me.Dressing){
            float fill=game.Hands(local).phase/Contract.TieAt;
            Plaque(x,y-48,216,42,soot);
            Stamp(20,x+7,y-42,28);
            Label(x+41,y-47,168,28,fill<1?"Перевязка":"Готово",17,vellum);
            Meter(x+43,y-17,155,5,fill,Teal);
        }else if(game.FreeDressings>0&&me.hp<100&&!me.Dead){
            Plaque(x,y-39,133,33,soot);
            Stamp(20,x+6,y-36,27);
            Label(x+39,y-39,91,32,"H   Бинт  ×"+game.FreeDressings,16,vellum);
        }
        void Row(int index,int value,Color32 shade){
            float top=y+7+index*34;
            Stamp(12+index,x+7,top+1,31);
            var low=value<19;
            if(low)shade=Color32.Lerp(shade,vellum,.42f+.36f*Mathf.Sin(Time.unscaledTime*5));
            b.Bar(x+43,top+8,151,17,new Color32(6,10,14,255),4);
            b.Bar(x+46,top+11,145,11,strip,2.7f);
            float width=Mathf.Clamp(value,0,100)*1.45f;
            if(width>0){
                b.Bar(x+46,top+11,width,11,shade,2.7f);
                b.Bar(x+48,top+11,width,2,new Color32(255,255,235,88),.7f);
            }
            for(int i=1;i<5;i++)b.Bar(x+45+i*29,top+11,2,11,new Color32(7,12,17,152),2.7f);
            Label(x+199,top,39,32,value.ToString(),18,low?poppy:vellum,2,true);
        }
        Row(0,Mathf.CeilToInt(me.hp),poppy);
        Row(1,Mathf.CeilToInt(me.stamina),reed);
        Row(2,Mathf.CeilToInt(me.charge),me.Lamp?new Color32(255,220,124,255):ember);
        b.Box(x+257,y+80,26,27,me.Lamp?ember:soot,5);
        Label(x+257,y+80,26,25,"F",16,me.Lamp?soot:vellum,1,true);
    }
    void ClockFace(bool camp,bool depart,float left){
        var b=drawField.ink;
        Plaque(22,20,257,60,soot,8);
        var phase=game.night?new Color32(171,201,255,255):ember;
        Stamp(depart?30:game.night?17:16,31,29,41);
        Label(82,22,101,33,depart?"ВЫЛЕТ":(game.night?"НОЧЬ ":"ДЕНЬ ")+game.ShiftNumber.ToString("00"),23,vellum,0,true);
        Label(82,50,109,22,depart?"До старта":game.night?"До рассвета":"До темноты",14,chalk);
        b.Bar(184,32,1.5f,34,edge,6);
        Label(193,21,74,55,Clock(left),26,left<30?poppy:phase,2,true);
        b.Bar(31,76,237,2,strip);
        b.Bar(31,76,237*Mathf.Clamp01(left/(depart?Contract.Boarding:game.night?Contract.Length-Contract.Dusk:Contract.Dusk)),2,phase,1);
        if(camp||game.broken||game.fuel<18||game.backup>0){
            Plaque(22,85,257,33,glass);
            Stamp(26,31,88,26);
            string energy=game.lampTrip>0?"Сбой света   "+Clock(game.lampTrip):game.backup>0?"Резерв   "+Clock(game.backup):game.broken?"Дизель разбит":!game.powered?"Бак пуст":
                "Бак  "+Mathf.CeilToInt(game.fuel)+"%    /    "+(game.boosted?"8 кВт":game.lampOn?"Прожектор":"Зарядка");
            Label(65,85,205,32,energy,16,game.broken||game.fuel<18?poppy:vellum);
        }
    }
    // Freight on the ground is only a forecast. On the final day the progress
    // switches to sealed deliveries and names the two outstanding amounts.
    void QuotaPlaque(bool camp,bool depart){
        float x=W-340;
        int value=depart?game.boardValue:game.Packed;
        bool met=value>=game.target;
        var b=drawField.ink;
        Plaque(x,20,318,camp?103:77,soot,9);
        Stamp(depart?30:24,x+9,26,34);
        Label(x+50,22,92,36,depart?"В ТРЮМЕ":"КВОТА",21,met?ice:ember,0,true);
        Label(x+140,22,164,36,value+" / "+game.target,21,met?ice:vellum,2,true);
        float part=Mathf.Clamp01(value/(float)Mathf.Max(game.target,1));
        b.Bar(x+13,60,290,7,strip,2.4f);
        if(part>0)b.Bar(x+13,60,290*part,7,met?ice:ember,2.4f);
        for(int i=1;i<10;i++)b.Bar(x+12+i*29,60,2,7,soot,2.4f);
        if(depart){
            Label(x+12,68,295,26,"Навес  "+game.GroundValue+"      Несут  "+game.MovingValue,16,vellum);
            if(camp)Label(x+12,93,295,25,"На борту  "+game.Aboard+" / "+game.Alive+"      TAB   Вылет",16,ice);
        }else{
            Label(x+12,68,143,26,"Смена  "+game.day+" из 3",16,vellum);
            Stamp(19,x+152,71,20);
            Label(x+174,68,132,26,"Касса "+game.cash+" кр.",16,vellum,2);
            if(!camp)return;
            string next=game.restWindow>0?"Сумерки   "+game.RestVotes+"/"+game.Alive+"     TAB  Рейс 17":
                me.haul>0&&!Contract.AtShed(me)?"Сдайте груз под навесом":
                met?"Собрано! Погрузите на дирижабль":
                game.day==1&&game.time<22&&me.cargo==0&&game.paid==0?"Смола за северными воротами":"B   Верстак      TAB   Планшет";
            Label(x+12,92,295,25,next,16,met||me.haul>0?ice:chalk);
        }
    }
    void LocationPlaque(int post){
        float x=W-340;
        Plaque(x,20,318,100,soot,9);
        Stamp(post switch{0=>0,1=>30,2=>6,3=>8,4=>7,_=>13},x+9,24,34);
        Label(x+51,22,254,36,District.Names[post],20,vellum,0,true);
        drawField.ink.Bar(x+12,59,292,1.3f,edge);
        Label(x+12,61,295,29,SiteTitle(post),17,ember);
        int jobId=game.Extra(post,me);
        string jobText=jobId>=0?(jobId==0&&game.sawTime>0?"Пила   "+Clock(game.sawTime):Contract.MachineNames[jobId]):
            game.stations[post]==2?Contract.Rewards[post]:"Линия   "+game.stations[post]+" / 2";
        Label(x+12,87,295,28,SiteDetail(post,jobText),16,ice);
        if(jobId>=0&&!me.Near(Contract.Machine(jobId),2.8f)&&me.Near(Contract.Machine(jobId),22))
            TagAt(Contract.Machine(jobId)+up*2.15f,"+   "+Mathf.RoundToInt(Contract.Flat(me.p-Contract.Machine(jobId)))+" м",Gold,85);
    }
    void FreightPlaque(string sector,int price){
        float x=W-340;
        Plaque(x,131,318,54,glass,7);
        Stamp(31,x+10,139,36);
        Label(x+52,132,135,25,"ГРУЗ 17",17,ember,0,true);
        Label(x+197,132,108,25,price+" кр.",17,reed,2,true);
        Label(x+52,154,168,26,sector,15,vellum);
        Label(x+220,154,85,26,"Z   Сигнал",15,chalk,2);
    }
    void Compass(float mid){
        var b=drawField.ink;
        int heading=Mathf.RoundToInt(Mathf.Repeat(yaw,360))%360;
        b.Box(mid-168,19,336,36,glass,7);
        int bearing=((heading+22)/45)%8;
        for(int j=-8;j<=8;j++){
            int y=Mathf.RoundToInt(yaw/5)+j;
            float dx=(y*5-yaw)*4.12f,ax=Mathf.Abs(dx);
            if(ax<51||ax>158)continue;
            int k=((y%72)+72)%72;
            if(k%9==0&&k/9!=bearing)Label(mid+dx-12,20,24,32,directions[k/9],15,k==0?poppy:vellum,1,true);
            else b.Bar(mid+dx-1,31,2,k%3==0?13:7,ax>134?edge:chalk);
        }
        b.Box(mid-47,20,94,34,soot,6);
        b.Triangle(mid-6,19,mid+6,19,mid,25,ember);
        Label(mid-44,22,36,31,directions[bearing],17,bearing==0?poppy:ember,1,true);
        Label(mid-11,22,55,31,heading.ToString("000")+"°",18,vellum,1,true);
    }
    void Prompt(string hint,string note,float mx,float my){
        if(me.task>=0&&me.task<game.hits.Length&&ToolStroke.Active(me.tool)){
            float y0=H-256;
            int k=field.nodes[me.task].kind;
            int count=ToolStroke.Count(me.tool,me.progress);
            int steps=Mathf.RoundToInt(game.Duration(me.task)/ToolStroke.Period(me.tool));
            float phase=ToolStroke.Phase(me.tool,me.progress);
            Plaque(23,y0,250,70,soot,8);
            Stamp(me.tool,31,y0+7,36);
            Label(74,y0+6,137,28,ResinField.Names[k],18,vellum);
            Label(199,y0+6,61,28,count+" / "+steps,18,ember,2,true);
            float width=219f/steps;
            for(int j=0;j<steps;j++){
                float level=j<count?1:j>count?0:Mathf.Min(1,phase/ToolStroke.Impact);
                float left=38+j*width;
                drawField.ink.Bar(left,y0+44,width-5,10,strip,3);
                drawField.ink.Bar(left,y0+44,(width-5)*level,10,j<count?reed:ember,3);
            }
            return;
        }
        int n=hint.IndexOf(' ');
        bool key=n==1&&(hint[0]>='A'&&hint[0]<='Z')||n==3&&hint[0]=='['||n==3&&hint.StartsWith("TAB");
        string op=key?hint.Substring(0,n).Trim('[',']'):"";
        if(key)hint=hint.Substring(n).TrimStart();
        float w=Mathf.Clamp(Mathf.Max(hint.Length*11.2f+(key?106:48),note.Length*8.6f+36),263,615);
        float x=mx-w*.5f,y=my+86;
        int h=note==""?49:78;
        // Keep the entire work surface visible, including the bottom row of
        // controls. A parcel and its instructions must not overlap either.
        if(game.FixtureAt(me)!=Contract.Fixture.None||game.Portage(local)||Contract.AtShed(me)||
           me.task>=game.hits.Length&&me.task<game.FirstAid)y=76;
        Plaque(x,y,w,h,soot,8);
        if(key){
            drawField.ink.Box(x+10,y+10,45,33,sunset,5);
            drawField.ink.Box(x+10,y+7,45,33,ember,5);
            Label(x+10,y+7,45,31,op,19,soot,1,true);
        }
        Label(x+(key?64:13),y+1,w-(key?78:26),44,hint,20,key?vellum:ember,1);
        if(note!="")Label(x+12,y+41,w-24,29,note,16,chalk,1);
        if(me.task>=0){
            float span=w-20;
            drawField.ink.Bar(x+10,y+h-5,span,4,strip,1);
            float length=game.Duration(me.task);
            drawField.ink.Bar(x+10,y+h-5,span*Mathf.Clamp01(me.progress/length),4,ember,1);
            if(ToolStroke.Active(me.tool)&&game.WorkTool(me.task)==me.tool&&!game.Hands(local).Manual)
                for(float s=ToolStroke.Contact(me.tool);s<length;s+=ToolStroke.Period(me.tool))
                    drawField.ink.Box(x+7+span*s/length,y+h-8,6,9,me.progress>=s?vellum:edge,1);
        }
    }
}
