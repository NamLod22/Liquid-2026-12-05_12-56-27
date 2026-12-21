using UnityEngine;
using LiquidSort.Core;

namespace LiquidSort.Visuals
{
    /// <summary>
    /// Synthesizes clean procedural sound effects and ambient lab music at runtime.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => Instance = null;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private AudioSource _sfxSource;
        private AudioSource _musicSource;

        private AudioClip _selectClip;
        private AudioClip _deselectClip;
        private AudioClip _pourClip;
        private AudioClip _tubeCompleteClip;
        private AudioClip _levelWinClip;
        private AudioClip _gameOverClip;
        private AudioClip _invalidClip;
        private AudioClip _clickClip;
        private AudioClip _boosterClip;
        private AudioClip _warningClip;
        private AudioClip _goldClip;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _musicSource.loop = true;

            BuildProceduralClips();
            ApplyVolumes();

            if (!SaveSystem.MusicMuted && _musicSource.clip != null)
            {
                _musicSource.Play();
            }
        }

        public void ApplyVolumes()
        {
            _sfxSource.volume = SaveSystem.SfxMuted ? 0f : SaveSystem.SfxVolume;
            _musicSource.volume = SaveSystem.MusicMuted ? 0f : SaveSystem.MusicVolume * 0.35f;

            if (!SaveSystem.MusicMuted && !_musicSource.isPlaying && _musicSource.clip != null)
            {
                _musicSource.Play();
            }
            else if (SaveSystem.MusicMuted && _musicSource.isPlaying)
            {
                _musicSource.Pause();
            }
        }

        public void PlaySelect() => PlaySfx(_selectClip, 0.7f);
        public void PlayDeselect() => PlaySfx(_deselectClip, 0.55f);
        public void PlayPour() => PlaySfx(_pourClip, 0.75f);
        public void PlayTubeComplete() => PlaySfx(_tubeCompleteClip, 0.85f);
        public void PlayLevelWin() => PlaySfx(_levelWinClip, 0.9f);
        public void PlayGameOver() => PlaySfx(_gameOverClip, 0.85f);
        public void PlayInvalid() => PlaySfx(_invalidClip, 0.65f);
        public void PlayClick() => PlaySfx(_clickClip, 0.6f);
        public void PlayBooster() => PlaySfx(_boosterClip, 0.85f);
        public void PlayEventWarning() => PlaySfx(_warningClip, 0.75f);
        public void PlayGoldEarned() => PlaySfx(_goldClip, 0.8f);

        private void PlaySfx(AudioClip clip, float scale)
        {
            if (clip == null || SaveSystem.SfxMuted) return;
            _sfxSource.PlayOneShot(clip, SaveSystem.SfxVolume * scale);
        }

        private void BuildProceduralClips()
        {
            _selectClip = CreateToneClip("Select", 0.08f, t => Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(520f, 780f, t / 0.08f) * t), 0.35f);
            _deselectClip = CreateToneClip("Deselect", 0.07f, t => Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(620f, 410f, t / 0.07f) * t), 0.25f);
            _clickClip = CreateToneClip("Click", 0.05f, t => Mathf.Sin(2f * Mathf.PI * 660f * t), 0.25f);
            _invalidClip = CreateToneClip("Invalid", 0.14f, t => Mathf.Sin(2f * Mathf.PI * 190f * t) * 0.7f + Mathf.Sin(2f * Mathf.PI * 145f * t) * 0.3f, 0.35f);

            // Liquid pour bubble sweep
            _pourClip = CreateToneClip("Pour", 0.36f, t =>
            {
                float progress = t / 0.36f;
                float freq = Mathf.Lerp(360f, 740f, progress) + Mathf.Sin(t * 55f) * 45f;
                return Mathf.Sin(2f * Mathf.PI * freq * t);
            }, 0.32f);

            // Tube complete chime (2-note arpeggio)
            _tubeCompleteClip = CreateArpeggioClip("TubeComplete", new[] { 587.33f, 880f }, 0.11f, 0.4f);

            // Level win fanfare (C-E-G-C)
            _levelWinClip = CreateArpeggioClip("LevelWin", new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.12f, 0.45f);

            // Game over descending chime
            _gameOverClip = CreateArpeggioClip("GameOver", new[] { 392.00f, 329.63f, 246.94f }, 0.16f, 0.45f);

            // Booster activation chime
            _boosterClip = CreateArpeggioClip("Booster", new[] { 659.25f, 987.77f }, 0.08f, 0.4f);

            // Event warning double-beep
            _warningClip = CreateArpeggioClip("Warning", new[] { 440f, 440f }, 0.11f, 0.35f);

            // Gold earned sparkle
            _goldClip = CreateArpeggioClip("Gold", new[] { 880f, 1174.66f, 1396.91f }, 0.07f, 0.38f);

            // Soft looping ambient pad
            _musicSource.clip = CreateAmbientPadClip();
        }

        private static AudioClip CreateToneClip(string name, float duration, System.Func<float, float> waveFn, float gain)
        {
            const int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(duration * sampleRate));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float env = Mathf.Sin(Mathf.PI * (i / (float)samples));
                data[i] = waveFn(t) * env * gain;
            }
            var clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateArpeggioClip(string name, float[] freqs, float noteDur, float gain)
        {
            const int sampleRate = 22050;
            int noteSamples = Mathf.RoundToInt(noteDur * sampleRate);
            int totalSamples = noteSamples * freqs.Length + Mathf.RoundToInt(0.15f * sampleRate);
            float[] data = new float[totalSamples];

            for (int n = 0; n < freqs.Length; n++)
            {
                int start = n * noteSamples;
                int len = Mathf.RoundToInt((noteDur + 0.14f) * sampleRate);
                for (int i = 0; i < len && start + i < totalSamples; i++)
                {
                    float t = i / (float)sampleRate;
                    float env = Mathf.Exp(-t * 7f) * Mathf.Min(1f, t * 40f);
                    data[start + i] += Mathf.Sin(2f * Mathf.PI * freqs[n] * t) * env * gain;
                }
            }

            var clip = AudioClip.Create(name, totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateAmbientPadClip()
        {
            const int sampleRate = 22050;
            const float duration = 4f;
            int samples = Mathf.RoundToInt(duration * sampleRate);
            float[] data = new float[samples];
            float[] chord = { 220f, 277.18f, 329.63f, 440f };

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float sum = 0f;
                for (int c = 0; c < chord.Length; c++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * chord[c] * t);
                }
                float lfo = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 0.25f * t);
                data[i] = (sum / chord.Length) * lfo * 0.18f;
            }
            var clip = AudioClip.Create("AmbientLab", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
