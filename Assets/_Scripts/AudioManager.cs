using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;
    [Header("UI Icons")]
    [SerializeField] private GameObject musicOnIcon;
    [SerializeField] private GameObject musicOffIcon;

    [SerializeField] private GameObject sfxOnIcon;
    [SerializeField] private GameObject sfxOffIcon;

    [Header("Sources")]
    [SerializeField] private AudioSource _sfxSource;
    [SerializeField] private AudioSource _musicSource;

    [Header("SFX")]
    [SerializeField] private AudioClip moveSound;
    [SerializeField] private AudioClip mergeSound;
    [SerializeField] private AudioClip bigMergeSound;
    [SerializeField] private AudioClip winSound;
    [SerializeField] private AudioClip loseSound;

    [Header("Music")]
    [SerializeField] private AudioClip bgMusic;

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        bool musicOn = PlayerPrefs.GetInt("MusicOn", 1) == 1;
        bool sfxOn = PlayerPrefs.GetInt("SFXOn", 1) == 1;

        _musicSource.mute = !musicOn;
        _sfxSource.mute = !sfxOn;
        UpdateUI();
        PlayMusic();
    }

    // ======================
    // 🎚️ UI
    // ======================

    void UpdateUI()
    {
        bool musicOn = !_musicSource.mute;
        bool sfxOn = !_sfxSource.mute;

        musicOnIcon.SetActive(musicOn);
        musicOffIcon.SetActive(!musicOn);

        sfxOnIcon.SetActive(sfxOn);
        sfxOffIcon.SetActive(!sfxOn);
    }

    // ======================
    // 🎮 SFX
    // ======================

    public void PlayMove()
    {
        PlaySFX(moveSound, 0.9f, 1.05f);
    }

    public void PlayMerge(int value)
    {
        float volume = Mathf.Clamp(value / 256f, 0.2f, 1f);

        PlaySFX(mergeSound, 0.95f, 1.05f, volume);

        if (value >= 128)
            PlaySFX(bigMergeSound, 0.9f, 1f);
    }

    public void PlayWin()
    {
        _musicSource.Stop();
        PlaySFX(winSound);
    }

    public void PlayLose()
    {
        _musicSource.Stop();
        PlaySFX(loseSound);
    }

    private void PlaySFX(AudioClip clip, float pitchMin = 1f, float pitchMax = 1f, float volume = 1f)
    {
        _sfxSource.pitch = Random.Range(pitchMin, pitchMax);
        _sfxSource.PlayOneShot(clip, volume);
    }
    public void ToggleSFX()
    {
        bool isMuted = _sfxSource.mute;
        _sfxSource.mute = !isMuted;

        PlayerPrefs.SetInt("SFXOn", isMuted ? 1 : 0);
        UpdateUI();
    }



    // ======================
    // 🎧 MUSIC
    // ======================

    public void PlayMusic()
    {
        if (bgMusic == null) return;

        _musicSource.clip = bgMusic;
        _musicSource.loop = true;
        _musicSource.volume = 0.3f;
        _musicSource.Play();
    }

    public void StopMusic()
    {
        _musicSource.Stop();
    }

    public void ToggleMusic()
    {
        bool isMuted = _musicSource.mute;
        _musicSource.mute = !isMuted;

        PlayerPrefs.SetInt("MusicOn", isMuted ? 1 : 0);
        UpdateUI();
    }

}
