using UnityEngine;

// Звуки событий и фоновая музыка. Синглтон, как GameManager:
// var audio = AudioManager.Instance; audio.PlayOneShot(audio.bumper);
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    public AudioClip launch, bumper, drain;
    public AudioClip music;
    [Range(0f, 1f)] public float musicVolume = 0.4f;
    [Tooltip("Временно выключена. Включить: галочка здесь (в обеих сценах) или true в коде + Pinball → Build Prototype")]
    public bool playMusic = false;

    AudioSource sfx;

    void Awake()
    {
        Instance = this;
        // Два «динамика» (аналог AudioStreamPlayer в Godot): один под короткие звуки, второй крутит музыку по кругу
        sfx = gameObject.AddComponent<AudioSource>();
        var bgm = gameObject.AddComponent<AudioSource>();
        bgm.clip = music;
        bgm.loop = true;
        bgm.volume = musicVolume;
        if (playMusic) bgm.Play();
    }

    // PlayOneShot не обрывает звук, который ещё играет: удары по бамперам накладываются друг на друга
    public void PlayOneShot(AudioClip clip) => sfx.PlayOneShot(clip);
}
