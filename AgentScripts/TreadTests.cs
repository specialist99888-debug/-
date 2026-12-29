using System;
using UnityEngine;
using V=UnityEngine.Vector3;

public static class TreadTests
{
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying)throw new InvalidOperationException("Run only in hidden Play mode");
        var shift=UnityEngine.Object.FindFirstObjectByType<Shift>();
        if(!shift)throw new InvalidOperationException("District17 not active");
        int count=0;
        void Step(int site,float x,float y,float z,string want){
            V p=District.Sites[site]+new V(x,y,z);
            string heard=PineAudio.Ground(p);
            if(heard!=want)throw new Exception($"Site {site}, point ({x},{y},{z}), heard {heard}, expected {want}");
            count++;
        }
        Step(0,13.54f,3.8f,8.59f,"wood");
        Step(0,13.51f,1.9f,-1.625f,"wood");
        Step(0,13.54f,.03f,8.59f,"mud");
        Step(1,-14,.27f,5.48f,"wood");
        Step(1,0,.27f,19,"wood");
        Step(2,2.978f,.039f,4.14f,"metal");
        Step(2,1.502f,.05f,4.14f,"metal");
        Step(2,-1,.05f,4.14f,"mud");
        Step(3,10,2.806f,-1.2885f,"metal");
        Step(3,0,5.612f,8,"metal");
        Step(3,0,.05f,8,"mud");
        Step(3,13,.05f,-7,"mud");
        Step(4,0,.05f,-11.4f,"metal");
        Step(4,2.1f,.05f,-11.4f,"metal");
        Step(4,2.24f,.05f,-11.4f,"mud");
        Step(4,0,.05f,-14,"mud");
        Step(4,0,.05f,-8.8f,"mud");
        Step(4,0,.063f,-7.21f,"metal");
        Step(4,-5.43f,.05f,2.64f,"metal");
        Step(4,7.27f,.054f,11.67f,"metal");
        Step(4,14.95f,.05f,6.11f,"mud");
        Step(5,-7.811f,.044f,-15.733f,"metal");
        Step(5,-5.22f,.054f,-15.733f,"mud");
        Step(5,-4,.054f,-14,"mud");
        Step(3,27,.02f,17,"grass");
        Step(4,-25,.02f,17,"grass");
        return "PASS "+count+" real surface positions. Wood decks, steel stairs, rail and rotated dam plates, adjacent or underlying dirt.";
    }
}
