using System.Collections;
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
            src.spatialBlend = 0f;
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
            if (_crowd != null) _crowd.volume = _crowdVolume;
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
            if (uiClickClip != null) _events.PlayOneShot(uiClickClip, _sfxVolume * 0.65f);
        }

        public void PlayWhistle()
        {
            if (whistleClip != null) _events.PlayOneShot(whistleClip, _sfxVolume);
        }

        public void OnGoal()
        {
            if (goalCheerClip != null) _events.PlayOneShot(goalCheerClip, _sfxVolume);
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
