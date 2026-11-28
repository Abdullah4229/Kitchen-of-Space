using System;
using UnityEngine;

namespace SpaceKitchen.Managers
{
    /// <summary>
    /// Centralized 2D Audio Manager for Space Kitchen.
    /// Automatically synthesizes crisp retro-space AudioClips in memory if custom clips are not assigned,
    /// ensuring immediate zero-latency audio feedback with zero GC allocations during gameplay.
    /// Phase 14: Separate music channel (procedural cozy ambient loop when no clip is assigned),
    /// independent SFX / Music volume + mute settings persisted in PlayerPrefs.
    /// </summary>
    [DisallowMultipleComponent]
    public class SoundManager2D : MonoBehaviour
    {
        public static SoundManager2D Instance { get; private set; }

        [Header("Volume & Mute")]
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.65f;
        [SerializeField] private bool isMuted;

        [Header("Background Music (Section 3.2 - Multi-Track Space Lounge Playlist)")]
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.45f;
        [SerializeField] private bool isMusicMuted;
        [Tooltip("Optional single custom music loop. If musicPlaylist has tracks, the playlist is played sequentially.")]
        [SerializeField] private AudioClip musicClip;
        [Tooltip("Sequential space restaurant soundtrack playlist (Lunch Break on Mars & Morning in the Mess Hall).")]
        [SerializeField] private AudioClip[] musicPlaylist;
        [SerializeField] private float musicFadeSpeed = 1.6f;

        private int currentTrackIndex;

        [Header("Optional Custom AudioClips (Auto-Synthesized if Null)")]
        [SerializeField] private AudioClip grabClip;
        [SerializeField] private AudioClip releaseClip;
        [SerializeField] private AudioClip bounceClip;
        [SerializeField] private AudioClip chopCompleteClip;
        [SerializeField] private AudioClip potDropClip;
        [SerializeField] private AudioClip potRejectClip;
        [SerializeField] private AudioClip cookCompleteClip;
        [SerializeField] private AudioClip serviceBoxClip;
        [SerializeField] private AudioClip cashRegisterClip;
        [SerializeField] private AudioClip customerAngryClip;
        [SerializeField] private AudioClip trashClip;
        [SerializeField] private AudioClip buttonClickClip;
        [SerializeField] private AudioClip dayCompleteClip;
        [SerializeField] private AudioClip chompClip;
        [SerializeField] private AudioClip customerArriveClip;

        private AudioSource sfxSource;
        private AudioSource musicSource;
        private float lastBounceSoundTime;
        private float musicFadeMultiplier;
        private const int SampleRate = 44100;
        private const int MusicSampleRate = 22050;

        public bool IsMuted => isMuted;
        public bool IsMusicMuted => isMusicMuted;
        public float SfxVolume => sfxVolume;
        public float MusicVolume => musicVolume;

        /// <summary>
        /// Raised whenever any audio setting changes (so settings UI can stay in sync).
        /// </summary>
        public event Action OnAudioSettingsChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureMusicManagerInScene()
        {
            if (Instance != null) return;
            var existing = FindAnyObjectByType<SoundManager2D>();
            if (existing != null)
            {
                Instance = existing;
                return;
            }
            var go = new GameObject("SoundManager");
            Instance = go.AddComponent<SoundManager2D>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // Preserve any serialized music tracks before removing duplicate component
                if ((Instance.musicPlaylist == null || Instance.musicPlaylist.Length == 0) &&
                    musicPlaylist != null && musicPlaylist.Length > 0)
                {
                    Instance.SetMusicPlaylist(musicPlaylist);
                }
                else if (Instance.musicClip == null && musicClip != null)
                {
                    Instance.SetSingleMusicClip(musicClip);
                }

                // IMPORTANT: Only destroy this component (never Destroy(gameObject)) if attached to a shared
                // container like [Managers] that also holds GameManager2D, ObjectPoolManager2D, RoomNavigationManager2D, etc.
                if (GetComponents<MonoBehaviour>().Length > 1)
                {
                    Destroy(this);
                }
                else
                {
                    Destroy(gameObject);
                }
                return;
            }

