using System.Collections.Generic;
using PocketGrid.Data;
using UnityEngine;
using UnityEngine.Pool;

namespace PocketGrid.Runtime
{
    /// <summary>
    /// Decoupled, pooled SFX player listening to an AudioEventChannel ScriptableObject.
    /// Zero allocations in Update().
    /// </summary>
    [Icon("Packages/com.tappytale.pocketgrid/Editor/Studio/Icons/AudioEventChannel.png")]
    public sealed class AudioPoolPlayer : MonoBehaviour
    {
        [SerializeField] private AudioEventChannel audioChannel;
        [SerializeField, Min(4)] private int defaultPoolCapacity = 12;
        [SerializeField, Min(4)] private int maxPoolSize = 32;

        private AudioEventChannel subscribedChannel;
        private ObjectPool<AudioSource> pool;
        private readonly List<AudioSource> activeSources = new List<AudioSource>(32);

        public void SetChannel(AudioEventChannel channel)
        {
            if (audioChannel == channel) return;
            Unsubscribe();
            audioChannel = channel;
            Subscribe();
        }

        private void Awake()
        {
            pool = new ObjectPool<AudioSource>(
                createFunc: CreateSource,
                actionOnGet: OnGetSource,
                actionOnRelease: OnReleaseSource,
                actionOnDestroy: OnDestroySource,
                collectionCheck: false,
                defaultCapacity: defaultPoolCapacity,
                maxSize: maxPoolSize);
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void OnDestroy()
        {
            Unsubscribe();
        }

        private void Subscribe()
        {
            if (!isActiveAndEnabled || !Application.IsPlaying(gameObject) || audioChannel == null || subscribedChannel != null)
                return;

            subscribedChannel = audioChannel;
            subscribedChannel.CueRequested += HandleCueRequested;
            subscribedChannel.ClipRequested += HandleClipRequested;
        }

        private void Unsubscribe()
        {
            if (ReferenceEquals(subscribedChannel, null)) return;
            subscribedChannel.CueRequested -= HandleCueRequested;
            subscribedChannel.ClipRequested -= HandleClipRequested;
            subscribedChannel = null;
        }

        private AudioSource CreateSource()
        {
            var go = new GameObject("PooledAudioSource");
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 4f;
            source.maxDistance = 35f;
            go.SetActive(false);
            return source;
        }

        private static void OnGetSource(AudioSource source)
        {
            if (source != null) source.gameObject.SetActive(true);
        }

        private static void OnReleaseSource(AudioSource source)
        {
            if (source == null) return;
            source.Stop();
            source.clip = null;
            source.outputAudioMixerGroup = null;
            source.gameObject.SetActive(false);
        }

        private static void OnDestroySource(AudioSource source)
        {
            if (source != null) Destroy(source.gameObject);
        }

        private const string SfxVolumePrefKey = "PocketGrid.SfxVolume";
        private static float? cachedSfxVolume;

        public static float MasterSfxVolume
        {
            get
            {
                if (!cachedSfxVolume.HasValue)
                    cachedSfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumePrefKey, 1f));
                return cachedSfxVolume.Value;
            }
            set
            {
                cachedSfxVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(SfxVolumePrefKey, cachedSfxVolume.Value);
            }
        }

        private void HandleCueRequested(AudioCueSO cue, Vector3 position)
        {
            if (this == null || !isActiveAndEnabled || cue == null || pool == null) return;
            AudioClip clip = cue.PickClip();
            if (clip == null) return;

            AudioSource source = pool.Get();
            source.transform.position = position;
            source.clip = clip;
            float sfxScale = cue.mixerGroup == null ? MasterSfxVolume : 1f;
            source.volume = cue.SampleVolume() * sfxScale;
            source.pitch = cue.SamplePitch();
            source.spatialBlend = cue.spatialBlend;
            source.outputAudioMixerGroup = cue.mixerGroup;
            source.Play();
            activeSources.Add(source);
        }

        private void HandleClipRequested(AudioClip clip, Vector3 position, float volume)
        {
            if (this == null || !isActiveAndEnabled || clip == null || pool == null) return;
            AudioSource source = pool.Get();
            source.transform.position = position;
            source.clip = clip;
            source.volume = Mathf.Clamp01(volume) * MasterSfxVolume;
            source.pitch = 1f;
            source.spatialBlend = 0.25f;
            source.outputAudioMixerGroup = null;
            source.Play();
            activeSources.Add(source);
        }

        private void Update()
        {
            for (int i = activeSources.Count - 1; i >= 0; i--)
            {
                AudioSource source = activeSources[i];
                if (source == null)
                {
                    activeSources.RemoveAt(i);
                    continue;
                }

                if (!source.isPlaying)
                {
                    activeSources.RemoveAt(i);
                    pool.Release(source);
                }
            }
        }
    }
}
