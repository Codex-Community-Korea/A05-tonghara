using UnityEngine;

namespace Signa
{
    // Apply gain after the visual package updates its own ambient source.
    [DefaultExecutionOrder(15000)]
    public sealed class RouteRadio : MonoBehaviour
    {
        AudioSource voice;
        AudioSource ambient;
        AudioSource breath;
        Transform audioRoot;
        float ambientVolume;
        bool bound;
        bool ducked;

        public AudioClip CurrentClip => voice ? voice.clip : null;
        public bool IsVoicePlaying => voice && voice.isPlaying;

        public void Initialize(Transform owner)
        {
            audioRoot = owner;
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0;
            voice.priority = 0;
            voice.volume = .85f;
        }

        public float Broadcast(string key)
        {
            AudioClip clip = Resources.Load<AudioClip>("SignaRadio/" + key);
            if (!clip) return 0;
            voice.Stop();
            voice.clip = clip;
            voice.Play();
            return clip.length;
        }

        public void PlayNotebook()
        {
            if (!breath) return;
            breath.mute = false;
            breath.loop = true;
            breath.Play();
        }

        public void SilenceNotebook()
        {
            if (!breath) return;
            breath.Stop();
            breath.mute = true;
        }

        void LateUpdate()
        {
            if (!bound)
            {
                bound = true;
                foreach (AudioSource source in audioRoot.GetComponentsInChildren<AudioSource>())
                {
                    if (!source.clip) continue;
                    if (source.clip.name == "AirWell")
                    {
                        ambient = source;
                        ambientVolume = source.volume;
                    }
                    else if (source.clip.name == "Breath841")
                        breath = source;
                }
                SilenceNotebook();
            }
            if (!ambient) return;
            bool speaking = IsVoicePlaying;
            if (speaking || ducked)
                ambient.volume = speaking ? ambientVolume * .22f : ambientVolume;
            ducked = speaking;
        }

        void OnDisable()
        {
            if (ambient && ducked) ambient.volume = ambientVolume;
            if (voice) voice.Stop();
        }
    }
}
