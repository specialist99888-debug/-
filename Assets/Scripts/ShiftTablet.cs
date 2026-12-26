using UnityEngine;
using Page=TabletScreen.Page;

public sealed partial class Shift
{
    TabletScreen tablet;
    int lastCycle;
    void OpenTablet(Page page,int shelf=0){
        if(!running||me.Dead||!game.live)return;
        if(game.freight.Holds(local)||game.courier==local){Feedback("G    Освободите руки","click");return;}
        tablet??=new TabletScreen(eye);
        tablet.Open(page,shelf);Show(ScreenMode.Tablet);
        if(!Application.isBatchMode){Submit();sound.Play("cloth");}
    }
    void DrawTablet(bool title,float t,float dt){
        if(tablet==null)return;
        bool active=!title&&mode==ScreenMode.Tablet&&game.live&&!me.Dead;
        if(active&&tablet.page==Page.Map&&!survey)survey=MakeSurvey();
        tablet.Render(active,t,dt,game,local,survey,notice>0?toast:"");
    }
    void TabletInput(){
        if(me.Dead||game.freight.Holds(local)||game.courier==local||Input.GetKeyDown(KeyCode.Tab)||Input.GetKeyDown(KeyCode.Escape)){
            Submit();Show(ScreenMode.Play);return;
        }
        float wheel=Input.mouseScrollDelta.y;
        if(wheel!=0)tablet.Scroll(wheel>0?-1:1);
        int hit=tablet.Pointer(Input.mousePosition,Time.frameCount>ignoreClick&&Input.GetMouseButtonDown(0));
        if(hit>=0){
            sound.Play("click");
            if(tablet.CanLeave(hit)){Submit();Show(ScreenMode.Play);return;}
        }
        Submit(tablet.Press(hit));
    }
    void CheckCycle(){
        if(game.cycle==lastCycle)return;
        lastCycle=game.cycle;
        travel.Clear();trigger.Clear();yaw=0;pitch=-3;
        notice=swipe=flare=0;
        if(!game.gathering)Show(ScreenMode.Play);
    }
}
