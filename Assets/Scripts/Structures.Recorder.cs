using UnityEngine;
using V3=UnityEngine.Vector3;

public static partial class Structures
{
    public sealed partial class RangerArt
    {
        static readonly V3 TapeDeck=new V3(1.187f,2.067f,.01f);
#if !PINE_WORKER
        readonly Transform[] spindles=new Transform[2], statusLamps=new Transform[3];
        Transform vu,rocker;
#endif
        const string Trim="e3c48e",Case="aa5225",Keys="3b3432",Lead="ded0ac";

        static void RecorderPanel(Geo g){
            var p=TapeDeck;
            void Shell(float z,float w,float h,float d,string colour){
                g.Box(p+Z*z,V(w,h,d),colour);
            }
            Shell(.211f,1.138f,.752f,.298f,Dark);
            Shell(.133f,1.181f,.785f,.219f,Case);
            Shell(.041f,1.094f,.736f,.067f,Brass);
            Shell(.008f,1.049f,.68f,.033f,Rubber);
            for(int s=-1;s<=1;s+=2){
                for(int q=-1;q<=1;q+=2){
                    V3 corner=p+V(s*.527f,q*.326f,-.004f);
                    g.Box(corner,V(.088f,.094f,.064f),Iron);
                    g.Rod(corner,corner-Z*.047f,.023f,.023f,Trim,6);
                }
                V3 pin=p+V(s*.311f,-.076f,-.065f);
                g.Rod(pin+Z*.069f,pin,.039f,.039f,SteelColour,9);
                g.Rod(pin,pin-Z*.019f,.024f,.024f,Ink,6);
                // Continuous exposed tape wraps the capstans and pickup.
                var bend=p+V(s*.224f,.066f,-.055f);
                g.Bar(bend+X*(s*.136f),pin-X*(s*.032f),.018f,.024f,"795338");
                g.Bar(pin-X*(s*.032f),p+V(s*.063f,-.095f,-.055f),.018f,.025f,"d79a58");
                g.Box(p+V(s*.228f,.103f,-.01f),V(.319f,.288f,.026f),Keys);
            }
            g.Box(p+V(0,-.093f,-.042f),V(.181f,.064f,.079f),Iron);
            g.Box(p+V(0,-.106f,-.083f),V(.126f,.029f,.012f),SteelColour);
            // Analogue level gauge and its cast guard.
            g.Box(p+V(-.293f,-.229f,-.031f),V(.354f,.144f,.059f),Iron);
            g.Box(p+V(-.293f,-.228f,-.063f),V(.302f,.096f,.017f),Lead);
            for(int i=-4;i<=4;i++)g.Box(p+V(-.293f+i*.031f,-.191f,-.074f),
                V(.012f,i%2==0?.032f:.021f,.005f),i>=3?Case:Ink,Rz(-5*i));
            for(int i=0;i<3;i++){
                V3 socket=p+V(.126f*i-.018f,-.229f,-.005f);
                g.Rod(socket,socket-Z*.044f,.054f,.054f,Iron,10);
                g.Rod(socket-Z*.044f,socket-Z*.052f,.041f,.041f,i==0?Teal:i==1?Case:"754123",10);
            }
            g.Box(p+V(.384f,-.224f,-.031f),V(.145f,.159f,.049f),Brass);
            g.Box(p+V(.384f,-.224f,-.063f),V(.113f,.139f,.032f),Keys);
            g.Box(p+V(0,.407f,.061f),V(.812f,.138f,.087f),Iron);
            Label(g,p+V(0,.411f,.007f),X,"НА ЖИВЦА",.078f,Trim);
            for(int i=-2;i<=2;i++)
                g.Box(p+V(i*.038f,.201f,-.015f),V(.012f,.106f,.021f),Iron);
            // The supply cable exits the case at the top and runs underneath the eave.
            var plug=p+V(.479f,.416f,.148f);
            g.Rod(plug-Y*.062f,plug+Y*.046f,.042f,.037f,Iron);
            g.Rod(plug+Y*.039f,plug+Y*.171f,.021f,.02f,Rubber);
            g.Bar(plug+Y*.171f,V(.463f,2.654f,.164f),.037f,.041f,Rubber);
            g.Rod(V(.463f,2.654f,.164f),V(.342f,2.831f,.168f),.021f,.021f,Rubber);
        }
#if !PINE_WORKER
        void BuildRecorder(){
            for(int i=0;i<2;i++){
                var g=new Geo();
                // Three lobes and three windows cut out of each flange.
                void Disc(float z,float r,string colour,int count=18){
                    g.Rod(Z*(z+.014f),Z*z,r,r,colour,count);
                }
                Disc(.008f,.189f,Lead);Disc(-.008f,.173f,"4e312b");Disc(-.021f,.147f,Trim);
                for(int k=0;k<3;k++){
                    var rot=Rz(120*k+18);
                    var centre=rot*V(0,.092f,0);
                    g.Rod(centre-Z*.02f,centre-Z*.032f,.046f,.047f,Ink,9);
                    g.Box(rot*V(0,.159f,-.023f),V(.038f,.024f,.019f),Case,rot);
                    g.Box(rot*V(0,-.089f,-.027f),V(.037f,.097f,.015f),SteelColour,rot);
                }
                Disc(-.041f,.062f,Brass,9);Disc(-.049f,.038f,Rubber,8);Disc(-.057f,.019f,Trim,6);
                spindles[i]=Place(g,root,"Катушка "+(i+1),TapeDeck+V((2*i-1)*.233f,.111f,-.067f));
            }
            for(int i=0;i<3;i++){
                var lamp=new Geo();
                lamp.Rod(V3.zero,-Z*.022f,.04f,.039f,i==0?"!52e8a4":i==1?"!ffba38":"!ff3825",10);
                statusLamps[i]=Place(lamp,root,"Лампа записи",TapeDeck+V(i*.126f-.018f,-.229f,-.059f));
            }
            var needle=new Geo();
            needle.Tri(V(-.011f,0,0),V(0,.093f,0),V(.011f,0,0),Red);
            needle.Rod(V3.zero,-Z*.021f,.015f,.015f,Copper);
            vu=Place(needle,root,"Уровень сигнала",TapeDeck+V(-.293f,-.276f,-.081f));
            var key=new Geo();
            key.Box(V3.zero,V(.096f,.122f,.049f),Red);
            key.Box(V(0,.026f,-.028f),V(.066f,.019f,.013f),Trim);
            rocker=Place(key,root,"Вызов",TapeDeck+V(.384f,-.224f,-.088f));
        }

