using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

// Batch mode has no visible IMGUI surface. Measure the actual player fonts,
// tab coordinates and the production fit function without creating any window.
public static class MenuTests
{
    public static string Run()
    {
        if(!Application.isBatchMode)throw new Exception("Use hidden editor");
        var font=Font.CreateDynamicFontFromOSFont(new[]{"Segoe UI","Arial"},26);
        var impact=Font.CreateDynamicFontFromOSFont(new[]{"Impact","Arial Black","Arial"},52);
        int n=0,min=99;
        var style=new GUIStyle(){font=font,fontStyle=FontStyle.Bold,richText=false,wordWrap=false};
        var fit=typeof(Shift).GetMethod("FitLabel",BindingFlags.NonPublic|BindingFlags.Static);
        void Check(string title,float width,int size,float height,bool banner=false,int lowerBound=14){
            style.font=banner?impact:font;
            style.fontSize=size;
            style.fontStyle=banner?FontStyle.Normal:FontStyle.Bold;
            fit.Invoke(null,new object[]{style,title,width});
            Vector2 dim=style.CalcSize(new GUIContent(title));
            if(dim.x>width+1||dim.y>height+5||style.fontSize<lowerBound)
                throw new Exception($"Label {n} '{title}' {dim.x:F1}x{dim.y:F1} at {style.fontSize}px, available {width}x{height}");
            n++;min=Math.Min(min,style.fontSize);
        }
        try{
            foreach(string path in Directory.GetFiles("Assets/Scripts","*.cs")){
                string code=File.ReadAllText(path);
                if(code.IndexOfAny(new[]{(char)0x2022,(char)0x00b7,(char)0x2219,(char)0x22c5,(char)0x25cf,(char)0x25e6,(char)0x2027})>=0)
                    throw new Exception("Found a dot separator in "+path);
            }
            string online=File.ReadAllText("Assets/Scripts/ShiftOnline.cs");
            int count=0,end=-9;
            foreach(Match m in Regex.Matches(online,"Tab\\(\\d,(\\d+),(\\d+),\"([^\"]+)\"")){
                int start=int.Parse(m.Groups[1].Value),width=int.Parse(m.Groups[2].Value);
                if(start-end<8||start+width>730)throw new Exception("Connection tabs overlap");
                Check(m.Groups[3].Value,width-34,20,50,false,18);
                end=start+width;count++;
            }
            if(count!=4||end!=730)throw new Exception("Expected four connection tabs");
            foreach(Match m in Regex.Matches(online,"Label\\(x,y\\+\\d+,(\\d+),(\\d+),\"([^\"]+)\",(\\d+),([^;]+)\\);"))
                Check(m.Groups[3].Value,int.Parse(m.Groups[1].Value),int.Parse(m.Groups[4].Value),int.Parse(m.Groups[2].Value),m.Groups[5].Value.Contains("true"));
            foreach(string s in new[]{"Создать комнату","Подключиться","Создать бригаду"})Check(s,301,25,60);
            foreach(string s in new[]{"Скопировать код комнаты","Возвращаем связь с сервисом…","Скопировать приглашение","Подключение к ретранслятору…"})Check(s,406,20,48);
            Check("Вставить",108,20,50);
            Check("5000 мс",95,17,39);
            Check("ВЕДУЩИЙ",139,16,41);
            Check("Скопировать для Radmin",230,20,50);
            Check("Подключены через ретранслятор",440,19,48);
            Check("В лагере    /    E  В квоту    R  Вскрыть",355,16,31);
            Check("Прямой UDP недоступен. Попробуйте Radmin или ретранслятор.",780,20,54);
            Check("Код BR17 открывает интернет-комнату. Для LAN нужен адрес с кодом.",730,18,32);
            Check("Доступ по приглашению     FishNet    /    "+Application.version+"     Все участники на одной версии",730,16,29);
            Check("На весь экран",141,20,45);
            Check("Скримеры",121,20,45);
            Check("Перезарядка / сеть базы",245,17,30);
            Check("Пеленг / зов бригады",245,17,30);
            foreach(var screen in new[]{new Vector2Int(1280,720),new Vector2Int(1920,1080),new Vector2Int(3440,1440)}){
                var fitSize=Shift.WindowSize(5000,3500,screen.x,screen.y);
                if(fitSize.x>screen.x-30||fitSize.y>screen.y-80||fitSize.x<960||fitSize.y<540)
                    throw new Exception("Restored window does not fit "+screen);
            }
            if(Shift.WindowSize(1600,900,1920,1080)!=new Vector2Int(1600,900))
                throw new Exception("Window restore changed saved size");
            if(n<30)throw new Exception("Menu schema changed");
            return $"PASS {n} text boxes, {count} tabs, smallest tested font {min}px, player {Application.version}";
        }finally{
            UnityEngine.Object.DestroyImmediate(font);
            if(impact)UnityEngine.Object.DestroyImmediate(impact);
        }
    }
}