            Instance = this;
            if (transform.parent == null && GetComponents<MonoBehaviour>().Length <= 1)
            {
                DontDestroyOnLoad(gameObject);
            }

            sfxSource = GetComponent<AudioSource>();
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
            }

            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f; // 2D sound

#if UNITY_EDITOR
            AutoAssignEditorMusicTracksIfEmpty();
#endif

            LoadAudioSettings();
            EnsureProceduralClips();
            SetupMusicSource();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (musicSource == null) return;

            // Smooth fade-in on start and when unmuting; uses unscaled time so it works while paused.
            float target = isMusicMuted ? 0f : 1f;
            if (!Mathf.Approximately(musicFadeMultiplier, target))
            {
                musicFadeMultiplier = Mathf.MoveTowards(musicFadeMultiplier, target, Time.unscaledDeltaTime * musicFadeSpeed);
                ApplyMusicVolume();
            }

            // Advance to the next track in the playlist when the current track finishes
            if (HasValidPlaylist(out int validCount) && validCount > 1 && !musicSource.loop)
            {
                if (!musicSource.isPlaying && musicSource.clip != null && Application.isFocused)
                {
                    AdvanceToNextPlaylistTrack();
                }
            }
        }

        private void LoadAudioSettings()
        {
            sfxVolume = PlayerPrefs.GetFloat(SaveDataManager2D.KeySfxVolume, sfxVolume);
            musicVolume = PlayerPrefs.GetFloat(SaveDataManager2D.KeyMusicVolume, musicVolume);
            isMuted = PlayerPrefs.GetInt(SaveDataManager2D.KeySfxMuted, isMuted ? 1 : 0) == 1;
            isMusicMuted = PlayerPrefs.GetInt(SaveDataManager2D.KeyMusicMuted, isMusicMuted ? 1 : 0) == 1;
        }

        private void SaveAudioSettings()
        {
            PlayerPrefs.SetFloat(SaveDataManager2D.KeySfxVolume, sfxVolume);
            PlayerPrefs.SetFloat(SaveDataManager2D.KeyMusicVolume, musicVolume);
            PlayerPrefs.SetInt(SaveDataManager2D.KeySfxMuted, isMuted ? 1 : 0);
            PlayerPrefs.SetInt(SaveDataManager2D.KeyMusicMuted, isMusicMuted ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void SetupMusicSource()
        {
            Transform existingChild = transform.Find("MusicSource");
            GameObject musicGo = existingChild != null ? existingChild.gameObject : new GameObject("MusicSource");
            if (existingChild == null)
            {
                musicGo.transform.SetParent(transform, false);
            }

            musicSource = musicGo.GetComponent<AudioSource>();
            if (musicSource == null)
            {
                musicSource = musicGo.AddComponent<AudioSource>();
            }

            musicSource.playOnAwake = false;
            musicSource.spatialBlend = 0f;
            musicSource.priority = 0;
            musicSource.ignoreListenerPause = true;

            AudioClip initialClip = ResolveInitialMusicClip(out bool shouldLoopSingle);
            musicSource.loop = shouldLoopSingle;
            musicSource.clip = initialClip;
            musicFadeMultiplier = 0f;
            ApplyMusicVolume();
            if (initialClip != null)
            {
                musicSource.Play();
            }
        }

        private bool HasValidPlaylist(out int validCount)
        {
            validCount = 0;
            if (musicPlaylist == null || musicPlaylist.Length == 0) return false;
            for (int i = 0; i < musicPlaylist.Length; i++)
            {
                if (musicPlaylist[i] != null) validCount++;
            }
            return validCount > 0;
        }

        private AudioClip ResolveInitialMusicClip(out bool shouldLoopSingle)
        {
            if (HasValidPlaylist(out int validCount))
            {
                shouldLoopSingle = (validCount == 1);
                for (int i = 0; i < musicPlaylist.Length; i++)
                {
                    if (musicPlaylist[i] != null)
                    {
                        currentTrackIndex = i;
                        return musicPlaylist[i];
                    }
                }
            }

            shouldLoopSingle = true;
            if (musicClip == null)
            {
                musicClip = CreateAmbientMusicLoop();
            }
            return musicClip;
        }

        private void AdvanceToNextPlaylistTrack()
        {
            if (musicPlaylist == null || musicPlaylist.Length == 0 || musicSource == null) return;

            int len = musicPlaylist.Length;
            for (int step = 1; step <= len; step++)
            {
                int nextIdx = (currentTrackIndex + step) % len;
                if (musicPlaylist[nextIdx] != null)
                {
                    currentTrackIndex = nextIdx;
                    musicSource.clip = musicPlaylist[nextIdx];
                    musicFadeMultiplier = 0.25f; // Gentle cross-in swell for the new song
                    ApplyMusicVolume();
                    musicSource.Play();
                    return;
                }
            }
        }

        public void SetMusicPlaylist(AudioClip[] clips)
        {
            if (clips == null || clips.Length == 0) return;
            musicPlaylist = clips;
            if (musicPlaylist[0] != null && musicClip == null)
            {
                musicClip = musicPlaylist[0];
            }
            if (musicSource != null)
            {
                AudioClip next = ResolveInitialMusicClip(out bool loopSingle);
                if (next != null && musicSource.clip != next)
                {
                    musicSource.loop = loopSingle;
                    musicSource.clip = next;
                    musicSource.Play();
                }
            }
        }

        public void SetSingleMusicClip(AudioClip clip)
        {
            if (clip == null) return;
            musicClip = clip;
            if (musicSource != null && (musicPlaylist == null || musicPlaylist.Length == 0))
            {
                musicSource.loop = true;
                musicSource.clip = clip;
                musicSource.Play();
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            AutoAssignEditorMusicTracksIfEmpty();
        }

        private void AutoAssignEditorMusicTracksIfEmpty()
        {
            var clip1 = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/Lunch_Break_on_Mars.mp3");
            var clip2 = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/Morning_in_the_Mess_Hall.mp3");
            if (clip1 == null && clip2 == null) return;

            if (musicClip == null)
            {
                musicClip = clip1 != null ? clip1 : clip2;
            }

            bool needsPlaylist = musicPlaylist == null || musicPlaylist.Length < 2 || musicPlaylist[0] == null || musicPlaylist[1] == null;
            if (needsPlaylist && clip1 != null && clip2 != null)
            {
                musicPlaylist = new AudioClip[] { clip1, clip2 };
            }
        }
#endif

        private void ApplyMusicVolume()
        {
            if (musicSource != null)
            {
                musicSource.volume = musicVolume * musicFadeMultiplier;
            }
        }

        private void EnsureProceduralClips()
        {
            if (grabClip == null)
                grabClip = CreateSweepClip("SFX_Grab", 420f, 680f, 0.065f, 0.45f);

            if (releaseClip == null)
                releaseClip = CreateSweepClip("SFX_Release", 540f, 340f, 0.055f, 0.35f);

            if (bounceClip == null)
                bounceClip = CreateSweepClip("SFX_Bounce", 260f, 170f, 0.045f, 0.28f);

            if (chopCompleteClip == null)
                chopCompleteClip = CreateTwoToneClip("SFX_ChopComplete", 587.33f, 880f, 0.08f, 0.12f, 0.5f);

            if (potDropClip == null)
                potDropClip = CreateSweepClip("SFX_PotDrop", 310f, 620f, 0.09f, 0.5f);

            if (potRejectClip == null)
                potRejectClip = CreateTwoToneClip("SFX_PotReject", 220f, 165f, 0.08f, 0.12f, 0.45f);

            if (cookCompleteClip == null)
                cookCompleteClip = CreateArpeggioClip("SFX_CookComplete", new float[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.075f, 0.55f);

            if (serviceBoxClip == null)
                serviceBoxClip = CreateTwoToneClip("SFX_ServiceBox", 659.25f, 987.77f, 0.08f, 0.14f, 0.5f);

            if (cashRegisterClip == null)
                cashRegisterClip = CreateArpeggioClip("SFX_CashRegister", new float[] { 659.25f, 783.99f, 987.77f, 1318.5f }, 0.07f, 0.6f);

            if (customerAngryClip == null)
                customerAngryClip = CreateTwoToneClip("SFX_CustomerAngry", 330f, 233.08f, 0.14f, 0.22f, 0.5f);

            if (trashClip == null)
                trashClip = CreateSweepClip("SFX_Trash", 480f, 140f, 0.12f, 0.4f);

            if (buttonClickClip == null)
                buttonClickClip = CreateSweepClip("SFX_ButtonClick", 720f, 920f, 0.04f, 0.4f);

            if (dayCompleteClip == null)
                dayCompleteClip = CreateArpeggioClip("SFX_DayComplete", new float[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f }, 0.09f, 0.6f);

            if (chompClip == null)
                chompClip = CreateTwoToneClip("SFX_Chomp", 290f, 410f, 0.045f, 0.055f, 0.4f);

            if (customerArriveClip == null)
                customerArriveClip = CreateTwoToneClip("SFX_CustomerArrive", 523.25f, 783.99f, 0.07f, 0.11f, 0.45f);
        }

        public void SetMuted(bool muted)
        {
            isMuted = muted;
            SaveAudioSettings();
            OnAudioSettingsChanged?.Invoke();
        }

        public void SetSfxVolume(float volume)
        {
            sfxVolume = Mathf.Clamp01(volume);
            SaveAudioSettings();
            OnAudioSettingsChanged?.Invoke();
        }

        public void SetMusicMuted(bool muted)
        {
            isMusicMuted = muted;
            SaveAudioSettings();
            OnAudioSettingsChanged?.Invoke();
        }

        public void SetMusicVolume(float volume)
        {
            musicVolume = Mathf.Clamp01(volume);
            ApplyMusicVolume();
            SaveAudioSettings();
            OnAudioSettingsChanged?.Invoke();
        }

        public void PlayGrab() => PlayClip(grabClip, 0.85f);
        public void PlayRelease() => PlayClip(releaseClip, 0.75f);

        public void PlayBounce(float impactSpeed = 2f)
        {
            if (Time.unscaledTime - lastBounceSoundTime < 0.06f) return;
            lastBounceSoundTime = Time.unscaledTime;

            float vol = Mathf.Clamp(impactSpeed * 0.15f, 0.15f, 0.65f);
            PlayClip(bounceClip, vol);
        }

        public void PlayChopComplete() => PlayClip(chopCompleteClip, 0.9f);
        public void PlayPotDrop() => PlayClip(potDropClip, 0.9f);
        public void PlayPotReject() => PlayClip(potRejectClip, 0.85f);
        public void PlayCookComplete() => PlayClip(cookCompleteClip, 1.0f);
        public void PlayServiceBox() => PlayClip(serviceBoxClip, 0.9f);
        public void PlayCashRegister() => PlayClip(cashRegisterClip, 1.0f);
        public void PlayCustomerAngry() => PlayClip(customerAngryClip, 0.9f);
        public void PlayTrash() => PlayClip(trashClip, 0.85f);
        public void PlayButtonClick() => PlayClip(buttonClickClip, 0.8f);
        public void PlayDayComplete() => PlayClip(dayCompleteClip, 1.0f);
        public void PlayChomp() => PlayClip(chompClip, 0.75f);
        public void PlayCustomerArrive() => PlayClip(customerArriveClip, 0.85f);

        private void PlayClip(AudioClip clip, float volumeMultiplier = 1f)
        {
            if (isMuted || sfxSource == null || clip == null) return;
            sfxSource.PlayOneShot(clip, sfxVolume * volumeMultiplier);
        }

        private static AudioClip CreateSweepClip(string name, float startFreq, float endFreq, float duration, float amplitude)
        {
            int sampleCount = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            float[] samples = new float[sampleCount];
            float phase = 0f;

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += (2f * Mathf.PI * freq) / SampleRate;

                // Smooth attack and exponential decay envelope
                float env = Mathf.Sin(t * Mathf.PI) * (1f - t * 0.5f);
                samples[i] = Mathf.Sin(phase) * amplitude * env;
            }

            AudioClip clip = AudioClip.Create(name, sampleCount, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateTwoToneClip(string name, float freqA, float freqB, float durA, float durB, float amplitude)
        {
            float totalDur = durA + durB;
            int sampleCount = Mathf.Max(64, Mathf.RoundToInt(SampleRate * totalDur));
            int splitIndex = Mathf.RoundToInt(SampleRate * durA);
            float[] samples = new float[sampleCount];
            float phase = 0f;

            for (int i = 0; i < sampleCount; i++)
            {
                bool isFirst = i < splitIndex;
                float freq = isFirst ? freqA : freqB;
                float localT = isFirst
                    ? (float)i / Mathf.Max(1, splitIndex)
                    : (float)(i - splitIndex) / Mathf.Max(1, sampleCount - splitIndex);

                phase += (2f * Mathf.PI * freq) / SampleRate;
                float env = (1f - localT * 0.75f);
                samples[i] = (Mathf.Sin(phase) * 0.8f + Mathf.Sin(phase * 2f) * 0.2f) * amplitude * env;
            }

            AudioClip clip = AudioClip.Create(name, sampleCount, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateArpeggioClip(string name, float[] notes, float noteDuration, float amplitude)
        {
            int samplesPerNote = Mathf.Max(32, Mathf.RoundToInt(SampleRate * noteDuration));
            int totalSamples = samplesPerNote * notes.Length;
            float[] samples = new float[totalSamples];
            float phase = 0f;

            for (int n = 0; n < notes.Length; n++)
            {
                float freq = notes[n];
                for (int i = 0; i < samplesPerNote; i++)
                {
                    int idx = n * samplesPerNote + i;
                    float localT = (float)i / samplesPerNote;
                    phase += (2f * Mathf.PI * freq) / SampleRate;
                    float env = Mathf.Sin(Mathf.Clamp01(localT * 8f) * Mathf.PI * 0.5f) * (1f - localT * 0.65f);
                    samples[idx] = (Mathf.Sin(phase) * 0.75f + Mathf.Sin(phase * 2f) * 0.25f) * amplitude * env;
                }
            }

            AudioClip clip = AudioClip.Create(name, totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// Synthesizes a deeply relaxing, serene cosmic ambient soundscape (Ebmaj9 - Cm9 - Abmaj7 - Bb6/9)
        /// with lush warm floating pads, soft sub drone, and sparse gentle celestial star chimes.
        /// Zero copyright risk, zero asset memory overhead, and smooth infinite looping.
        /// </summary>
        private static AudioClip CreateAmbientMusicLoop()
        {
            const float chordDuration = 6.2f;
            const float padAttack = 2.2f;
            const float padRelease = 2.4f;

            float[][] chords =
            {
                new float[] { 155.56f, 196.00f, 233.08f, 293.66f, 349.23f }, // Ebmaj9
                new float[] { 130.81f, 155.56f, 196.00f, 233.08f, 293.66f }, // Cm9
                new float[] { 103.83f, 130.81f, 155.56f, 207.65f, 261.63f }, // Abmaj7
                new float[] { 116.54f, 146.83f, 174.61f, 207.65f, 246.94f }  // Bb6/9
            };
            float[] bassRoots = { 77.78f, 65.41f, 51.91f, 58.27f }; // Eb2, C2, Ab1, Bb1

            int chordCount = chords.Length;
            int loopSamples = Mathf.RoundToInt(chordDuration * chordCount * MusicSampleRate);
            int chordSamples = Mathf.RoundToInt(chordDuration * MusicSampleRate);
            int attackSamples = Mathf.RoundToInt(padAttack * MusicSampleRate);
            int releaseSamples = Mathf.RoundToInt(padRelease * MusicSampleRate);
            int voiceSamples = chordSamples + releaseSamples;

            float[] mix = new float[loopSamples];

            for (int c = 0; c < chordCount; c++)
            {
                int start = c * chordSamples;

                // Lush warm cosmic pad: soft harmonic swell with subtle detuning for celestial stereo-like chorus
                for (int n = 0; n < chords[c].Length; n++)
                {
                    AddPhasorVoice(mix, start, voiceSamples, chords[c][n], 0.048f, attackSamples, chordSamples, releaseSamples);
                    AddPhasorVoice(mix, start, voiceSamples, chords[c][n] * 1.0035f, 0.035f, attackSamples, chordSamples, releaseSamples);
                }

                // Deep, comforting warm space sub drone
                AddPhasorVoice(mix, start, voiceSamples, bassRoots[c], 0.095f, attackSamples, chordSamples, releaseSamples);
                AddPhasorVoice(mix, start, voiceSamples, bassRoots[c] * 2f, 0.040f, attackSamples, chordSamples, releaseSamples);

                // Sparse, peaceful star chimes (only 2 gentle floating bells per 6.2s chord)
                float[] chimeTones = { chords[c][3] * 2f, chords[c][4] * 2f };
                int chimeOffset1 = Mathf.RoundToInt(1.8f * MusicSampleRate);
                int chimeOffset2 = Mathf.RoundToInt(4.4f * MusicSampleRate);

                AddPluck(mix, start + chimeOffset1, Mathf.RoundToInt(2.4f * MusicSampleRate), chimeTones[0], 0.038f);
                AddPluck(mix, start + chimeOffset2, Mathf.RoundToInt(2.4f * MusicSampleRate), chimeTones[1], 0.032f);
            }

            // Normalize with comfortable, non-fatiguing soft lounge headroom
            float peak = 0.0001f;
            for (int i = 0; i < loopSamples; i++)
            {
                float a = Mathf.Abs(mix[i]);
                if (a > peak) peak = a;
            }
            float gain = 0.72f / peak;
            for (int i = 0; i < loopSamples; i++)
            {
                mix[i] *= gain;
            }

            AudioClip clip = AudioClip.Create("Music_SpaceAmbientLoop", loopSamples, 1, MusicSampleRate, false);
            clip.SetData(mix, 0);
            return clip;
        }

        private static void AddPhasorVoice(float[] buffer, int startSample, int lengthSamples, float frequency, float amplitude,
                                           int attackSamples, int sustainEndSample, int releaseSamples)
        {
            int total = buffer.Length;
            double w = 2.0 * Math.PI * frequency / MusicSampleRate;
            double cosW = Math.Cos(w);
            double sinW = Math.Sin(w);
            double re = 1.0;
            double im = 0.0;

            for (int i = 0; i < lengthSamples; i++)
            {
                float env;
                if (i < attackSamples)
                {
                    float x = (float)i / attackSamples;
                    env = x * x * (3f - 2f * x); // smoothstep attack
                }
                else if (i < sustainEndSample)
                {
                    env = 1f;
                }
                else
                {
                    float x = 1f - (float)(i - sustainEndSample) / releaseSamples;
                    env = x * x * (3f - 2f * x); // smoothstep release
                }

                // Soft 2nd harmonic for warmth: sin(2a) = 2 sin(a) cos(a)
                float sample = (float)(im + 0.18 * (2.0 * im * re));
                buffer[(startSample + i) % total] += sample * amplitude * env;

                double nRe = re * cosW - im * sinW;
                double nIm = re * sinW + im * cosW;
                re = nRe;
                im = nIm;
            }
        }

        private static void AddPluck(float[] buffer, int startSample, int lengthSamples, float frequency, float amplitude)
        {
            int total = buffer.Length;
            double w = 2.0 * Math.PI * frequency / MusicSampleRate;
            double cosW = Math.Cos(w);
            double sinW = Math.Sin(w);
            double re = 1.0;
            double im = 0.0;
            double decay = Math.Exp(-4.2 / MusicSampleRate); // per-sample exponential decay
            double env = 1.0;
            int attack = Mathf.Max(1, MusicSampleRate / 200); // 5 ms click-free attack

            for (int i = 0; i < lengthSamples; i++)
            {
                float a = i < attack ? (float)i / attack : 1f;
                float sample = (float)(im * 0.8 + 0.2 * (2.0 * im * re));
                buffer[(startSample + i) % total] += sample * amplitude * (float)env * a;

                env *= decay;
                double nRe = re * cosW - im * sinW;
                double nIm = re * sinW + im * cosW;
                re = nRe;
                im = nIm;
            }
        }
    }
}
