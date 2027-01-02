using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace FootballCareer.Unity
{
    /// <summary>
    /// Commercial-grade match audio controller: stadium crowd loop, dynamic goal cheer,
    /// referee whistle, and UI/SFX volume channels persisted via PlayerPrefs.
    /// Replaces raw Invoke() with safe coroutines and respects AudioMixer if assigned.
    /// </summary>
    public class MatchAudioDirector : MonoBehaviour
    {
        [SerializeField] private AudioMixer audioMixer;
        [SerializeField] private AudioClip crowdLoopClip;
        [SerializeField] private AudioClip goalCheerClip;
        [SerializeField] private AudioClip whistleClip;
        [SerializeField] private AudioClip uiClickClip;
        [SerializeField] private AudioClip introAnthemClip;

        private AudioSource _crowd;
        private AudioSource _events;
        private AudioSource _music;
        private float _sfxVolume = 0.9f;
        private float _crowdVolume = 0.35f;
        private float _musicVolume = 0.55f;
        private Coroutine _whistleRoutine;
        // v2.5: ducking (-6 dB crowd/music under events), SFX pitch
        // variation 0.94-1.06, and a real-voice budget (Antigravity audio).
        private float _duckUntil;
        private int _pitchStep;
        private readonly Queue<float> _voiceEnds = new Queue<float>();
        public const int MaxRealVoices = 24;
        public const float DuckFactor = 0.5f; // -6.02 dB
        public bool IsDucking => Time.unscaledTime < _duckUntil;
        public static float DuckedVolume(float volume, bool ducking) =>
            Mathf.Clamp01(volume * (ducking ? DuckFactor : 1f));
        public static float PitchForStep(int step) =>
            0.94f + 0.03f * (Mathf.Abs(step) % 5); // 0.94,0.97,1.00,1.03,1.06
        public void Duck(float seconds = 1.6f) =>
            _duckUntil = Mathf.Max(_duckUntil, Time.unscaledTime + seconds);
        private bool TryReserveVoice(float clipLength)
        {
            float now = Time.unscaledTime;
            while (_voiceEnds.Count > 0 && _voiceEnds.Peek() <= now) _voiceEnds.Dequeue();
            if (_voiceEnds.Count >= MaxRealVoices) return false;
            _voiceEnds.Enqueue(now + Mathf.Max(0.05f, clipLength));
            return true;
        }
        private void PlayEvent(AudioClip clip, float volume, bool duck)
        {
            if (clip == null || _events == null || !TryReserveVoice(clip.length)) return;
            _events.pitch = PitchForStep(_pitchStep++);
            _events.PlayOneShot(clip, volume);
            if (duck) Duck();
        }
        public static string QaSelfTest()
        {
            var fails = new List<string>();
            void Check(bool c, string n) { if (!c) fails.Add(n); }
            Check(Mathf.Approximately(DuckedVolume(0.8f, true), 0.4f), "duck-6db");
            Check(Mathf.Approximately(DuckedVolume(0.8f, false), 0.8f), "no-duck-passthrough");
            for (int i = 0; i < 10; i++)
            {
                float pitch = PitchForStep(i);
                Check(pitch >= 0.94f && pitch <= 1.06f, $"pitch-range-{i}");
            }
            Check(PitchForStep(0) != PitchForStep(1), "pitch-varies");
            Check(MaxRealVoices == 24, "voice-budget-24");
            Check(CrowdVolumeFor(0.35f, 1f) > CrowdVolumeFor(0.35f, 0f), "crowd-excitement");
            return fails.Count == 0
                ? "QA_AUDIO_OK ducking=-6dB pitch=0.94-1.06 voices<=24"
                : "QA_AUDIO_FAIL " + string.Join(",", fails);
        }

        // Phase 4 dynamic crowd excitement (0..1): sustained target fed by
        // MatchPhase4Controller + decaying spikes from goals/chances/saves.
        private float _excitementTarget = 0.15f;
        private float _excitement = 0.15f;
        private float _excitementSpike;
        public float CrowdExcitement => _excitement;

        /// <summary>Crowd loop volume for a base volume + excitement (QA-tested).</summary>
        public static float CrowdVolumeFor(float baseVolume, float excitement) =>
            Mathf.Clamp01(baseVolume * (0.72f + 0.85f * Mathf.Clamp01(excitement)));

        /// <summary>Crowd loop pitch for an excitement level (QA-tested).</summary>
        public static float CrowdPitchFor(float excitement) =>
            0.95f + 0.11f * Mathf.Clamp01(excitement);

        /// <summary>Sustained excitement level (ball danger / tension), 0..1.</summary>
        public void SetCrowdExcitement(float value) =>
            _excitementTarget = Mathf.Clamp01(value);

        /// <summary>Instant excitement spike that decays over a few seconds.</summary>
        public void AddExcitement(float level) =>
            _excitementSpike = Mathf.Clamp01(Mathf.Max(_excitementSpike, level));

        public void OnChance() => AddExcitement(0.72f);
        public void OnSave() => AddExcitement(0.82f);
        public void OnFoul() => AddExcitement(0.45f); // audible groan/boo swell

        /// <summary>Make sure the crowd loop is actually playing (match start).</summary>
        public void EnsureCrowdPlaying()
        {
            if (_crowd == null) return;
            if (_crowd.clip == null && crowdLoopClip != null) _crowd.clip = crowdLoopClip;
            if (_crowd.clip != null && !_crowd.isPlaying) _crowd.Play();
        }

        private void Update()
        {
            _excitementSpike = Mathf.MoveTowards(_excitementSpike, 0f,
                                                 Time.unscaledDeltaTime * 0.14f);
            float target = Mathf.Max(_excitementTarget, _excitementSpike);
            float rate = target > _excitement ? 3.0f : 0.8f; // fast attack, slow release
            _excitement = Mathf.MoveTowards(_excitement, target,
                                            rate * Time.unscaledDeltaTime);
            bool ducking = IsDucking;
            if (_crowd != null)
            {
                _crowd.volume = DuckedVolume(CrowdVolumeFor(_crowdVolume, _excitement), ducking);
                _crowd.pitch = CrowdPitchFor(_excitement);
            }
            if (_music != null) _music.volume = DuckedVolume(_musicVolume, ducking);
        }

        private void Awake()
        {
            _crowd = AddChannel("Crowd", loop: true);
            _events = AddChannel("SFX", loop: false);
            _music = AddChannel("Music", loop: true);
            LoadVolumeSettings();
        }

        private AudioSource AddChannel(string groupName, bool loop)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.loop = loop;
            src.playOnAwake = false;
            // Stadium events slightly spatial; crowd/music stay 2D beds.
            src.spatialBlend = groupName == "SFX" ? 0.65f : 0f;
            src.dopplerLevel = 0f;
            src.minDistance = 80f; src.maxDistance = 300f; // no audible attenuation across stadium
            if (audioMixer != null)
            {
                var groups = audioMixer.FindMatchingGroups(groupName);
                if (groups.Length > 0) src.outputAudioMixerGroup = groups[0];
            }
            return src;
        }

        public void LoadVolumeSettings()
        {
            bool enabled = PlayerPrefs.GetInt("fe_sound_on", 1) == 1;
            _sfxVolume = PlayerPrefs.GetFloat("fe_vol_sfx", 0.9f);
            _crowdVolume = PlayerPrefs.GetFloat("fe_vol_crowd", 0.35f);
            _musicVolume = PlayerPrefs.GetFloat("fe_vol_music", 0.55f);
            AudioListener.volume = enabled ? PlayerPrefs.GetFloat("fe_vol_master", 1f) : 0f;
            ApplyVolumes();
        }

        public void SetChannelVolumes(float master, float music, float crowd, float sfx, bool enabled)
        {
            _musicVolume = Mathf.Clamp01(music);
            _crowdVolume = Mathf.Clamp01(crowd);
            _sfxVolume = Mathf.Clamp01(sfx);
            AudioListener.volume = enabled ? Mathf.Clamp01(master) : 0f;
            PlayerPrefs.SetInt("fe_sound_on", enabled ? 1 : 0);
            PlayerPrefs.SetFloat("fe_vol_master", Mathf.Clamp01(master));
            PlayerPrefs.SetFloat("fe_vol_music", _musicVolume);
            PlayerPrefs.SetFloat("fe_vol_crowd", _crowdVolume);
            PlayerPrefs.SetFloat("fe_vol_sfx", _sfxVolume);
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            if (_crowd != null) _crowd.volume = CrowdVolumeFor(_crowdVolume, _excitement);
            if (_events != null) _events.volume = _sfxVolume;
            if (_music != null) _music.volume = _musicVolume;
        }

        private void Start()
        {
            if (crowdLoopClip != null)
            {
                _crowd.clip = crowdLoopClip;
                _crowd.Play();
            }
            PlayWhistle();
        }

        public void PlayIntroMusic()
        {
            if (introAnthemClip != null && !_music.isPlaying)
            {
                _music.clip = introAnthemClip;
                _music.Play();
            }
        }

        public void StopMusic()
        {
            if (_music != null && _music.isPlaying) _music.Stop();
        }

        public void PlayUiClick()
        {
            PlayEvent(uiClickClip, _sfxVolume * 0.65f, duck: false);
        }

        public void PlayWhistle()
        {
            PlayEvent(whistleClip, _sfxVolume, duck: true);
        }

        public void OnGoal()
        {
            AddExcitement(1f);
            PlayEvent(goalCheerClip, _sfxVolume, duck: true);
            if (_whistleRoutine != null) StopCoroutine(_whistleRoutine);
            _whistleRoutine = StartCoroutine(DelayedWhistle(2.5f));
        }

        public void OnFullTime()
        {
            if (_whistleRoutine != null) StopCoroutine(_whistleRoutine);
            _whistleRoutine = StartCoroutine(TripleWhistle());
        }

        private IEnumerator DelayedWhistle(float delay)
        {
            yield return new WaitForSeconds(delay);
            PlayWhistle();
        }

        private IEnumerator TripleWhistle()
        {
            PlayWhistle();
            yield return new WaitForSeconds(0.55f);
            PlayWhistle();
            yield return new WaitForSeconds(0.55f);
            PlayWhistle();
        }
    }
}
