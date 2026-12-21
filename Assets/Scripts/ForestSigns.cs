using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using Cell=UnityEngine.Vector2Int;
using static District;

public sealed partial class ResinField
{
    // Pure scenery outside the playable carriageway. All generators read the
    // same seed. These don't take up harvest IDs or create network objects.
    readonly struct Warning
    {
        public readonly V spot,face;
        public readonly int style;
        public Warning(V at,V normal,int kind){spot=at;face=normal;style=kind;}
    }
    readonly Dictionary<Cell,List<Warning>> warnings=new();

    void IndexWarnings()
    {
        rng=new System.Random(3516);
        for(int i=3;i<Roads.Count;i+=rng.Next(4,7)){
            var segment=Roads[i];
            var tangent=(segment.b-segment.a).normalized;
            var side=Vector2.Perpendicular(tangent)*(rng.Next(2)==0?1:-1);
            var position=segment.b+side*(segment.width+.65f);
            V p=Ground(new V(position.x,0,position.y));
            if(Clearing(p)||Pool(p)>=0||Road(p)<.29f||Site(p,37)>=0)continue;
            var cell=CellAt(p);
            if(points.TryGetValue(cell,out var ids)&&ids.Exists(k=>(nodes[k].p-p).sqrMagnitude<2.1f))continue;
            if(!warnings.TryGetValue(cell,out var list))warnings[cell]=list=new List<Warning>();
            if(list.Exists(w=>(w.spot-p).sqrMagnitude<16*16))continue;
            list.Add(new Warning(p,new V(-side.x,0,-side.y),i==3?0:rng.Next(6)));
        }
    }
    bool NearWarning(Cell q,V p){
        if(warnings.TryGetValue(q,out var list))foreach(var w in list)
            if((p-w.spot).sqrMagnitude<1.6f)return true;
        return false;
    }

