#if RESIN_TEST_DRIVER && !UNITY_EDITOR
using System;
using UnityEngine;
using V=UnityEngine.Vector3;

// Scripted takes use the same camera, workers, tool sockets, foliage, cargo
// and light volumes as live play. They do not enter a lobby or write a slot.
public sealed partial class Shift {
    const string FilmPrefix="cut";
    bool Establish=>take!=null&&take.StartsWith(FilmPrefix,StringComparison.Ordinal);
    V cart,track;
    bool portraitFrame;
    int catalog;
    Contract.Crew Actor(int slot,V pos,float heading,int tool=0,float speed=0){
        if(game.crew[slot]==null)game.Add(slot,"Лесник "+slot);
        var a=game.crew[slot];
        a.p=pos;a.yaw=heading;a.tool=tool;a.speed=speed;
        return a;
    }
    void ShelfLoad(int i,int kind){
        var b=game.crates[i];b.kind=(Contract.PackageKind)kind;
        b.centre=Contract.Shelf(i);b.bearing=90;b.stored=true;b.value=163+i*7;
    }
    void ApproachFlight(){
        game.state=Contract.Result.Evacuation;game.day=3;
        game.time=57;game.boardCount=4;game.boardValue=1645;
    }
    void NewTrack(){
        game.bossHP=game.bossMax=4800;game.time=320;game.bear=new V(205,0,-280);
        game.InitHorrors();
        catalog=-1;holster=0;pitch=yaw=0;me.tool=0;me.beam=false;
        if(take=="cutPitch"||take=="cutTap"){
            catalog=field.nodes.FindIndex(node=>node.kind==1);
            cart=field.nodes[catalog].p;
            track=District.Ground(cart-new V(.147f,0,1.61f));
        }
        if(take=="cutQuarry"||take=="cutOre"||take=="cutCrank"){
            game.pit.bottom=true;game.pit.bridged=3;game.stations[2]=2;
            game.pit.shield=3;Outposts.SyncCage(game);
        }
        if(take=="cutFoundry"||take=="cutFull"||take=="cutGauge"){
            game.stations[0]=2;game.mill.pin=game.PinGoal;game.mill.detent=1;
            game.mill.rpm=.93f;game.mill.power=true;game.mill.gear=game.MillTarget;
            for(int j=0;j<3;j++)game.PlaceFind(Contract.Outfeed(j),Contract.PackageKind.Timber,game.MillPay(j));
        }
        if(take=="cutShed"||take=="cutLast"){
            for(int i=0;i<8;i++)ShelfLoad(i,(i+2)%8);
        }
        if(take is "cutMira" or "cutGlance" or "cutHold" or "cutBow" or "cutSky" or "cutMap" or "cutBeds"){
            game.flight=Contract.FlightPhase.Chart;
        }
        if(take is "cutLift" or "cutTwo" or "cutRamp" or "cutReturn" or "cutDoor" or "cutLast" or "cutScale"){
            ApproachFlight();
        }
        if(take=="cutLift")game.flight=Contract.FlightPhase.Climbing;
        if(take=="cutPier"){game.perks|=2;game.tide.winch=true;game.tide.running=true;}
        if(take=="cutWater"){game.perks|=2;game.stations[1]=2;}
        if(take=="cutShout"){
            V p=District.Ground(new V(-61,0,78));
            cart=p;track=Quaternion.Euler(0,-71,0)*V.forward;
            game.ReelTarget(0,District.Ground(p+track*6.15f),-track);
        }
        Direct(0,false);
        var b=bodies[0];b.enabled=false;b.transform.position=me.p;b.enabled=true;
        field.PhysicsNear(game.crew);Physics.SyncTransforms();
        for(int i=0;i<64;i++)field.Render(me.p,game.hits,.038f);
        for(int i=0;i<12;i++)Direct(0,true);
        Debug.Log($"TAKE {take} start={totalFrames} at={me.p} shape={(portraitFrame?"portrait":"wide")}");
    }
    void Direct(float f,bool draw){
        float u=Mathf.Clamp01(f);
        float ease=u*.65f+.35f*Mathf.SmoothStep(0,1,u);
        V At(V a,V b)=>V.Lerp(a,b,ease);
        V P(float x,float y,float z)=>new V(x,y,z);
        var pit=District.Sites[2];V from=V.zero,to=V.forward;
        float lens=53;
        bool gear=false,pointTorch=false;
        float boom=0;
        void Set(V a,V b,float size,float time=346){
            from=a;to=b;lens=size;game.time=time;
        }
        void Deck(V a,V b,float angle){
            Set(a+up*Contract.Cruise,b+up*Contract.Cruise,angle,24);
        }
        switch(take){
            case "cutSky":
                Deck(At(P(41,17,-56),P(44,14,-41)),P(0,10.22f,-26),portraitFrame?77:43);
                break;
            case "cutBow":
                Deck(At(P(-8,8,7),P(4,5,4)),P(0,11,-25),portraitFrame?75:41);
                break;
            case "cutCamp":
                Set(At(P(-5,17,-22),P(1,11,-15)),At(P(0,1,.5f),P(0,2,2)),51,846);
                break;
            case "cutCabins":
                Set(At(P(-1.37f,1.18f,-8.22f),P(-.52f,1.32f,-6.27f)),P(-2.87f,1.63f,1.6f),55,804);
                break;
            case "cutWater":
                Set(At(P(264.24f,-2.31f,97.33f),P(264.99f,-2.07f,102.7f)),P(264,-1.62f,120),55,849);
                break;
            case "cutMira":
                Deck(At(P(.54f,4.84f,-30.15f),P(-.11f,4.93f,-30.94f)),P(.02f,4.53f,-32.65f),portraitFrame?45:35);
                break;
            case "cutGlance":
                Deck(At(P(-.54f,4.69f,-30.85f),P(-.29f,4.71f,-31.12f)),P(.034f,4.66f,-31.86f),portraitFrame?55:33);
                break;
            case "cutMap":
                Deck(At(P(-.53f,5.08f,-23.01f),P(-1.06f,4.82f,-23.89f)),P(-2.82f,5,-24.19f),53);
                break;
            case "cutHold":
                Deck(At(P(-.48f,4.85f,-20.56f),P(.38f,4.63f,-24.39f)),P(0,5.28f,-33.5f),57);
                break;
            case "cutBeds":
                Deck(At(P(.19f,4.7f,-24.8f),P(-.37f,4.98f,-23)),P(-2.17f,4.87f,-21.6f),55);
                break;
            case "cutPitch":
                Set(At(cart+P(-1.89f,1.69f,-2.36f),cart+P(-.35f,1.37f,-2.14f)),cart+up*1.35f,43,831);
                break;
            case "cutTap":
                Set(track+up*1.63f,field.HarvestPoint(catalog,track),62,770);
                me.task=catalog;me.tool=game.WorkTool(catalog);me.progress=game.Duration(catalog)*u;
                gear=true;break;
            case "cutPath":{
                V foot=District.Ground(At(P(-.6f,0,10.4f),P(-.6f,0,16.9f)));
                Actor(1,foot,1,6,.71f);Actor(2,District.Ground(foot+P(1.37f,0,2.45f)),1,0,.68f);
                Set(foot+P(.82f,.91f,portraitFrame?-4.05f:-3.55f),foot+P(.635f,1.33f,2),portraitFrame?58:48,35);
                break;
            }
            case "cutShed":
                Set(At(P(-1.14f,1.3f,-7.41f),P(-1.7f,1.39f,-5.43f)),P(-5.46f,1.6f,-5.47f),portraitFrame?78:54,139);
                break;
            case "cutQuarry":
                Set(At(P(12.27f,1.72f,2.09f),P(13.45f,1.39f,4.91f)),P(13.9f,1.65f,8.48f),52,321);
                from+=pit-up*Contract.SeamDepth;to+=pit-up*Contract.SeamDepth;
                break;
            case "cutOre":
                Set(pit+At(P(13.53f,-3.65f,1.18f),P(12.6f,-3.7f,1.29f)),pit+Contract.RareFace+up*1.25f,44,532);
                break;
            case "cutCrank":
                game.pit.bottom=false;game.pit.moving=true;game.pit.travel=.25f+.57f*u;
                Outposts.SyncCage(game);
                Actor(1,Contract.CageAt(game.pit.Height)+P(.02f,.06f,0),171,6);
                Set(pit+At(P(12.3f,-3.78f,9.3f),P(13.21f,-3.64f,10.84f)),Contract.CageAt(game.pit.Height)+up*1.15f,53,397);
                break;
            case "cutFoundry":
                Set(At(P(-194,1.32f,200),P(-190.95f,1.91f,202.41f)),P(-190,2,209),54,341);
                break;
            case "cutFull":
                Set(At(P(-186.55f,1.53f,198.8f),P(-188.3f,1.29f,199.69f)),P(-188.46f,1.04f,203.5f),46,303);
                break;
            case "cutGauge":
                game.mill.heat=.18f+u*.557f;game.mill.load=u;game.mill.gear=(int)(1+u*1.99f);
                Set(At(P(-192.53f,1.54f,206.26f),P(-191.77f,1.34f,206.72f)),P(-192.06f,1.26f,208.56f),43,871);
                if(portraitFrame){
                    from=At(P(-191.87f,1.52f,206.55f),P(-191.53f,1.33f,206.85f));
                    to=P(-191.644f,1.389f,208.03f);lens=54;
                }
                break;
            case "cutPier":
                game.tide.haul=.19f+u*.73f;
                Set(At(P(260,1.92f,111.4f),P(258.7f,1.53f,112.3f)),P(259.7f,1.16f,118.3f),57,997);
                break;
            case "cutShout":
                Set(cart+up*1.36f+track*ease*2.88f,cart+track*6.15f+up*2.35f,55,897);
                me.beam=true;break;
            case "cutMist":{
                V floor=District.Ground(P(-124,0,144));
                Set(floor+At(P(.34f,1.19f,0),P(-1.39f,1.52f,3.8f)),floor+P(-3.9f,2.94f,26),54,893);
                break;
            }
            case "cutListen":{
                var p=District.Ground(P(.46f,0,23.42f));
                Actor(1,p,195+21*ease,1);
                Set(p+At(P(-1.04f,1.32f,-2.07f),P(-.27f,1.49f,-1.87f)),p+up*1.29f,portraitFrame?58:41,936);
                pointTorch=true;break;
            }
            case "cutLamp":
            case "cutCharge":
            case "cutTeeth":{
                bool rush=take=="cutCharge",teeth=take=="cutTeeth";
                float z=teeth?26.8f:18.4f;
                game.bear=District.Ground(P(.08f,0,z-(rush?ease*4.68f:teeth?ease*1.3f:ease*.83f)));
                game.face=V.back;game.bearPace=rush?1:teeth?0:.32f;game.rushing=rush;
                V a=teeth?At(P(-.95f,5.02f,16.51f),P(-.14f,5.65f,portraitFrame?18.76f:19.82f)):P(0,1.52f,(rush?6.75f:8.33f)+ease);
                V target=game.bear+up*(teeth?6.13f:rush?5.14f+ease*1.63f:5.7f);
                if(teeth)target.z-=3.05f;
                Set(a,target,teeth?(portraitFrame?67:46):rush?72:62,955);
                me.beam=true;if(take=="cutLamp"){me.tool=1;gear=!portraitFrame;boom=Mathf.Clamp01((u-.56f)*28)*Mathf.Clamp01((.96f-u)*3);}
                break;
            }
            case "cutReturn":
                Set(At(P(-2.39f,2.87f,-4.12f),P(-1.03f,1.68f,-6.43f)),P(0,10,-23),67,1.9f+3.16f*u);
                break;
            case "cutRamp":
                Set(At(P(.87f,1.16f,-10.65f),P(-.28f,2.92f,-14.77f)),P(0,4.6f,-21.93f),47,50);
                break;
            case "cutTwo":{
                float z=-11.34f-u*5.96f;
                var floor=P(0,Mathf.Clamp01((-z-10.92f)/8.8f)*3.2f+.054f,z);
                Actor(1,floor-P(1.011f,0,0),90,0,.58f);
                Actor(2,floor+P(1.011f,0,0),270,0,.58f);
                var b=game.crates[0];b.kind=Contract.PackageKind.Timber;b.centre=floor+up*.848f;b.value=415;b.lead=1;b.mate=2;
                Set(floor+At(P(-.97f,1.11f,4.66f),P(.9f,.424f,4.3f)),floor+P(0,1.21f,-.2f),portraitFrame?89:48,152);
                break;
            }
            case "cutScale":
                game.boardValue=u<.37f?1645:2060;game.boardCount=u<.37f?4:5;
                Set(At(P(-.55f,4.44f,-18.48f),P(.04f,4.89f,-19.7f)),P(0,5.86f,-22.7f),46,190);
                break;
            case "cutLift":
                game.passage=.08f+u*2.95f;
                Set(At(P(1.28f,4.98f,-.87f),P(2.43f,10.55f,-2.83f)),P(0,8.62f+game.Altitude,-24),61,75);
                break;
            case "cutLast":
                game.crates[8].kind=Contract.PackageKind.Freight;game.crates[8].value=812;
                game.crates[8].centre=game.ReelSettle(P(.17f,.63f,-6.24f));
                Set(At(P(-1.01f,.85f,-9.41f),P(-.38f,.62f,-8.15f)),P(.17f,.47f,-6.24f),48,198);
                break;
            default: throw new InvalidOperationException(take);
        }
        if(take is "cutFoundry" or "cutFull" or "cutGauge"){from+=up*6;to+=up*6;}
        if(take=="cutPier"){from-=up*3.73f;to-=up*3.73f;}
        me.p=from-up*1.62f;
        var look=Quaternion.LookRotation(to-from).eulerAngles;
        yaw=me.yaw=look.y;pitch=me.pitch=Mathf.DeltaAngle(0,look.x);
        if(!draw)return;
        picture.fov=(int)lens;eye.fieldOfView=lens;flare=boom;
        RenderWorld(frameStep);
        if(!gear)hands.root.gameObject.SetActive(false);
        if(pointTorch){
            var worker=workers[1];worker.LookBack(4,19+Mathf.Sin(f*6)*13);
            worker.PointLight(from+P(-.9f,.72f,0),.74f);
            worker.Speak(.45f);
        }
    }
}
#endif
