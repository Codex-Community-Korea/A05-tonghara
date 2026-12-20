using UnityEngine;
using State = Signa.DroneCrossing.LinkState;

namespace Signa.Visual
{
    [DisallowMultipleComponent]
    public sealed class RescueAudio : MonoBehaviour
    {
        [SerializeField, Range(0, 1)] float musicVolume = .32f;
        [SerializeField, Range(0, 1)] float radioVolume = .46f;
        [SerializeField, Range(0, 1)] float signalVolume = .68f;
        [SerializeField] bool radioOnStart = true;

        DroneCrossing crossing;
        AudioSource music, radio, signal;
        AudioClip latch, edge, slip, recall, resolve;
        bool warned, subscribed, laptop;

        static AudioClip Clip(string id) => Resources.Load<AudioClip>("SignaV7/" + id);

        AudioSource Channel(float gain)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.volume = gain;
            return source;
        }

        void Start()
        {
            crossing = GetComponentInParent<DroneCrossing>();
            if (!crossing) return;
            music = Channel(musicVolume);
            music.clip = Clip("AirWell");
            music.loop = true;
            radio = Channel(radioVolume);
            radio.clip = Clip("Breath841");
            signal = Channel(signalVolume);
            latch = Clip("Latch");
            edge = Clip("Edge");
            slip = Clip("Slip");
            recall = Clip("Recall");
            resolve = Clip("Resolve");
            Connect();
            if (laptop || radioOnStart) Broadcast(laptop);
        }

        void OnEnable()
        {
            if (!music) return;
            Connect();
            if (laptop) Broadcast(true);
        }

        void Connect()
        {
            if (!crossing || subscribed) return;
            subscribed = true;
            crossing.StateChanged += Changed;
            if (music.clip) music.Play();
            warned = crossing.State == State.Linked && crossing.Progress >= DroneCrossing.WarningProgress;
        }

        void OnDisable()
        {
            if (subscribed && crossing) crossing.StateChanged -= Changed;
            subscribed = false;
            if (music) music.Stop();
            if (radio) radio.Stop();
            if (signal) signal.Stop();
        }

        public void PlayRadio() => Broadcast(false);
        public void PlayLaptop() => Broadcast(true);
        public void StopRadio()
        {
            laptop = false;
            if (radio) radio.Stop();
        }

        void Broadcast(bool repeat)
        {
            laptop = repeat;
            if (!radio || !radio.clip || !isActiveAndEnabled) return;
            if (radio.isPlaying && radio.loop == repeat) return;
            radio.Stop();
            radio.loop = repeat;
            radio.Play();
        }

        void Cue(AudioClip clip)
        {
            signal.Stop();
            signal.clip = clip;
            if (clip) signal.Play();
        }

        void Changed(State state)
        {
            warned = false;
            switch (state)
            {
                case State.Linked: Cue(latch); break;
                case State.Released: Cue(slip); break;
                case State.Recalled: Cue(recall); break;
                case State.FinalLinked: StopRadio(); Cue(resolve); break;
                case State.Ready:
                    // Landing can follow release in the same frame.
                    if (signal.clip != slip) signal.Stop();
                    break;
            }
        }

        void LateUpdate()
        {
            if (!subscribed || !crossing) return;
            if (crossing.State == State.Linked && !warned &&
                crossing.Progress >= DroneCrossing.WarningProgress)
            {
                warned = true;
                Cue(edge);
            }
            music.volume = musicVolume;
            signal.volume = signalVolume;
            radio.volume = radioVolume * (signal.isPlaying ? .45f : 1f);
        }
    }
}
