using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

public static class FieldOverlayTests {
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying)throw new InvalidOperationException("Needs hidden Play mode");
        var shift=UnityEngine.Object.FindFirstObjectByType<Shift>();
        const BindingFlags privateField=BindingFlags.Instance|BindingFlags.NonPublic;
        var draw=typeof(Shift).GetMethod("PaintField",privateField);
        int checks=0;
        void Require(bool good,string message){
            if(!good)throw new Exception(message);
            checks++;
        }
        var kit=Resources.Load<Texture2D>("ForestTools");
        Require(kit&&kit.width==1536&&kit.height==780&&kit.mipmapCount>=5&&kit.filterMode==FilterMode.Trilinear,"invalid art");
        shift.StartContract(0);var c=shift.game;var p=c.crew[0];
        p.p=new Vector3(0,.05f,-8.71f);
        c.time=24;
        for(int i=1;i<6;i++)c.Add(i,"Стажёр"+i);
        var sizes=new[]{(1024,768),(1280,720),(1366,768),(1920,1080),(2560,1080),(3840,2160)};
        foreach(var (w,h) in sizes){
            foreach(int yaw in new[]{0,46,-141,359}){
                typeof(Shift).GetField("yaw",privateField).SetValue(shift,(float)yaw);
                p.hp=yaw==46?14:100;p.tool=yaw==46?6:0;
                draw.Invoke(shift,new object[]{w,h});
                var overlay=typeof(Shift).GetField("overlay",privateField).GetValue(shift);
                var sheet=(PinePaper)overlay.GetType().GetField("ink").GetValue(overlay);
                var labels=(List<Text>)overlay.GetType().GetField("labels").GetValue(overlay);
                Require(sheet&&sheet.mainTexture==kit,"atlas unbound");
                int active=0,keys=0;bool quota=false,direction=false;
                foreach(var label in labels){
                    if(!label.gameObject.activeSelf)continue;
                    string msg=label.text;
                    var r=label.rectTransform;
                    float x=r.anchoredPosition.x,y=-r.anchoredPosition.y;
                    Vector2 box=sheet.rectTransform.sizeDelta;
                    Require(x>=-.12f&&y>=-.12f&&x+r.sizeDelta.x<=box.x+.12f&&y+r.sizeDelta.y<=box.y+.12f,
                        msg+" outside "+w+"x"+h);
                    Require(!msg.Contains("\u00b7")&&!msg.Contains("\u2022")&&!msg.Contains(" . "),"dot separator");
                    if(msg=="КВОТА")quota=true;
                    if(msg==(yaw==46?"СВ":yaw==-141?"ЮЗ":"С"))direction=true;
                    if(y>box.y-77&&msg.Length==1&&"1234567890Y".Contains(msg))keys++;
                    active++;
                }
                Require(active>20&&active<=80&&keys==11,"label pool or belt "+keys);
                Require(direction&&quota,"heading or objective missing "+yaw);
            }
        }
        shift.StartContract(0);
        return "PASS "+checks+" field UI checks, 6 workers, 24 layouts, 4:3 to 21:9, 720p through 2160p";
    }
}
