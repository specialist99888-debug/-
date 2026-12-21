using UnityEngine;

// A silent carrier keeps a single DSP stream open while somebody speaks.
// Unity spatialises and attenuates this stream at the player's head or the creature.
[RequireComponent(typeof(AudioSource))]
public sealed class VoiceOutput : MonoBehaviour
{
    public readonly SpeechQueue audioQueue=new();
    public volatile bool radio,echo;
    volatile int rate;
    void OnEnable(){Refresh();AudioSettings.OnAudioConfigurationChanged+=Changed;}
    void Changed(bool devicesChanged){Refresh();}
    void Refresh(){rate=AudioSettings.outputSampleRate;}
    void OnDisable(){AudioSettings.OnAudioConfigurationChanged-=Changed;audioQueue.Clear();}
    void OnAudioFilterRead(float[] data,int channels){
        audioQueue.Read(data,channels,rate,radio,echo);
    }
}
