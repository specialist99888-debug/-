using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using V=UnityEngine.Vector3;
using K=Contract.Tackle;
using Op=Contract.ActionId;

public static class RangerHudTests
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Run(){
        var t=new SiteTrial("Hunter HUD",6);
        var c=t.c;var p=c.crew[0];
        var scene=t.scene;
        int layouts=0;
        var paint=typeof(Shift).GetMethod("PaintField",Hidden);
        object Read(string key)=>typeof(Shift).GetField(key,Hidden).GetValue(scene);
        void Set(string key,object value)=>typeof(Shift).GetField(key,Hidden).SetValue(scene,value);
        void Verify(string wanted,string other=""){
            Set("yaw",p.yaw);Set("pitch",p.pitch);
            t.Draw();
            foreach(var (w,h) in new[]{(1024,768),(1280,720),(1366,768),(1920,1080),(2560,1080),(3840,2160)}){
                paint.Invoke(scene,new object[]{w,h});
                var layer=Read("overlay");
                var labels=(List<Text>)layer.GetType().GetField("labels").GetValue(layer);
                Vector2 box=((PinePaper)layer.GetType().GetField("ink").GetValue(layer)).rectTransform.sizeDelta;
                int count=0;bool found=false,second=other=="";
                var entries=new List<(string,Rect,bool)>();
                foreach(var txt in labels){
                    if(!txt.gameObject.activeSelf)continue;
                    var r=txt.rectTransform;
                    float x=r.anchoredPosition.x,y=-r.anchoredPosition.y;
                    bool interest=txt.text.Contains(wanted)||other!=""&&txt.text.Contains(other);
                    found|=txt.text.Contains(wanted);second|=txt.text.Contains(other);
                    if(interest){
                        count++;
                        t.Check(txt.fontSize>=13&&txt.preferredWidth<=r.sizeDelta.x+1.05f,"readable "+txt.text+" "+txt.fontSize+" "+txt.preferredWidth+"/"+r.sizeDelta.x);
                        t.Check(x>12&&x+r.sizeDelta.x<box.x-12&&y>16&&y+r.sizeDelta.y<box.y-12,"padding "+txt.text);
                    }
                    // Measure actual glyph extents (not the whole label box).
                    float wide=txt.preferredWidth,high=Mathf.Min(txt.preferredHeight,txt.fontSize*1.12f);
                    x+=(r.sizeDelta.x-wide)*(txt.alignment==TextAnchor.MiddleCenter?.5f:txt.alignment==TextAnchor.MiddleRight?1:0);
                    y+=(r.sizeDelta.y-high)*.5f;
                    var rect=new Rect(x,y,wide,high);
                    foreach(var (word,area,target) in entries){
                        if(interest||target)t.Check(!area.Overlaps(rect),"overlap "+word+" "+area+" with "+txt.text+" "+rect);
                    }
                    entries.Add((txt.text,rect,interest));
                }
                t.Check(found&&second&&count>=1,"missing "+wanted+" or "+other);
                layouts++;
            }
        }
        try{
            c.bulletin="Груз ждёт под навесом";c.news=5;c.woods.rage=89;
            c.boards=31;c.steel=40;
            for(int i=1;i<=3;i++){
                var kind=(K)i;
                t.Move(0,new V(4.09f,0,Contract.RackPoint(kind).z),90,15);
                c.breach=1;c.assault=0;
                Verify("ЯРОСТЬ",Contract.TrapUse(kind));
                c.breach=0;c.assault=-1;
                t.Send(0,(Op)((int)Op.FetchBrake+i-1));
                t.Check(c.Pocket(0)==kind,"take "+kind);
                t.Wait(.79f);
                Verify("Вернуть","Колесо");
            }
            c.time=40;
            t.Move(0,new V(4.09f,0,Contract.Recorder.z),90,-12);
            Verify("Голосовать за вызов","Запишите рёв");
            t.Send(0,Op.RecordTape);Verify("Отозвать голос","Голоса  1 / 4");
            t.Check(c.Hands(0).kind==Contract.Gesture.Press&&c.WorkContact(p).HasValue&&
                V.Distance(c.WorkContact(p).Value,Contract.Recorder)<.51f,"finger reaches switch");
            var deck=c.FieldTape;
            deck.Close();deck.live=true;deck.day=1;c.warning=7.6f;
            Verify("К защите дизеля","Колокол вызвал");
            c.warning=0;c.dayVisit=31;c.bossHP=c.bossMax=4800;c.bear=V.forward*38;
            Verify("Подманите","ЗАПИСЬ");
            c.bear=V.forward*14;deck.track=2.7f;deck.lost=2.6f;
            Verify("К посту","ЗАПИСЬ");
            deck.lost=0;c.threat=Contract.Threat.Howl;c.brace=1.5f;
            Verify("В укрытие","ЗАПИСЬ");
            c.threat=Contract.Threat.None;c.brace=0;deck.roar=true;deck.track=15.8f;
            Verify("Рёв записан","ЗАПИСЬ");
            deck.live=false;deck.value=600;deck.track=16;c.dayVisit=0;
            Verify("Забрать запись","Заберите радиокейс");
            deck.Reset();c.bossHP=c.bossMax=0;
            t.Move(0,District.Ground(V.forward*17),0,29);
            p.tool=3;p.longGun=true;p.mag=0;p.rounds=4;
            Verify("УСТАНОВИТЬ","Перезарядить");
            Set("settingTrap",true);
            Verify("Дождитесь конца действия","Отмена");
            t.Wait(.8f);Verify("Поставить","Отмена");
            var blue=(TrapArt[])Read("blueprint");
            t.Check(blue[2].root.gameObject.activeSelf,"preview live");
            t.Send(0,Op.SetTrap);t.Draw();
            var active=(TrapArt[])Read("installed");
            t.Check(!blue[2].root.gameObject.activeSelf&&active[0].root.gameObject.activeSelf,"one device visible at transfer");
            V last=active[0].root.position;
            for(int i=0;i<20;i++){
                t.Tick(1);t.Draw();V here=active[0].root.position;
                t.Check((here-last).magnitude<.375f,"jump in animation");last=here;
            }
            t.Check((last-c.woods.devices[0].point).magnitude<.001f,"flat on ground");
            t.Wait(1.05f);Verify("Завести","Забрать с собой");
            t.Send(0,Op.TakeTrap);t.Wait(.74f);t.Draw();
            t.Check(!active[0].root.gameObject.activeSelf,"packed model hidden");
            c.woods.ready=false;t.Draw();
            t.Check(!((Structures.RangerArt)Read("ranger")).root.gameObject.activeSelf,"hidden on old world");
            return "PASS "+t.checks+" HUD and rig checks, "+layouts+" layouts. Real six-person scene and physical arming.";
        }finally{Set("settingTrap",false);t.Begin(1);}
    }
}
