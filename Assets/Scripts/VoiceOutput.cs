using UnityEngine;

// A silent carrier keeps a single DSP stream open while somebody speaks.
// Unity spatialises and attenuates this stream at the player's head or the creature.
[RequireComponent(typeof(AudioSource))]
public sealed class VoiceOutput : MonoBehaviour
{
    public readonly SpeechQueue audioQueue=new();
    public volatile bool radio,echo;
    volatile int rate;
#if RESIN_TEST_DRIVER && !UNITY_EDITOR
    internal static bool renderTest;
    internal static int calls,spatialBlocks,radioBlocks,mimicBlocks;
#endif
    void OnEnable(){Refresh();AudioSettings.OnAudioConfigurationChanged+=Changed;}
    void Changed(bool devicesChanged){Refresh();}
    void Refresh(){rate=AudioSettings.outputSampleRate;}
    void OnDisable(){AudioSettings.OnAudioConfigurationChanged-=Changed;audioQueue.Clear();}
    void OnAudioFilterRead(float[] data,int channels){
        audioQueue.Read(data,channels,rate,radio,echo);
#if RESIN_TEST_DRIVER && !UNITY_EDITOR
        if(renderTest)System.Threading.Interlocked.Increment(ref calls);
        if(renderTest)for(int j=0;j<data.Length;j++){
            if(System.Math.Abs(data[j])<.001f)continue;
            if(echo)System.Threading.Interlocked.Increment(ref mimicBlocks);
            else if(radio)System.Threading.Interlocked.Increment(ref radioBlocks);
            else System.Threading.Interlocked.Increment(ref spatialBlocks);
            break;
        }
#endif
    }
}
