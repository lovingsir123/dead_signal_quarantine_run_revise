using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace DeadSignal
{
    /// <summary>
    /// Central audio service for ambience, one-shots, footsteps and menu UI feedback.
    /// </summary>
    [NoAutoStaticsCleanup]
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Sources")]
        public AudioSource ambienceSource;
        public AudioSource sfxSource;
        public AudioSource footstepSource;

        [Header("Ambience")]
        public AudioClip ambienceClip;

        [Header("UI")]
        public AudioClip uiHoverClip;
        public AudioClip uiClickClip;
        public AudioClip lockedClip;

        [Header("Gameplay")]
        public AudioClip keycardClip;
        public AudioClip relayClip;
        public AudioClip relayPowerClip;
        public AudioClip gateOpenClip;
        public AudioClip damageClip;
        public AudioClip zombieAttackClip;
        public AudioClip victoryClip;
        public AudioClip defeatClip;
        public AudioClip footstepClip;

        [Header("Zombie")]
        public AudioClip[] zombieGroanClips;

        [Header("Mix")]
        [Range(0f, 1f)] public float masterVolume = 0.82f;
        [Range(0f, 1f)] public float musicVolume = 0.62f;
        public bool muted;

        private const string MasterKey = "ds_master";
        private const string MusicKey = "ds_music";
        private const string MutedKey = "ds_muted";

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            LoadSettings();

            if (ambienceSource != null)
            {
                ambienceSource.loop = true;
                ambienceSource.playOnAwake = false;
                ambienceSource.spatialBlend = 0f;
            }

            if (sfxSource != null)
            {
                sfxSource.playOnAwake = false;
                sfxSource.spatialBlend = 0f;
            }

            if (footstepSource != null)
            {
                footstepSource.playOnAwake = false;
                footstepSource.spatialBlend = 0f;
            }

            ApplyMix();
        }

        private void Start()
        {
            if (ambienceSource != null && ambienceClip != null)
            {
                ambienceSource.clip = ambienceClip;
                ambienceSource.Play();
            }
        }

        public void PlayUiHover()
        {
            PlayOneShot(uiHoverClip, 0.28f, Random.Range(0.97f, 1.03f));
        }

        public void PlayUiClick()
        {
            PlayOneShot(uiClickClip, 0.62f, 1f);
        }

        public void PlayLocked()
        {
            PlayOneShot(lockedClip, 0.55f, 1f);
        }

        public void PlayKeycard()
        {
            PlayOneShot(keycardClip, 0.85f, 1f);
        }

        public void PlayRelay()
        {
            PlayOneShot(relayClip, 0.85f, 1f);
            PlayOneShot(relayPowerClip, 0.55f, 1f);
        }

        public void PlayGate()
        {
            PlayOneShot(gateOpenClip, 0.85f, 1f);
        }

        public void PlayDamage()
        {
            PlayOneShot(damageClip, 0.6f, Random.Range(0.9f, 1.05f));
        }

        public void PlayZombieAttack()
        {
            PlayOneShot(zombieAttackClip, 0.55f, Random.Range(0.85f, 1.05f));
        }

        public void PlayWin()
        {
            PlayOneShot(victoryClip, 0.9f, 1f);
        }

        public void PlayLose()
        {
            PlayOneShot(defeatClip, 0.9f, 1f);
        }

        public void PlayFootstep(bool running)
        {
            if (footstepSource == null || footstepClip == null)
            {
                return;
            }

            footstepSource.pitch = Random.Range(0.82f, 0.98f);
            footstepSource.volume = running ? 0.38f : 0.24f;
            footstepSource.PlayOneShot(footstepClip);
        }

        public void PlayZombieGroan(float distanceToPlayer)
        {
            if (zombieGroanClips == null || zombieGroanClips.Length == 0 || sfxSource == null)
            {
                return;
            }

            float attenuation = Mathf.Clamp01(1f - distanceToPlayer / 16f);
            if (attenuation <= 0.02f)
            {
                return;
            }

            AudioClip clip = zombieGroanClips[Random.Range(0, zombieGroanClips.Length)];
            sfxSource.pitch = Random.Range(0.88f, 1.02f);
            sfxSource.PlayOneShot(clip, 0.48f * attenuation);
            sfxSource.pitch = 1f;
        }

        private void PlayOneShot(AudioClip clip, float volume, float pitch)
        {
            if (clip == null || sfxSource == null)
            {
                return;
            }

            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(clip, volume);
            sfxSource.pitch = 1f;
        }

        public void SetMasterVolume(float value)
        {
            masterVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MasterKey, masterVolume);
            ApplyMix();
        }

        public void SetMusicVolume(float value)
        {
            musicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MusicKey, musicVolume);
            ApplyMix();
        }

        public void SetMuted(bool value)
        {
            muted = value;
            PlayerPrefs.SetInt(MutedKey, muted ? 1 : 0);
            ApplyMix();
        }

        private void ApplyMix()
        {
            AudioListener.volume = muted ? 0f : masterVolume;
            if (ambienceSource != null)
            {
                ambienceSource.volume = musicVolume;
            }
        }

        private void LoadSettings()
        {
            masterVolume = PlayerPrefs.GetFloat(MasterKey, masterVolume);
            musicVolume = PlayerPrefs.GetFloat(MusicKey, musicVolume);
            muted = PlayerPrefs.GetInt(MutedKey, muted ? 1 : 0) == 1;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
