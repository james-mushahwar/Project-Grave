using System.Reflection;
using _Scripts.Gameplay.ActionSequence;
using _Scripts.Gameplay.Animate.Player;
using _Scripts.Gameplay.Architecture.Managers;
using _Scripts.Gameplay.General.Identification;
using _Scripts.Gameplay.General.Morgue;
using _Scripts.Gameplay.Player.Controller;
using _Scripts.Gameplay.Settings;
using _Scripts.Org;
using Cinemachine;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Playables;
using UnityEngine.Timeline;

public class ActionSequenceManagerTests
{
    private GameObject _objects;
    private MasterProjectSettings _settings;
    private ActionSequenceManager _manager;
    private TestSequence _sequence;
    private const EActionSequenceEvent SequenceEvent = EActionSequenceEvent.Day0_CloseGate;

    [SetUp]
    public void SetUp()
    {
        _objects = new GameObject("ActionSequenceManagerTests");
        var gameState = _objects.AddComponent<GameStateManager>();
        _objects.AddComponent<MorgueManager>();
        _manager = _objects.AddComponent<ActionSequenceManager>();
        _settings = ScriptableObject.CreateInstance<MasterProjectSettings>();
        SetField(gameState, "_masterProjectSettings", _settings);

        var sequenceSettings = new ActionSequenceSettings();
        SetField(sequenceSettings, "_actionSequenceEvent", SequenceEvent);
        _sequence = new TestSequence(_objects.AddComponent<RuntimeID>(), sequenceSettings);
        _manager.TryRegisterActionSequence(_sequence);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_objects);
        Object.DestroyImmediate(_settings);
    }

    [Test]
    public void RepeatedStartDoesNotLeaveSequencePlayingAcrossDays()
    {
        for (int day = 0; day < 3; day++)
        {
            Assert.IsTrue(_manager.TryPlayActionSequence(SequenceEvent));
            Assert.IsFalse(_manager.TryPlayActionSequence(SequenceEvent));
            _sequence.OnCompleted();
            Assert.IsFalse(_manager.IsPlayingActionSequence(SequenceEvent));
            Assert.IsFalse(_manager.LockPlay);
        }
    }

    [Test]
    public void FailedStartDoesNotLeaveSequencePlaying()
    {
        _sequence.FailPlay = true;
        LogAssert.Expect(LogType.Warning, "Failed to play action sequence " + SequenceEvent);
        Assert.IsFalse(_manager.TryPlayActionSequence(SequenceEvent));
        Assert.IsFalse(_manager.IsPlayingActionSequence(SequenceEvent));
        Assert.IsFalse(_manager.LockPlay);
    }

    [TestCase(EActionSequenceEvent.Day0_FinishWork, true)]
    [TestCase(EActionSequenceEvent.Day0_FinishWork, false)]
    [TestCase(EActionSequenceEvent.DayAny_FinishWork, true)]
    [TestCase(EActionSequenceEvent.DayAny_FinishWork, false)]
    public void FinishWorkOnlyStartsTableExitWhenTableIsInRoom(EActionSequenceEvent finishWork, bool tableInRoom)
    {
        var operationManager = _objects.AddComponent<OperationManager>();
        var table = _objects.AddComponent<OperatingTable>();
        table.TableInRoom = tableInRoom;
        SetField(operationManager, "_operatingTable", table);

        var settings = new ActionSequenceSettings();
        SetField(settings, "_actionSequenceEvent", EActionSequenceEvent.Day0_TableExits);
        var exit = new TestSequence(_objects.AddComponent<RuntimeID>(), settings);
        _manager.TryRegisterActionSequence(exit);

        _manager.SetPreviousActionSequence(finishWork);

        Assert.AreEqual(finishWork, _manager.PreviousMajorActionSequence);
        Assert.AreEqual(tableInRoom, exit.IsPlaying());
    }

    [TestCase(true)]
    [TestCase(false)]
    public void PulleySequenceLocksPlayWithoutChangingStoryProgress(bool fullGame)
    {
        SetField(_settings, "_playFullGame", fullGame);
        SetField(_manager, "_previousMajorActionSequence", EActionSequenceEvent.Day0_AssistantEnters);
        SetField(_manager, "_previousAnyActionSequence", EActionSequenceEvent.Day0_TableExits);
        SetField(_manager, "_actionSequenceEventCounter", 2);

        var settings = new ActionSequenceSettings();
        SetField(settings, "_actionSequenceEvent", EActionSequenceEvent.DayAny_UsePulley);
        var pulley = new TestSequence(_objects.AddComponent<RuntimeID>(), settings);
        _manager.TryRegisterActionSequence(pulley);

        Assert.IsTrue(_manager.TryPlayActionSequence(EActionSequenceEvent.DayAny_UsePulley));
        Assert.IsTrue(_manager.LockPlay);
        Assert.IsTrue(_manager.IsPlayingActionSequence(EActionSequenceEvent.DayAny_UsePulley));
        Assert.AreEqual(EActionSequenceEvent.Day0_AssistantEnters, _manager.PreviousMajorActionSequence);
        Assert.AreEqual(EActionSequenceEvent.Day0_TableExits, GetField(_manager, "_previousAnyActionSequence"));
        Assert.AreEqual(2, GetField(_manager, "_actionSequenceEventCounter"));

        pulley.OnCompleted();
        Assert.IsFalse(_manager.LockPlay);
        Assert.IsFalse(_manager.IsPlayingActionSequence(EActionSequenceEvent.DayAny_UsePulley));
    }

    [Test]
    public void StoppedSequenceReleasesMovementLock()
    {
        Assert.IsTrue(_manager.TryPlayActionSequence(SequenceEvent));
        Assert.IsTrue(_manager.LockPlay);

        _sequence.Stop();
        _manager.OnActionSequenceStopped(_sequence);

        Assert.IsFalse(_manager.LockPlay);
        Assert.IsFalse(_manager.IsPlayingActionSequence(_sequence));
    }

    [Test]
    public void PulleyPrefabHasLockingRoutineAndHandle()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Prefabs/Gameplay/World/Pulley/Pulley.prefab");
        Assert.IsNotNull(prefab);
        var actor = prefab.GetComponent<_Scripts.Gameplay.General.Morgue.PulleyActor>();
        var sequence = prefab.GetComponent<RoutineActionSequence>();
        Assert.IsNotNull(actor);
        Assert.IsNotNull(sequence);
        Assert.AreSame(sequence, GetField(actor, "_pulleySequence"));
        Assert.IsNotNull(GetField(actor, "_handleTransfrom"));
        Assert.IsNotNull(sequence.RuntimeId);
        Assert.AreEqual(EActionSequenceEvent.DayAny_UsePulley, sequence.ActionSequenceSettings.ActionSequenceEvent);
        Assert.IsTrue(sequence.ActionSequenceSettings.LockPlay);
        Assert.IsFalse(sequence.ActionSequenceSettings.IsCritical);

        _sequence.FailPlay = false;
        Assert.IsTrue(_manager.TryPlayActionSequence(SequenceEvent));
        _sequence.OnCompleted();
        Assert.IsFalse(_manager.IsPlayingActionSequence(SequenceEvent));
    }

    [Test]
    public void DayLoopSleepCannotInterruptTutorial()
    {
        var settings = new ActionSequenceSettings();
        SetField(settings, "_actionSequenceEvent", EActionSequenceEvent.DayAny_GoToSleep);
        var sleep = new TestSequence(_objects.AddComponent<RuntimeID>(), settings);
        _manager.TryRegisterActionSequence(sleep);

        SetField(_manager, "_previousMajorActionSequence", EActionSequenceEvent.DayAny_WakeUp);
        Assert.IsFalse(_manager.TryPlayActionSequence(EActionSequenceEvent.DayAny_GoToSleep));
        Assert.AreEqual(EActionSequenceEvent.DayAny_WakeUp, _manager.PreviousMajorActionSequence);

        SetField(MorgueManager.Instance, "_workDoneForDay", true);
        Assert.IsFalse(_manager.TryPlayActionSequence(EActionSequenceEvent.DayAny_GoToSleep));

        SetField(_manager, "_previousMajorActionSequence", EActionSequenceEvent.Day0_PickupSaw);
        Assert.IsTrue(_manager.CanPlayActionSequence(EActionSequenceEvent.Day0_MeetReceptionist, null));
        Assert.IsTrue(_manager.CanPlayActionSequence(EActionSequenceEvent.Day0_GoToSleep, null));
    }

    [Test]
    public void DayLoopSleepRequiresCompletedWorkAfterTutorial()
    {
        SetField(MorgueManager.Instance, "_dayCount", 1);
        Assert.IsFalse(_manager.CanPlayActionSequence(EActionSequenceEvent.DayAny_GoToSleep, null));

        SetField(MorgueManager.Instance, "_workDoneForDay", true);
        Assert.IsTrue(_manager.CanPlayActionSequence(EActionSequenceEvent.DayAny_GoToSleep, null));
    }

    [Test]
    public void PlayerLookDoesNotRotateSharedTimelineCameraAfterSequence()
    {
        var playerObject = new GameObject("Player");
        playerObject.transform.SetParent(_objects.transform);
        var player = playerObject.AddComponent<PlayerController>();
        var playerCameraObject = new GameObject("Player camera");
        playerCameraObject.transform.SetParent(player.transform);
        var playerCamera = playerCameraObject.AddComponent<CinemachineVirtualCamera>();
        var timelineCameraObject = new GameObject("Shared timeline camera");
        timelineCameraObject.transform.SetParent(_objects.transform);
        var timelineCamera = timelineCameraObject.AddComponent<CinemachineVirtualCamera>();
        timelineCamera.transform.rotation = Quaternion.Euler(-9f, 87f, 0f);

        object firstPersonCamera = new FVirtualCamera();
        SetField(firstPersonCamera, "_virtualCamera", playerCamera);
        SetField(player, "_firstPersonVCam", firstPersonCamera);
        var rotateView = typeof(PlayerController).GetMethod("RotateView", BindingFlags.Instance | BindingFlags.NonPublic);
        Quaternion timelineRotation = timelineCamera.transform.rotation;
        Quaternion playerRotation = player.transform.rotation;

        rotateView.Invoke(player, new object[] { timelineCamera, 10f, 5f });
        Assert.Less(Quaternion.Angle(timelineRotation, timelineCamera.transform.rotation), 0.001f);
        Assert.Less(Quaternion.Angle(playerRotation, player.transform.rotation), 0.001f);

        rotateView.Invoke(player, new object[] { playerCamera, 10f, 5f });
        Assert.That(Quaternion.Angle(playerRotation, player.transform.rotation), Is.EqualTo(10f).Within(0.01f));
        rotateView.Invoke(player, new object[] { playerCamera, 0f, 0f });
        Assert.That(Quaternion.Angle(Quaternion.identity, playerCamera.transform.localRotation), Is.EqualTo(5f).Within(0.01f));
        Assert.Less(Quaternion.Angle(timelineRotation, timelineCamera.transform.rotation), 0.001f);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void HolderSnapDoesNotMovePlayerOrDetachedCharacter(bool attached)
    {
        var player = CreatePlayer();
        player.transform.position = new Vector3(1f, 0f, 0f);
        player.transform.rotation = Quaternion.Euler(0f, 25f, 0f);
        var holder = player.PlayerCharacterHolder;
        holder.SetParent(attached ? player.transform : _objects.transform);
        holder.position = new Vector3(1f, 1f, 1f);
        holder.rotation = Quaternion.Euler(12f, 25f, 7f);
        var character = new GameObject("Detached character");
        character.transform.SetParent(_objects.transform);
        character.transform.position = new Vector3(2f, 3f, 4f);
        SetField(player, "_playerCharacterAnimator", character.AddComponent<PlayerCharacterAnimator>());
        SetField(player, "velocity", Vector3.one);
        Vector3 playerPosition = player.transform.position;
        Quaternion playerRotation = player.transform.rotation;
        Vector3 characterPosition = character.transform.position;
        Quaternion characterRotation = character.transform.rotation;

        var target = new GameObject("Snap target").transform;
        target.SetParent(_objects.transform);
        target.SetPositionAndRotation(new Vector3(10f, 2f, 3f), Quaternion.Euler(20f, 90f, 10f));

        Assert.IsTrue(player.TrySnapPlayerHolderTo(target));
        Assert.AreEqual(target, holder.parent);
        Assert.AreEqual(Vector3.zero, holder.localPosition);
        Assert.That(Quaternion.Angle(holder.localRotation, Quaternion.identity), Is.LessThan(0.01f));
        Assert.That(Quaternion.Angle(holder.rotation, target.rotation), Is.LessThan(0.01f));
        target.SetPositionAndRotation(new Vector3(15f, 4f, 2f), Quaternion.Euler(30f, 45f, 15f));
        Assert.That(Vector3.Distance(holder.position, target.position), Is.LessThan(0.001f));
        Assert.That(Quaternion.Angle(holder.rotation, target.rotation), Is.LessThan(0.01f));
        Assert.AreEqual(playerPosition, player.transform.position);
        Assert.Less(Quaternion.Angle(playerRotation, player.transform.rotation), 0.001f);
        Assert.AreEqual(characterPosition, character.transform.position);
        Assert.Less(Quaternion.Angle(characterRotation, character.transform.rotation), 0.001f);
        Assert.AreEqual(Vector3.one, player.Velocity);
        Assert.IsTrue(player.CharacterController.enabled);
    }

    [Test]
    public void HolderSnapFailsWhenHolderIsMissing()
    {
        var player = CreatePlayer();
        SetField(player, "_playerCharacterHolder", null);
        var target = new GameObject("Snap target").transform;
        target.SetParent(_objects.transform);

        LogAssert.Expect(LogType.Error, "Cannot snap player holder: the holder is missing.");
        Assert.IsFalse(player.TrySnapPlayerHolderTo(target));
    }

    [Test]
    public void HolderSnapRejectsTargetInsideHolder()
    {
        var player = CreatePlayer();
        var holder = player.PlayerCharacterHolder;
        var target = new GameObject("Invalid snap target").transform;
        target.SetParent(holder, false);

        LogAssert.Expect(LogType.Error, "Cannot snap player holder: the target is inside the holder.");
        Assert.IsFalse(player.TrySnapPlayerHolderTo(target));
        Assert.AreEqual(player.transform, holder.parent);
    }

    [Test]
    public void HolderRestoresStartingLocalPoseWhenReturningToPlayer()
    {
        var player = CreatePlayer();
        var holder = player.PlayerCharacterHolder;
        var cameraParent = new GameObject("First person camera").transform;
        cameraParent.SetParent(player.transform, false);
        holder.SetParent(cameraParent, false);
        Vector3 initialPosition = new Vector3(0.2f, -0.5f, 0.3f);
        Quaternion initialRotation = Quaternion.Euler(12f, 25f, 7f);
        holder.SetLocalPositionAndRotation(initialPosition, initialRotation);
        typeof(PlayerController).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(player, null);

        var target = new GameObject("Snap target").transform;
        target.SetParent(_objects.transform);
        target.SetPositionAndRotation(new Vector3(10f, 2f, 3f), Quaternion.Euler(0f, 90f, 0f));

        for (int i = 0; i < 2; i++)
        {
            Vector3 positionBeforeDetach = holder.position;
            Quaternion rotationBeforeDetach = holder.rotation;
            player.SetPlayerHolderViewParent(null);
            Assert.That(Vector3.Distance(holder.position, positionBeforeDetach), Is.LessThan(0.001f));
            Assert.That(Quaternion.Angle(holder.rotation, rotationBeforeDetach), Is.LessThan(0.01f));
            Assert.IsTrue(player.TrySnapPlayerHolderTo(target));
            player.SetPlayerHolderViewParent(null, preserveSnap: true);
            player.SetPlayerHolderViewParent(cameraParent, preserveSnap: true);
            Assert.AreEqual(target, holder.parent);
            Assert.That(Vector3.Distance(holder.position, target.position), Is.LessThan(0.001f));

            player.SetPlayerHolderViewParent(cameraParent);
            Assert.AreEqual(cameraParent, holder.parent);
            Assert.That(Vector3.Distance(holder.localPosition, initialPosition), Is.LessThan(0.001f));
            Assert.That(Quaternion.Angle(holder.localRotation, initialRotation), Is.LessThan(0.01f));
        }
    }

    [Test]
    public void SequenceSnapIsBestEffortAndNeverBlocksPlay()
    {
        _manager.TrySnapPlayerOnSequenceStart(_sequence.ActionSequenceSettings);
        var target = new GameObject("Snap target").transform;
        target.SetParent(_objects.transform);
        SetField(_sequence.ActionSequenceSettings, "_playerSnapTarget", target);

        LogAssert.Expect(LogType.Error, "Cannot snap player for action sequence: no player is available.");
        _manager.TrySnapPlayerOnSequenceStart(_sequence.ActionSequenceSettings);
        Assert.IsTrue(_manager.TryPlayActionSequence(SequenceEvent));
        _sequence.OnCompleted();

        var player = CreatePlayer();
        var playerManager = _objects.AddComponent<PlayerManager>();
        SetField(playerManager, "_currentPlayerController", player);
        target.position = new Vector3(4f, 2f, 8f);
        _manager.TrySnapPlayerOnSequenceStart(_sequence.ActionSequenceSettings);
        Assert.That(Vector3.Distance(player.PlayerCharacterHolder.position, target.position), Is.LessThan(0.001f));
        Assert.AreEqual(Vector3.zero, player.transform.position);
    }

    [Test]
    public void MissingSequenceContentDoesNotSnapPlayer()
    {
        var player = CreatePlayer();
        var playerManager = _objects.AddComponent<PlayerManager>();
        SetField(playerManager, "_currentPlayerController", player);
        var target = new GameObject("Snap target").transform;
        target.SetParent(_objects.transform);
        target.position = Vector3.one;
        var settings = new ActionSequenceSettings();
        SetField(settings, "_playerSnapTarget", target);
        SetField(settings, "_actionSequenceEvent", SequenceEvent);

        var sequenceObject = new GameObject("Sequence");
        sequenceObject.SetActive(false);
        sequenceObject.transform.SetParent(_objects.transform);
        var routine = sequenceObject.AddComponent<RoutineActionSequence>();
        SetField(routine, "_actionSequenceSettings", settings);
        LogAssert.Expect(LogType.Error, "No routine found for " + SequenceEvent);
        Assert.IsFalse(routine.Play());
        Assert.AreEqual(Vector3.zero, player.PlayerCharacterHolder.position);

        var director = sequenceObject.AddComponent<PlayableDirector>();
        var timeline = sequenceObject.AddComponent<TimelineActionSequence>();
        SetField(timeline, "_actionSequenceSettings", settings);
        SetField(timeline, "_playableDirector", director);
        LogAssert.Expect(LogType.Error, "Cannot start action sequence: the playable director or timeline is missing.");
        Assert.IsFalse(timeline.Play());
        Assert.AreEqual(Vector3.zero, player.PlayerCharacterHolder.position);
    }

    [Test]
    public void TimelineSnapsOnStartButNotOnResume()
    {
        var player = CreatePlayer();
        var playerManager = _objects.AddComponent<PlayerManager>();
        SetField(playerManager, "_currentPlayerController", player);
        var target = new GameObject("Snap target").transform;
        target.SetParent(_objects.transform);
        target.position = new Vector3(3f, 4f, 5f);
        var settings = new ActionSequenceSettings();
        SetField(settings, "_playerSnapTarget", target);

        var sequenceObject = new GameObject("Sequence");
        sequenceObject.SetActive(false);
        sequenceObject.transform.SetParent(_objects.transform);
        var director = sequenceObject.AddComponent<PlayableDirector>();
        director.playOnAwake = false;
        var asset = ScriptableObject.CreateInstance<TimelineAsset>();
        asset.durationMode = TimelineAsset.DurationMode.FixedLength;
        asset.fixedDuration = 1;
        director.playableAsset = asset;
        var timeline = sequenceObject.AddComponent<TimelineActionSequence>();
        timeline.enabled = false;
        SetField(timeline, "_actionSequenceSettings", settings);
        SetField(timeline, "_playableDirector", director);
        sequenceObject.SetActive(true);

        try
        {
            Assert.IsTrue(timeline.Play());
            Assert.AreEqual(target, player.PlayerCharacterHolder.parent);
            player.PlayerCharacterHolder.SetParent(player.transform, false);
            SetField(timeline, "_isPaused", true);
            Assert.IsTrue(timeline.Play());
            Assert.AreEqual(player.transform, player.PlayerCharacterHolder.parent);
        }
        finally
        {
            director.Stop();
            director.playableAsset = null;
            Object.DestroyImmediate(asset);
        }
    }

    [Test]
    public void PreservingSnapDoesNotResnapHolder()
    {
        var player = CreatePlayer();
        var target = new GameObject("Snap target").transform;
        target.SetParent(_objects.transform);
        Assert.IsTrue(player.TrySnapPlayerHolderTo(target));
        player.PlayerCharacterHolder.SetParent(player.transform, false);

        player.SetPlayerHolderViewParent(null, preserveSnap: true);

        Assert.AreEqual(player.transform, player.PlayerCharacterHolder.parent);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void ArmVisibilityTogglesOnlySelectedAnimatorGameObject(bool leftArm)
    {
        var player = CreatePlayer();
        var left = new GameObject("Left arm");
        var right = new GameObject("Right arm");
        left.transform.SetParent(player.transform);
        right.transform.SetParent(player.transform);
        var leftAnimator = left.AddComponent<Animator>();
        var rightAnimator = right.AddComponent<Animator>();
        var characterAnimator = right.AddComponent<PlayerCharacterAnimator>();
        SetField(characterAnimator, "_leftArmAnimator", leftAnimator);
        SetField(characterAnimator, "_normalAnimator", rightAnimator);
        SetField(player, "_playerCharacterAnimator", characterAnimator);

        player.SetLeftArmVisible(false);
        Assert.AreEqual(!leftArm, left.activeSelf);
        Assert.AreEqual(leftArm, right.activeSelf);

        player.SetLeftArmVisible(true);
        Assert.IsTrue(left.activeSelf);
        Assert.IsTrue(right.activeSelf);
    }

    [Test]
    public void ArmVisibilityReportsMissingAnimators()
    {
        var player = CreatePlayer();
        LogAssert.Expect(LogType.Error, "Cannot set arm visibility: an arm animator is missing.");
        player.SetLeftArmVisible(false);
    }

    private PlayerController CreatePlayer()
    {
        var playerObject = new GameObject("Player");
        playerObject.transform.SetParent(_objects.transform);
        playerObject.AddComponent<CharacterController>();
        var player = playerObject.AddComponent<PlayerController>();
        var holder = new GameObject("Player holder").transform;
        holder.SetParent(player.transform, false);
        SetField(player, "_playerCharacterHolder", holder);
        return player;
    }

    private static void SetField(object target, string name, object value)
    {
        target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }

    private static object GetField(object target, string name)
    {
        return target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    }

    private class TestSequence : IActionSequence
    {
        public bool FailPlay;
        private bool _playing;
        public ActionSequenceSettings ActionSequenceSettings { get; }
        public RuntimeID RuntimeId { get; }

        public TestSequence(RuntimeID runtimeId, ActionSequenceSettings settings)
        {
            RuntimeId = runtimeId;
            ActionSequenceSettings = settings;
        }

        public bool Play()
        {
            if (FailPlay || _playing) return false;
            _playing = true;
            return true;
        }

        public bool Stop() { _playing = false; return true; }
        public bool Pause() { return false; }
        public bool IsPlaying() { return _playing; }
        public bool CanPlay() { return !_playing; }
        public void OnStarted() { }
        public void OnPaused() { }
        public void OnCompleted()
        {
            _playing = false;
            ActionSequenceManager.Instance.OnActionSequenceCompleted(ActionSequenceSettings.ActionSequenceEvent);
        }
    }
}
