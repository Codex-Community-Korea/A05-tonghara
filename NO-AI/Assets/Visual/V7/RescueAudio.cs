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

        [SerializeField, Range(0, 1)] float environmentVolume = .38f;
        DroneCrossing crossing;
        GrayboxRoute route;
        AudioSource garden, city, wind, impact;
        AudioClip deck;
        float blend;
        bool landingPending, released, final, wasFinal;

        bool AtNotebook => route && route.isActiveAndEnabled && route.IsFinalAttempt;
        float GateMix => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-13f, -5f, crossing.FeetPosition.z));

        AudioSource Bed(string name)
        {
            var source = Channel(0);
            source.clip = Clip(name);
            source.loop = true;
            return source;
        }

        static void Begin(AudioSource source)
        {
            if (source.clip && !source.isPlaying) source.Play();
        }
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
            route = crossing.GetComponent<GrayboxRoute>();
            garden = Bed("Canopy");
            city = Bed("Ring");
            wind = Bed("Rush");
            impact = Channel(signalVolume);
            deck = Clip("Deck");
            music = Channel(0);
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
            if (laptop || (radioOnStart && (!route || route.RadioVisible))) Broadcast(laptop);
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
            crossing.Retried += ResetSounds;
            blend = GateMix;
            final = AtNotebook;
            released = crossing.State == State.Released;
            Mix();
            Begin(music);
            Begin(garden);
            Begin(city);
            Begin(wind);
            warned = crossing.State == State.Linked && crossing.Progress >= DroneCrossing.WarningProgress;
        }

        void OnDisable()
        {
            if (subscribed && crossing)
            {
                crossing.StateChanged -= Changed;
                crossing.Retried -= ResetSounds;
            }
            if (garden) garden.Stop();
            if (city) city.Stop();
            if (wind) wind.Stop();
            if (impact) impact.Stop();
            landingPending = false;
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

        void ResetSounds()
        {
            // Ready arrives before Retried, even after a mid-flight reset.
            landingPending = released = warned = wasFinal = final = false;
            signal.Stop();
            impact.Stop();
            wind.volume = 0;
            StopRadio();
        }

        void Changed(State state)
        {
            warned = false;
            switch (state)
            {
                case State.Linked:
                    final = AtNotebook;
                    landingPending = released = false;
                    impact.Stop();
                    Cue(latch);
                    break;
                case State.Released: released = true; Cue(slip); break;
                case State.Recalled: Cue(recall); break;
                case State.FinalLinked: StopRadio(); Cue(resolve); break;
                case State.Ready:
                    landingPending = released;
                    released = false;
                    if (signal.clip != slip) signal.Stop();
                    break;
            }
        }

        void Mix()
        {
            float dt = Time.deltaTime;
            blend = Mathf.MoveTowards(blend, GateMix, dt * 2f);
            garden.volume = environmentVolume * Mathf.Sqrt(1 - blend);
            city.volume = environmentVolume * .82f * Mathf.Sqrt(blend);
            music.volume = musicVolume * (.24f + .76f * blend);
            bool flying = crossing.State == State.Linked || crossing.State == State.Released;
            float speed = flying ? Mathf.Clamp01(crossing.Velocity.magnitude / 8f) : 0;
            wind.volume = Mathf.MoveTowards(wind.volume, signalVolume * .48f * speed, dt * 1.6f);
            impact.volume = signalVolume * .85f;
            signal.volume = signalVolume;
            radio.volume = radioVolume * (signal.isPlaying ? .45f : 1f) * (laptop ? 1f : 1f - blend);
        }

        void LateUpdate()
        {
            if (!subscribed || !crossing) return;
            bool notebook = AtNotebook;
            if (notebook && !wasFinal) PlayLaptop();
            wasFinal = notebook;
            if (landingPending)
            {
                landingPending = false;
                if (crossing.IsGrounded && deck)
                {
                    impact.clip = deck;
                    impact.Play();
                }
            }
            if (crossing.State == State.Linked && !final && !notebook && !warned &&
                crossing.Progress >= DroneCrossing.WarningProgress)
            {
                warned = true;
                Cue(edge);
            }
            Mix();
        }
    }
}