        void ShowRecorder(Contract c,float time){
            var reel=c?.FieldTape;
            bool live=reel!=null&&reel.live;
            float age=live&&c.TrailHunt?Contract.RecordingWindow-c.dayVisit:0;
            bool signal=live&&c.HeardAtPost&&reel.lost<=0;
            bool voice=signal&&c.threat==Contract.Threat.Howl;
            float spin=(reel?.track??0)*233;
            spindles[0].localRotation=Rz(37+spin);
            spindles[1].localRotation=Rz(-18+spin*1.263f);
            float gain=signal?(voice?.82f:.36f)+.104f*Mathf.Sin(21*age)+.079f*Mathf.Sin(41*age):0;
            vu.localRotation=Rz(53-gain*100);
            float push=0;
            if(c!=null)foreach(var p in c.crew){
                if(p==null||p.actionTime<=0||p.action!=Contract.Gesture.Press||!c.AtRecorder(p))continue;
                push=Mathf.Max(push,Mathf.Sin(Mathf.PI*p.actionTime/Contract.GestureDuration(p.action)));
            }
            rocker.localRotation=Rx(live?19:-19+38*push);
            for(int i=0;i<3;i++){
                bool lit=reel!=null&&(i==0?reel.value>0||live&&reel.roar:
                    i==1?reel.ballot>0&&Mathf.Sin(time*12)>0||signal:live&&(signal||Mathf.Sin(time*7.7f)>0));
                if(statusLamps[i].gameObject.activeSelf!=lit)statusLamps[i].gameObject.SetActive(lit);
            }
        }
#endif
    }
}
