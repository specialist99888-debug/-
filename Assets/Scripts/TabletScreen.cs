using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Op=Contract.ActionId;
using P=UnityEngine.Vector2;
using V=UnityEngine.Vector3;

internal sealed partial class TabletScreen
{
    internal enum Page { Debt, Shop, Log, Goods, Order, Flight, Map, Stories, Instruments }
    readonly FieldTablet model;
    readonly Camera eye;
    readonly RectTransform surface;
    readonly TabletInk ink,mapInk;
    readonly RawImage photo;
    readonly Texture2D portrait;
    readonly Font impact,body;
    readonly List<Text> labels=new(56);
    readonly List<Area> areas=new(24);
    static readonly Color32 Cream=C(0xffe6ad),Bright=C(0xfff0cc),Fire=C(0xff771d),Hot=C(0xffaa34),
        Coal=C(0x242522),Dark=C(0x161b1c),Black=C(0x13181a),Soot=C(0x313431),Pewter=C(0x565749),
        Line=C(0x777362),Muted=C(0xc9be9e),Cool=C(0x81edc2),Red=C(0xff8365),Beige=C(0xd0b57c);
    public Page page{get;private set;}
    public int shelf{get;private set;}
    P cursor;
    Contract c;
    Contract.Crew p;
    int slot,used,over;
    float refreshAt,confirmUntil;
    Op confirm;
    struct Area{public Rect rect;public int code;}
    const int Prev=11,Next=12,Close=13,Submit=32;
    static Color32 C(int hex)=>new((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
    static RectTransform RectPart(Transform parent,string label){
        var r=(RectTransform)new GameObject(label,typeof(RectTransform)).transform;
        r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new P(0,1);
        r.sizeDelta=new P(FieldTablet.Width,FieldTablet.Height);r.anchoredPosition=P.zero;
        return r;
    }
    static TabletInk Layer(Transform parent){
        var l=RectPart(parent,"Шелкография").gameObject.AddComponent<TabletInk>();l.raycastTarget=false;return l;
    }
    public TabletScreen(Camera camera){
        model=new FieldTablet(camera);eye=camera;
        surface=RectPart(model.root,"Экран");surface.pivot=new P(.5f,.5f);
        surface.localScale=V.one*.001f;surface.localPosition=FieldTablet.Point(0,-8,-14);
        var cv=surface.gameObject.AddComponent<Canvas>();cv.renderMode=RenderMode.WorldSpace;cv.worldCamera=camera;
        cv.sortingOrder=12;
        ink=Layer(surface);
        photo=RectPart(surface,"Снимок").gameObject.AddComponent<RawImage>();photo.raycastTarget=false;
        mapInk=Layer(surface);
        portrait=Resources.Load<Texture2D>("MiraFlight");
        impact=Font.CreateDynamicFontFromOSFont(new[]{"Impact","Arial Black","Arial"},55);
        body=Font.CreateDynamicFontFromOSFont(new[]{"Segoe UI","Arial"},32);
        cursor=P.one*(-1000);
    }
    public void Open(Page start,int aisle=0){
        focused=-1;page=start;shelf=aisle;refreshAt=0;confirm=Op.None;areas.Clear();over=-1;
    }
    int focused=-1;
    public void Focus(int index){
        if(page!=Page.Shop||index<0||index>=Contract.Goods.Length)return;
        focused=index;shelf=index/Contract.Rows;refreshAt=0;
    }
    void Label(float x,float y,float w,float h,string title,int size,Color32 col,int align=0,bool head=false){
        if(used==labels.Count){
            var rect=RectPart(surface,"Строка "+used);
            var text=rect.gameObject.AddComponent<Text>();
            text.supportRichText=false;text.raycastTarget=false;text.resizeTextForBestFit=true;
            text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Truncate;
            text.resizeTextMinSize=17;
            labels.Add(text);
        }
        var a=labels[used++];if(!a.gameObject.activeSelf)a.gameObject.SetActive(true);
        var rt=a.rectTransform;
        const float k=2;
        rt.localScale=V.one/k;rt.anchoredPosition=new P(x,-y);rt.sizeDelta=new P(w*k,h*k);
        a.font=head?impact:body;a.fontStyle=head?FontStyle.Normal:FontStyle.Bold;
        a.alignment=align==1?TextAnchor.MiddleCenter:align==2?TextAnchor.MiddleRight:TextAnchor.MiddleLeft;
        a.fontSize=(int)(size*k);a.resizeTextMaxSize=(int)(size*k);
        a.color=col;a.text=title;
    }
    void Photo(Texture tex,float x,float y,float w,float h){
        photo.gameObject.SetActive(true);photo.texture=tex;
        if(tex==portrait){
            ink.Tile(x,y,w,h,7,Soot);
            photo.uvRect=new Rect(.134f,.65f,.73f,.34f);
        }else photo.uvRect=new Rect(0,0,1,1);
        photo.rectTransform.anchoredPosition=new P(x,-y);
        photo.rectTransform.sizeDelta=new P(w,h);
    }
    int Hit(P at){
        for(int i=areas.Count-1;i>=0;i--)if(areas[i].rect.Contains(at))return areas[i].code;
        return -1;
    }
    bool Touch(float x,float y,float w,float h,int code,bool allow=true){
        if(!allow)return false;
        areas.Add(new Area{code=code,rect=new Rect(x,y,w,h)});
        return areas[^1].rect.Contains(cursor);
    }
    public P PixelToScreen(P at)=>RectTransformUtility.WorldToScreenPoint(eye,surface.TransformPoint(
        new V(at.x-FieldTablet.Width/2,FieldTablet.Height/2-at.y,0)));
    public int Pointer(P screen,bool tap){
        if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(surface,screen,eye,out var pos))return -1;
        cursor=new P(pos.x+FieldTablet.Width/2,FieldTablet.Height/2-pos.y);
        int hit=Hit(cursor);
        if(over!=hit||tap){refreshAt=0;over=hit;}
        return tap?hit:-1;
    }
    public bool CanLeave(int code)=>code==Close;
    public void Scroll(int direction){
        if(page!=Page.Shop)return;
        focused=-1;shelf=(shelf+direction+Contract.Aisles.Length)%Contract.Aisles.Length;refreshAt=0;
    }
    public Op Press(int code){
        if(code<0)return Op.None;
        refreshAt=0;
        if(code>=Submit){
            var op=(Op)(code-Submit);
            if((op==Op.Renew||op==Op.Evacuate||op==Op.Launch&&c.Landed||op==Op.RestAtCamp&&!c.RestReady(slot))&&(confirm!=op||Time.unscaledTime>confirmUntil)){
                confirm=op;confirmUntil=Time.unscaledTime+3;return Op.None;
            }
            confirm=Op.None;return op;
        }
        confirm=Op.None;
        if(code==Prev||code==Next)Scroll(code==Prev?-1:1);
        else if(code<= (int)Page.Instruments){
            focused=-1;page=(Page)code;if(page==Page.Shop)shelf=c!=null&&c.AtCounter(p)?3:0;
        }
        return Op.None;
    }
    static int Act(Op op)=>Submit+(int)op;
    void Chip(float x,float y,float w,float h,string text,int code,bool active=false,bool ready=true,int size=20){
        bool hover=Touch(x,y,w,h,code,ready);
        ink.Tile(x,y+3,w,h,6,Black);
        ink.Tile(x,y,w,h,6,hover?Bright:active?Fire:ready?Pewter:Soot);
        Label(x+5,y-1,w-10,h,text,size,hover||active?Dark:ready?Cream:Muted,1,true);
    }
    static readonly int[] hills={97,85,90,87,91,92,88,81,76,88,98};
    void Header(){
        // Printed wordmark above the recessed glass.
        for(int j=0;j<3;j++)ink.Tree(62+j*13,-20,22+(1-Mathf.Abs(j))*10,Cream);
        Label(113,-48,153,29,"PINE & PANIC",23,Cream,0,true);
        ink.Tile(0,0,536,662,12,C(0x272d2c));
        for(int i=0;i<13;i++)ink.Tree(43+i*37,659,91+(i*53%119),C(0x202827));
        for(int i=0;i<5;i++)ink.Tree(44+i*111,658,87+(i*83%127),C(0x1e2524));
        ink.Quad(new(6,98),new(297,3),new(468,3),new(2,168),new Color32(255,235,195,9));
        string title=page==Page.Flight?c.Assessing?"ИТОГИ":c.Planning?"МАРШРУТ":"РЕЙС  17":page==Page.Shop&&shelf>=3?"БОРТ  17":"СМЕНА "+c.ShiftNumber.ToString("00");
        Label(27,5,334,84,title,62,Cream,0,true);
        ink.Tree(388,79,43,Beige);ink.Tree(418,81,65,Cream);ink.Tree(447,81,34,Beige);
        int[] h=hills;
        for(int j=0;j<10;j++)ink.Quad(new(15+50*j,h[j]),new(65+50*j,h[j+1]),new(65+50*j,100),new(15+50*j,100),j<8?C(0xb64920):C(0xd25724));
        bool cross=Touch(474,14,48,54,Close);
        ink.Tile(479,21,36,36,5,cross?Fire:Soot);
        ink.Line(new(489,31),new(505,47),3,cross?Dark:Cream);
        ink.Line(new(505,31),new(489,47),3,cross?Dark:Cream);
        int selected=page==Page.Shop?1:page==Page.Log||page==Page.Map||page==Page.Stories||page==Page.Instruments?2:0;
        for(int j=0;j<3;j++){
            float x=17+j*165;
            bool active=selected==j,hover=Touch(x+3,111,164,58,j);
            ink.Tile(x,active?105:112,160,active?67:60,6,hover?Bright:active?Fire:Cream,14);
            Label(x+13,active?105:113,148,58,j==0?"КВОТА":j==1?"МАГАЗИН":"ЖУРНАЛ",active?34:27,Dark,1,true);
        }
    }
    public void Render(bool visible,float t,float dt,Contract game,int worker,Texture map,string notice){
        model.Show(visible,t,dt);
        if(!visible)return;
        if(t<refreshAt&&dt>0&&game==c)return;
        refreshAt=t+.12f;
        c=game;slot=worker;p=c.crew[worker];
        used=0;ink.Begin();mapInk.Begin();areas.Clear();photo.gameObject.SetActive(false);
        Header();
        switch(page){
            case Page.Debt:Debt();break;
            case Page.Shop:Shop();break;
            case Page.Order:Order();break;
            case Page.Flight:Flight();break;
            case Page.Goods:Pack();break;
            default:Journal(map);break;
        }
        if(page==Page.Shop){
            Chip(17,565,244,44,"РЮКЗАК   "+p.cargo+" / "+p.Capacity,(int)Page.Goods);
            Chip(270,565,248,44,c.Landed?"ВЫЛЕТ   /   "+Timer():"ДОСТАВКА",(int)Page.Flight,c.Landed);
        }else if(page==Page.Debt||page==Page.Order||page==Page.Goods||page==Page.Flight){
            Chip(17,566,160,43,"ГРУЗ   "+p.cargo+" / "+p.Capacity,(int)Page.Goods,page==Page.Goods);
            Chip(185,566,160,43,c.CanClaim?"ЗАБРАТЬ ПРЕМИЮ":"ЗАКАЗ",(int)Page.Order,page==Page.Order||c.CanClaim);
            Chip(353,566,165,43,c.Landed?"РЕЙС   "+Timer():c.Planning?"МАРШРУТ":c.Assessing?"ИТОГИ":"РЕЙС  17",(int)Page.Flight,page==Page.Flight||c.Landed);
        }
        string status=notice!=""?notice:"TAB   /   Закрыть     "+(c.Airborne?c.AreaTitle:c.Landed?"До отлёта   "+Timer():c.night?"Ночь    "+Timer():"До темноты   "+Timer());
        ink.Tile(16,621,502,31,5,Dark);
        Label(21,621,492,30,status,16,notice!=""?Cool:Muted,1);
        ink.Finish();mapInk.Finish();
        for(int i=used;i<labels.Count;i++)if(labels[i].gameObject.activeSelf)labels[i].gameObject.SetActive(false);
    }
    string Timer(){
        int t=Mathf.Max(0,Mathf.CeilToInt((c.state==Contract.Result.Evacuation?Contract.Boarding:c.night?Contract.Length:Contract.Dusk)-c.time));
        return t/60+":"+(t%60).ToString("00");
    }
}
