using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

public static class RelayHudTests
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Run(){
        var t=new SiteTrial("Relay HUD",6);
        var c=t.c;var p=c.crew[0];
        var paint=typeof(Shift).GetMethod("PaintField",Hidden);
        var overlay=typeof(Shift).GetField("overlay",Hidden);
        c.drawers=8;c.instructions=8;c.stations[3]=2;
        int layouts=0;
        void Verify(string detail,bool pairs=false){
            foreach(var (w,h) in new[]{(1024,768),(1280,720),(1366,768),(1920,1080),(2560,1080),(3840,2160)}){
                paint.Invoke(t.scene,new object[]{w,h});
                var layer=overlay.GetValue(t.scene);
                var labels=(List<Text>)layer.GetType().GetField("labels").GetValue(layer);
                Vector2 box=((PinePaper)layer.GetType().GetField("ink").GetValue(layer)).rectTransform.sizeDelta;
                int count=0;bool found=false;
                foreach(var txt in labels){
                    if(!txt.gameObject.activeSelf)continue;
                    var r=txt.rectTransform;
                    float x=r.anchoredPosition.x,y=-r.anchoredPosition.y;
                    if(txt.text.Contains(detail))found=true;
                    if(x<350&&y>box.y-345&&y<box.y-172){
                        if(txt.text=="1"||txt.text=="2")count++;
                        t.Check(txt.fontSize>=14&&txt.preferredWidth<=r.sizeDelta.x+1.05f,"readable "+txt.text+" "+txt.fontSize+" "+txt.preferredWidth+"/"+r.sizeDelta.x);
                        t.Check(x>20&&x+r.sizeDelta.x<353&&y+r.sizeDelta.y<box.y-176,"no overlap "+txt.text);
                    }
                }
                t.Check(found&&(!pairs||count==10),"missing "+detail+" "+count);
                layouts++;
            }
        }
        t.Move(0,Contract.RelayDesk-Vector3.forward*1.72f,0,12);
        Verify("КАНАЛ",true);
        t.Check(c.HeardCode(p,out var source)==c.Wave(c.band.dial)&&source.y>Contract.RelayDesk.y+1,"operator receives the dial");
        p.yaw=180;t.Check(c.HeardCode(p,out _)==0,"turn away for silence");p.yaw=0;
        c.band.jam=4.7f;Verify("ЧУЖОЙ ПОЗЫВНОЙ");
        t.Check(c.HeardCode(p,out _)==0,"no pips in jam");
        c.band.jam=0;c.band.left=70;Verify("Дайте пеленг");
        for(int i=0;i<3;i++){
            t.Move(0,Contract.RelayPost(i)-Vector3.forward*1.72f,0,13);
            Verify("МАЯК",true);
            t.Check(c.HeardCode(p,out _)==c.PostCode(i),"local post pip");
        }
        t.Move(0,Contract.Mast+new Vector3(1,0,-12));
        Verify("Достать детектор");p.tool=Contract.Finder;
        Verify("Ищите пик сигнала");
        c.band.fix=3;Verify("Маяк   /");
        for(int j=0;j<7;j++){
            c.time=(j+.06f)/2.2f;
            t.Check(c.LitBeat(c.CallCode,j)==(j<5),"five lights then rest");
            c.time=(j+.47f)/2.2f;
            t.Check(c.LitBeat(c.CallCode,j)==(j<5&&Contract.LongBeat(c.CallCode,j)),"long and short");
        }
        c.stations[4]=2;c.stations[5]=2;
        t.Move(0,Contract.Still-Vector3.forward*1.72f,0,12);
        c.culture.running=true;Verify("КРИОСТАТ");
        c.culture.running=false;c.culture.trip=2.4f;Verify("АВАРИЙНЫЙ СБРОС");
        c.culture.trip=0;c.culture.stage=3;Verify("ПРОБА ГОТОВА");
        t.Move(0,Contract.Selector-Vector3.forward*1.62f,0,12);
        Verify("КАНАЛ 03");
        c.sluice.drain=c.sluice.committed=true;c.sluice.start=4;Verify("ОТКАЧКА");
        c.sluice.start=0;c.sluice.left=9;Verify("ДО ПОДЪЁМА ВОДЫ");
        t.Move(0,c.LockBase-Vector3.forward*1.93f,0,23);
        Verify("ЗАСОВЫ");
        c.sluice.looted=true;c.sluice.left=4;Verify("СКОРО СБРОС");
        c.sluice.left=0;c.sluice.flood=3;Verify("СБРОС ВОДЫ");
        t.Begin(1);
        return "PASS "+t.checks+" checks, "+layouts+" layouts. Silent comparison of light, HUD and pip commands.";
    }
}
