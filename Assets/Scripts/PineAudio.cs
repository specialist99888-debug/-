using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Forest ambience, tools and contract signals. One shared bank per player process.</summary>
public sealed class PineAudio : IDisposable
{
    const int Rate = 24000;
    const double Tau = Math.PI * 2;
    const string Group = "Blackpine Audio";
    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    static readonly Dictionary<string, float> levels = new Dictionary<string, float>();
    readonly AudioSource wind, drone, engine, rain;
    float waterStep;
    readonly AudioSource[] voices = new AudioSource[15];
    readonly System.Random dice = new System.Random();
    readonly Transform group;
    int nextVoice, foot;
    float bird = 2.4f, twig = 6, heartbeat, steps, lastRoar = 10;

    public PineAudio(Transform parent)
    {
        if (!clips.TryGetValue("wind", out var check) || !check) BuildBank();
        group = parent.Find(Group);
        if (!group)
        {
            group = new GameObject(Group).transform;
            group.SetParent(parent, false);
        }
        wind = Source("wind");
        drone = Source("drone");
        engine = Source("engine");rain=Source("rain");
        for (int i = 0; i < voices.Length; i++) voices[i] = Source("voice " + i);
    }

    AudioSource Source(string id)
    {
        var existing = group.Find(id);
        if (existing) return existing.GetComponent<AudioSource>();
        var speaker = new GameObject(id);
        speaker.transform.SetParent(group, false);
        var a = speaker.AddComponent<AudioSource>();
        a.playOnAwake = false;
        a.spatialBlend = 0;
        a.dopplerLevel = 0;
        if (clips.TryGetValue(id, out var loop))
        {
            a.loop = true;
            a.clip = loop;
            a.volume = 0;
            a.Play();
        }
        return a;
    }

    float R(float min, float max) => min + (max - min) * (float)dice.NextDouble();

    void Cue(string id, float pitch = 1, float pan = 0, float strength = 1)
    {
        if (!group || id == null || !clips.TryGetValue(id, out var clip)) return;
        var a = voices[nextVoice++ % voices.Length];
        a.clip = clip;
        a.volume = levels[id] * strength;
        a.panStereo = pan;
        a.pitch = pitch;
        a.Play();
    }

    public void Local(string id,float pan,float gain)
    {
        Cue(id,R(.91f,1.09f),Mathf.Clamp(pan,-.88f,.88f),gain);
    }

    public void Play(string id)
    {
        if (id == "roar")
        {
            if (lastRoar < 1.8f) return;
            lastRoar = 0;
        }
        bool vary = id == "roar" || id == "chop" || id == "shotgun" || id == "rifle" || id == "hurt";
        Cue(id, vary ? R(.93f, 1.06f) : 1);
    }

    public void Weather(float dt,float wet,float wading)
    {
        rain.volume=Mathf.Lerp(rain.volume,levels["rain"]*wet,dt*1.6f);
        if(wading>.1f&&(waterStep-=wading*dt)<=0){waterStep=.38f;Cue("splash",R(1.16f,1.37f),R(-.26f,.26f),.51f);}
    }
    public void Tick(float dt, float night, float speed, float bearDistance, float generatorDistance, bool powered)
    {
        if (!group || dt <= 0) return;
        dt = Mathf.Min(dt, .25f);
        night = Mathf.Clamp01(night);
        speed = Mathf.Clamp01(speed);
        float danger = Mathf.Clamp01(1 - bearDistance / 28f) * night;
        float motor = powered ? Mathf.Clamp01(1 - generatorDistance / 21f) : 0;
        wind.volume = Mathf.Lerp(wind.volume, levels["wind"] * (1 - night * .23f), dt * 2);
        drone.volume = Mathf.Lerp(drone.volume, levels["drone"] * night * (.68f + .38f * danger), dt * 2);
        engine.volume = Mathf.Lerp(engine.volume, levels["engine"] * motor * motor, dt * 4);
        engine.pitch = Mathf.Lerp(engine.pitch, powered ? 1 : .35f, dt * 3);
        lastRoar += dt;
        if ((bird -= dt) <= 0)
        {
            bool dark = night > .55f;
            Cue(dark ? "owl" : dice.Next(2) == 0 ? "finch" : "thrush", R(.85f, 1.11f), R(-.85f,.85f), R(.48f,1));
            bird = dark ? R(13, 25) : R(4, 10);
        }
        if ((twig -= dt) <= 0)
        {
            Cue("twig", R(.64f, 1.1f), R(-.9f, .9f), R(.5f, .9f) + .28f * danger);
            twig = R(9, 23) * (1 - danger * .62f);
        }
        if (danger > .05f && (heartbeat -= dt) <= 0)
        {
            Cue("pulse", 1 + .15f * danger, 0, danger);
            heartbeat = 1.06f - .61f * danger;
        }
        if (speed < .06f) steps = 0;
        else if ((steps -= dt * (1.05f + speed * 2.12f)) <= 0)
        {
            foot ^= 1;
            Cue(foot == 0 ? "heel" : "toe", R(.87f, 1.14f), foot == 0 ? -.14f : .14f, .5f + .49f * speed);
            steps = 1;
        }
    }

