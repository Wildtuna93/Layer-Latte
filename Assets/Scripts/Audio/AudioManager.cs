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

        public static AudioManager Ensure()
        {
            if (I != null) return I;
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
            music.volume = 0.5f;
            music.playOnAwake = false;
            sfx = new AudioSource[6];
            for (int i = 0; i < sfx.Length; i++)
            {
                sfx[i] = gameObject.AddComponent<AudioSource>();
                sfx[i].playOnAwake = false;
            }
            buttonClip = Resources.Load<AudioClip>("button");
            var song = Resources.Load<AudioClip>("music");
            if (song != null)
            {
                music.clip = song;
                PlayMusic();
            }
        }

        public void PlayMusic()
        {
            if (music.clip == null || music.isPlaying) return;
            if (!App.Save.music) return;
            music.Play();
            musicStarted = true;
        }

        public void ApplyMusic()
        {
            if (music.clip == null) return;
            if (App.Save.music && !Clock.Frozen) PlayMusic();
            else music.Pause();
        }

        public void PauseForBackground()
        {
            if (music.isPlaying) music.Pause();
        }

        public void ResumeFromBackground()
        {
            if (App.Save.music && music.clip != null && musicStarted) music.UnPause();
        }

        public void Click() { Play(buttonClip != null ? buttonClip : Synth.Click); }
        public void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null || App.Save == null || !App.Save.sounds) return;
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
