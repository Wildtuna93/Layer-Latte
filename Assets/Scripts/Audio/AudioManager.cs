using System.Collections;
using UnityEngine;

namespace LayerLatte
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager I { get; private set; }

        AudioSource music;
        AudioSource[] sfx;
        int cursor;
        AudioClip buttonClip;
        bool musicStarted;
        bool backgrounded;
        bool musicHeldAfterLoss;
        float musicGain = 1f;
        Coroutine musicRamp;

        public static AudioManager Ensure()
        {
            if (I != null)
            {
                I.ApplyVolumes();
                I.ApplyMusic();
                return I;
            }
            var go = new GameObject("Audio");
            DontDestroyOnLoad(go);
            return go.AddComponent<AudioManager>();
        }

        void Awake()
        {
            if (I != null && I != this)
            {
                Destroy(gameObject);
                return;
            }
            I = this;
            DontDestroyOnLoad(gameObject);
            Synth.Build();
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.playOnAwake = false;
            sfx = new AudioSource[6];
            for (int i = 0; i < sfx.Length; i++)
            {
                sfx[i] = gameObject.AddComponent<AudioSource>();
                sfx[i].playOnAwake = false;
            }
            buttonClip = Resources.Load<AudioClip>("button");
            music.clip = Resources.Load<AudioClip>("music");
            ApplyVolumes();
            ApplyMusic();
        }

        public void ApplyVolumes()
        {
            var save = App.Save;
            music.volume = save.audioVolumes.music * musicGain;
            float effectsVolume = save.sounds ? save.audioVolumes.effects : 0f;
            foreach (var source in sfx) source.volume = effectsVolume;
        }

        public void ApplyMusic()
        {
            if (music.clip == null) return;
            if (!App.Save.music || backgrounded)
            {
                music.Pause();
                if (!musicHeldAfterLoss) CancelMusicRamp();
                return;
            }
            if (musicHeldAfterLoss) return;
            if (!music.isPlaying)
            {
                if (musicStarted) music.UnPause();
                else
                {
                    music.Play();
                    musicStarted = true;
                }
            }
            if (musicRamp == null && (music.pitch < 1f || musicGain < 1f))
                musicRamp = StartCoroutine(RampMusic(1f, 1f, 1.15f));
        }

        public void PauseForBackground()
        {
            backgrounded = true;
            ApplyMusic();
        }

        public void ResumeFromBackground()
        {
            backgrounded = false;
            ApplyMusic();
        }

        public void SlowMusicOnLoss()
        {
            if (musicHeldAfterLoss) return;
            musicHeldAfterLoss = true;
            CancelMusicRamp();
            const float idlePitch = 0.08f;
            if (music.isPlaying && music.volume > 0f)
                musicRamp = StartCoroutine(RampMusic(idlePitch, 0f, 1.9f));
            else
            {
                music.Pause();
                SetMusicPlayback(idlePitch, 0f);
            }
        }

        IEnumerator RampMusic(float targetPitch, float targetGain, float duration)
        {
            bool slowing = musicHeldAfterLoss;
            float initialPitch = music.pitch;
            float initialGain = musicGain;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                float t = elapsed / duration;
                float pitchProgress = slowing ? t * t : 1f - (1f - t) * (1f - t);
                float gainProgress = slowing ? t * t * t : t * t;
                SetMusicPlayback(Mathf.Lerp(initialPitch, targetPitch, pitchProgress),
                    Mathf.Lerp(initialGain, targetGain, gainProgress));
                yield return null;
            }
            SetMusicPlayback(targetPitch, targetGain);
            if (slowing) music.Pause();
            musicRamp = null;
        }

        public void ResumeMusicAfterLoss()
        {
            if (!musicHeldAfterLoss) return;
            CancelMusicRamp();
            musicHeldAfterLoss = false;
            ApplyMusic();
        }

        void CancelMusicRamp()
        {
            if (musicRamp == null) return;
            StopCoroutine(musicRamp);
            musicRamp = null;
        }

        void SetMusicPlayback(float pitch, float gain)
        {
            music.pitch = pitch;
            musicGain = gain;
            music.volume = App.Save.audioVolumes.music * gain;
        }

        public void Click() { Play(buttonClip != null ? buttonClip : Synth.Click); }

        public void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null || App.Save == null || !App.Save.sounds || App.Save.audioVolumes.effects <= 0f) return;
            var src = sfx[cursor];
            cursor = (cursor + 1) % sfx.Length;
            src.pitch = pitch;
            src.PlayOneShot(clip, volume);
            src.pitch = 1f;
        }

        public void Pour(char code)
        {
            Pour(code, 1f);
        }

        public void Pour(char code, float pitch)
        {
            AudioClip clip = code == 'F' ? Synth.PourFoam : (code == 'S' || code == 'K' ? Synth.PourThick : Synth.Pour);
            Play(clip, 0.4f, pitch);
        }
    }
}