    public void Dispose()
    {
        if (!group) return;
        group.gameObject.SetActive(false);
        group.SetParent(null);
        UnityEngine.Object.Destroy(group.gameObject);
    }

    // Offline DSP. Attack/release ramps keep edits click-free. Frequencies are in Hz.
    struct Noise
    {
        public uint state;
        public float Next()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (int)state * (1f / 2147483648f);
        }
    }

    static float Sin(double cycles) => (float)Math.Sin(Tau * cycles);
    static float Coeff(float hz) => (float)(1 - Math.Exp(-Tau * hz / Rate));
    static float Ramp(float v) => v <= 0 ? 0 : v >= 1 ? 1 : v;
    static float Gate(float t, float length, float attack, float tail) =>
        Ramp(t / attack) * Ramp((length - t) / tail);

    sealed class Track
    {
        readonly float[] samples;
        Noise noise;
        readonly int channels;

        public Track(float length, int channels = 1)
        {
            this.channels = channels;
            samples = new float[(int)(Rate * length) * channels];
            noise = new Noise { state = 0x4bddab61u ^ (uint)samples.Length };
        }

        public void Tone(float at, float length, float from, float to, float volume,
            float attack = .003f, float decay = 4, float brass = 0, float trill = 0)
        {
            int start = (int)(at * Rate);
            double phase = 0;
            for (int i = 0; i < length * Rate && i + start < samples.Length; i++)
            {
                float t = (float)i / Rate, u = t / length;
                float bend = (1 - u) * (1 - u);
                phase += (to + (from - to) * bend + trill * Sin(t * 15)) / Rate;
                float env = volume * Gate(t, length, attack, length * .22f) * (float)Math.Exp(-u * decay);
                float tone = Sin(phase);
                if (brass > 0) tone += brass * (.52f * Sin(phase * 2.003) + .33f * Sin(phase * 3)
                                         + .2f * Sin(phase * 4.01) + .14f * Sin(phase * 6));
                samples[i + start] += tone * env;
            }
        }

        public void Rustle(float at, float length, float low, float high, float volume, float attack = .002f, float decay = 5)
        {
            int start = (int)(at * Rate);
            float slow = 0, fast = 0, a = Coeff(low), b = Coeff(high);
            for (int i = 0; i < length * Rate && i + start < samples.Length; i++)
            {
                float n = noise.Next();
                slow += (n - slow) * a;
                fast += (n - fast) * b;
                float t = (float)i / Rate;
                samples[i + start] += (fast - slow) * volume * Gate(t, length, attack, length * .25f) *
                    (float)Math.Exp(-decay * t / length);
            }
        }

        public void Bell(float at, float hz, float gain, float duration)
        {
            Tone(at, duration, hz * 1.003f, hz, gain, .009f, 3.2f);
            Tone(at, duration * .69f, hz * 2.01f, hz * 2, gain * .24f, .004f);
            Tone(at, duration * .33f, hz * 3.97f, hz * 3.96f, gain * .095f);
            Rustle(at, .045f, 1500, 3600, gain * .2f);
        }

        public void Roar()
        {
            // A rough vocal pulse excites two moving resonances, with a second low register.
            Rustle(0, .38f, 150, 770, .46f, .22f, 1.7f);
            double phase = 0;
            float rough = 0, grit = 0, y1 = 0, y2 = 0, z1 = 0, z2 = 0;
            for (int i = 0; i < 2.22f * Rate; i++)
            {
                float t = (float)i / Rate;
                float open = Gate(t, 2.22f, .28f, .89f) * (.8f + .18f * Sin(t * 1.1));
                float breath = noise.Next();
                rough += .0057f * (breath - rough);
                grit += .19f * (breath - grit);
                phase += (38 + 46 * open + 4 * Sin(13 * t) + 115 * rough) / Rate;
                float throat = Sin(phase);
                float drive = Math.Max(0, throat) * (1 + 1.8f * grit) - .31f + grit * .47f;
                float y = .092f * drive + 1.956f * Sin(.25 + (300 + 237 * open) / Rate) * y1 - .957f * y2;
                float z = .15f * drive + 1.91f * Sin(.25 + (850 + 398 * open) / Rate) * z1 - .913f * z2;
                y2 = y1; y1 = y; z2 = z1; z1 = z;
                samples[i + (int)(Rate * .19f)] += open * (.54f * Sin(.5 * phase) + .74f * throat +
                    .39f * y + .42f * z + grit * .36f) * (.87f + .14f * Sin(t * 27));
            }
            Rustle(1.71f, .91f, 110, 1080, 1.2f, .25f, 1.9f);
        }

        public void Loop(string id, float gain)
        {
            const int overlap = Rate / 2;
            int frames = samples.Length / channels;
            for (int ch = 0; ch < channels; ch++)
            {
                float low = 0, body = 0, leaves = 0, wander = 0, rumble = 0;
                for (int i = 0; i < frames + overlap; i++)
                {
                    float t = (float)i / Rate;
                    float n = noise.Next();
                    low += (n - low) * .016f;
                    body += (n - body) * .105f;
                    leaves += (n - leaves) * .52f;
                    wander += (n - wander) * .00053f;
                    rumble += (n - rumble) * .004f;
                    float v;
                    if (id == "wind")
                    {
                        float gust = .67f + .21f * Sin(.113 * t + ch * .09) + .08f * Sin(.35 * t) + wander * 3;
                        v = gust * (2.1f * (low - rumble) + .41f * (body - low) + .062f * (leaves - body));
                    }
                    else if(id=="rain"){
                        float drip=Ramp((n-.968f)*29);
                        v=.44f*(body-low)+.14f*(leaves-body)+.045f*(n-leaves)+.042f*drip;
                    }
                    else if (id == "drone")
                    {
                        float pad = .22f * Sin(55 * t) + .23f * Sin(73.42 * t + ch * .043)
                                    + .13f * Sin(74.09 * t) + .103f * Sin(110.3 * t + ch * .12);
                        float chirr = Ramp(3 * Sin(.51 * t + ch * .4) - 1.65f) * Ramp(4 * Sin(17 * t));
                        v = (.73f + .19f * Sin(.18 * t) + 1.8f * wander) * pad + .3f * (low - rumble)
                            + .029f * chirr * Sin(t * (2910 + 80 * ch) + .9 * Sin(11 * t));
                    }
                    else
                    {
                        double motor = 24 * t + .055 * Sin(.67 * t) + .014 * Sin(5 * t);
                        float piston = Ramp(Sin(motor));
                        v = .32f * Sin(2 * motor) + .24f * Sin(4 * motor) + .12f * Sin(7 * motor)
                            + piston * (.15f * Sin(11 * motor) + .76f * body + .11f * leaves);
                    }
                    int frame = i % frames;
                    int index = frame * channels + ch;
                    if (i < frames) samples[index] = v;
                    else samples[index] += (v - samples[index]) * (1 - frame / (float)overlap);
                }
            }
            Save(id, gain);
        }

        public void Save(string id, float gain, float echo = 0)
        {
            float peak = .001f;
            for (int i = 0; i < samples.Length; i++)
            {
                if (echo > 0 && i >= 2261) samples[i] += echo * samples[i - 2261];
                if (echo > 0 && i >= 3362) samples[i] += .69f * echo * samples[i - 3362];
                peak = Math.Max(peak, Math.Abs(samples[i]));
            }
            // Gentle saturation controls sharp transients before source gains are applied.
            for (int i = 0; i < samples.Length; i++)
                samples[i] = samples[i] * 1.5f / (peak + .5f * Math.Abs(samples[i]));
            var clip = AudioClip.Create("Blackpine / " + id, samples.Length / channels, channels, Rate, false);
            clip.SetData(samples, 0);
            clips[id] = clip;
            levels[id] = gain;
        }
    }

    static void BuildBank()
    {
        new Track(13.5f, 2).Loop("wind", .17f);
        new Track(10.3f, 2).Loop("drone", .069f);
        new Track(3.2f).Loop("engine", .15f);
        new Track(7.7f,2).Loop("rain",.112f);
        var t=new Track(1.7f);
        for(int i=0;i<5;i++) t.Rustle(.21f*i,.58f,320,5200,.81f/(i+1),.072f);
        t.Save("rustle",.25f,.31f);
        t=new Track(2.2f);
        for(int i=0;i<4;i++){
            t.Rustle(i*.39f,.48f,750,3950,.83f,.18f);
            t.Tone(i*.39f,.54f,243+i*11,103,.13f,.19f,1.1f,.49f,6);
        }
        t.Save("whisper",.21f,.31f);
        t=new Track(1.2f);
        for(int i=0;i<4;i++){
            float at=i*.111f+i*i*.018f;
            t.Tone(at,.23f,299,73,1);t.Rustle(at,.093f,200,2310,.9f);
        }
        t.Save("knock",.25f,.28f);
        t=new Track(1.65f);
        t.Tone(.08f,1.24f,830,154,.35f,.2f,2.1f,.68f,21);
        t.Tone(.02f,1.37f,537,112,.54f,.17f,1.8f,.39f,16);
        t.Rustle(.035f,1.2f,426,3500,1,.21f);
        t.Save("screech",.23f,.25f);
        t=new Track(.85f);
        t.Rustle(0,.71f,120,2130,1,.03f);t.Rustle(.05f,.52f,830,5410,.7f,.1f);
        for(int i=0;i<9;i++)t.Tone(.032f*i,.092f,189+26*i,537+87*i,.087f);
        t.Save("splash",.17f,.17f);
        t = new Track(1.5f);
        for (int i = 0; i < 3; i++)
            t.Tone(.24f * i, .17f, 2870 + i * 120, 1970, .8f, .022f, 1.1f, 0, 98);
        t.Tone(.81f, .26f, 1730, 2650, .6f, .035f, 1.7f, 0, 85);
        t.Save("finch", .036f, .14f);
        t = new Track(1.61f);
        t.Tone(0, .35f, 1180, 1670, 1, .081f, .72f, .11f, 34);
        for (int i = 0; i < 5; i++)
            t.Tone(.46f + i * .123f, .116f, 2160, 1510, .57f, .013f, .94f, .1f);
        t.Save("thrush", .042f, .19f);
        t = new Track(2.6f);
        t.Tone(0, .61f, 482, 362, .8f, .13f, 1.25f, .21f, 3);
        t.Tone(.94f, .24f, 483, 421, .64f, .049f, .8f, .21f);
        t.Tone(1.24f, .86f, 438, 315, 1, .12f, 1, .2f, 4);
        t.Save("owl", .073f, .26f);
        t = new Track(.92f);
        for (int i = 0; i < 4; i++)
        {
            float at = i * i * .024f;
            t.Rustle(at, .087f, 320, 4200, 1 - .18f * i);
            t.Tone(at, .106f, 760 - i * 60, 365, .32f);
        }
        t.Rustle(.26f, .5f, 160, 2800, .48f, .05f);
        t.Save("twig", .13f, .19f);
        t = new Track(.5f);
        t.Tone(0, .19f, 94, 43, 1, .019f, 3.6f, .35f);
        t.Tone(.167f, .21f, 79, 45, .68f, .013f, 4, .26f);
        t.Save("pulse", .17f);
        for (int i = 0; i < 2; i++)
        {
            t = new Track(.36f + i * .02f);
            t.Tone(0, .132f, 122 - i * 13, 48, .48f, .012f);
            t.Rustle(0, .214f, 44, 560, 2.9f, .016f);
            t.Rustle(.032f, .265f, 440, 2900, .46f, .034f);
            for (int j = 0; j < 5; j++) t.Rustle(.02f + j * (.016f + .003f * i), .035f, 830, 4200, .22f);
            t.Save(i == 0 ? "heel" : "toe", .148f);
        }
        t = new Track(.71f);
        t.Rustle(0, .155f, 230, 1600, 1.15f, .095f, 1.6f);
        t.Rustle(.103f, .13f, 360, 4600, 1.5f);
        t.Tone(.104f, .256f, 244, 83, .91f, .003f, 5, .47f);
        t.Tone(.104f, .222f, 530, 380, .31f);
        t.Rustle(.15f, .32f, 760, 3100, .56f);
        t.Save("chop", .297f, .14f);
        t = new Track(.49f);
        t.Bell(0, 587, .68f, .24f);
        t.Bell(.082f, 880, .68f, .37f);
        t.Save("loot", .102f);
        t = new Track(.7f);
        t.Rustle(0, .14f, 510, 5400, 1);
        t.Bell(.044f, 740, .67f, .35f);
        t.Bell(.144f, 1109, .51f, .49f);
        t.Save("sale", .133f);
        foreach (bool heavy in new[] { true, false })
        {
            t = new Track(heavy ? 1.67f : 1.18f);
            t.Rustle(0, .094f, 600, 5900, heavy ? 1.15f : 1.57f, .001f);
            t.Rustle(.005f, heavy ? .68f : .46f, 68, 2100, 2.94f, .002f, 6);
            t.Tone(0, heavy ? .31f : .19f, heavy ? 148 : 221, 39, 1.1f, .002f, 4.7f, .49f);
            t.Rustle(.045f, heavy ? 1.49f : .99f, 65, 510, 1.68f, .07f, 4);
            float eject = heavy ? .405f : .144f;
            t.Rustle(eject, .178f, 920, 4300, .55f, .012f);
            t.Bell(eject, 1932, .093f, .16f);
            t.Rustle(eject + .122f, .089f, 360, 3100, .81f);
            t.Save(heavy ? "shotgun" : "rifle", heavy ? .46f : .39f, .226f);
        }
        t = new Track(1.17f);
        t.Rustle(0, .83f, 380, 4200, 1, .009f);
        t.Tone(.02f, .44f, 103, 53, .42f);
        t.Tone(.023f, .9f, 1630, 1290, .123f, .023f, 3.8f);
        t.Save("flash", .215f, .19f);
        t = new Track(.115f);
        t.Rustle(0, .07f, 250, 3800, 1);
        t.Tone(.008f, .085f, 485, 210, .42f);
        t.Save("click", .138f);
        t = new Track(3.19f);
        t.Roar();
        t.Save("roar", .35f, .21f);
        t = new Track(.54f);
        t.Rustle(0, .34f, 64, 1010, 2.59f);
        t.Tone(0, .321f, 168, 64, .81f, .024f, 3.3f, .86f, 11);
        t.Save("hurt", .256f);
        t = new Track(1.06f);
        t.Rustle(0, .14f, 510, 4200, 1);
        t.Bell(.062f, 440, .66f, .39f);
        t.Bell(.155f, 587.33f, .68f, .48f);
        t.Bell(.233f, 740, .6f, .73f);
        t.Save("upgrade", .165f, .08f);
        t = new Track(2.81f);
        t.Bell(0, 293.66f, .65f, 1.87f);
        t.Bell(.31f, 440, .61f, 1.64f);
        t.Bell(.65f, 587.33f, .54f, 1.91f);
        t.Save("dawn", .113f, .22f);
        t = new Track(3.1f);
        t.Tone(0, 2.39f, 71, 73.42f, .95f, .179f, .29f, 1.55f, .18f);
        t.Tone(.102f, 2.37f, 107, 110.2f, .57f, .17f, .33f, 1.4f, .15f);
        t.Rustle(0, 2.56f, 83, 670, .47f, .119f, 1);
        t.Save("horn", .245f, .23f);
        foreach (bool win in new[] { true, false })
        {
            t = new Track(3.75f);
            var melody = win ? new[] { 293.66f, 369.99f, 440f, 587.33f } : new[] { 293.66f, 261.63f, 220f, 146.83f };
            for (int i = 0; i < melody.Length; i++)
            {
                float at = i * (win ? .178f : .342f);
                t.Bell(at, melody[i], .57f, 1.63f);
                t.Tone(at, 2.52f, melody[i] * .495f, melody[i] * .5f, .35f, .16f, 2.62f, .49f);
            }
            t.Tone(.1f, 3.25f, 73.42f, win ? 73.42f : 51f, .48f, .24f, 1.41f, .78f);
            t.Save(win ? "win" : "loss", .18f, .205f);
        }
    }
}
