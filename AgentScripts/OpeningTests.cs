using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

public static class OpeningTests {
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying)throw new InvalidOperationException("Run in hidden Play mode");
        var game=UnityEngine.Object.FindFirstObjectByType<Shift>();
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        var type=typeof(Shift);
        object Get(string name)=>type.GetField(name,flags).GetValue(game);
        void Set(string name,object value){
            if(name=="mode"){type.GetProperty(name,flags).SetValue(game,Enum.Parse(typeof(Shift.ScreenMode),value.ToString()));return;}
            var field=type.GetField(name,flags);
            field.SetValue(game,field.FieldType.IsEnum?Enum.Parse(field.FieldType,value.ToString()):value);
        }
        object Do(string name,params object[] args)=>type.GetMethod(name,flags).Invoke(game,args);
        void Select(string name)=>Do("UseChoice",Enum.Parse(type.GetNestedType("Choice",BindingFlags.NonPublic),name));
        int checks=0;
        void Require(bool good,string message){
            if(!good)throw new Exception(message);
            checks++;
        }
        Do("Home","");
        var title=Resources.Load<Texture2D>("PineTitle");
        Require(title&&title.width>640,"missing title");
        var badge=Resources.Load<Texture2D>("NightWatch");
        Require(badge!=null,"missing badge");
        var sizes=new[]{(1024,768),(1280,720),(1366,768),(1920,1080),(2560,1080),(3840,2160),(3840,1080)};
        foreach(var (w,h) in sizes){
            for(int stage=0;stage<7;stage++){
                bool intro=stage==0,normal=stage>=1&&stage<=3,waiting=stage==6;
                bool rejoin=stage==3;
                int tier=stage>=2?17:0;
                Set("opening",intro?.715f:5.1f);
                Set("question",stage==4?"Replace":stage==5?"Quit":"None");
                Set("mode",waiting?"Waiting":"Title");
                Set("error",rejoin?"Не удалось войти в бригаду. Попробуйте снова.":"");
                Do("PaintWatch",w,h,tier,rejoin?82f:0f);
                float width=Convert.ToSingle(Get("W")),height=Convert.ToSingle(Get("H"));
                int count=(int)Get("linkCount");
                var seats=(Array)Get("links");
                var names=new HashSet<string>();
                var boxes=new List<Rect>();
                for(int i=0;i<count;i++){
                    var seat=seats.GetValue(i);
                    var name=seat.GetType().GetField("key").GetValue(seat).ToString();
                    var box=(Rect)seat.GetType().GetField("rect").GetValue(seat);
                    Require(names.Add(name),"repeated "+name);
                    Require(box.x>=0&&box.y>=0&&box.xMax<=width&&box.yMax<=height,"clipped "+name);
                    Require(box.width>=43&&box.height>=43,"hit area "+name);
                    Require(!boxes.Exists(b=>b.Overlaps(box)),name+" overlaps another action");
                    Require(Do("FindChoice",box.center).ToString()==name,"cannot select "+name);
                    boxes.Add(box);
                }
                Require(names.Contains("Watch")==normal&&names.Contains("Skip")==intro,"opening skip/film");
                Require(names.Contains("Rejoin")==rejoin&&names.Contains("Resume")== (tier>0&&normal),"context");
                Require(names.Contains("Cancel")==waiting&&names.Contains("Confirm")== (stage==4||stage==5),"dialog");
                if(normal)Require(names.IsSupersetOf(new[]{"Crew","Solo","Picture","Guide","Exit","Window","Volume"}),"base actions");
                var overlay=Get("overlay");
                var labels=(List<Text>)overlay.GetType().GetField("labels").GetValue(overlay);
                bool welcome=false;
                foreach(var field in labels){
                    if(!field.gameObject.activeSelf)continue;
                    var rect=field.rectTransform;
                    float left=rect.anchoredPosition.x,top=-rect.anchoredPosition.y;
                    Vector2 wh=rect.sizeDelta;
                    Require(left>=-.1f&&top>=-.1f&&left+wh.x<=width+.1f&&top+wh.y<=height+.1f,"outside "+field.text);
                    if(field.text=="ДОБРО ПОЖАЛОВАТЬ НА БОРТ!"){
                        welcome=true;
                        Require(field.preferredWidth<=wh.x+1,"welcome width "+field.preferredWidth+" / "+wh.x+" at "+w);
                    }
                    Require(!field.text.Contains("ДОБРО НА БОРТ"),"incomplete greeting");
                }
                Require(welcome==normal,"film title visibility");
            }
        }
        Do("Home","");
        Set("opening",5f);
        object slot=Get("soloSlot");
        Select("Exit");Require(Get("question").ToString()=="Quit","quit prompt");
        Select("Back");Require(Get("question").ToString()=="None","quit cancel");
        Set("question","Replace");Select("Back");
        Require(slot==Get("soloSlot")&&game.mode.ToString()=="Title","save retained");
        Select("Guide");Require(game.mode.ToString()=="Guide","guide");
        Do("Home","");
        Set("soloSlot",null);
        try{
            Select("Solo");
            Require(game.game!=null&&game.game.Planning&&game.game.Airborne,"start at chart");
        }finally{
            Set("soloSlot",slot);
            Do("Home","");
        }
        return "PASS "+checks+" opening checks, 49 layouts, click targets and first departure";
    }
}
