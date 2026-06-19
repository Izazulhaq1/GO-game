using UnityEngine;

/// <summary>
/// Manages all game audio including sound effects.
/// Generates simple procedural sounds using AudioClip.Create 
/// (no external audio files needed).
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    private AudioSource audioSource;
    
    // Sound effect clips (generated procedurally)
    private AudioClip placeSound;
    private AudioClip captureSound;
    private AudioClip gameOverSound;
    private AudioClip buttonClickSound;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.volume = 0.5f;
            
            GenerateSounds();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Generate all sound effects procedurally.
    /// </summary>
    private void GenerateSounds()
    {
        placeSound = SoundGenerator.GenerateStonePlace();
        captureSound = SoundGenerator.GenerateCapture();
        gameOverSound = SoundGenerator.GenerateGameOver();
        buttonClickSound = SoundGenerator.GenerateButtonClick();
    }

    /// <summary>
    /// Play the stone placement sound.
    /// </summary>
    public void PlayPlaceSound()
    {
        PlaySound(placeSound, 0.6f);
    }

    /// <summary>
    /// Play the stone capture sound.
    /// </summary>
    public void PlayCaptureSound()
    {
        PlaySound(captureSound, 0.7f);
    }

    /// <summary>
    /// Play the game over sound.
    /// </summary>
    public void PlayGameOverSound()
    {
        PlaySound(gameOverSound, 0.8f);
    }

    /// <summary>
    /// Play the button click sound.
    /// </summary>
    public void PlayButtonClick()
    {
        PlaySound(buttonClickSound, 0.4f);
    }

    /// <summary>
    /// Play a sound clip at the specified volume.
    /// </summary>
    private void PlaySound(AudioClip clip, float volume)
    {
        if (clip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clip, volume);
        }
    }
}