using UnityEngine;

namespace Spiral.UI
{
    /// <summary>Central UI sound bank; clips wired by builder, volume from settings.</summary>
    public class UISoundBank : MonoBehaviour
    {
        public static UISoundBank Instance { get; private set; }
        public AudioClip hover, select, back, sting, unlock, pauseOpen, pauseClose,
            checkpoint, deathToll, secret, menuDrone;
        public AudioSource sfx, music;
        [Range(0f, 1f)] public float musicVolume = 0.55f;

        private void Awake()
        {
            Instance = this;
            if (sfx == null) sfx = gameObject.AddComponent<AudioSource>();
            if (music == null) music = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false; music.playOnAwake = false;
        }

        public void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null || sfx == null) return;
            sfx.pitch = pitch;
            sfx.PlayOneShot(clip, volume);
        }

        public void Hover() => Play(hover, 0.32f, UnityEngine.Random.Range(0.96f, 1.05f));
        public void Select() => Play(select, 0.55f);
        public void Back() { /* v3: silence */ }
        public void Sting() => Play(sting, 0.9f);
        public void Unlock() => Play(unlock, 0.9f);
        public void PauseOpen() => Play(pauseOpen, 0.8f);
        public void PauseClose() => Play(pauseClose, 0.8f);
        public void Checkpoint() => Play(checkpoint, 0.85f);
        public void Death() => Play(deathToll, 1f);
        public void Secret() => Play(secret, 0.9f);

        public void StartMenuMusic()
        {
            if (menuDrone == null || music.isPlaying) return;
            music.clip = menuDrone; music.loop = true; music.volume = 0f;
            music.Play();
            StartCoroutine(UITween.Run(3f,
                e => music.volume = musicVolume * e, UITween.EaseInOut));
        }

        public void StopMenuMusic(float fade = 1.2f)
        {
            if (!music.isPlaying) return;
            float v = music.volume;
            StartCoroutine(UITween.Run(fade, e => music.volume = v * (1f - e),
                UITween.EaseInOut, () => music.Stop()));
        }
    }

}
