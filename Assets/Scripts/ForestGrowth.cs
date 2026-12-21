using UnityEngine;
using V=UnityEngine.Vector3;
using Cell=UnityEngine.Vector2Int;
using static District;

public sealed partial class ResinField
{
    // Prefabricated sprays are baked into the nearby cell meshes. No per-plant
    // objects, colliders, frame updates, or draw calls.
    readonly Geo[,] sprays=new Geo[7,4];
    readonly Geo[] ferns=new Geo[7],snags=new Geo[3];
    readonly Geo reeds=new(),lilies=new(),caps=new();
    readonly Geo[] brambles=new Geo[7];
    static readonly string[,] grasses={
        {"556436","86823f","4c6639","9f9e54"},
        {"8b6533","ac7830","84632e","c59951"},
        {"574746","725037","603932","9c7048"},
        {"405850","556c4c","385047","678057"},
        {"73512e","886b36","946036","ae8939"},
        {"485938","60783d","526930","869a52"},
        {"3f543f","496650","607c5f","659a74"}
    };

    void SeedUnderstory()
    {
        for(int biome=0;biome<7;biome++){
            for(int j=0;j<4;j++){
                var g=sprays[biome,j]=new Geo();
                for(int k=0;k<8;k++){
                    var d=Dir(k*2.39f);
                    var t=Dir(k*2.39f+1.57f);
                    V root=d*R(.01f,.22f)-up*.105f;
                    string color=grasses[biome,(j+k/2)%4];
                    V tip=root+d*R(.11f,.56f)+up*R(.36f,.81f);
                    if(j%2==0){
                        V elbow=V.Lerp(root,tip,.6f)+up*.14f+t*R(-.12f,.12f);
                        g.Quad(root,elbow-t*.083f,tip,elbow+t*.083f,color);
                    }else g.Tri(root-t*.054f,tip,root+t*.064f,color);
                }
                if(j==3){
                    V v=up*.83f+V.right*.12f;
                    g.Quad(V.zero,V.forward*.014f,v+V.forward*.014f,v,grasses[biome,1]);
                    g.Tri(v-up*.19f,v+up*.16f+V.right*.043f,v+V.right*.056f,biome==6?"8ad8bf":"bc985f");
                }
            }
            Geo bush=ferns[biome]=new Geo();
            for(int j=0;j<6;j++){
                V d=Dir(j*2.39f),side=Dir(j*2.39f+1.57f);
                V elbow=d*R(.31f,.55f)+up*R(.32f,.62f);
                V end=elbow+d*.45f-up*.18f;
                bush.Quad(-up*.073f,elbow-side*.067f,end,elbow+side*.067f,grasses[biome,0]);
                for(int n=0;n<3;n++){
                    V origin=n==0?elbow*.63f:V.Lerp(elbow,end,(n-1)*.43f);
                    V outer=origin+d*.23f+up*(.13f-.047f*n);
                    V spread=side*(.21f-.038f*n);
                    bush.Tri(origin,outer-spread,outer,grasses[biome,n]);
                    bush.Tri(origin,outer+spread,outer,grasses[biome,n+1]);
                }
            }
        }
        // Sparse clusters of berry canes and nettles. Keep the track itself clear.
        for(int biome=0;biome<7;biome++){
            var thorn=brambles[biome]=new Geo();
            for(int j=0;j<7;j++){
                V dir=Dir(j*2.39f),side=Dir(j*2.39f+1.57f);
                V foot=dir*.13f-up*.095f;
                V tip=up*R(.31f,1.24f)+dir*R(.31f,.83f);
                thorn.Tri(foot-side*.016f,tip,foot+side*.014f,"594431");
                thorn.Frond(foot+up*.19f,tip+up*.129f,(side+up*(j%2==0?.58f:-.28f))*.416f,grasses[biome,j%4],true);
                thorn.Frond(V.Lerp(foot,tip,.45f),tip+side*.321f,up*.215f,grasses[biome,(j+1)%4],true);
                if(j%3==0){
                    V o=V.Lerp(foot,tip,.81f);
                    for(int i=0;i<3;i++)thorn.Ball(o+Dir(i*2.1f)*.032f-up*(.012f*i),V.one*.038f,i==0?"b62623":"822724",4,2);
                }
            }
        }
        // Fallen wood and conspicuous shelf fungi in moist areas.
        for(int i=0;i<snags.Length;i++){
            var stump=snags[i]=new Geo();
            float h=.49f+.13f*i;
            V a=up*h;
            stump.Rod(-up*.41f,a,.42f,.31f,Pick(bark),7);
            stump.Rod(a,a+up*.016f,.28f,.258f,"a37d52",7);
            stump.Rod(a+up*.016f,a+up*.021f,.139f,.139f,"7a503c",6);
            for(int j=0;j<3;j++){
                V basePoint=Dir(j*2.39f)*.35f+up*R(.19f,h);
                stump.Ball(basePoint,new V(.153f,.054f,.149f),"be753b",5,2);
            }
        }
        for(int j=0;j<3;j++){
            V a=Dir(j*2.39f)*.18f,b=a+up*R(.128f,.29f);
            caps.Rod(a-up*.12f,b,.021f,.035f,"cfb786",3);
            caps.Rod(b,b+up*.064f,.122f,.026f,j==0?"ca4b29":"af3723",6);
        }
        for(int j=0;j<8;j++){
            V d=Dir(j*2.39f);
            V a=d*.19f-up*.098f;
            V b=a+up*R(.89f,1.58f)+d*R(.1f,.42f);
            V side=Dir(j*2.39f+1.57f)*.043f;
            reeds.Tri(a-side,b,a+side,Pick(leaf));
            if(j%3==0)reeds.Rod(b-up*.069f,b+up*.13f,.031f,.029f,"84442f",4);
        }
        for(int j=0;j<4;j++){
            V center=Dir(j*2.39f)*R(.21f,.54f)+up*j*.006f;
            float radius=R(.13f,.29f);
            for(int k=0;k<7;k++)
                lilies.Tri(center,center+Dir(.7854f*k)*radius,center+Dir(.7854f*(k+1))*radius,j%2==0?"506a39":"3d5a39");
        }
    }

