using UnityEngine;

/// <summary>
/// Generates simple procedural sound effects using waveform synthesis.
/// Creates AudioClips from mathematical wave functions.
/// No external audio files are needed.
/// </summary>
public static class SoundGenerator
{
    private static int sampleRate = 44100;

    /// <summary>
    /// Generate a stone placement sound (short, percussive "clack").
    /// Simulates the sound of a Go stone being placed on a wooden board.
    /// </summary>
    public static AudioClip GenerateStonePlace()
    {
        float duration = 0.15f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float envelope = Mathf.Exp(-t * 30f); // Fast decay

            // Mix of frequencies for a wooden "clack" sound
            float sound = 0f;
            sound += Mathf.Sin(2f * Mathf.PI * 800f * t) * 0.5f;   // High tap
            sound += Mathf.Sin(2f * Mathf.PI * 400f * t) * 0.3f;   // Mid resonance
            sound += Mathf.Sin(2f * Mathf.PI * 200f * t) * 0.2f;   // Low thud
            
            // Add some noise for realism
            sound += (Random.Range(-1f, 1f) * 0.1f) * Mathf.Exp(-t * 50f);
            
            samples[i] = sound * envelope;
        }

        return CreateClip("StonePlace", samples);
    }

    /// <summary>
    /// Generate a capture sound (slightly longer, satisfying "clink-scatter").
    /// </summary>
    public static AudioClip GenerateCapture()
    {
        float duration = 0.3f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float envelope = Mathf.Exp(-t * 15f);

            float sound = 0f;
            // Multiple "clinking" tones
            sound += Mathf.Sin(2f * Mathf.PI * 1200f * t) * 0.3f;
            sound += Mathf.Sin(2f * Mathf.PI * 900f * t) * 0.2f;
            sound += Mathf.Sin(2f * Mathf.PI * 600f * t) * 0.3f;
            sound += Mathf.Sin(2f * Mathf.PI * 300f * t) * 0.2f;

            // Slight delayed "rattle" effect
            float rattle = Mathf.Sin(2f * Mathf.PI * 1500f * t) * 
                           Mathf.Exp(-(t - 0.05f) * (t - 0.05f) * 500f) * 0.2f;
            sound += rattle;

            samples[i] = sound * envelope;
        }

        return CreateClip("Capture", samples);
    }

    /// <summary>
    /// Generate a game over sound (ascending or descending chord).
    /// </summary>
    public static AudioClip GenerateGameOver()
    {
        float duration = 1.0f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float envelope = Mathf.Exp(-t * 3f) * Mathf.Min(t * 20f, 1f); // Fade in then decay

            // Pleasant chord (C major: C4, E4, G4)
            float sound = 0f;
            sound += Mathf.Sin(2f * Mathf.PI * 261.63f * t) * 0.4f;  // C4
            sound += Mathf.Sin(2f * Mathf.PI * 329.63f * t) * 0.3f;  // E4
            sound += Mathf.Sin(2f * Mathf.PI * 392.00f * t) * 0.3f;  // G4
            
            // Add a higher octave that fades in later
            float lateEnvelope = Mathf.Max(0f, (t - 0.2f) * 5f) * Mathf.Exp(-(t - 0.2f) * 4f);
            sound += Mathf.Sin(2f * Mathf.PI * 523.25f * t) * 0.2f * lateEnvelope; // C5

            samples[i] = sound * envelope;
        }

        return CreateClip("GameOver", samples);
    }

    /// <summary>
    /// Generate a simple button click sound.
    /// </summary>
    public static AudioClip GenerateButtonClick()
    {
        float duration = 0.05f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float envelope = Mathf.Exp(-t * 60f);

            float sound = Mathf.Sin(2f * Mathf.PI * 1000f * t) * 0.5f +
                          Mathf.Sin(2f * Mathf.PI * 1500f * t) * 0.3f;

            samples[i] = sound * envelope;
        }

        return CreateClip("ButtonClick", samples);
    }

    /// <summary>
    /// Create an AudioClip from sample data.
    /// </summary>
    private static AudioClip CreateClip(string name, float[] samples)
    {
        AudioClip clip = AudioClip.Create(name, samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}