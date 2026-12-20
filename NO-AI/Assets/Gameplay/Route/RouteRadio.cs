using UnityEngine;

namespace Signa
{
    // Apply gain after the visual package updates its own ambient source.
    [DefaultExecutionOrder(15000)]
    public sealed class RouteRadio : MonoBehaviour
    {
        AudioSource voice;
        AudioSource ambient, canopy, leaves, street, rush;
        AudioSource breath;
        Transform audioRoot;

        bool bound;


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

        public void StopVoice() { if (voice) voice.Stop(); }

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
                    switch (source.clip.name)
                    {
                        case "AirWell": ambient = source; break;
                        case "Canopy": canopy = source; break;
                        case "Leaves": leaves = source; break;
                        case "Ring": street = source; break;
                        case "Rush": rush = source; break;
                        case "Breath841": breath = source; break;
                    }
                }
                SilenceNotebook();
            }
            float gain = IsVoicePlaying ? .22f : 1f;
            var crossing = audioRoot.GetComponent<DroneCrossing>();
            float city = crossing ? CityLayout.MarketBlend(crossing.FeetPosition) : 1;
            if (canopy && street)
            {
                // R2's bed levels are authored by V7. Translate the blend to the new forest gate.
                float streetGain = street.volume;
                float forestBed = streetGain / .94f * Mathf.Sqrt(1 - city) * gain;
                canopy.volume = forestBed;
                if (leaves) leaves.volume = forestBed * .42f;
                street.volume = streetGain * Mathf.Sqrt(city) * gain;
            }
            if (ambient) ambient.volume *= (.24f + .76f * city) * gain;
            if (rush) rush.volume *= gain;
        }

        void OnDisable()
        {
            if (voice) voice.Stop();
        }
    }
}
