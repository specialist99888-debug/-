using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class Shift
{
    // A printed survey, intentionally missing the crew's live position and minor tracks.
    Texture2D survey,scope;
    const int Chart=600;
    static Texture2D MakeSurvey()
    {
        var bitmap=new Texture2D(Chart,Chart,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        var pixels=new Color32[Chart*Chart];
        const float unit=2f*District.Limit/Chart;
        var dark=new Color32(24,44,44,255);var light=new Color32(94,111,85,255);
        var contour=new Color32(98,126,102,255);
        for(int y=0;y<Chart;y+=3){
            float west=0;
            for(int x=0;x<Chart;x+=3){
                V p=new V((x-Chart/2)*unit,0,(y-Chart/2)*unit);
                float h=District.Height(p.x,p.z);
                float relief=Mathf.Clamp01(.26f+h*.008f+(h-west)*.043f);
                Color32 color=Color32.Lerp(dark,light,relief);
                if(Mathf.FloorToInt(h/12)!=Mathf.FloorToInt(west/12))color=Color32.Lerp(color,contour,.47f);
                west=h;
                for(int j=0;j<3;j++)for(int i=0;i<3;i++)pixels[(y+j)*Chart+x+i]=color;
            }
        }
        foreach(var basin in District.Lakes){
            for(int y=-Mathf.CeilToInt(basin.rz*1.14f/unit);y<=basin.rz*1.14f/unit;y++)
            for(int x=-Mathf.CeilToInt(basin.rx*1.14f/unit);x<=basin.rx*1.14f/unit;x++){
                var p=basin.origin+new V(x*unit,0,y*unit);
                float r=basin.Radius(p.x,p.z);if(r>1)continue;
                int u=Chart/2+Mathf.RoundToInt(p.x/unit),v=Chart/2+Mathf.RoundToInt(p.z/unit);
                if(u<0||u>=Chart||v<0||v>=Chart)continue;
                pixels[v*Chart+u]=basin.bog?(Mathf.Abs(x+y)%6<2?new Color32(122,143,89,255):new Color32(70,102,76,255)):
                    Color32.Lerp(new Color32(20,54,76,255),new Color32(54,130,148,255),r*r);
            }
        }
        foreach(var trail in District.Roads){
            if(trail.width<1.6f)continue;
            for(int i=0;i<=4;i++){
                var p=Vector2.Lerp(trail.a,trail.b,i*.25f)/unit;
                int u=Chart/2+Mathf.RoundToInt(p.x),v=Chart/2+Mathf.RoundToInt(p.y);
                if(u<=0||u>=Chart-1||v<=0||v>=Chart-1)continue;
                var color=trail.width>=2?new Color32(237,199,137,255):new Color32(155,146,118,255);
                pixels[v*Chart+u]=color;
                if(trail.width>=2)pixels[(v+1)*Chart+u]=pixels[v*Chart+u+1]=color;
            }
        }
        for(int i=0;i<pixels.Length;i++)
            if((i%Chart)%50==0||(i/Chart)%50==0)pixels[i]=Color32.Lerp(pixels[i],new Color32(204,214,178,255),.17f);
        bitmap.SetPixels32(pixels);bitmap.Apply(false,true);return bitmap;
    }
    void Sight()
    {
        if(!scope){
            const int size=384;
            scope=new Texture2D(size,size,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var px=new Color32[size*size];
            for(int i=0;i<px.Length;i++){
                float r=new Vector2(i%size+.5f-size*.5f,i/size+.5f-size*.5f).magnitude/(size*.5f);
                float edge=.26f*Mathf.InverseLerp(.69f,.95f,r)+.74f*Mathf.InverseLerp(.951f,.961f,r);
                px[i]=new Color32(5,6,9,(byte)(255*edge));
            }
            scope.SetPixels32(px);scope.Apply(false,true);
        }
        float sizeView=Mathf.Min(H,W),x=(W-sizeView)*.5f,y=(H-sizeView)*.5f;
        Color outside=new Color32(5,6,9,255);
        RectFill(0,0,x+1,H,outside);RectFill(W-x-1,0,x+1,H,outside);
        RectFill(0,0,W,y,outside);RectFill(0,H-y,W,y,outside);
        GUI.DrawTexture(new Rect(x,y,sizeView,sizeView),scope);
    }
    void Journal()
    {
        if(!survey)survey=MakeSurvey();
        float left=(W-1200)/2,top=(H-800)/2,x=left+30,y=top+98;
        Shade(left,top,1200,800);
        Label(x,top+15,630,56,"ЛЕСНИЧЕСТВО   /   17",38,Snow,0,true);
        Label(x,top+61,606,28,"СЕВЕР   ↑     КЛЕТКА   200 М     СХЕМА ОСНОВНЫХ ТРОП",15,Dim);
        RectFill(x-2,y-2,Chart+4,Chart+4,Dim,2);
        GUI.DrawTexture(new Rect(x,y,Chart,Chart),survey);
        for(int i=-1;i<District.Sites.Length;i++){
            V place=i<0?V.zero:District.Sites[i];
            float dx=x+Chart*.5f+place.x*Chart/(2*District.Limit),dy=y+Chart*.5f-place.z*Chart/(2*District.Limit);
            Color tint=i<0?Gold:game.stations[i]==2?Green:Snow;
            RectFill(dx-18,dy-18,36,36,Ink,18);RectFill(dx-14,dy-14,28,28,tint,14);
            Label(dx-15,dy-15,30,30,i==-1?"Б":(i+1).ToString(),17,Ink,1);
        }
        bool cache=game.cacheKnown&&!game.cacheTaken;
        if(cache){
            float dx=x+Chart*.5f+game.Cache.x*Chart/(2*District.Limit);
            float dy=y+Chart*.5f-game.Cache.z*Chart/(2*District.Limit);
            RectFill(dx-10,dy-10,20,20,Ink,5);RectFill(dx-7,dy-7,14,14,Teal,3);
            RectFill(dx-3,dy-3,6,6,Ink,2);
        }
        var parcel=game.freight;
        if(parcel.Available){
            V at=Contract.Manifest.DropSite(parcel.day);
            float dx=x+Chart*.5f+at.x*Chart/(2*District.Limit),dy=y+Chart*.5f-at.z*Chart/(2*District.Limit);
            if(parcel.day==1){
                Line(dx,dy,27,2,-123,Coral);dx-=14.7f;dy-=22.6f;
            }
            RectFill(dx-10,dy-10,20,20,Ink,5);RectFill(dx-7,dy-7,14,14,Coral,3);
            RectFill(dx-1,dy-7,2,14,Ink);
            Label(x,y+608,603,32,"Сброс   /   "+parcel.Sector+"     "+parcel.Price+" кр. или припасы",17,Coral);
        }else Label(x,y+608,603,32,parcel.status==Contract.Shipment.Credit?"Ящик опечатан на складе у трапа":"Пломба вскрыта. Припасы на складе",17,Green);
        Label(x,y+642,630,30,"Б   Лагерь     Q   Пеленг базы     Z   Сбор бригады и поиск груза в 140 м",16,Dim);
        Label(x,y+671,604,24,cache?CacheReading():me.callDelay>0?"Рация   /   Повтор через "+Mathf.CeilToInt(me.callDelay)+" с":"Сигнал стоит 4% заряда. Напарники видят место вызова 8 секунд.",15,Teal);
        float right=x+632;
        Label(right,top+18,505,40,"ПРЕМИАЛЬНЫЕ ОБЪЕКТЫ     "+game.Completed+" / 6",23,game.Completed==6?Green:Gold);
        Label(right,top+59,519,31,"Каждый объект приносит 200 кр. в кассу бригады.",17,Snow);
        for(int i=0;i<6;i++){
            int state=game.stations[i];
            float sy=y+i*67;
            Color tint=state==2?Green:Gold;
            RectFill(right,sy,508,62,Panel,6);
            Label(right+12,sy+1,388,30,(i+1)+"     "+District.Names[i],19,Snow);
            Label(right+389,sy+1,103,30,state==2?"ГОТОВО":state+" / 2",16,tint,2);
            string job=state==2?"":Contract.HasWorkshop(i)?SiteTitle(i):Contract.Jobs[i,state];
            Label(right+38,sy+29,465,29,state==2?Contract.Benefits[i]:Contract.HasWorkshop(i)?job:job+"   /   "+Contract.Benefits[i],15,state==2?Green:Dim);
        }
        float vy=y+418;
        Label(right,vy,505,34,"РЮКЗАК    "+me.cargo+" / "+me.Capacity+"     "+me.haul+" кр.",20,Gold);
        for(int i=0;i<5;i++){
            int k=ResinField.Tool[i];float sy=vy+40+33*i;
            Label(right+5,sy,190,30,ResinField.Names[i]+"    × "+me.load[i],17,Snow);
            Label(right+202,sy,220,30,"["+ (k+1)+"]   "+ResinField.Gear[k],17,me.tool==k?Gold:Dim);
            Label(right+412,sy,90,30,game.Price(i)+" кр.",17,Teal,2);
        }
        Label(right,vy+213,513,31,"J    Записи бригады         M    Закрыть схему",16,Dim);
    }
}