    void Undergrowth(Cell q,Geo g)
    {
        V origin=Base(q);
        rng=new System.Random(Seed(q)+216);
        for(int i=0;i<1100;i++){
            var p=Ground(origin+new V(R(0,Tile),0,R(0,Tile)));
            if(Clearing(p))continue;
            int pool=Pool(p,.12f);
            float road=Road(p);
            Quaternion turn=Quaternion.Euler(0,R(0,360),0);
            float s=R(.56f,1.29f);
            if(pool>=0&&p.y<Lakes[pool].origin.y+.11f){
                var lake=Lakes[pool];
                float depth=lake.origin.y-p.y;
                if(depth>.55f||depth>.14f&&i%3==0){
                    if(i%(lake.bog?3:12)!=0)continue;
                    V a=new(p.x,lake.origin.y+.028f,p.z);
                    g.Stamp(lilies,a,s,turn);
                }else if(i%3==0)g.Stamp(reeds,p,s,turn);
                else g.Stamp(sprays[(int)Stand.Fen,i%4],p,s*1.25f,turn);
                continue;
            }
            if(road<.04f){
                if(i%7==1)g.Ball(p,new V(s*.12f,s*.068f,s*.105f),Pick(rock),5,2);
                else if(i%5==2){
                    V end=Ground(p+Dir(R(0,6))*s*.42f);
                    g.Bar(p+up*.022f,end+up*.012f,.026f,.042f,Pick(bark));
                }
                continue;
            }
            int biome=(int)Grove(p,pool);
            float patch=Mathf.Sin(p.z*.31f+p.x*.18f)*Mathf.Cos(p.z*.18f-p.x*.39f);
            s*=Mathf.Clamp(.94f+patch*.65f,.44f,1.53f)*Mathf.Lerp(.48f,1,Mathf.Clamp01(road));
            Geo model;
            if(road>1.3f&&i%119==7){model=snags[i%3];s=Mathf.Min(1.13f,s);}
            else if(i%14==4&&road>.43f&&patch>-.19f)model=brambles[biome];
            else if(i%71==9&&biome!=(int)Stand.Scorched)model=caps;
            else if(i%8==3&&patch>-.31f)model=ferns[biome];
            else model=sprays[biome,i%4];
            g.Stamp(model,p,s,turn);
            if(i%3==0&&patch>-.03f){
                for(int m=0;m<3;m++){
                    V shoulder=Ground(p+Dir(2.4f*m+i)*.44f);
                    if(Road(shoulder)<0)continue;
                    g.Stamp(sprays[biome,(i+m)%4],shoulder,s*.75f,Quaternion.Euler(0,53*m+i,0));
                }
            }
        }
    }
}