    void Warnings(Cell q,Geo g)
    {
        if(!warnings.TryGetValue(q,out var list))return;
        rng=new System.Random(Seed(q)+671);
        foreach(var w in list){
            V p=w.spot,f=w.face,r=V.Cross(up,f);
            var rot=Quaternion.LookRotation(f);
            V At(float x,float y,float z)=>p+r*x+up*y+f*z;
            switch(w.style){
                case 0:{
                    // A helmet left on an abandoned picket, hanging by its chin strap.
                    g.Bar(p-up*.32f,At(-.1f,2.3f,0),.146f,.136f,"604131");
                    g.Bar(At(-.48f,1.98f,0),At(.82f,2.08f,0),.104f,.128f,"78513a");
                    g.Bar(At(-.08f,1.38f,0),At(.36f,2.01f,0),.08f,.1f,"4e382f");
                    V knot=At(.61f,2.1f,0),cap=At(.61f,1.46f,0);
                    g.Bar(knot,cap-r*.17f,.024f,.025f,"27212a");
                    g.Bar(knot,cap+r*.17f,.024f,.025f,"27212a");
                    g.Ball(cap,new V(.218f,.21f,.226f),"e49520",8,5,rot);
                    g.Box(cap-up*.08f+f*.039f,new V(.501f,.066f,.546f),"e9a428",rot);
                    g.Box(cap-up*.123f,new V(.376f,.034f,.398f),"29222a",rot);
                    g.Box(cap+up*.038f+f*.222f,new V(.133f,.103f,.04f),"423232",rot);
                    g.Box(cap+up*.038f+f*.245f,new V(.073f,.062f,.017f),"edcf94",rot);
                    g.Bar(At(.52f,2.11f,0),At(.68f,2.11f,0),.14f,.12f,"922920");
                    break;
                }
                case 1:{
                    // The wire runs back into the forest, not across the path.
                    V pole=At(.31f,4.61f,-.27f);
                    g.Rod(p-up*.49f,pole,.17f,.104f,"4a3431",7);
                    V beam=pole-up*.42f;
                    g.Bar(beam-f*.96f,beam+f*.96f,.134f,.17f,"6e4937");
                    for(int sign=-1;sign<=1;sign+=2){
                        V insulator=beam+f*sign*.78f;
                        g.Rod(insulator,insulator+up*.23f,.096f,.082f,"829499",6);
                        V root=insulator+up*.194f;
                        V end=sign==1?root+r*.49f-up*2.15f:Ground(p+r*4.7f-f*2.1f);
                        V a=root;
                        for(int k=1;k<=7;k++){
                            float t=k/7f;
                            V b=V.Lerp(root,end,t)-up*(t*(1-t)*2.65f)+r*Mathf.Sin(t*3.14f)*.39f;
                            g.Bar(a,b,.032f,.037f,"201d25");
                            a=b;
                        }
                        if(sign==1)for(int j=0;j<3;j++)
                            g.Bar(end,end+Dir(j*2.09f)*.074f-up*.14f,.015f,.014f,"cc8341");
                    }
                    break;
                }
                case 2:{
                    // Three fresh gashes in the red closure board.
                    for(int j=-1;j<=1;j+=2)g.Bar(At(j*.56f,-.39f,0),At(j*.56f,1.68f,0),.13f,.13f,"5c392e");
                    for(int j=0;j<3;j++)
                        g.Box(At(0,1.01f+j*.212f,.12f),new V(1.59f,.202f,.126f),j==1?"99412a":"7e3326",rot);
                    for(int j=-1;j<=1;j++){
                        V bottom=At(j*.19f-.17f,.93f,.191f);
                        V tip=At(j*.19f+.18f,1.52f,.191f);
                        g.Tri(bottom-r*.042f,tip+r*.061f,tip-r*.043f,"241a1c");
                        g.Tri(bottom-r*.086f,bottom-r*.042f,tip-r*.043f,"eeb371");
                    }
                    BloodTrail(g,p+f,r,f);
                    break;
                }
                case 3:{
                    // Amber arrows at infrequent intervals indicate the direction of camp.
                    float side=V.Dot(r,p)>0?-1:1;
                    g.Bar(p-up*.41f,p+up*2.21f,.18f,.18f,"5c4033");
                    g.Box(At(0,1.72f,.151f),new V(1.4f,.546f,.139f),"302d2a",rot);
                    g.Box(At(0,1.72f,.229f),new V(1.31f,.463f,.033f),"593a28",rot);
                    g.Box(At(-side*.087f,1.72f,.254f),new V(.78f,.103f,.024f),"fdbb49",rot);
                    for(int j=-1;j<=1;j+=2)
                        g.Bar(At(.136f*side,1.72f+.19f*j,.257f),At(.45f*side,1.72f,.257f),.085f,.078f,"fdbb49");
                    g.Box(At(0,.82f,0),new V(.193f,.17f,.193f),"bf5926",rot);
                    break;
                }
                case 4:{
                    // Torn, once-taut survey tape.
                    for(int sign=-1;sign<=1;sign+=2){
                        V a=Ground(p+r*sign);
                        V b=a+up*1.41f+r*sign*.16f;
                        g.Bar(a-up*.25f,b,.089f,.089f,"6f4939");
                        V end=b-up*.17f;
                        for(int k=0;k<8;k++){
                            V next=end-r*sign*.119f-up*(.01f+.014f*k);
                            g.Quad(end,end-up*.122f,next-up*.122f,next,k%2==0?"d1b582":"ab321d");
                            end=next;
                        }
                        g.Tri(end,end-up*.122f,end+r*.066f-up*.41f,"b83f23");
                    }
                    BloodTrail(g,p,r,f);
                    break;
                }
                default:{
                    // Three-toed prints lead off the road and disappear in the brush.
                    for(int j=0;j<5;j++){
                        var a=Ground(p+r*((j%2==0?.23f:-.23f)+.37f*j)+f*(3.74f-.88f*j));
                        g.Ball(a,new V(.18f,.014f,.19f),"352623",7,2,rot);
                        for(int k=-1;k<=1;k++){
                            V toe=Ground(a-f*.224f+r*k*.135f);
                            g.Ball(toe,new V(.053f,.015f,.076f),"35272a",5,2,rot);
                        }
                    }
                    break;
                }
            }
        }
    }

    void BloodTrail(Geo g,V p,V across,V along)
    {
        for(int j=0;j<22;j++){
            float s=R(.021f,.118f)*(1-j*.029f);
            var a=Ground(p+along*R(.12f,1.23f)+across*R(-.12f,j*.15f));
            var color=j%3==0?"641d18":"441b21";
            g.Ball(a,new V(s,.012f,s*.79f),color,6,2);
        }
    }
}
