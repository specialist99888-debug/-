using UnityEngine;

public sealed partial class Shift
{
    PictureBoard board;
    int pictureHover=-1,dragging=-1,shownFPS=-1;
    float nextRepeat;
    int SecondsLeft=>Mathf.Clamp(Mathf.CeilToInt(confirmUntil-Time.realtimeSinceStartup),0,DisplaySeconds);
    int countdown;
    bool peeking;
    int menuWidth=>Screen.width;
    int menuHeight=>Screen.height;

    void OpenPicture(int tab=0){
        if(pictureOpen||voiceMenu||mode!=ScreenMode.Title&&mode!=ScreenMode.Pause)return;
        EnsureFonts();
        board??=new PictureBoard(this,heavy,bold);
        ReadDisplay();
        editPicture=savedPicture.Copy();
        DefineOptions();
        pictureOpen=true;pictureHover=dragging=-1;peeking=false;
        pictureTab=tab;selectedRow=tab==2?1:0;
        board.canvas.gameObject.SetActive(true);
        ApplyPicture(editPicture);
        board.Resize(menuWidth,menuHeight);
        board.Draw();
        ignoreClick=Time.frameCount+1;
    }
    void ClosePicture(bool keep){
        if(!pictureOpen)return;
        if(keep){
            KeepDisplay();
            savedPicture=editPicture.Copy();
            if(CanResize){
                PlayerPrefs.SetString(PictureOptions.Key,JsonUtility.ToJson(savedPicture));
                PlayerPrefs.Save();
            }
        }else RevertDisplay();
        pictureOpen=false;
        board.canvas.gameObject.SetActive(false);
        ApplyPicture(savedPicture);
        editPicture=null;pictureRows=null;dragging=-1;
        ignoreClick=Time.frameCount+2;
    }
    void PickTab(int next){
        pictureTab=(next+pictureRows.Length)%pictureRows.Length;
        selectedRow=0;dragging=-1;
    }
    void PickQuality(int tier){
        editPicture.SetQuality(tier);
        if(tier!=0)editPicture.effects=true;
        ApplyPicture(editPicture);
    }
    void ActivatePicture(int id,Vector2 point){
        if(id==PictureBoard.None)return;
        if(!Application.isBatchMode)sound.Play("click");
        if(Confirming){
            if(id==PictureBoard.Undo)RevertDisplay();
            else if(id==PictureBoard.Keep)ClosePicture(true);
            return;
        }
        if(id==PictureBoard.Discard||id==PictureBoard.Close){ClosePicture(false);return;}
        if(id==PictureBoard.DriverLink){PickTab(4);return;}
        if(id==PictureBoard.Save){
            if(!PreviewDisplay())ClosePicture(true);
            else{dragging=-1;pictureHover=-1;}
        }else if(id==PictureBoard.Factory){
            editPicture=PictureOptions.Default(SystemInfo.graphicsMemorySize);
            wantFull=wasFull;sizeChoice=System.Array.IndexOf(sizesAvailable,originalWindow);
            DefineOptions();ApplyPicture(editPicture);
        }else if(id>=PictureBoard.Rows){
            selectedRow=id-PictureBoard.Rows;
            var row=PageRows[selectedRow];
            if(!row.Available)return;
            if(row.Slider){
                if(point.x>=PictureBoard.SlideX-13&&point.x<=PictureBoard.SlideX+PictureBoard.SlideSpan+13){
                    dragging=selectedRow;DragValue(point.x);
                }
            }else if(row.Change(point.x>=351&&point.x<435?-1:1))ApplyPicture(editPicture);
        }else if(id>=PictureBoard.Tabs)PickTab(id-PictureBoard.Tabs);
        else if(id>=PictureBoard.Presets)PickQuality(id-PictureBoard.Presets);
    }
    bool DragValue(float x){
        if(!PageRows[dragging].Change(0,Mathf.Clamp01((x-PictureBoard.SlideX)/PictureBoard.SlideSpan)))return false;
        ApplyPicture(editPicture);return true;
    }
    void UpdatePictureUI(){
        bool dirty=board.Resize(menuWidth,menuHeight);
        if(Confirming&&Time.realtimeSinceStartup>=confirmUntil){RevertDisplay();dirty=true;}
        if(shownFPS!=frameRate||countdown!=SecondsLeft){dirty=true;shownFPS=frameRate;countdown=SecondsLeft;}
        if(!Application.isFocused){if(dirty)board.Draw();dragging=-1;return;}
        bool Key(KeyCode key)=>Input.GetKeyDown(key);
        if(Key(KeyCode.Escape)){
            if(!Confirming){ClosePicture(false);return;}
            RevertDisplay();dirty=true;
        }
        Vector2 point=board.Local(Input.mousePosition);
        int hit=board.Hit(point);
        bool showScene=!Confirming&&(Input.GetKey(KeyCode.Space)||hit==PictureBoard.View&&Input.GetMouseButton(0)&&dragging<0);
        if(showScene!=peeking){
            peeking=showScene;board.canvas.gameObject.SetActive(!peeking);dirty=true;
        }
        if(peeking){dragging=-1;return;}
        if(hit!=pictureHover){
            dirty=true;pictureHover=hit;
            if(!Confirming&&hit>=PictureBoard.Rows&&dragging<0)selectedRow=hit-PictureBoard.Rows;
        }
        if(!Input.GetMouseButton(0))dragging=-1;
        if(Key(KeyCode.Return)||Key(KeyCode.KeypadEnter)){
            ActivatePicture(Confirming?PictureBoard.Keep:PictureBoard.Save,point);dirty=true;
        }else if(Input.GetMouseButtonDown(0)&&Time.frameCount>ignoreClick){
            ActivatePicture(hit,point);dirty=true;
        }else if(!Confirming){
            if(dragging>=0)dirty|=DragValue(point.x);
            else if(Key(KeyCode.Tab)){
                PickTab(pictureTab+(Input.GetKey(KeyCode.LeftShift)?-1:1));dirty=true;
            }else if(Key(KeyCode.F11)&&CanResize){wantFull=!wantFull;dirty=true;}
            else if(Key(KeyCode.UpArrow)||Key(KeyCode.DownArrow)){
                selectedRow=(selectedRow+PageRows.Length+(Key(KeyCode.UpArrow)?-1:1))%PageRows.Length;dirty=true;
            }else{
                float wheel=hit>=PictureBoard.Rows?Input.mouseScrollDelta.y:0;
                bool left=Input.GetKey(KeyCode.LeftArrow),right=Input.GetKey(KeyCode.RightArrow);
                bool down=Key(KeyCode.LeftArrow)||Key(KeyCode.RightArrow);
                if(wheel!=0||down||(left||right)&&Time.unscaledTime>=nextRepeat){
                    nextRepeat=Time.unscaledTime+(down?.34f:.082f);
                    if(wheel!=0)selectedRow=hit-PictureBoard.Rows;
                    var row=PageRows[selectedRow];
                    if(row.Change(wheel!=0?wheel>0?1:-1:left?-1:1)){ApplyPicture(editPicture);dirty=true;}
                }
            }
        }
        if(dirty&&pictureOpen)board.Draw();
    }
    string paceText;
    int oldRate=-1,oldScale;
    void DisplayRate(){
        int pct=RenderPercent;
        if(oldRate!=frameRate||oldScale!=pct){
            oldRate=frameRate;oldScale=pct;
            paceText=frameRate+" FPS    /    "+pct+"%";
        }
        float x=drawField==null?W*.5f-84:309;
        RectFill(x,H-57,168,34,Ink,5);
        Label(x+2,H-58,164,34,paceText,17,frameRate>=50?Teal:Gold,1);
    }
}
