using System.IO;
using UnityEngine;
using UnityEngine.Video;

public sealed partial class Shift {
    const string TrainingFilm="Briefing.mp4";
    VideoPlayer projector;
    AudioSource booth;
    bool filming,filmPaused;
    float filmStart,showControls;
    Vector2 filmCursor;

    void PlayBriefing(){
        string file=Path.Combine(Application.streamingAssetsPath,TrainingFilm);
        if(!File.Exists(file)){
            error="Не найден фильм. Управление доступно в разделе «Как играть».";return;
        }
        if(!projector){
            var box=Piece("Кинобудка").gameObject;
            projector=box.AddComponent<VideoPlayer>();projector.playOnAwake=false;
            projector.isLooping=false;projector.renderMode=VideoRenderMode.APIOnly;
            projector.waitForFirstFrame=true;projector.skipOnDrop=true;
            projector.source=VideoSource.Url;
            if(Application.isBatchMode||PineAudio.Silent){
                projector.audioOutputMode=VideoAudioOutputMode.None;
                projector.controlledAudioTrackCount=0;
            }
            else{
                booth=box.AddComponent<AudioSource>();booth.playOnAwake=false;booth.spatialBlend=0;
                projector.audioOutputMode=VideoAudioOutputMode.AudioSource;
                projector.controlledAudioTrackCount=1;
                projector.SetTargetAudioSource(0,booth);
            }
            projector.errorReceived+=(v,why)=>{
                if(!filming)return;
                Debug.LogWarning("Не удалось воспроизвести инструктаж. "+why);
                StopFilm("Фильм недоступен. Правила есть в разделе «Как играть».");
            };
            projector.prepareCompleted+=v=>{if(filming&&!filmPaused)v.Play();};
            projector.loopPointReached+=v=>StopFilm();
        }
        pressMenu=Choice.None;error="";filmPaused=false;filming=true;filmStart=Time.realtimeSinceStartup;
        showControls=filmStart+2.6f;filmCursor=Input.mousePosition;
        sound.EndTitleSound();sound.MuteScene(true);
        projector.url=file;projector.Prepare();
    }
    void StopFilm(string reason=""){
        if(!filming)return;
        filming=false;filmPaused=false;
        if(projector)projector.Stop();
        sound.MuteScene(false);WatchReset();
        error=reason;ignoreClick=Time.frameCount+2;
    }
    void SetFilmPause(bool pause){
        if(!filming)return;
        filmPaused=pause;
        if(!projector||!projector.isPrepared)return;
        if(pause)projector.Pause();else projector.Play();
    }
    void FilmControl(){
        if(Input.GetKeyDown(KeyCode.Escape)){StopFilm();return;}
        Vector2 cursor=Input.mousePosition;
        if((cursor-filmCursor).sqrMagnitude>4){filmCursor=cursor;showControls=Time.realtimeSinceStartup+2;}
        bool click=Input.GetMouseButtonDown(0);
        if(click&&cursor.x>Screen.width-231*Screen.width/W&&cursor.y>Screen.height-97*Screen.width/W){
            StopFilm();return;
        }
        if(click||Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Return)){
            SetFilmPause(!filmPaused);showControls=Time.realtimeSinceStartup+1.6f;return;
        }
        if(!projector.isPrepared)return;
        int direction=Input.GetKeyDown(KeyCode.LeftArrow)?-1:Input.GetKeyDown(KeyCode.RightArrow)?1:0;
        if(direction!=0&&projector.canSetTime){
            projector.time=Mathf.Clamp((float)projector.time+direction*5,0,Mathf.Max(0,(float)projector.length-.2f));
            showControls=Time.realtimeSinceStartup+2;
        }
    }
    void FilmFrame(){
        float now=Time.realtimeSinceStartup;
        bool active=projector&&projector.isPrepared&&projector.texture;
        if(!active&&!filmPaused&&now>filmStart+12){StopFilm("Фильм не открылся. Правила есть в разделе «Как играть».");return;}
        drawField.Cinema(active?projector.texture:null,W,H);
        if(!active||filmPaused){
            if(active)RectFill(0,0,W,H,new Color32(9,14,24,125));
            Label(0,H/2-51,W,102,filmPaused?"ПАУЗА":"ГОТОВИМ ПОКАЗ",47,linen,1,true);
        }
        if(!active||filmPaused||now<showControls){
            RectFill(W-223,28,185,51,tar,5);Label(W-223,28,185,51,"Закрыть   ESC",18,linen,1);
            if(active){
                float at=(float)projector.time,len=Mathf.Max(1,(float)projector.length);
                RectFill(36,28,592,51,tar,5);
                Label(53,28,541,51,(filmPaused?"Продолжить":"Пауза")+"   ПРОБЕЛ      ←  5 с  →        "+Clock(at)+"  /  "+Clock(len),18,linen);
                RectFill(0,H-6,W,6,tar);RectFill(0,H-6,W*Mathf.Clamp01(at/len),6,oldGold);
            }
        }
    }
}
