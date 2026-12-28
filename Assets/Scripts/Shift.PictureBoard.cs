using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class Shift
{
    // Electronic field case. Geometry and text share screen coordinates with
    // input. A separate overlay keeps type sharp at any internal render scale.
    sealed class PictureBoard
    {
        readonly Shift owner;
        public readonly Canvas canvas;
        readonly PinePaper paper;
        readonly Font display,regular;
        readonly List<Text> captions=new();
        int used;
        public float scale,left,top;
        int width,height;
        float W=>width/scale;
        float H=>height/scale;
        public const int Span=746,Height=852,RowTop=211,Pitch=52,SlideX=383,SlideSpan=228;
        public const int None=-1,Close=1,Factory=2,Discard=3,Save=4,Keep=5,Undo=6,View=7,DriverLink=8,
            Presets=10,Tabs=20,Rows=30;
        static readonly string[] presets={"Быстро","Баланс","Высоко","Ультра"};
        static readonly string[] tabs={"Экран","Детали","Свет","Камера","GPU"};
        const float TabW=688f/5;
        static readonly Color32 ground=new(16,23,26,250),rim=new(84,91,85,255),dark=new(12,18,21,255),
            slab=new(32,42,45,255),lined=new(47,59,61,255),accent=new(255,164,45,255),
            paperWhite=new(255,242,208,255),soft=new(193,205,202,255),off=new(141,154,154,255),
            mint=new(108,235,191,255),rust=new(225,91,28,255),red=new(255,122,84,255);
        public PictureBoard(Shift owner,Font display,Font regular){
            this.owner=owner;this.display=display;this.regular=regular;
            var surface=new GameObject("Экран настроек",typeof(RectTransform),typeof(Canvas)){layer=5};
            canvas=surface.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=99;
            paper=Make<PinePaper>("Обложка");
            paper.raycastTarget=false;
        }
        T Make<T>(string name) where T:Graphic{
            var node=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(T)){layer=5};
            var r=(RectTransform)node.transform;
            r.SetParent(canvas.transform,false);
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);
            return node.GetComponent<T>();
        }
        public bool Resize(int w,int h){
            if(w==width&&h==height)return false;
            width=Mathf.Max(1,w);height=Mathf.Max(1,h);
            canvas.scaleFactor=scale=Mathf.Min(width/1320f,height/900f);
            left=Mathf.Round(Mathf.Clamp(W*.039f,28,90));
            top=Mathf.Round((H-Height)*.5f);
            paper.rectTransform.sizeDelta=new Vector2(W,H);
            return true;
        }
        public Vector2 Local(Vector2 point)=>new(point.x/scale-left,(height-point.y)/scale-top);
        void Title(float x,float y,float w,float h,string s,int size,Color32 colour,int alignment=0,bool head=false,bool wrap=false){
            if(captions.Count==used){
                var item=Make<Text>("Надпись");
                item.raycastTarget=false;item.supportRichText=false;
                item.verticalOverflow=VerticalWrapMode.Overflow;
                captions.Add(item);
            }
            Text label=captions[used++];
            if(!label.gameObject.activeSelf)label.gameObject.SetActive(true);
            label.font=head?display:regular;
            label.fontStyle=head||wrap?FontStyle.Normal:FontStyle.Bold;
            label.horizontalOverflow=wrap?HorizontalWrapMode.Wrap:HorizontalWrapMode.Overflow;
            label.fontSize=size;label.color=colour;
            label.alignment=alignment==2?TextAnchor.MiddleRight:alignment==1?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            label.rectTransform.anchoredPosition=new Vector2(x,-y);
            label.rectTransform.sizeDelta=new Vector2(w,h);
            label.text=s;
            if(!wrap&&label.preferredWidth>w){
                label.fontSize=Mathf.Max(12,Mathf.FloorToInt(size*(w-1)/label.preferredWidth));
            }
        }
        static bool Inside(Vector2 p,float x,float y,float w,float h)=>p.x>=x&&p.x<x+w&&p.y>=y&&p.y<y+h;
        float cx=>W*.5f-263;
        float cy=>H*.5f-123;
        public int Hit(Vector2 p){
            if(owner.Confirming){
                p+=new Vector2(left-cx,top-cy);
                return Inside(p,30,165,216,54)?Undo:Inside(p,258,165,238,54)?Keep:None;
            }
            if(Inside(p,664,23,52,48))return Close;
            if(Inside(p,W-left-361,H-top-88,329,56))return View;
            if(Inside(p,159,94,560,47))return Presets+Mathf.FloorToInt((p.x-159)/140);
            if(Inside(p,29,152,688,51))return Tabs+Mathf.FloorToInt((p.x-29)/TabW);
            if(owner.pictureTab==0&&Inside(p,30,490,685,166))return DriverLink;
            if(Inside(p,29,RowTop,688,owner.PageRows.Length*Pitch))return Rows+Mathf.FloorToInt((p.y-RowTop)/Pitch);
            if(Inside(p,30,777,160,52))return Factory;
            if(Inside(p,329,777,173,52))return Discard;
            if(Inside(p,513,777,203,52))return Save;
            return None;
        }
        void Frame(){
            float x=left,y=top;
            paper.Box(x+5,y+9,Span,Height,new Color32(0,0,0,96),19);
            paper.Box(x,y,Span,Height,rim,16);
            paper.Box(x+2,y+2,Span-4,Height-4,ground,15);
            // Three folded peaks and a sunrise cut out of the header.
            paper.Box(x+2,y+2,Span-4,85,new Color32(27,37,39,255),14);
            paper.Disc(x+531,y+52,28,new Color32(212,112,39,255),32);
            var ridge=new Color32(70,80,74,255);
            paper.Triangle(x+219,y+86,x+420,y+30,x+611,y+86,ridge);
            paper.Triangle(x+417,y+86,x+571,y+41,x+668,y+86,ridge);
            paper.Triangle(x+256,y+86,x+461,y+54,x+584,y+86,dark);
            paper.Triangle(x+459,y+86,x+595,y+62,x+687,y+86,dark);
            for(int i=0;i<18;i++)paper.Pine(x+325+i*19,y+86,14+(i*17)%19,dark);
            paper.Pine(x+568,y+86,52,dark);paper.Pine(x+596,y+86,68,dark);
            paper.Pine(x+622,y+86,47,dark);
            for(int i=0;i<3;i++)paper.Bar(x+32+i*13,y+29,8,35,accent,12);
            Title(x+91,y+11,213,67,"ГРАФИКА",46,paperWhite,0,true);
            paper.Bar(x+21,y+86,Span-42,2,lined);
            bool close=owner.pictureHover==Close;
            paper.Box(x+670,y+25,44,43,close?paperWhite:lined,8);
            paper.Line(x+685,y+39,x+699,y+53,3,close?dark:paperWhite);
            paper.Line(x+699,y+39,x+685,y+53,3,close?dark:paperWhite);
            int profile=owner.editPicture.DetailTier();
            Title(x+33,y+93,118,48,profile<0?"СВОИ":"КАЧЕСТВО",17,soft);
            for(int i=0;i<4;i++){
                bool selected=profile==i,over=owner.pictureHover==Presets+i;
                float px=x+159+i*140;
                paper.Box(px,y+98,133,40,selected?accent:over?paperWhite:lined,6);
                Title(px,y+97,133,40,presets[i],19,selected||over?dark:paperWhite,1);
            }
            for(int i=0;i<tabs.Length;i++){
                float tx=x+29+i*TabW;
                bool selected=i==owner.pictureTab,over=owner.pictureHover==Tabs+i;
                var c=selected?accent:over?paperWhite:soft;
                paper.Box(tx,y+152,TabW-3,49,selected||over?lined:slab,5);
                if(selected)paper.Bar(tx,y+197,TabW-3,4,accent);
                Icon(i,tx+(i==4?34:i==2?28:23),y+176,c);
                Title(tx+(i==4?55:i==2?49:42),y+151,87,49,tabs[i],20,c);
            }
        }
        void Icon(int index,float x,float y,Color32 c){
            switch(index){
                case 0:
                    paper.Box(x-13,y-10,26,18,c,2);paper.Bar(x-10,y-7,20,12,slab);
                    paper.Bar(x-2,y+7,4,3,c);paper.Bar(x-8,y+10,16,2,c);break;
                case 1:
                    paper.Pine(x-6,y+11,23,c);paper.Pine(x+6,y+11,29,c);break;
                case 2:
                    paper.Disc(x,y,6,c);
                    for(int i=0;i<8;i++){
                        float a=i*.785398f,dx=Mathf.Cos(a),dy=Mathf.Sin(a);
                        paper.Line(x+dx*8.6f,y+dy*8.6f,x+dx*13,y+dy*13,2.4f,c);
                    }break;
                case 4:
                    paper.Box(x-10,y-10,20,20,c,2);
                    paper.Box(x-7,y-7,14,14,slab,2);
                    paper.Box(x-4,y-4,8,8,c,1);
                    for(int i=-6;i<=6;i+=6){
                        paper.Bar(x+i-1,y-14,2,5,c);paper.Bar(x+i-1,y+9,2,5,c);
                        paper.Bar(x-14,y+i-1,5,2,c);paper.Bar(x+9,y+i-1,5,2,c);
                    }break;
                case 3:
                    paper.Box(x-13,y-8,26,18,c,3);paper.Box(x-6,y-11,12,7,c,2);
                    paper.Disc(x,y+1,7,slab);paper.Disc(x,y+1,4,c);break;
            }
        }
        void DrawRow(int index,PictureRow row){
            float x=left,y=top+RowTop+index*Pitch;
            bool selected=index==owner.selectedRow;
            bool over=owner.pictureHover==Rows+index;
            bool allowed=row.Available;
            Color32 c=allowed?paperWhite:off;
            if(selected||over){
                paper.Box(x+29,y+1,686,50,over?lined:slab,4);
                paper.Bar(x+29,y+6,4,40,allowed?accent:off);
            }
            paper.Bar(x+34,y+51,678,1,lined);
            Title(x+46,y,325,50,row.title,20,c);
            if(row.toggle){
                bool yes=row.read()!=0;
                Title(x+488,y,139,50,row.Value,19,!allowed?off:yes?mint:c,2);
                paper.Box(x+644,y+12,56,28,!allowed?lined:yes?mint:rim,8);
                paper.Box(x+(yes?673:648),y+16,23,20,!allowed?off:yes?dark:paperWhite,5);
            }else if(row.Slider){
                bool fixedRatio=owner.gpu.Temporal&&row==owner.pictureRows[4][3];
                float a=x+SlideX,w=SlideSpan*(fixedRatio?Mathf.InverseLerp(row.min,row.max,owner.RenderPercent):row.Fraction);
                paper.Bar(a,y+23,SlideSpan,6,rim);
                paper.Bar(a,y+23,w,6,allowed?accent:off);
                if(row.min<0)paper.Bar(a+SlideSpan*.5f-1,y+17,2,18,off);
                paper.Box(a+w-7,y+14,14,24,allowed?paperWhite:off,4);
                Title(x+627,y,72,50,fixedRatio?owner.RenderPercent+"%":row.Value,19,c,2);
            }else{
                float l=x+377,r=x+682;
                if(allowed){
                    paper.Triangle(l,y+25,l+9,y+17,l+9,y+33,accent);
                    paper.Triangle(r+9,y+25,r,y+17,r,y+33,accent);
                }
                string value=row==owner.pictureRows[0][1]&&owner.wantFull?Pixels(owner.desktopSize):row.Value;
                if(owner.gpu.Temporal){
                    if(row==owner.pictureRows[4][1]&&owner.gpu.Quality==PineGPU.Native&&owner.gpu.Active==PineFilter.DLSS)value="DLAA";
                    if(row==owner.pictureRows[4][4])value="Выкл";
                    if(row==owner.pictureRows[1][0])value=FilterTitle(owner.gpu.Active);
                }
                Title(l+21,y,r-l-33,50,value,19,c,1);
            }
        }
        void Button(int id,float x,float y,float width,string label,bool primary=false){
            bool over=owner.pictureHover==id;
            paper.Box(x,y+3,width,52,primary?rust:dark,7);
            paper.Box(x,y,width,52,over?paperWhite:primary?accent:lined,7);
            Title(x,y,width,50,label,20,over||primary?dark:paperWhite,1);
        }
        void GpuStatus(bool link){
            float x=left+30,y=top+(link?490:535);
            var device=owner.gpu;
            var input=owner.InternalPixels(width,height);
            var active=device.Active;
            if(device.Active==PineFilter.FSR1&&owner.RenderPercent>100)active=PineFilter.Linear;
            bool hover=link&&owner.pictureHover==DriverLink;
            paper.Box(x,y,685,link?166:137,hover?lined:slab,9);
            paper.Bar(x,y+15,4,36,mint);
            Icon(4,x+32,y+31,mint);
            Title(x+56,y+4,416,18,"ВИДЕОКАРТА ЭТОГО ПК",13,soft);
            Title(x+56,y+21,416,31,device.Name,21,paperWhite);
            var api=device.Api switch {
                UnityEngine.Rendering.GraphicsDeviceType.Direct3D12=>"DX12",
                UnityEngine.Rendering.GraphicsDeviceType.Direct3D11=>"DX11",_=>device.Api.ToString()
            };
            Title(x+470,y+10,195,39,device.Memory==""?api:api+"   /   "+device.Memory,16,soft,2);
            paper.Bar(x+17,y+57,651,1,lined);
            string label=active==PineFilter.Linear&&owner.RenderPercent==100?"Без масштабирования":FilterTitle(active);
            Title(x+18,y+59,267,37,label,18,mint);
            Title(x+283,y+59,381,37,Pixels(input)+"    →    "+Pixels(new Vector2Int(width,height)),18,paperWhite,2);
            if(link){
                paper.Box(x+17,y+103,651,47,hover?paperWhite:accent,6);
                Title(x+27,y+104,586,42,"GPU     Масштаб, резкость и задержка ввода",19,dark,1);
                paper.Triangle(x+638,y+119,x+648,y+126,x+638,y+134,dark);
            }else{
                string help=device.Dlss?(device.CanDLAA?"DLSS и DLAA доступны":"DLSS доступен"):device.Api!=UnityEngine.Rendering.GraphicsDeviceType.Direct3D12?
                    "Для FSR 2 откройте игру в DirectX 12":"DLSS доступен на совместимых GeForce RTX";
                if(device.Retry||owner.picture.filter!=device.Active)help="Этот фильтр недоступен. Выбран совместимый режим.";
                if(owner.picture.latency>1&&!device.Pacing.Supports(owner.picture.latency))
                    help="Драйвер не поддерживает выбранный режим задержки.";
                Title(x+18,y+94,648,34,help,16,soft);
            }
        }
        void Contents(){
            var rows=owner.PageRows;
            int tab=owner.pictureTab;
            float x=left,y=top;
            for(int i=0;i<rows.Length;i++)DrawRow(i,rows[i]);
            if(tab==3){
                paper.Box(x+30,y+550,685,101,slab,8);
                Icon(3,x+69,y+601,accent);
                Title(x+98,y+560,579,79,"В прицеле и на экране планшета размытие, зерно и цветовые искажения отключаются автоматически.",19,soft,0,false,true);
            }
            if(tab==0||tab==4)GpuStatus(tab==0);
            if(tab==1)Title(x+41,y+632,665,40,"Профиль сохраняет угол обзора, фильтр GPU, лимит FPS и цвет.",16,soft);
            var help=rows[owner.selectedRow];
            string hint=help.Available?help.hint:help.blocked;
            if(tab==4&&owner.selectedRow==0&&help.Available)hint=owner.ModeHelp();
            if(tab==4&&owner.selectedRow==5&&help.Available)hint=owner.LatencyHelp();
            if(owner.pictureHover==DriverLink)hint="Открыть настройки для этой видеокарты.";
            if(owner.pictureHover>=Presets&&owner.pictureHover<Presets+4)
                hint=owner.pictureHover switch {
                    Presets=>"Снижает разрешение мира до 75%. Без теней, отражений и свечения.",
                    Presets+1=>"Умеренная нагрузка для ноутбуков. Рендер 90%, лёгкие тени и отражения.",
                    Presets+2=>"Полное разрешение, густая трава, лучи и детальные тени. Подходит для большинства игровых ПК.",
                    _=>"Дальние тени, максимальная дальность леса и отражения. Самая высокая нагрузка на видеокарту."
                };
            if(owner.pictureHover==Factory)hint="Вернуть рекомендованные настройки для этого ПК. Размер окна сохранится.";
            if(owner.pictureHover==Discard||owner.pictureHover==Close)hint="Вернуться без сохранения изменений.";
            if(owner.pictureHover==Save)hint="Сохранить настройки на этом ПК. Для смены режима экрана понадобится подтверждение.";
            paper.Box(x+30,y+690,686,71,slab,7);
            paper.Disc(x+55,y+725,12,accent);
            Title(x+42,y+709,26,30,"i",20,dark,1);
            Title(x+81,y+693,617,65,hint,18,soft,0,false,true);
            Button(Factory,x+30,y+777,160,"Сбросить");
            Button(Discard,x+329,y+777,173,"Отмена");
            Button(Save,x+513,y+777,203,"Применить",true);
        }
        void Status(){
            float x=W-355,y=top;
            paper.Box(x,y,323,70,ground,9);
            paper.Bar(x,y+12,4,46,mint);
            string fps=owner.frameRate>0?owner.frameRate+" FPS":"Замер FPS";
            Title(x+17,y+2,138,63,fps,29,mint,0,true);
            int pct=owner.RenderPercent;
            string target=owner.gpu.Temporal?owner.gpu.Active+"  ":owner.picture.adaptive>0?"АВТО  ":"РЕНДЕР  ";
            Title(x+144,y+5,158,29,target+pct+"%",16,paperWhite,2);
            Title(x+133,y+31,169,30,Pixels(owner.InternalPixels(width,height)),16,soft,2);
            if(owner.net!=null)Title(x,y+79,313,36,"Смена продолжается",20,red,2);
            x=W-361;y=H-88;
            paper.Box(x,y,329,56,ground,9);
            paper.Box(x+10,y+11,104,34,owner.pictureHover==View?accent:paperWhite,5);
            Title(x+10,y+10,104,34,"ПРОБЕЛ",16,dark,1);
            Title(x+123,y+1,201,52,"Удержать и скрыть",17,paperWhite,1);
        }
        void Question(){
            paper.Bar(0,0,W,H,new Color32(2,7,9,119));
            paper.Box(cx,cy,526,246,rim,14);
            paper.Box(cx+2,cy+2,522,242,ground,12);
            Title(cx+30,cy+21,469,57,"ОСТАВИТЬ РЕЖИМ?",36,paperWhite,0,true);
            Title(cx+30,cy+83,465,40,"Возврат к прежнему режиму через "+owner.SecondsLeft+" с",19,soft);
            paper.Bar(cx+30,cy+130,466,5,lined);
            paper.Bar(cx+30,cy+130,466f*owner.SecondsLeft/DisplaySeconds,5,accent);
            Button(Undo,cx+30,cy+165,216,"Вернуть");
            Button(Keep,cx+258,cy+165,238,"Сохранить",true);
        }
        public void Draw(){
            used=0;paper.Begin();
            if(owner.Confirming)Question();
            else{Frame();Contents();Status();}
            for(int i=used;i<captions.Count;i++)captions[i].gameObject.SetActive(false);
            paper.Finish();
        }
    }
}
