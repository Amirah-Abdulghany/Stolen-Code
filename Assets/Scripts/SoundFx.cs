using UnityEngine;

// Little sound effects made from pure tones, so the game needs no audio files.
//
//   SoundFx.Tick();      // countdown tick
//   SoundFx.Success();   // puzzle solved
//
// Want real sounds instead? Replace the body of any method with
// Source.PlayOneShot(yourAudioClip).
public static class SoundFx
{
    const int SampleRate = 44100;

    static AudioSource source;
    static AudioClip tick, urgentBeep, alarm, success, error, victory, defeat, click;

    public static void Tick()       { Play(ref tick, "Tick", () => Tone(0.05f, 1000, 1000, false, 0.35f), 0.6f); }
    public static void UrgentBeep() { Play(ref urgentBeep, "Urgent", () => Tone(0.12f, 1500, 1500, true, 0.25f), 0.8f); }
    public static void Alarm()      { Play(ref alarm, "Alarm", () => Tone(0.7f, 600, 1200, true, 0.22f), 0.8f); }
    public static void Error()      { Play(ref error, "Error", () => Tone(0.35f, 160, 110, true, 0.3f), 0.9f); }
    public static void Click()      { Play(ref click, "Click", () => Tone(0.03f, 700, 500, false, 0.3f), 0.5f); }
    public static void Success()    { Play(ref success, "Success", () => Melody(new float[] { 660, 880, 1320 }, 0.09f), 0.8f); }
    public static void Victory()    { Play(ref victory, "Victory", () => Melody(new float[] { 523, 659, 784, 1047, 784, 1047 }, 0.14f), 0.9f); }
    public static void Defeat()     { Play(ref defeat, "Defeat", () => Melody(new float[] { 392, 330, 262, 196 }, 0.25f), 0.9f); }

    // ---- how the sounds are made ----

    // Every scene gets its own invisible speaker the first time a sound plays.
    static AudioSource Source
    {
        get
        {
            if (source == null)
            {
                source = new GameObject("Sound FX").AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f; // 2D: same volume wherever the player stands
            }
            return source;
        }
    }

    // Builds the clip the first time it's needed, then just plays it.
    static void Play(ref AudioClip clip, string name, System.Func<float[]> makeSamples, float volume)
    {
        if (clip == null)
        {
            float[] samples = makeSamples();
            clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
        }
        Source.PlayOneShot(clip, volume);
    }

    // A single tone that slides from startHz to endHz. Square waves sound harsher (alarms, errors).
    static float[] Tone(float seconds, float startHz, float endHz, bool square, float loudness)
    {
        int count = Mathf.CeilToInt(SampleRate * seconds);
        float[] samples = new float[count];
        float phase = 0;

        for (int i = 0; i < count; i++)
        {
            float progress = (float)i / count;
            phase += 2 * Mathf.PI * Mathf.Lerp(startHz, endHz, progress) / SampleRate;

            float wave = Mathf.Sin(phase);
            if (square) wave = Mathf.Sign(wave);

            // Fade in and out very quickly so the sound doesn't "click".
            float fade = Mathf.Min(1f, progress * 40f) * Mathf.Min(1f, (1f - progress) * 8f);
            samples[i] = wave * fade * loudness;
        }
        return samples;
    }

    // Several short tones one after another.
    static float[] Melody(float[] notesHz, float secondsPerNote)
    {
        int perNote = Mathf.CeilToInt(SampleRate * secondsPerNote);
        float[] samples = new float[perNote * notesHz.Length];

        for (int n = 0; n < notesHz.Length; n++)
        {
            float[] note = Tone(secondsPerNote, notesHz[n], notesHz[n], false, 0.35f);
            note.CopyTo(samples, n * perNote);
        }
        return samples;
    }
}
