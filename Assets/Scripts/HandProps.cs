using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static ShiftArt;

// Small items share the same dimensions and detailing in the first person and on a teammate.
internal static class HandProps
{
    internal enum Item { Battery,Boards,Parcel,Firewood,Gauze,Card,Radio,Flare,Count }
    const string Dark="25212b",Paint="e89a2b",Metal="5b5760",Trim="8c817b",Light="!fcba51";
    static readonly V X=V.right,Y=V.up,Z=V.forward;
    internal const float BoardScale=5.8f;
    internal static void Bundle(Geo g,V centre,float scale){
        for(int i=0;i<5;i++){
            V p=centre+(i-2)*.133f*scale*Y;
            g.Box(p,new V(3.55f,.12f,.59f)*scale,i%2==0?"dba85f":"ab763d");
            for(int j=0;j<7;j++){
                V a=p+new V(-1.68f+Mathf.Repeat(j*.288f+i*.41f,2.52f),-.045f+.014f*j,-.296f)*scale;
                g.Tri(a,a+X*.69f*scale,a+Y*.018f*scale,"986135");
            }
            g.Box(p+Y*.057f*scale,new V(3.55f,.008f,.591f)*scale,"e6a862");
        }
        for(int i=-1;i<=1;i+=2){
            V middle=centre+X*(.94f*i*scale);
            g.Box(middle,new V(.134f,.675f,.614f)*scale,Leather);
            g.Box(middle-Z*.315f*scale,new V(.151f,.112f,.035f)*scale,Trim);
            g.Box(middle-Z*.336f*scale,new V(.085f,.046f,.012f)*scale,Metal);
        }
    }
    internal static Transform Create(Transform parent,Item id)
    {
        var g=new Geo();
        switch(id){
            case Item.Battery:
                Press(g,V.zero,new V(.431f,.208f,.24f),.018f,Dark,Metal);
                Press(g,Y*.09f,new V(.442f,.052f,.257f),.01f,Paint,"fdc45b");
                Press(g,-Z*.122f,new V(.255f,.094f,.012f),.005f,Metal,Trim);
                g.Box(new V(.042f,0,-.131f),new V(.135f,.055f,.012f),Ink);
                for(int i=0;i<5;i++)g.Box(new V(-.008f+i*.025f,0,-.139f),new V(.018f,.035f,.007f),i==4?Dark:"!aadc45");
                g.Tri(new V(-.104f,-.027f,-.131f),new V(-.078f,.032f,-.131f),new V(-.05f,-.027f,-.131f),Safety);
                g.Bar(new V(-.073f,.018f,-.132f),new V(-.083f,-.01f,-.132f),.006f,.009f,Ink);
                for(int k=-1;k<=1;k+=2){
                    V post=new V(.158f*k,.11f,.039f);
                    g.Rod(post,post+Y*.044f,.022f,.016f,k<0?"b53925":Trim,9);
                    g.Rod(post+Y*.04f,post+Y*.048f,.011f,.011f,Bolt,6);
                    g.Box(X*k*.152f-Y*.015f,new V(.026f,.179f,.25f),Ink);
                    g.Box(X*k*.087f+Y*.143f,new V(.024f,.063f,.027f),Metal);
                    for(int i=0;i<5;i++)g.Box(X*k*.215f-Z*(.086f-i*.04f),new V(.013f,.166f,.015f),Metal);
                }
                g.Bar(new V(-.095f,.166f,0),new V(.095f,.166f,0),.026f,.032f,Leather);
                break;
            case Item.Boards:
                Bundle(g,V.zero,1/BoardScale);
                break;
            case Item.Parcel:
                Press(g,V.zero,new V(.412f,.24f,.306f),.023f,"95623a","d6a955");
                for(int k=-1;k<=1;k+=2)g.Box(X*.168f*k,new V(.039f,.249f,.317f),Metal);
                g.Box(-Z*.157f,new V(.219f,.105f,.014f),Tape);
                for(int i=-1;i<=1;i++)g.Box(new V(i*.042f,0,-.166f),new V(.023f,.071f,.01f),Ink,Q.Euler(0,0,-19));
                g.Box(Y*.118f,new V(.397f,.014f,.062f),Leather);break;
            case Item.Firewood:
                for(int i=0;i<3;i++){
                    V p=new V(0,i==2?.048f:-.035f,i==0?-.066f:i==1?.066f:0);
                    g.Rod(p-X*.214f,p+X*.215f,.065f,.067f,i==0?"68402e":"75432b",9);
                    g.Rod(p-X*.22f,p-X*.211f,.058f,.058f,"d59654",9);
                    g.Rod(p+X*.211f,p+X*.22f,.054f,.055f,"cc904b",9);
                }
                for(int i=-1;i<=1;i+=2)g.Rod(X*i*.119f,X*i*.108f,.136f,.136f,"b49465",11);
                break;
            case Item.Gauze:
                g.Rod(-X*.051f,X*.051f,.059f,.059f,Tape,13);
                g.Rod(-X*.015f,X*.015f,.061f,.061f,"b33227",13);
                for(int i=-1;i<=1;i+=2)g.Rod(X*.05f*i,X*.053f*i,.026f,.026f,Leather,11);
                break;
            case Item.Card:
                Press(g,V.zero,new V(.148f,.093f,.008f),.003f,Tape);
                g.Box(Y*.032f-Z*.005f,new V(.143f,.015f,.003f),Rust);
                for(int i=0;i<12;i++)
                    g.Box(new V(i*.006f-.007f,-.007f,-.005f),new V(i%3==0?.003f:.001f,.041f,.002f),Ink);
                g.Box(-X*.046f-Z*.005f,new V(.029f,.034f,.003f),Paint);
                break;
            case Item.Radio:
                Press(g,V.zero,new V(.14f,.249f,.078f),.015f,Ink,Metal);
                g.Box(new V(0,.039f,-.044f),new V(.11f,.075f,.014f),Dark);
                for(int i=0;i<5;i++){
                    g.Box(new V(-.036f+i*.018f,.024f+.004f*i,-.053f),new V(.01f,.018f+.008f*i,.006f),Light);
                    g.Box(new V(0,-.023f-.012f*i,-.041f),new V(.09f,.007f,.008f),Metal);
                }
                g.Box(new V(-.047f,.09f,-.04f),new V(.014f,.011f,.006f),"!5dff9d");
                g.Box(new V(.072f,.028f,0),new V(.013f,.056f,.032f),Safety);
                g.Rod(new V(-.043f,.117f,0),new V(-.043f,.345f,0),.009f,.006f,Metal,7);
                g.Rod(new V(.035f,.103f,0),new V(.035f,.166f,0),.019f,.019f,Metal,8);
                break;
            case Item.Flare:
                g.Rod(-Y*.121f,Y*.106f,.027f,.027f,"db3721",9);
                g.Rod(Y*.083f,Y*.138f,.028f,.026f,Tape,9);
                g.Rod(Y*.128f,Y*.151f,.03f,.03f,"!ff8b38",9);
                g.Rod(Y*.02f,Y*.063f,.028f,.028f,Ink,9);
                break;
        }
        var result=g.Make(parent,"Carry "+id);
        result.gameObject.SetActive(false);return result;
    }
}
