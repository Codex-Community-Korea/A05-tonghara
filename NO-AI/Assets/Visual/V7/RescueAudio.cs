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
        AudioClip deck, gate;
        RouteRadio voice;
        QuietStreet street;
        AudioSource march, collar, threat;
        bool turning, pursuing, streetActive;
        float streetGrace;

        void StopStreet()
        {
            if (march && march.isPlaying) march.Stop();
            if (collar && collar.isPlaying) collar.Stop();
            if (threat && threat.isPlaying) threat.Stop();
            turning = pursuing = streetActive = false;
        }

        void MixStreet(bool speaking)
        {
            if (!street) street = crossing.GetComponent<QuietStreet>();
            streetGrace = Mathf.MoveTowards(streetGrace,0,Time.deltaTime);
            if (!street || !street.isActiveAndEnabled || !route || !route.isActiveAndEnabled ||
                street.GameOver || streetGrace>0 || crossing.OnPracticeFlight || crossing.IsDrill ||
                crossing.AtPracticePad || !street.MarketActive ||
                (route.CurrentStage != GrayboxRoute.Stage.Intersection &&
                 route.CurrentStage != GrayboxRoute.Stage.Approach))
            {
                if (streetActive) StopStreet();
                return;
            }
            streetActive = true;
            bool chase = street.Pursuit;
            bool turn = street.Staring;
            float cue = Mathf.Clamp01(street.StopCue);
            bool hold = street.Frozen || cue>=1 || turn || chase;
            float clear = 1-.78f*(speaking ? 1 : duck);
            march.volume = environmentVolume*.77f*clear*(1-.32f*cue);
            collar.volume = signalVolume*.63f*clear;
            threat.volume = signalVolume*.58f*clear;

            // One loop for the whole column. Do not let a tail ring through the stop.
            if (hold)
            {
                if (march.isPlaying) march.Stop();
            }
            else Begin(march);
            if (turn && !turning && !pursuing) Begin(collar);
            if (chase && !pursuing) Begin(threat);
            turning = turn;
            pursuing = chase;
        }
        AudioSource leaves, foot;
        readonly AudioClip[] boards = new AudioClip[3], gravel = new AudioClip[5];
        Vector3 previous;
        float nextStep, strideGain;
        int boardTake, gravelTake;
        bool grounded;
        [SerializeField, Range(0, 1)] float stepVolume = .44f;
        bool gatePlayed;
        float duck, windGain;
        AudioClip cast, catchBolt;
        double pauseEnd = -1;
        bool swinging;
        bool MainFlight => route && route.isActiveAndEnabled &&
            route.CurrentStage == GrayboxRoute.Stage.FirstCrossing;

        void EndSwing()
        {
            swinging = false;
            wind.pitch = 1;
        }
        float blend;
        bool landingPending, released, final, wasFinal;

        bool AtNotebook => route && route.isActiveAndEnabled && route.IsFinalAttempt;
        const float Sill = 3.70f;
        // The trail doubles back south before crossing the west shutter eastbound.
        static bool InMarket(Vector3 p) => p.z>=16f && p.x>=-10.9f;
        static float Approach(Vector3 p) => Mathf.SmoothStep(0,1,
            Mathf.InverseLerp(-16,-10,p.x)*Mathf.InverseLerp(13,17,p.z));
        // RouteRadio remixes this single bed into foliage and street in LateUpdate.
        float GateMix => voice ? 1f : CityLayout.MarketBlend(crossing.FeetPosition);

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
            voice = crossing.GetComponentInChildren<RouteRadio>();
            street = crossing.GetComponent<QuietStreet>();
            march = Bed("MarketStride");
            collar = Channel(0);
            collar.clip = Clip("CollarTurn");
            threat = Channel(0);
            threat.clip = Clip("StreetThreat");
            leaves = Bed("Leaves");
            foot = Channel(0);
            for (int i = 0; i < boards.Length; i++) boards[i] = Clip("Board" + i);
            for (int i = 0; i < gravel.Length; i++) gravel[i] = Clip("Gravel" + i);
            garden = Bed("Canopy");
            city = Bed("Ring");
            wind = Bed("Rush");
            impact = Channel(signalVolume);
            deck = Clip("Deck");
            gate = Clip("Gate");
            gatePlayed = InMarket(crossing.FeetPosition);
            music = Channel(0);
            music.clip = Clip("AirWell");
            music.loop = true;
            radio = Channel(radioVolume);
            radio.clip = Clip("Breath841");
            signal = Channel(signalVolume);
            latch = Clip("Latch");
            cast = Clip("CableCast");
            catchBolt = Clip("CableCatch");
            edge = Clip("Edge");
            slip = Clip("Slip");
            recall = Clip("Recall");
            resolve = Clip("Resolve");
            Connect();
            if (laptop || (!voice && radioOnStart && (!route || route.RadioVisible))) Broadcast(laptop);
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
            ResetWalk();
            blend = GateMix;
            final = AtNotebook;
            released = crossing.State == State.Released;
            Mix();
            Begin(music);
            Begin(garden);
            Begin(leaves);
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
            StopStreet();
            if (garden) garden.Stop();
            if (leaves) leaves.Stop();
            if (foot) foot.Stop();
            if (city) city.Stop();
            if (wind) wind.Stop();
            if (impact) impact.Stop();
            landingPending = false;
            if (wind) EndSwing();
            pauseEnd = -1;
            windGain = duck = 0;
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
            radio.volume = Mathf.Clamp01(1.24f * radioVolume);
            radio.Play();
        }

        void Cue(AudioClip clip)
        {
            signal.Stop();
            signal.clip = clip;
            if (clip)
            {
                signal.volume = CueGain();
                signal.Play();
            }
        }

        void ResetSounds()
        {
            StopStreet();
            streetGrace = .04f;
            // Ready arrives before Retried, even after a mid-flight reset.
            landingPending = released = warned = wasFinal = final = false;
            signal.Stop();
            impact.Stop();
            gatePlayed = InMarket(crossing.FeetPosition);
            ResetWalk();
            EndSwing();
            pauseEnd = -1;
            wind.volume = windGain = 0;
            StopRadio();
        }

        void Changed(State state)
        {
            warned = false;
            bool second = swinging;
            if (second) EndSwing();
            switch (state)
            {
                case State.Linked:
                    final = AtNotebook;
                    // A second link must follow release without a Ready or retry.
                    bool transfer = released && (crossing.PracticeTransfer || (MainFlight && crossing.HasTransferred));
                    swinging = transfer;
                    landingPending = released = false;
                    impact.Stop();
                    // CableCatch contains exactly 5292 frames of lead at 44.1 kHz.
                    // A retry cancels the pending impact through the same source.
                    Cue(transfer && catchBolt ? catchBolt : final || !cast ? latch : cast);
                    break;
                case State.Released:
                    released = true;
                    if (!second && (crossing.IsDrill || (MainFlight && !crossing.HasTransferred)))
                    {
                        signal.Stop();
                        impact.Stop();
                        foot.Stop();
                        pauseEnd = AudioSettings.dspTime + .082;
                    }
                    else Cue(slip); // Practice, second release and subsequent crossings.
                    break;
                case State.Recalled: Cue(recall); break;
                case State.FinalLinked: StopRadio(); Cue(resolve); break;
                case State.Ready:
                    landingPending = released;
                    released = false;
                    if (signal.clip != slip) signal.Stop();
                    break;
            }
        }

        float CueGain()
        {
            float speech = voice && voice.IsVoicePlaying ? 1 : duck;
            float reduction = signal.clip == edge ? .56f : .72f;
            float gain = Mathf.Min(signalVolume,.74f);
            if (signal.clip == catchBolt) gain = Mathf.Min(.74f,gain*(1+.085f*(1-speech)));
            return gain * (1 - reduction * speech);
        }

        void Mix()
        {
            float dt = Time.deltaTime;
            blend = Mathf.MoveTowards(blend, GateMix, dt * 2f);
            // Give the whole transmission room, including pauses between breaths.
            bool speaking = (voice && voice.IsVoicePlaying) ||
                (radio.isPlaying && !radio.mute && radioVolume > 0);
            duck = Mathf.MoveTowards(duck, speaking ? 1f : 0f, dt * (speaking ? 18f : 2.5f));
            MixStreet(speaking);
            // Only our beds dip. RouteRadio writes its own voice and performs
            // its final forest/city balance later. Never feed its gain back into wind.
            float room = Mathf.SmoothStep(0,1,Mathf.Clamp01((float)(AudioSettings.dspTime-pauseEnd)/.060f));
            var listener = crossing.FeetPosition;
            float open = listener.x < -6f ? 1 : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.7f, 5.5f, listener.z));
            garden.volume = room * environmentVolume * (.26f + .74f * open) * (1 - blend) * (1 - .53f * duck);
            leaves.volume = room * environmentVolume * (.13f + .67f * open) * (1 - blend) * (1 - .68f * duck);
            foot.volume = room * stepVolume * strideGain * (1 - .60f * duck);
            city.volume = room * environmentVolume * (.61f + .39f * open) * .94f * Mathf.Sqrt(blend) * (1 - .58f * duck);
            music.volume = room * musicVolume * (.21f + .65f * blend) * (1 - .66f * duck);
            bool flying = crossing.State == State.Linked || crossing.State == State.Released;
            float speed = flying ? Mathf.Clamp01(crossing.Velocity.magnitude / 8f) : 0;
            float flow = .39f * speed;
            if (swinging)
            {
                // Leave the bolt transient clear, then let the existing Rush loop
                // crest just after the low point and soften on the climb.
                float t = crossing.Progress * crossing.HoldSeconds;
                float sweep = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.19f,.69f,t))
                            * Mathf.SmoothStep(1,0,Mathf.InverseLerp(.72f,1.23f,t));
                float exit = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.91f,1.23f,t));
                flow = .10f + .52f*sweep + exit*(flow-.10f);
                wind.pitch = .92f + .25f*sweep + .08f*exit;
            }
            float rush = signalVolume * flow * (1 - .68f * duck);
            windGain = Mathf.MoveTowards(windGain, rush, dt * 1.6f);
            wind.volume = room * windGain;
            impact.volume = impact.clip == gate ? environmentVolume * .36f * (1 - .6f * duck)
                : signalVolume * .85f * (1 - .5f * duck);
            signal.volume = CueGain();
            radio.volume = Mathf.Clamp01(1.24f * radioVolume);
        }

        void ResetWalk()
        {
            foot.Stop();
            previous = crossing.FeetPosition;
            grounded = crossing.IsGrounded;
            nextStep = .26f;
            boardTake = gravelTake = 0;
            strideGain = 0;
        }

        void Walk()
        {
            Vector3 feet = crossing.FeetPosition;
            float dx = feet.x - previous.x, dz = feet.z - previous.z;
            float distance = Mathf.Sqrt(dx * dx + dz * dz);
            previous = feet;
            bool onFloor = crossing.IsGrounded && crossing.State == State.Ready;
            bool walking = grounded && onFloor && !InMarket(feet) && Mathf.Abs(feet.y)<.55f &&
                distance > .0001f && distance <= (DroneCrossing.RunSpeed+.65f) * Time.deltaTime + .02f;
            grounded = onFloor;
            if (!walking)
            {
                nextStep = .26f;
                return;
            }
            nextStep -= distance;
            if (nextStep > 0) return;
            nextStep += 1.12f;
            if (nextStep < 0) nextStep = 1.12f;
            bool inside = feet.z < Sill && feet.x > -6f;
            AudioClip take = inside ? boards[boardTake] : gravel[gravelTake];
            if (inside) boardTake = (boardTake + 1) % boards.Length;
            else gravelTake = (gravelTake + 2) % gravel.Length;
            if (!take) return;
            float fade = 1f - Approach(feet);
            strideGain = inside ? 1f : .82f * fade;
            foot.clip = take;
            foot.volume = stepVolume * strideGain * (1 - .60f * duck);
            foot.Play();
        }

        void LateUpdate()
        {
            if (!subscribed || !crossing) return;
            if (!gatePlayed && InMarket(crossing.FeetPosition))
            {
                gatePlayed = true;
                if (gate && crossing.State == State.Ready && !landingPending)
                {
                    impact.clip = gate;
                    impact.volume = environmentVolume * .36f * (1 - .6f * duck);
                    impact.Play();
                }
            }
            Walk();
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
