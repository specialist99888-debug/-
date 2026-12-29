using UnityEngine;
using V=UnityEngine.Vector3;
using Cell=UnityEngine.Vector2Int;
using static District;

public sealed partial class ResinField
{
    // Keep silhouettes visible beyond the moving grass patches. These larger
    // plants also appear in the depth buffer used for shoreline reflections.
    readonly Geo[] ferns=new Geo[7],snags=new Geo[3];
    readonly Geo reeds=new(),lilies=new(),caps=new();
    readonly Geo[] brambles=new Geo[7];
    static readonly string[,] grasses={
        {"4d6037","72813d","536e3c","a2a756"},
        {"786132","aa7b34","898042","c39852"},
        {"574746","725037","603932","9c7048"},
        {"405850","556c4c","385047","678057"},
        {"66552e","887239","896237","ae8939"},
        {"395444","667c42","4b6945","97a85a"},
        {"3f5447","496650","607c5f","699d75"}
    };

    void SeedUnderstory()
    {
        for(int biome=0;biome<7;biome++){
            Geo bush=ferns[biome]=new Geo();
            for(int j=0;j<5;j++){
                V d=Dir(j*2.39f),side=Dir(j*2.39f+1.57f);
                V elbow=d*R(.25f,.42f)+up*R(.32f,.58f);
                V end=elbow+d*.36f-up*.115f;
                V rib=side*.013f;
                bush.Quad(-up*.096f-rib,elbow-rib,elbow+rib,-up*.096f+rib,grasses[biome,0]);
                bush.Tri(elbow-rib,end,elbow+rib,grasses[biome,1]);
                for(int n=0;n<5;n++){
                    V origin=n<2?elbow*(.52f+.24f*n):V.Lerp(elbow,end,(n-2)*.3f);
                    V to=n<2?elbow*.21f:(end-elbow)*.27f;
                    V spread=side*(.19f-.018f*n)+d*.018f;
                    V lift=up*(.09f-.018f*n);
                    for(int s=-1;s<=1;s+=2){
                        V tip=origin+to*1.21f+lift+spread*s;
                        bush.Quad(origin,origin+spread*(s*.63f)+lift,tip,origin+to*.89f,grasses[biome,(n+s+1)%3]);
                    }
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
            V b=a+up*R(.84f,1.39f)+d*R(.08f,.32f);
            V side=Dir(j*2.39f+1.57f)*.018f;
            V bend=V.Lerp(a,b,.58f)-d*.066f;
            reeds.Quad(a-side,bend-side,bend+side,a+side,grasses[(int)Stand.Fen,j%3]);
            reeds.Tri(bend-side,b,bend+side,grasses[(int)Stand.Fen,1+j%3]);
            if(j%3==0)reeds.Rod(b-up*.069f,b+up*.101f,.027f,.023f,"804630",5);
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
            if(ClearOfPlants(p,true))continue;
            int pool=Pool(p,.12f);
            float road=Road(p);
            Quaternion turn=Quaternion.Euler(0,R(0,360),0);
            float s=R(.56f,1.29f);
            if(pool>=0&&p.y<Lakes[pool].origin.y+.11f){
                var lake=Lakes[pool];
                float depth=lake.origin.y-p.y;
                if(depth>.24f){
                    if(i%(lake.bog?7:22)!=0)continue;
                    V a=new(p.x,lake.origin.y+.028f,p.z);
                    Plant(g,lilies,a,s*.84f,turn);
                }else if(i%(lake.bog?4:7)==0&&road>.15f)Plant(g,reeds,p,s,turn);
                continue;
            }
            if(road<.04f){
                if(i%7==1)g.Ball(p,new V(s*.12f,s*.068f,s*.105f),Pick(rock),5,2);
                else if(i%5==2){
                    V end=Ground(p+Dir(R(0,6))*s*.42f);
                    Twig(g,p,end,Pick(bark));
                }
                continue;
            }
            int biome=(int)Grove(p,pool);
            float patch=Mathf.Sin(p.z*.31f+p.x*.18f)*Mathf.Cos(p.z*.18f-p.x*.39f);
            s*=Mathf.Clamp(.94f+patch*.65f,.44f,1.53f)*Mathf.Lerp(.48f,1,Mathf.Clamp01(road));
            Geo model;
            if(road>1.3f&&i%119==7){model=snags[i%3];s=Mathf.Min(1.13f,s);}
            else if(i%14==4&&road>.43f&&patch>-.19f){model=brambles[biome];s*=.78f;}
            else if(i%71==9&&biome!=(int)Stand.Scorched)model=caps;
            else if(i%11==3&&patch>-.31f){model=ferns[biome];s=Mathf.Min(1.16f,s);}
            else continue;
            Plant(g,model,p,s,turn);
        }
    }
}
