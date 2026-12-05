
using UnityEngine;

public class SoundManager : MonoBehaviour
{
    // Jedyna instancja SoundManager dostępna w całej grze.
    public static SoundManager Instance { get; private set; }

    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Volume")]
    [SerializeField, Range(0f, 1f)]
    private float musicVolume = 0.5f;

    [SerializeField, Range(0f, 1f)]
    private float sfxVolume = 1f;


    // Wykonuje się podczas inicjalizacji obiektu.
    private void Awake()
    {
        // Sprawdzamy, czy SoundManager już istnieje.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        // Ustawiamy aktualny obiekt jako jedyną instancję.
        Instance = this;

        // Nie niszczymy menedżera podczas zmiany sceny.
        DontDestroyOnLoad(gameObject);

        // Ustawiamy początkową głośność.
        musicSource.volume = musicVolume;
        sfxSource.volume = sfxVolume;
    }


    // Odtwarzanie efektów dźwiękowych.
    public void PlaySFX(AudioClip clip)
    {
        if (clip == null)
            return;

        sfxSource.PlayOneShot(clip, sfxVolume);
    }


    // Odtwarzanie muzyki w tle.
    public void PlayMusic(AudioClip clip)
    {
        if (clip == null)
            return;

        musicSource.clip = clip;
        musicSource.loop = true;
        musicSource.Play();
    }


    // Zatrzymywanie muzyki.
    public void StopMusic()
    {
        musicSource.Stop();
    }


    // Zmiana głośności muzyki.
    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        musicSource.volume = musicVolume;
    }


    // Zmiana głośności efektów dźwiękowych.
    public void SetSFXVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        sfxSource.volume = sfxVolume;
    }
}
