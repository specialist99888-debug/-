using System;
using UnityEngine;
using System.Reflection;

// Invoke in an isolated Play Mode session. Does not read the desktop or move the pointer.
public static class CameraTests {
    public static string Run()
    {
        var scene=UnityEngine.Object.FindFirstObjectByType<Shift>();
        if(!Application.isPlaying||scene==null)throw new InvalidOperationException("Start Play Mode in District17.");
        const BindingFlags privateInstance=BindingFlags.Instance|BindingFlags.NonPublic;
        var render=typeof(Shift).GetMethod("RenderWorld",privateInstance);
        scene.StartContract(0);
        var p=scene.game.crew[0];
        var cam=scene.eye.transform;
        render.Invoke(scene,new object[]{0f});
        var origin=cam.position;
        var rot=cam.rotation;
        for(int i=1;i<=180;i++){
            p.speed=i%3*.5f;
            p.panic=i%2==0?.72f:0;
            render.Invoke(scene,new object[]{1/60f});
            if(cam.position!=origin || Quaternion.Angle(rot,cam.rotation)>.001f)
                throw new InvalidOperationException("Unexpected camera motion at sample "+i);
        }
        return "PASS 180 camera samples at rest, walk, sprint and hit animation. No camera offsets or roll.";
    }
}
