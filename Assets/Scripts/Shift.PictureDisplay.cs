using System.Collections.Generic;
using UnityEngine;

public sealed partial class Shift
{
    const int DisplaySeconds=15;
    int sizeChoice;
    Vector2Int desktopSize,originalSize,originalWindow;
    Vector2Int[] sizesAvailable;
    bool wantFull,wasFull;
    float confirmUntil;
    bool Confirming=>confirmUntil>0;
    static string Pixels(Vector2Int p)=>p.x+" × "+p.y;

    public static Vector2Int[] MonitorSizes(Vector2Int current,Vector2Int desktop){
        var list=new List<Vector2Int>{current};
        Vector2Int[] common={
            new(960,540),new(1024,576),new(1152,648),new(1280,720),new(1280,800),
            new(1366,768),new(1440,810),new(1600,900),new(1680,945),new(1920,1080),
            new(1920,1200),new(2048,1152),new(2560,1080),new(2560,1440),
            new(3200,1800),new(3440,1440),new(3840,2160)
        };
        foreach(var size in common){
            if(size!=WindowSize(size.x,size.y,desktop.x,desktop.y)||list.Contains(size))continue;
            list.Add(size);
        }
        list.Sort((a,b)=>a.x==b.x?a.y.CompareTo(b.y):a.x.CompareTo(b.x));
        return list.ToArray();
    }
    void ReadDisplay(){
        wasFull=wantFull=CanResize&&Screen.fullScreen;
        originalSize=new Vector2Int(Screen.width,Screen.height);
        desktopSize=originalSize;
        if(CanResize){
            var info=Screen.mainWindowDisplayInfo;
            desktopSize=new Vector2Int(info.width>0?info.width:Screen.currentResolution.width,
                info.height>0?info.height:Screen.currentResolution.height);
        }
        originalWindow=wasFull?WindowSize(PlayerPrefs.GetInt(WidthPref,1600),PlayerPrefs.GetInt(HeightPref,900),
            desktopSize.x,desktopSize.y):originalSize;
        sizesAvailable=MonitorSizes(originalWindow,desktopSize);
        sizeChoice=System.Array.IndexOf(sizesAvailable,originalWindow);
    }
    void RequestDisplay(Vector2Int size,bool full){
        if(!CanResize)return;
        Screen.SetResolution(size.x,size.y,full?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
        displayReady=Time.unscaledTime+.55f;ignoreClick=Time.frameCount+3;
    }
    bool PreviewDisplay(){
        if(!CanResize||wantFull==wasFull&&(wantFull||originalWindow==sizesAvailable[sizeChoice]))return false;
        confirmUntil=Time.realtimeSinceStartup+DisplaySeconds;
        RequestDisplay(wantFull?desktopSize:sizesAvailable[sizeChoice],wantFull);
        return true;
    }
    void RevertDisplay(){
        if(!Confirming)return;
        confirmUntil=0;
        RequestDisplay(originalSize,wasFull);
        wantFull=wasFull;sizeChoice=System.Array.IndexOf(sizesAvailable,originalWindow);
    }
    void KeepDisplay(){
        if(!Confirming)return;
        confirmUntil=0;
        if(!CanResize)return;
        var size=wantFull?originalWindow:sizesAvailable[sizeChoice];
        PlayerPrefs.SetInt(WidthPref,size.x);PlayerPrefs.SetInt(HeightPref,size.y);
        PlayerPrefs.SetInt(FullPref,wantFull?1:0);
    }
}
