using System;
using System.Collections;
using System.IO;
using System.Linq;
using Signa;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class G2Smoke
{
    const string Pending = "Signa.G2Smoke.Pending";
    const string Filming = "Signa.G2Smoke.Filming";
    const string MainScene = "Assets/Scenes/Main.unity";

    public static void Run() => Begin(true);
    public static void RunPublic() => Begin(false);

    static void Begin(bool filming)
    {
        EditorSceneManager.OpenScene(MainScene);
        var route = UnityEngine.Object.FindAnyObjectByType<GrayboxRoute>();
        Require(route.IsPublicDemo, "Main Inspector defaults to Public");
        if (filming) SetFilming(route);
        SessionState.SetBool(Pending, true);
        SessionState.SetBool(Filming, filming);
        EditorApplication.EnterPlaymode();
    }

    static void SetFilming(GrayboxRoute route)
    {
        var inspector = new SerializedObject(route);
        inspector.FindProperty("playMode").enumValueIndex = (int)GrayboxRoute.SessionMode.Filming;
        inspector.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void BuildEchoWindows() => Build(MainScene, "SignaEchoRelay", "SIGNA-Echo-Relay.exe");
    public static void BuildWindows() => Build(MainScene, "SignaForestR2Release", "SIGNA-Forest-R2.exe");

    public static void BuildFilmingWindows()
    {
        string temporaryScene = AssetDatabase.GenerateUniqueAssetPath("Assets/Scenes/Main-Filming-Build.unity");
        var scene = EditorSceneManager.OpenScene(MainScene);
        SetFilming(UnityEngine.Object.FindAnyObjectByType<GrayboxRoute>());
        if (!EditorSceneManager.SaveScene(scene, temporaryScene, true))
            throw new IOException("Could not save the temporary filming scene");
        try
        {
            Build(temporaryScene, "SignaForestR2Film", "SIGNA-Forest-R2-Film.exe", exit: false);
        }
        finally
        {
            EditorSceneManager.OpenScene(MainScene);
            AssetDatabase.DeleteAsset(temporaryScene);
        }
        EditorApplication.Exit(0);
    }

    static void Build(string scene, string folder, string executable, bool exit = true)
    {
        string location = Path.Combine("Build", folder, executable);
        Directory.CreateDirectory(Path.GetDirectoryName(location));
        BuildReport report = BuildPipeline.BuildPlayer(
            new[] { scene }, location,
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log($"G2 BUILD {report.summary.result} {Path.GetFullPath(location)}");
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"Build failed: {report.summary.result}");
        if (exit) EditorApplication.Exit(0);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Verify()
    {
        if (!SessionState.GetBool(Pending, false)) return;
        SessionState.EraseBool(Pending);
        bool filming = SessionState.GetBool(Filming, false);
        UnityEngine.Object.FindAnyObjectByType<GrayboxRoute>().StartCoroutine(VerifyAfterStart(filming));
    }

    static IEnumerator VerifyAfterStart(bool filming)
    {
        yield return null;
        yield return null;
        Finish(() =>
        {
            var route = UnityEngine.Object.FindAnyObjectByType<GrayboxRoute>();
            var crossing = route.GetComponent<DroneCrossing>();
            Camera view = Camera.main;
            Require(view.TryGetComponent<Signa.Visual.SignaCamera>(out _) &&
                crossing.GetComponentInChildren<Signa.Visual.RefugeSet>().transform.Find("Refuge | set"),
                "Semin R2 camera and new refuge anchors are active");
            Transform traveller = crossing.Hand.parent.Find("Traveller");
            Require(traveller && Vector3.Distance(view.transform.position, crossing.Hand.position) > 1.65f,
                "Semin camera frames the traveller in third person at launch");
            var radio = route.GetComponentInChildren<RouteRadio>();
            Require(radio.CurrentClip && radio.CurrentClip.name == "Opening" && radio.IsVoicePlaying,
                "Korean opening voice starts without input");
            AudioSource[] channels = route.GetComponentsInChildren<AudioSource>();
            AudioSource ambient = channels.Single(source => source.clip && source.clip.name == "AirWell");
            AudioSource breath = channels.Single(source => source.clip && source.clip.name == "Breath841");
            AudioSource canopy = channels.Single(source => source.clip && source.clip.name == "Canopy");
            AudioSource street = channels.Single(source => source.clip && source.clip.name == "Ring");
            Require(ambient.volume < .1f && canopy.volume > street.volume && canopy.volume < .12f &&
                breath.mute && !breath.isPlaying,
                "opening ducks R2 ambience and uses the forest bed");
            RunRoute(filming);
        });
    }

    static void Finish(Action test)
    {
        try
        {
            test();
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    static void RunRoute(bool filming)
    {
        var route = UnityEngine.Object.FindAnyObjectByType<GrayboxRoute>();
        var crossing = route.GetComponent<DroneCrossing>();
        var outline = crossing.GetComponentInChildren<LinkRangeOutline>();
        Require(QuietStreet.WithinSightHeight(.64f) && !QuietStreet.WithinSightHeight(.65f), "listener vision stops at 0.65 metres");
        Physics.SyncTransforms();
        foreach (var name in new[]{"Training","Relay","Records"})
        {
            var wall=route.transform.Find($"Graybox Rooftops/{name} Building/{name} Body").GetComponent<BoxCollider>();
            Require(wall.enabled && !wall.isTrigger, name+" has a solid building shell");
            foreach (var side in new[]{Vector3.left,Vector3.right,Vector3.back,Vector3.forward})
            {
                var edge=wall.bounds.center+Vector3.Scale(wall.bounds.extents,side);
                Require(wall.Raycast(new Ray(edge+side,-side),out var hit,1.1f) &&
                    Mathf.Abs(hit.distance-1)<.01f, name+" blocks approach from "+side);
            }
        }
        Require(UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None)
            .Count(c=>c.name=="Apartment shell" && c.enabled && !c.isTrigger)>=8,"nearby apartment walls and rooftop rooms are solid");
        float risk=QuietStreet.UpdateWarning(0,true,true,false,1f);
        Require(Mathf.Abs(risk-.4f)<.001f && QuietStreet.UpdateWarning(risk,false,false,false,.6f)==0,
            "short sprint builds recoverable alert");
        Require(QuietStreet.UpdateWarning(risk,true,true,false,1.51f)>=1 &&
            QuietStreet.UpdateWarning(0,true,false,true,1f)<1, "sustained movement still triggers pursuit");
        Transform firstDrone = crossing.DroneAnchor;
        Require(route.transform.Find("Graybox Rooftops/Relay Building/RelayRoofArtAnchor").position == CityLayout.FirstRoof &&
            route.transform.Find("Graybox Rooftops/Records Building/RecordsRoofArtAnchor").position == CityLayout.Records,
            "R2 flight framing resolves the two new roof anchors");
        const float dt = .01f;
        Vector3 World(float x, float y, float z) => CityLayout.District(new Vector3(x, y, z));

        void Step(bool held = false, Vector2 move = default, bool interact = false, bool retry = false,
            bool replay = false)
        {
            crossing.Tick(move, false, held, retry, dt);
            route.Advance(interact, held, replay, dt);
        }

        void Hold(int steps)
        {
            for (int i = 0; i < steps; i++) Step(held: true);
        }

        void Release(int steps)
        {
            for (int i = 0; i < steps; i++) Step();
        }

        void Walk(float x, float z, bool held = false)
        {
            Vector2 target = new(x, z);
            for (int i = 0; i < 800; i++)
            {
                Vector3 feet = crossing.FeetPosition;
                Vector2 remaining = target - new Vector2(feet.x, feet.z);
                if (remaining.magnitude < .075f) return;
                Step(held: held, move: remaining.normalized);
            }
            throw new InvalidOperationException($"Walking to {target} timed out at {crossing.FeetPosition} ({route.CurrentStage})");
        }

        void Local(float x, float z, bool held = false)
        {
            Vector3 position = World(x, 0, z);
            Walk(position.x, position.z, held);
        }

        void ExteriorStairs()
        {
            Walk(6, 19.2f);
            Walk(6, 21.55f);
            Walk(10.3f, 21.55f);
            Walk(10.3f, 28.75f);
            Walk(13, 32);
        }

        void ServiceStairs()
        {
            Walk(9, 19.5f);
            Walk(10.3f, 21.55f);
            Walk(16, 21.7f);
            Walk(16, 29.45f);
            Walk(16, 34.35f);
            Walk(11.1f, 34.4f);
            Walk(11.1f, 31.8f);
            Walk(13, 32);
        }

        void EnterRelayRoom()
        {
            Local(-6.35f, 17.1f);
            Local(-6.35f, 19.2f);
            Local(-5.45f, 19.25f);
        }

        void ExitRelayRoom(bool held = false)
        {
            Local(-6.35f, 19.2f, held);
            Local(-6.35f, 17.1f, held);
            Local(0, 17.1f, held);
        }

        void ReachSecondDrone(bool held = false)
        {
            ExitRelayRoom(held);
            Local(0, 11, held);
        }

        void FallsBackTo(Vector3 checkpoint, Vector2 direction, int relayCount)
        {
            bool falling = false;
            for (int i = 0; i < 320; i++)
            {
                Step(move: direction);
                falling |= crossing.FeetPosition.y < checkpoint.y - .5f;
                if (falling && crossing.FeetPosition == checkpoint)
                {
                    Require(route.RelaysActivated == relayCount, $"fall returns to relay {relayCount} with progress intact");
                    return;
                }
            }
            throw new InvalidOperationException($"Fall did not recover at relay {relayCount}: {crossing.FeetPosition}");
        }

        Require(route.IsPublicDemo != filming, "requested Inspector mode is active");
        foreach (string clip in new[] { "Opening", "Identity", "MarketCall", "FindUs", "Eyes", "Maintenance", "Confirmed", "Crossing", "Crowd", "Handoff", "Power", "Release", "Signal", "Last", "Patrol", "CitizenA", "CitizenB", "TowerHint", "FilmCrossing", "Finished" })
            Require(Resources.Load<AudioClip>("SignaRadio/" + clip)?.length > 1, $"Korean radio clip {clip} is included");
        Require(crossing.GetComponentInChildren<Signa.Visual.CityVista>(true)?.enabled == false,
            "previous CityVista mass is disabled without replacing the V1 prefab");
        Require(route.transform.Find("Forest and Market Street/CC0 Crossroads street lamp") &&
            route.transform.Find("Forest and Market Street/CC0 Closed road barrier") &&
            route.transform.Find("Forest and Market Street/CC0 Market exterior air conditioner") &&
            route.transform.Find("Maintenance District/CC0 Manual power cabinet"), "four CC0 prop prefabs are placed");
        outline.Refresh();
        Require(!outline.IsVisible && !crossing.ScannerTracking && !crossing.HandoffInRange &&
            route.CurrentStage == GrayboxRoute.Stage.StartRoom, "forest shelter starts safe with no link or pursuit");
        Step(replay: true);
        Require(route.GetComponentInChildren<RouteRadio>().CurrentClip.name == "Opening", "T replays Korean opening");
        Walk(0, 4.7f);
        for (int i = 0; i < 125; i++) Step(move: Vector2.right);
        Require(crossing.FeetPosition.x < 3.9f && crossing.IsGrounded && !crossing.ScannerTracking,
            "walking into the forest perimeter is safe");
        Walk(0, 4.7f);
        Walk(0, 5.05f);
        Walk(-3, 6);
        Walk(-3, 8.4f);
        Step(retry: true);
        Require(crossing.FeetPosition == new Vector3(-3, .08f, 8) &&
            route.CurrentStage == GrayboxRoute.Stage.Courtyard, "forest retry rejoins the path");
        Step();
        for (int i = 0; i < 50; i++)
        {
            crossing.Tick(Vector2.up, false, false, false, dt, true);
            route.Advance(false, false, false, dt);
        }
        Require(crossing.IsGrounded && crossing.FeetPosition.z > 11f &&
            Mathf.Abs(crossing.Velocity.z - DroneCrossing.RunSpeed) < .001f, "Shift accelerates along the trail");
        Step(move: Vector2.up);
        Require(crossing.Velocity.z < DroneCrossing.RunSpeed, "releasing Shift returns to walking speed");
        Walk(-3, 13);
        for(int i=0;i<42;i++) Step(move:Vector2.up);
        Require(crossing.FeetPosition.z<14.25f && route.CurrentStage==GrayboxRoute.Stage.Courtyard,
            "the old straight sightline and shortcut are closed by the bank");
        Walk(-3,8.7f);
        for(int i=3;i<CityLayout.Hollow.Length;i++)
        {
            var bend=CityLayout.Hollow[i];
            Walk(bend.x,bend.z);
            Require(crossing.IsGrounded && crossing.FeetPosition.y>-.09f &&
                (i>=10 || route.CurrentStage==GrayboxRoute.Stage.Courtyard), $"forest approach {i} {crossing.FeetPosition}");
            if(i==7 || i==9)
            {
                Step(retry:true);Step();
                Require(route.CurrentStage==GrayboxRoute.Stage.Courtyard &&
                    (i==7 ? crossing.FeetPosition.x < -22 : Mathf.Abs(crossing.FeetPosition.x+14)<.3f),
                    "forest retry uses the current bend");
            }
        }
        Walk(-3,19);
        Step(retry: true);
        Require(crossing.FeetPosition == new Vector3(-3, .08f, 19) &&
            route.CurrentStage == GrayboxRoute.Stage.Intersection, "market retry returns to the junction");
        Step();
        Require(route.CurrentStage == GrayboxRoute.Stage.Intersection && crossing.IsGrounded && !route.CanLink,
            "bent forest trail leads into the new cross street");
        // Exercise the optional paths from the same public entry. Check actual
        // contact and stage state at each stop, including both return directions.
        void Visit(float x, float z)
        {
            Walk(x, z);
            Step();
            Require(crossing.IsGrounded && Mathf.Abs(crossing.FeetPosition.y) < .25f &&
                !route.CanLink && route.RelaysActivated == 0, $"walkable detour at {x},{z}");
        }
        Visit(-8.75f,20.1f);
        Visit(-10.45f,19f);
        Visit(-3,19);
        foreach (float x in new[] {-8f, 2f})
        {
            Visit(x, 19);
            Visit(x, 27);
            for (int i = 0; i < 70; i++) Step(move: Vector2.up);
            Require(crossing.FeetPosition.z < 29.1f && crossing.IsGrounded, $"overlook at {x} blocks the edge");
            Visit(x, 19);
        }
        Visit(20, 19);
        Visit(20, 27);
        Visit(16, 27);
        Visit(20, 27);
        Visit(20, 19);
        Visit(-3, 19);
        Walk(-3, 28.25f);
        for (int i = 0; i < 30; i++) Step(move: Vector2.up);
        Require(crossing.FeetPosition.z < 29.1f && crossing.IsGrounded, "north branch has a readable physical dead end");
        Walk(-3, 19);
        Walk(-8.75f, 20.1f);
        Require(!GameObject.Find("Market Practice Drone") && !GameObject.Find("West training course"),
            "market is free of tutorial drones");
        Hold(12);
        Require(crossing.State==DroneCrossing.LinkState.Ready && !crossing.HasTransferred,"no practice link at west gate");
        Step();
        Walk(-3,19);
        Walk(1.65f,19.45f);
        Hold(12);
        Require(crossing.State==DroneCrossing.LinkState.Ready && !crossing.HasTransferred,"no practice link at stairs");
        Step(retry:true); Step();
        Require(Vector3.Distance(crossing.FeetPosition,new Vector3(-3,.08f,19))<.12f,"market retry uses the junction");
        ExteriorStairs();
        Require(GameObject.Find("Second Moving Drone") != null && !crossing.HandoffInRange,
            "receiver visible before firing and unavailable before release");
        Require(route.CurrentStage == GrayboxRoute.Stage.FirstCrossing && crossing.IsGrounded &&
            CityLayout.OnRoof(crossing.FeetPosition, CityLayout.Training, CityLayout.TrainingSize),
            "exterior stair plus turn reaches training roof");
        void RetryOnRoof()
        {
            Step(held: true, retry: true);
            Require(crossing.FeetPosition == CityLayout.TrainingStop && crossing.MustReleaseLinkKey &&
                route.CurrentStage == GrayboxRoute.Stage.FirstCrossing && !crossing.HasTransferred,
                "roof checkpoint keeps the release gate and clears transfer");
            Step(held: true);
            Require(crossing.State == DroneCrossing.LinkState.Ready, "held E cannot launch on retry");
            Step();
        }
        RetryOnRoof();
        Hold(202);
        Require(crossing.State == DroneCrossing.LinkState.Recalled, "first drone recalls after the time limit");
        RetryOnRoof();
        Hold(62);
        Release(200);
        Require(route.CurrentStage == GrayboxRoute.Stage.FirstCrossing && crossing.IsGrounded &&
            Vector3.Distance(crossing.FeetPosition, CityLayout.TrainingStop) < .15f, "missed first swing falls back to the roof");
        // Walk back down to exercise the other entrance without rewinding a save.
        Walk(10.3f, 28.75f);
        Walk(10.3f, 21.55f);
        Walk(6, 21.55f);
        Walk(6, 19.2f);
        Walk(-3, 19);
        ServiceStairs();
        Require(route.CurrentStage == GrayboxRoute.Stage.FirstCrossing && crossing.IsGrounded,
            "service alley and its switchback reach the same roof");
        Vector3 trainingView = new(13, 7.12f, 32);
        Vector3 toRelay = World(-5.05f, .45f, 19.35f) - trainingView;
        Require(Physics.Raycast(trainingView, toRelay.normalized, toRelay.magnitude),
            "first relay room is screened from the training roof");

        Walk(13, 30.35f);
        Require(!crossing.IsInLinkRange, "outside range on new roof");
        Walk(13, 32, held: true);
        outline.Refresh();
        float height = CityLayout.FirstAnchor.y - (CityLayout.Training.y + crossing.StandingHandHeight);
        float expectedRadius = Mathf.Sqrt(DroneCrossing.LinkReach * DroneCrossing.LinkReach - height * height);
        Require(outline.IsVisible && Mathf.Abs(outline.HorizontalRadius - expectedRadius) < .001f &&
            crossing.IsInLinkRange && crossing.MustReleaseLinkKey, "clipped standing range uses the new roof height and early E gates");
        Require(outline.GetComponent<Collider>() == null, "range outline is non-colliding");

        foreach (int count in new[] { 130, 150, 180, 195, 199 })
        {
            RetryOnRoof();
            Hold(76);
            Require(crossing.FeetPosition.y < CityLayout.Training.y - 1f &&
                Vector3.ProjectOnPlane(crossing.Velocity, Vector3.up).magnitude > CityLayout.FirstVelocity.magnitude + 3f &&
                !crossing.IsGrounded, "first swing dips and accelerates below the launch roof");
            Hold(count - 76);
            Vector3 releaseFrom = crossing.FeetPosition;
            Release(105);
            Vector3 land = crossing.FeetPosition;
            bool landed = crossing.IsGrounded && CityLayout.OnRoof(land, CityLayout.FirstRoof, CityLayout.FirstRoofSize);
            Debug.Log($"FOREST FIRST {count * .01:F2}s released at {releaseFrom}, landed={landed} at {land}");
            Require(!landed && !crossing.IsGrounded && !crossing.HasTransferred && land.y < CityLayout.FirstRoof.y && releaseFrom.x > CityLayout.FirstAnchor.x + 3 &&
                releaseFrom.z > CityLayout.FirstAnchor.z + 4, $"{count * .01:F2}s solo release falls short of the distant maintenance roof");
        }

        RetryOnRoof();
        Hold(152);
        outline.Refresh();
        Require(crossing.ScannerTracking && !outline.IsVisible, "sustained link reveals pursuit and hides the ground range");
        Step();
        Require(!crossing.ScannerTracking && crossing.State == DroneCrossing.LinkState.Released,
            "release keeps motion and ends pursuit");
        for (int i = 0; i < 45 && !crossing.HandoffInRange; i++) Step(held: true);
        Require(crossing.HandoffInRange && crossing.State == DroneCrossing.LinkState.Released,
            "held E cannot catch moving drone early");
        Step();
        Step(held: true);
        Require(crossing.HasTransferred && crossing.State == DroneCrossing.LinkState.Linked &&
            !crossing.IsGrounded && crossing.DroneAnchor != firstDrone &&
            crossing.DroneAnchor.GetComponentInChildren<Signa.Visual.RescueShell>(),
            "fresh E switches the active R2 drone anchor in midair");
        Hold(58);
        Require(!crossing.CanDismount && crossing.FeetPosition.y < 4.4f && !crossing.IsGrounded,
            "second tether accelerates through the low point below the distant roof");
        Hold(60);
        Require(crossing.CanDismount && crossing.FeetPosition.y > CityLayout.FirstRoof.y,
            "second tether carries the player above the landing lip");
        Release(105);
        Require(crossing.HasTransferred && crossing.IsGrounded && route.CurrentStage == GrayboxRoute.Stage.Relay,
            "dismount from receiver lands at screened maintenance district");

        Step(retry: true);
        Require(route.CurrentStage == GrayboxRoute.Stage.Relay &&
            crossing.FeetPosition == CityLayout.FirstRoof + Vector3.up * .08f,
            "successful transfer saves the maintenance roof");
        Step();
        int holes = 0;
        for (int x = 255; x < 271; x++)
            for (int z = 391; z < 468; z++)
                if (!Physics.Raycast(new Vector3((x+.5f)*.1f, 7, (z+.5f)*.1f) + CityLayout.DistrictOffset, Vector3.down, 4.2f,
                    ~0, QueryTriggerInteraction.Ignore)) holes++;
        Require(holes == 0, "both return stairs join the landing with continuous flooring");
        Local(0, 10.6f);
        Local(-5.5f, 10.6f);
        Local(-5.7f, 11.7f);
        Step(interact: true);
        Require(route.ServiceToolsReady && !route.ServicePowerReady, "low alley provides tools only");
        Step(retry: true);
        Require(route.ServiceToolsReady && route.CurrentStage == GrayboxRoute.Stage.Relay,
            "maintenance inventory survives retry");
        Step();
        Local(0, 10.6f);
        Local(-5.5f, 10.6f);
        Local(-5.5f, 11.7f);
        Local(-5.5f, 17);
        EnterRelayRoom();
        Step(interact: true);
        Require(route.RelaysActivated == 0 && !route.ServiceLatchOpen, "screened relay rejects tool-only interaction");
        ExitRelayRoom();
        Local(0, 15.8f);
        Hold(80);
        Release(1);
        Require(!route.ServiceLatchOpen, "latch requires manual power");
        Local(0, 17.1f);
        Local(11.4f, 17.1f);
        Local(11.55f, 12.65f);
        Step(interact: true);
        Require(route.ServicePowerReady, "high deck CC0 cabinet supplies manual power");
        Local(11.4f, 17.1f);
        Local(0, 17.1f);
        Local(0, 15.8f);
        Hold(25);
        Release(1);
        Require(!route.ServiceLatchOpen, "early latch release fails");
        Hold(82);
        Release(1);
        Require(route.ServiceLatchOpen, "timed latch retries immediately");
        Local(0, 17.1f);
        EnterRelayRoom();
        Step(interact: true);
        Require(route.InCloseUp && !route.transform.Find("Relay listener"), "first relay cuts to existing market listeners");
        void Frame(Vector2 direction=default, bool down=false, bool boost=false, bool skip=false) =>
            crossing.DriveFrame(direction,boost,down,false,skip,false,false,dt);
        var street=crossing.GetComponent<QuietStreet>();
        var firstListener=street.ListenerHead(2);
        Vector3 startPosition=crossing.FeetPosition;
        for(int i=0;i<275;i++)Frame(Vector2.up);
        Require(!firstListener.GetChild(3).gameObject.activeSelf && crossing.FeetPosition==startPosition &&
            route.CurrentThought.Contains("어디야"), "citizen wakes up while movement is held");
        if(filming)Frame(skip:true);
        else {
            for(int i=0;i<300;i++)Frame();
            Require(route.CurrentThought.Contains("계단으로"), "second market voice");
            for(int i=0;i<320 && route.InCloseUp;i++)Frame();
        }
        Require(!route.InCloseUp && firstListener.GetChild(3).gameObject.activeSelf && route.RelaysActivated==1,
            "cut ends within nine seconds or skips cleanly");
        Vector3 checkpoint = World(-5.45f, .08f, 19.25f);
        Step(held: true, retry: true);
        Require(crossing.FeetPosition == checkpoint && crossing.MustReleaseLinkKey,
            "first checkpoint saves screened room and fresh-input gate");
        ReachSecondDrone(held: true);
        if (!filming)
        {
            Require(!route.CanLink && !crossing.RoutePriority, "public crossing uses patrol controls");
            Vector3 heading=CityLayout.Records-crossing.FeetPosition;
            Vector2 dir=new Vector2(heading.x,heading.z).normalized;
            Frame();
            Frame(dir,true);
            Require(crossing.Sky.Attached, "patrol can be hooked at launch");
            for(int i=1;i<240 && crossing.Sky.Flying;i++){
                Frame(dir,i<100,i==100);
            }
            Require(!crossing.Sky.Flying && !crossing.Sky.Attached, "land with patrol released");
        }
        else
        {
            Require(crossing.IsInLinkRange && crossing.State == DroneCrossing.LinkState.Ready &&
                crossing.MustReleaseLinkKey, "new shortcut reaches second launch without auto-linking");
            Step();
            Hold(125);
            Require(crossing.Velocity.x > 0 && crossing.Velocity.z > 0, "filming second crossing follows its different diagonal");
            Release(95);
        }
        Require(route.CurrentStage == GrayboxRoute.Stage.DistrictRelays, "second diagonal lands at records building");
        Step(retry: true);
        Require(route.CurrentStage == GrayboxRoute.Stage.DistrictRelays &&
            crossing.FeetPosition == CityLayout.Records + Vector3.up * .08f,
            "second landing saves the records roof before the next relay");
        Step();
        Local(6, 26);
        Step(interact: true);
        Require(route.RelaysActivated == 1 && !route.CanLink, "notebook remains hidden before four relays");
        Local(9.7f, 27.5f);
        Step(interact: true);
        Require(route.RelaysActivated == 1, "fourth relay rejects out-of-order interaction");
        if (!filming)
        {
            Local(9.47f, 29.72f);
            Require(!crossing.RoutePriority, "tower cannot be operated from front");
            Local(9.47f, 31.5f);
            Local(9.85f, 31.5f);
            Require(crossing.RoutePriority, "receiver owns E instead of skyline");
            Hold(12); Release(1); Hold(12); Release(1); Hold(75); Release(1);
            Require(route.RelaysActivated == 1, "scan required before echo");
            Step(interact: true);
            var echoRadio = route.GetComponentInChildren<RouteRadio>();
            Require(echoRadio.CurrentClip.name == "EchoScan", "receiver plays rhythm on shared voice channel");
            Hold(12); Release(1); Hold(71); Release(1);
            Require(echoRadio.CurrentClip.name == "EchoMiss" && route.RelaysActivated == 1, "incorrect echo stays playable");
            Hold(12); Release(1); Hold(12); Release(1); Hold(75); Release(1);
            Require(echoRadio.CurrentClip.name == "EchoOK" && route.RelaysActivated == 2 && route.CurrentStage == GrayboxRoute.Stage.PublicComplete,
                "hidden short short long completes public route");
            Step(retry: true);
            Require(route.CurrentStage == GrayboxRoute.Stage.PublicComplete && !route.CanLink,
                "completed public route cannot enter filming");
            return;
        }
        Local(8.6f, 27.5f);
        Local(8.85f, 23.8f);
        Step(interact: true);
        Require(route.RelaysActivated == 2, "records relay activates second");
        Step(retry: true);
        Require(crossing.FeetPosition == World(8.85f, -1.42f, 23.8f), "R returns to records checkpoint");
        FallsBackTo(World(8.85f, -1.42f, 23.8f), Vector2.left, 2);
        Local(9.55f, 23.7f);
        Local(13, 23.7f);
        Local(13, 25);
        Step(interact: true);
        Require(route.RelaysActivated == 3, "lower alley relay activates third");
        Step(retry: true);
        Require(crossing.FeetPosition == World(13, -2.42f, 25), "R returns to lower alley checkpoint");
        FallsBackTo(World(13, -2.42f, 25), Vector2.up, 3);
        Local(13, 27.1f);
        Local(9.7f, 27.1f);
        Require(crossing.FeetPosition.y > 2.8f, "short return stairs climb to the roof");
        Local(9.7f, 29.65f);
        Local(13, 29.65f);
        Require(crossing.FeetPosition.y < 2.25f, "street-end stairs return to the lower alley");
        Local(9.7f, 29.65f);
        Local(9.7f, 27.5f);
        Step(interact: true);
        Require(route.RelaysActivated == 4 && route.CurrentStage == GrayboxRoute.Stage.Notebook,
            "fourth relay unlocks notebook");
        FallsBackTo(World(9.7f, -1.42f, 27.5f), Vector2.right, 4);
        Local(6, 26);
        Step(interact: true);
        Hold(100);
        Release(75);
        Require(route.IsFinalAttempt && crossing.State == DroneCrossing.LinkState.Ready,
            "early final release permits another attempt");
        Step(retry: true);
        Require(route.CurrentStage == GrayboxRoute.Stage.Notebook && route.RelaysActivated == 4,
            "R preserves all relays and requires notebook confirmation again");
        Local(6, 26);
        Step(interact: true);
        Hold(199);
        Require(crossing.State == DroneCrossing.LinkState.Linked, "final remains linked just before 2 s");
        Hold(2);
        Camera camera = Camera.main;
        camera.GetComponent<Signa.Visual.SignaCamera>().Follow();
        Transform window = route.transform.Find("Graybox Courtyard/WindowAnchor");
        Require(window && Vector3.Distance(camera.transform.position, window.position) < 2.6f,
            "R2 window reveal cuts back to the new forest shelter");
        Require(route.CurrentStage == GrayboxRoute.Stage.Ending &&
            crossing.State == DroneCrossing.LinkState.FinalLinked && crossing.Progress == 1,
            "final two seconds reach H-0842 ending");
    }

    static void Require(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException(label);
        Debug.Log("G2 PASS " + label);
    }
}
