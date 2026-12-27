using UnityEngine;

public sealed partial class Shift
{
    const string FullPref="Borderless17",WidthPref="WindowWidth17",HeightPref="WindowHeight17";
    float displayReady;
    // Keep an explicit size rather than the maximised desktop dimensions.
    // Leaving borderless must fit the title bar and taskbar on this display.
    public static Vector2Int WindowSize(int width,int height,int desktopWidth,int desktopHeight){
        int maxW=Mathf.Max(640,desktopWidth-34),maxH=Mathf.Max(360,desktopHeight-96);
        return new Vector2Int(Mathf.Clamp(width,Mathf.Min(960,maxW),maxW),
            Mathf.Clamp(height,Mathf.Min(540,maxH),maxH));
    }
    static bool CanResize=>!Application.isBatchMode&&!Application.isEditor;
    void RestoreDisplay(){
        if(!CanResize||!PlayerPrefs.HasKey(FullPref))return;
        // An explicit player launch option takes priority over the last button press.
        foreach(var arg in System.Environment.GetCommandLineArgs())
            if(arg=="-screen-fullscreen"||arg=="-screen-width"||arg=="-screen-height"||arg=="-popupwindow")return;
        bool full=PlayerPrefs.GetInt(FullPref,0)==1;
        if(full!=Screen.fullScreen)ApplyDisplay(full);
    }
    void ToggleDisplay(){
        if(!CanResize||Time.unscaledTime<displayReady)return;
        bool full=!Screen.fullScreen;
        if(full){
            PlayerPrefs.SetInt(WidthPref,Screen.width);
            PlayerPrefs.SetInt(HeightPref,Screen.height);
        }
        ApplyDisplay(full);
        PlayerPrefs.SetInt(FullPref,full?1:0);PlayerPrefs.Save();
    }
    void ApplyDisplay(bool full){
        var monitor=Screen.mainWindowDisplayInfo;
        int w=monitor.width>0?monitor.width:Screen.currentResolution.width;
        int h=monitor.height>0?monitor.height:Screen.currentResolution.height;
        Vector2Int size=full?new Vector2Int(w,h):WindowSize(PlayerPrefs.GetInt(WidthPref,1600),PlayerPrefs.GetInt(HeightPref,900),w,h);
        Screen.SetResolution(size.x,size.y,full?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
        displayReady=Time.unscaledTime+.55f;ignoreClick=Time.frameCount+3;
    }
    void DisplayButton(float x,float y,float width){
        if(Btn(x,y,width,45,Screen.fullScreen?"В окно":"На весь экран",false,"F11",CanResize))ToggleDisplay();
    }
}
