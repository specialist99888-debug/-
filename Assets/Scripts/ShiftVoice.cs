using UnityEngine;

public sealed partial class Shift
{
    void VoiceButton(float x,float y,float width,float height){
        if(Btn(x,y,width,height,"Голосовой чат",false,voice?.Enabled==true?"V    /    C":"Микр. выкл.",voice!=null))voiceMenu=true;
    }
    void VoiceMenu(){
        float x=(W-1020)/2,y=(H-754)/2;
        Shade(x,y,1020,754);x+=43;
        Brand(x,y+30);
        Label(x,y+65,880,66,"ГОЛОСА БРИГАДЫ",48,Snow,0,true);
        Label(x,y+139,935,34,"V    Говорить рядом   /   до 30 м                    C    Рация   /   вся бригада",21,Gold);
        Label(x,y+177,936,32,"Удерживайте клавишу в игре или в лобби. В лобби вас слышит вся бригада.",18,Dim);
        RectFill(x+492,y+235,2,380,new Color(.3f,.28f,.3f));
        Label(x,y+226,462,30,"ВАШ МИКРОФОН",16,Gold);
        if(Btn(x,y+262,459,48,voice.Enabled?"Выключить микрофон":"Включить по клавише",voice.Enabled))
            voice.Enable(!voice.Enabled);
        if(Btn(x,y+325,459,45,voice.Device,false,"Сменить",voice.Enabled&&!voice.Selecting))voice.SelectDevice();
        Label(x,y+397,462,30,"ПОДРАЖАТЕЛЬ",16,Gold);
        if(Btn(x,y+433,459,46,"Повторять мои фразы",voice.CanRepeat,voice.CanRepeat?"Да":"Нет",voice.Enabled||voice.CanRepeat))
            voice.PermitEcho(!voice.CanRepeat);
        Label(x,y+492,462,96,"Монстр может выманить вас голосом напарника.\nДо 3,2 с вашей речи останется в памяти ведущего\nна 45 с. При отключении повтора фраза стирается.",17,Dim);
        Label(x+525,y+226,410,30,"ГРОМКОСТЬ БРИГАДЫ    /    "+Mathf.RoundToInt(voice.Mix*100)+"%",16,Gold);
        voice.Mix=GUI.HorizontalSlider(new Rect(x+525,y+274,405,23),voice.Mix,0,1);
        int row=0;
        for(int i=0;i<N;i++){
            var p=game.crew[i];if(i==local||p==null)continue;
            float yy=y+312+56*row++;
            if(Btn(x+525,yy,406,44,p.name,false,voice.Muted(i)?"Заглушён":"Слышу"))voice.Mute(i);
        }
        if(row==0)Label(x+525,y+324,406,42,"Ожидание напарников",18,Dim);
        else Label(x+525,y+595,408,30,"Нажмите на имя, чтобы отключить звук.",16,Dim);
        if(!string.IsNullOrEmpty(voice.Problem))Label(x,y+595,467,42,voice.Problem,18,Coral);
        if(Btn(x,y+650,319,56,"Готово",true,"ESC"))voiceMenu=false;
        Label(x+356,y+650,575,56,"Микрофон и повторы нужно разрешать для каждой сессии.",17,Dim);
    }
    void VoiceMeter(float x,float y,int slot){
        Color c=voice.Radio(slot)?Gold:Teal;
        for(int j=0;j<5;j++){
            float amp=j switch{1=>13,2=>18,3=>10,_=>6};
            float h=3+amp*Mathf.Clamp01(voice.Level(slot)*1.5f);
            RectFill(x+j*7,y+9-h*.5f,4,h,c,2);
        }
    }
    void MicStatus(float y){
        bool active=voice.Capturing,problem=voice.Problem!="";
        if(!active&&!voice.Starting&&!problem&&game.time>19)return;
        float width=problem?425:active?217:258;
        RectFill(27,y,width,37,Panel,5);
        if(problem){Label(38,y,width-22,37,voice.Problem,16,Coral);return;}
        string hint=voice.Starting?"Подключаю микрофон…":active?voice.Radio(local)?"В эфире":"Говорю рядом":voice.Enabled?"V   Рядом       C   Рация":"Esc    Включить микрофон";
        Label(38,y,width-22,37,hint,16,active?Teal:Dim);
        if(active)VoiceMeter(187,y+9,local);
    }
}
