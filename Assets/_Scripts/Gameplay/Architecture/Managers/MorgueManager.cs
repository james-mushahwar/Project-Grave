using _Scripts.CautionaryTalesScripts;
using _Scripts.Gameplay.Architecture.DayCycle;
using _Scripts.Gameplay.General.Morgue;
using _Scripts.Gameplay.General.Morgue.Bodies;
using _Scripts.Gameplay.Input.InputController;
using _Scripts.Org;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using System;
using Random = UnityEngine.Random;
using _Scripts.Gameplay.Settings;
using _Scripts.Gameplay.General.Morgue.Operation.OperationState;
using UnityEngine.Playables;
using _Scripts.Gameplay.General.Morgue.Storage;
using _Scripts.Gameplay.Characters.Receptionist;
using _Scripts._Game.Dialogue;
using _Scripts.Gameplay.Player.Controller;
using _Scripts.Gameplay.Animate.Player;
using _Scripts.Gameplay.ActionSequence;

namespace _Scripts.Gameplay.Architecture.Managers{

    public enum ETimingType
    {
        None = 0,
        Poor = 1, 
        Okay = 2,
        Great = 3,
        Perfect = 4,
    }

    public enum EDayStage : uint
    {
        Morning = 0,
        Afternoon,
        Evening,
        Night,
        COUNT
    }

    public enum  EDayTimeline : uint 
    {
        None,
        Morning_Start,
        Morning_WakeUp,
        Morning_StartWork,
        Midday_Start,
        Evening_Start,
        Evening_EndWork,
        Night_Start,
        Night_SunDown,
        Night_LightsOut,
        COUNT
    }

    public enum  EDayTimeTransition : uint
    {

        Timelapse_Normal = 0,
        Timelapse_Fast,

        Measured, // should be a set amount of time between two timeline stages e.g. Work time duration to move from Morning to Night

        Instant,

        NONE
    }

    public struct FTimelineChange
    {
        public bool _isTimeTravelForwards;
        public int _hoursDifference;
        public int _minutesDifference;
    }

    [Serializable]
    public struct FTimingValues
    {
        [SerializeField] private float _nullTiming;
        [SerializeField] private float _poorTiming;
        [SerializeField] private float _okayTiming;
        [SerializeField] private float _greatTiming;
        [SerializeField] private float _perfectTiming;

        public float NullTiming { get => _nullTiming; }
        public float PoorTiming { get => _poorTiming; }
        public float OkayTiming { get => _okayTiming; }
        public float GreatTiming { get => _greatTiming; }
        public float PerfectTiming { get => _perfectTiming; }

        public float GetValue(ETimingType timing)
        {
            if (timing == ETimingType.None)
            {
                return _nullTiming;
            }
            if (timing == ETimingType.Poor)
            {
                return _poorTiming;
            }
            if (timing == ETimingType.Okay)
            {
                return _okayTiming;
            }
            if (timing == ETimingType.Great)
            {
                return _greatTiming;
            }
            if (timing == ETimingType.Perfect)
            {
                return _perfectTiming;
            }
            return _nullTiming;
        }
    }

    public class MorgueManager : GameManager<MorgueManager>, IManager
    {
        public const uint MORGUE_TIMING_PERFECT = 4;
        public const uint MORGUE_TIMING_GREAT = 3;
        public const uint MORGUE_TIMING_OKAY = 2;
        public const uint MORGUE_TIMING_POOR = 1;
        public const uint MORGUE_TIMING_NULL = 0;

        private DayNightCycle _dayNightCycle;

        //private EDayStage _dayStage = EDayStage.Afternoon;
        //how many days the player has played, to be saved
        private int _dayCount = 0;
        public int DayCount { get => _dayCount; }
        public bool IsTutorialDay
        {
            get
            {
                return DayCount == 0;
            }
        }

        private int _currentHour;
        private int _currentMinute;

        private bool _workTimeActive = false; // is work time active?
        private float _workTimeRemaining;
        private bool _workDoneForDay = false;
        public bool WorkdDoneForDay
        {
            get
            {
                return _workDoneForDay;
            }
        }
        [SerializeField]
        private float _workDuration;
        public float WorkDuration
        {
            get => _workDuration;
        }

        private EDayTimeline _targetTimeline;
        private EDayTimeTransition _timeTransition;
        private EDayTimeline _currentTimeline;

        private Coroutine _playerSleepCoroutine;

        public bool IsCriticalCoroutinePlaying
        {
            get
            {
                return _playerSleepCoroutine != null;
            }
        }

        public EDayTimeline NextCellestialTimeline
        {
            get
            {
                if (_currentTimeline >= EDayTimeline.Morning_Start && _currentTimeline < EDayTimeline.Midday_Start)
                {
                    return EDayTimeline.Midday_Start;
                }
                else if (_currentTimeline >= EDayTimeline.Midday_Start && _currentTimeline < EDayTimeline.Evening_Start)
                {
                    return EDayTimeline.Evening_Start;
                }
                else if (_currentTimeline >= EDayTimeline.Evening_Start && _currentTimeline < EDayTimeline.Night_Start)
                {
                    return EDayTimeline.Night_Start;
                }
                else if (_currentTimeline >= EDayTimeline.Night_Start)
                {
                    return EDayTimeline.Morning_Start;
                }
                else
                {
                    throw new Exception("Current timeline is not within expected range for celestial timelines.");
                }


                //if (_currentTimeline >= EDayTimeline.Morning_Start && _currentTimeline < EDayTimeline.Midday_Start)
                //{
                //    return EDayTimeline.Midday_Start;
                //}
                //else if (_currentTimeline >= EDayTimeline.Midday_Start && _currentTimeline < EDayTimeline.Evening_Start)
                //{
                //    return EDayTimeline.Evening_Start;
                //}
                //else if (_currentTimeline >= EDayTimeline.Evening_Start && _currentTimeline < EDayTimeline.Night_Start)
                //{
                //    return EDayTimeline.Night_Start;
                //}
                //else if (_currentTimeline >= EDayTimeline.Night_Start)
                //{
                //    return EDayTimeline.Morning_Start;
                //}
                //else
                //{
                //    throw new Exception("Current timeline is not within expected range for celestial timelines.");
                //}
            }
        }

        public EDayTimeline TargetTimeline { get => _targetTimeline; set => _targetTimeline = value; }
        public EDayTimeTransition TimeTransition { get => _timeTransition; set => _timeTransition = value; }
        public EDayTimeline CurrentTimeline { get => _currentTimeline; set => _currentTimeline = value; }

        private Dictionary<EDayTimeline, Tuple<int, int>> _timeMilestones = new Dictionary<EDayTimeline, Tuple<int, int>>()
        {
            { EDayTimeline.Morning_Start, new Tuple<int, int>(6, 0) },
            { EDayTimeline.Morning_WakeUp, new Tuple<int, int>(8, 0) },
            { EDayTimeline.Morning_StartWork, new Tuple<int, int>(9, 0) },
            { EDayTimeline.Midday_Start, new Tuple<int, int>(12, 0) },
            { EDayTimeline.Evening_Start, new Tuple<int, int>(17, 0) },
            { EDayTimeline.Evening_EndWork, new Tuple<int, int>(18, 0) },
            { EDayTimeline.Night_Start, new Tuple<int, int>(21, 0) },
            { EDayTimeline.Night_SunDown, new Tuple<int, int>(22, 0) },
            { EDayTimeline.Night_LightsOut, new Tuple<int, int>(23, 0) },
        };

        private static string[] MORGUE_TIMING_PHRASES =
        {
            "NOTHING",
            "POOR",
            "OKAY",
            "GREAT",
            "PERFECT",
        };

        [SerializeField] 
        private Color[] _timingColours = new Color[5];

        [SerializeField] private MorgueBodyAtlas _morgueBodyAtlas;
        [SerializeField] private MorgueActor _morgueActor;
        private GameObject _houseChuteRoot;
        private List<MorgueActor> _pendingHouseMorgueActors = new List<MorgueActor>();
        private Dictionary<BodyMorgueActor, HashSet<MorgueContract>> _bodyContracts = new Dictionary<BodyMorgueActor, HashSet<MorgueContract>>();

        private Receptionist _receptionist;

        public Receptionist Receptionist
        {
            get { return _receptionist; }
        }

        private GameObject _hooksOnChain;
        private GroupMorgueStorage _hooksStorage;

        private Coroutine _spawnBodyCoroutine;
        private bool _contractSubmissionInProgress;
        private bool _endingWorkContracts;
        private bool _isNightShift;

        public Coroutine SpawnBodyCororutine
        {
            get
            {
                return _spawnBodyCoroutine;
            }
        }

        public bool WorkTimeActive { get => _workTimeActive; }
        public float WorkTimeRemaining { get => _workTimeRemaining; }
        public bool IsNightShift => _isNightShift;
        public bool CanChooseNightShiftContracts => _isNightShift && !_endingWorkContracts;

        private List<IMorgueTickable> _morgueTickables = new List<IMorgueTickable>();
        private List<IMorgueTickable> _morgueTickablesToBeRemoved = new List<IMorgueTickable>();


        // as gamestate is being generated
        public virtual void ManagedPreInitialiseGameState() { }
        // after gamestate is generated
        public virtual void ManagedPostInitialiseGameState()
        {
            
        }
        // before main menu loads
        public virtual void ManagedPreMainMenuLoad() { }
        // after main menu loads
        public virtual void ManagedPostMainMenuLoad() { }
        // before world (level, area, zone) starts loading
        public virtual void ManagedPreInGameLoad() { }
        // after world (level, area, zone) finished loading
        public virtual void ManagedPostInGameLoad()
        {
            if (GameStateManager.Instance.IsPlayingFullGame)
            {
                _houseChuteRoot = GameObject.FindGameObjectWithTag("Transform_ChuteRoot");

                for (int i = 0; i < 15; i++)
                {
                    MorgueActor actor = Instantiate<MorgueActor>(_morgueActor, _houseChuteRoot.transform, false);
                    actor.transform.localPosition = Vector3.left * (i * 2.0f);
                    actor.gameObject.SetActive(false);
                    _pendingHouseMorgueActors.Add(actor);
                }
            }

            if (InputManager.Instance != null)
            {
                //InputManager.Instance.MasterPlayerInput.Game.Debug_SpawnBody.started += ctx => SpawnBodySequenceCommand();
                //InputManager.Instance.MasterPlayerInput.Game.Debug_SpawnBody.started += ctx => LowerHooksOnChain();
                //InputManager.Instance.MasterPlayerInput.Game.Debug_SpawnBody.started += ctx => Debug_PlayerDrowsy();
                //InputManager.Instance.MasterPlayerInput.Game.Debug_SpawnBody.started += ctx => Debug_PlayerSleep();
                //InputManager.Instance.MasterPlayerInput.Game.Debug_SpawnBody.started += ctx => Debug_OpenGate();
                //InputManager.Instance.MasterPlayerInput.Game.Debug_SpawnBody.started += ctx => InvokeDayNightTransition();
                InputManager.Instance.MasterPlayerInput.Game.Debug_1.started += ctx => Debug_AddCurrency();
                InputManager.Instance.MasterPlayerInput.Game.Debug_2.started += ctx => Debug_ResolveDeadlineReward();
                InputManager.Instance.MasterPlayerInput.Game.Debug_3.started += ctx => Debug_StartNightShift();
            }

            _morgueTickables = FindObjectsOfType<MonoBehaviour>(true).OfType<IMorgueTickable>().ToList();
            foreach (IMorgueTickable morgueTickable in _morgueTickables)
            {
                morgueTickable.Setup();
            }

            _dayNightCycle = FindAnyObjectByType<DayNightCycle>();
            _dayNightCycle.Setup();

            _currentTimeline = EDayTimeline.Midday_Start;

            ActionSequenceManager.Instance.TryAssignEventRoutine(EActionSequenceEvent.Day0_GoToSleep, PlayerSleep);
            ActionSequenceManager.Instance.TryAssignEventRoutine(EActionSequenceEvent.DayAny_GoToSleep, PlayerSleep);

            ActionSequenceManager.Instance.TryAssignEventRoutine(EActionSequenceEvent.DayAny_EndOfWorkingDay_DeadlineQuota, EndOfWorkingDay_DeadlineBalanceCheck);

            ActionSequenceManager.Instance.TryAssignEventRoutine(EActionSequenceEvent.Chapter1_AllDeadlinesFinished_Summary, Chapter1_AllDeadlinesFinished_Explanation);

            if (GameStateManager.Instance.IsPlayingFullGame)
            {
                if (GameStateManager.Instance.IsSkippingToDayLoop)
                {
                    ActionSequenceManager.Instance.TryPlayActionSequence(EActionSequenceEvent.Day0_GoToSleep);
                }
                else
                {
                    ActionSequenceManager.Instance.TryPlayActionSequence(EActionSequenceEvent.DayAny_WakeUp);
                }
            }
            //Debug_SpawnMorgueActor();

            _hooksOnChain = GameObject.FindGameObjectWithTag("Storage_HooksOnChain");
            _hooksStorage = _hooksOnChain.GetComponent<GroupMorgueStorage>();

            //receptionist
            _receptionist = FindAnyObjectByType<Receptionist>();
            _receptionist.Setup();
        }

        private void Debug_StartNightShift()
        {
            EnterNightShift();
        }

        #region Debug Functions
        private void Debug_PlayerDrowsy()
        {
            PlayerManager.Instance.CurrentPlayerController.TriggerDrowsy();
        }

        private void Debug_PlayerSleep()
        {
            //if (_playerSleepCoroutine == null)
            //{
            //    _playerSleepCoroutine = StartCoroutine(PlayerSleep());
            //}

            ActionSequenceManager.Instance.TryPlayActionSequence(EActionSequenceEvent.Day0_GoToSleep);
        }

        private void Debug_AddCurrency()
        {
            CollectibleManager.Instance.AddCurrency(5);
        }
        bool closed = true;

        public void Debug_OpenGate()
        {

            /*AudioListener[] listeners = GameObject.FindObjectsByType<AudioListener>(FindObjectsSortMode.None);

            Debug.Log($"<color=orange>Found {listeners.Length} Audio Listeners in the scene:</color>");

            foreach (AudioListener listener in listeners)
            {
                // Log the name and the path of the GameObject hosting it
                Debug.Log($"Audio Listener found on GameObject: <b>{listener.name}</b>", listener.gameObject);
            }*/

            if (closed)
            {
                ActionSequenceManager.Instance.TryPlayActionSequence(EActionSequenceEvent.Day0_OpenGate);
            }
            else
            {
                ActionSequenceManager.Instance.TryPlayActionSequence(EActionSequenceEvent.Day0_CloseGate);
            }
            closed = !closed;
        }

        private void Debug_ResolveDeadlineReward()
        {
            PlayerController pc = PlayerManager.Instance.CurrentPlayerController;
            if (pc != null)
            {
                ECollectibleItem item = ECollectibleItem.Candle;
                while (CollectibleManager.Instance.IsItemUnlocked(item))
                {
                    item = (ECollectibleItem)((int)item - 1);
                }
                StartCoroutine(pc.PlayerPickupItem(item));

            }
        }
#endregion
        public IEnumerator PlayerSleep()
        {
            if (_isNightShift && _workTimeActive)
            {
                StopWorkingDay();
            }

            while (_endingWorkContracts)
            {
                yield return null;
            }

            if (_isNightShift)
            {
                ContractsManager.Instance.ClearSelectedContract(null, false);
                _isNightShift = false;
                ContractsManager.Instance.OnShiftChanged();
            }

            //disable player effects
            VolumeManager.Instance.SetPlayerDrowsy(false);

            ContractsManager.Instance.ClearSelectedContract(null, false);

            InvokeDayNightTransition(EDayTimeline.Morning_Start, EDayTimeTransition.Instant);

            _dayCount++;
            ProgressManager.Instance.UpdateChapter();
            HourglassManager.Instance.StartNewDay();
            _workDoneForDay = false;
            // make camera fade to black
            UIManager.Instance.ShowLoadingScreen(true);

            // show the day info updates
            yield return UIManager.Instance.EndOfDayScreen();

            // calculate timeline change for waking up the next day
            FTimelineChange timelineDiff = CalculateTimelineChange(EDayTimeline.Morning_WakeUp);
            // move timeline ahead that amount instantly
            yield return MoveTimeline(timelineDiff);

            // set next day, reset day time, increment day loops
            // what stays the same?: table position, stored items
            // what progresses?: time of day, infection, decay, 

            // camera fade from black
            UIManager.Instance.ShowLoadingScreen(false);

            _playerSleepCoroutine = null;

            ContractsManager.Instance.GenerateContracts();
            OnStimulusReceived(EMorgueStimulus.DayEvent_StartDay);

            ActionSequenceManager.Instance.TryPlayActionSequence(EActionSequenceEvent.Day0_OpenGate);

            ActionSequenceManager.Instance.SetPreviousActionSequence(EActionSequenceEvent.DayAny_WakeUp);
        }

        public EDayTimeline GetDayTimeline()
        {
            if (TargetTimeline == EDayTimeline.None)
            {
                return CurrentTimeline;
            }
            return TargetTimeline;
        }

        private IEnumerator MoveTimeline(FTimelineChange timelineDiff)
        {
            //_dayNightCycle.PlayDayNightTimeline(time)
            yield return null;
        }

        private FTimelineChange CalculateTimelineChange(EDayTimeline timeline, int dayIncrement = 0)
        {
            int nextHour = _timeMilestones[timeline].Item1;
            int nextMinute = _timeMilestones[timeline].Item2;

            int hoursDifference = 0;
            int minutesDifference = 0;

            bool isTimeTravelForwards = true;
            // calculate new day
            if (dayIncrement > 0)
            {
                isTimeTravelForwards = true;
                minutesDifference = (60 - _currentMinute) + nextMinute;
                if (minutesDifference == 60)
                {
                    minutesDifference = 0;
                }
                hoursDifference = (24 - _currentHour) + nextHour + (minutesDifference > 0 ? -1 : 0);
            }
            else if (dayIncrement < 0)
            {
                isTimeTravelForwards = false;
                minutesDifference = -(_currentMinute - nextMinute);
                hoursDifference = -(_currentHour + (24 - nextHour));
            }
            else
            {
                // same day, calculate if forwards or back
                int currentTime = _currentHour * 100 + _currentMinute;
                int nextTime = _currentHour * 100 + _currentMinute;

                if (nextTime > currentTime)
                {
                    isTimeTravelForwards = true;
                    minutesDifference = (60 - _currentMinute) + nextMinute;
                    if (minutesDifference == 60)
                    {
                        minutesDifference = 0;
                    }
                    hoursDifference = (24 - _currentHour) + nextHour + (minutesDifference > 0 ? -1 : 0);
                }
                else
                {
                    isTimeTravelForwards = false;
                    minutesDifference = -(_currentMinute - nextMinute);
                    hoursDifference = -(_currentHour + (24 - nextHour));
                }
            }

            FTimelineChange timelineChange = new FTimelineChange();
            timelineChange._isTimeTravelForwards = isTimeTravelForwards;
            timelineChange._hoursDifference = hoursDifference;
            timelineChange._minutesDifference = minutesDifference;

            return timelineChange;
        }

        // save states are restored
        public virtual void ManagedRestoreSave() { }
        // after save states are restored
        public virtual void ManagedPostRestoreSave() { }
        // before play begins 
        public virtual void ManagedPrePlayGame() { }
        // tick for playing game 
        public virtual void ManagedTick() 
        { 
            for (int i = 0; i < _morgueTickables.Count; i++)
            {
                _morgueTickables[i].Tick();
            }

            if (GameStateManager.Instance.IsPlayingFullGame)
            {
                #region DayNight Cycle
                _dayNightCycle.ManagedTick();
                #endregion

                
            }
        }
        public virtual void ManagedFixedTick()
        {
            if (GameStateManager.Instance.IsPlayingFullGame)
            {
                if (_workTimeActive)
                {
                    TickWorkTime();
                }
            }
        }
        // before world (level, area, zone) starts unloading
        public virtual void ManagedPreTearddownGame() { }
        // after world (level, area, zone) unloading
        public virtual void ManagedPostTearddownGame() { }

        //Timings
        public static string GetTimingPhrase(int index)
        {
            return MORGUE_TIMING_PHRASES[index];
        }

        public void SpawnBodySequenceCommand(bool exitAndEnter, bool isContractSubmission)
        {
            if (_spawnBodyCoroutine == null)
            {
                bool tableInRoom = OperationManager.Instance.OperatingTable.TableInRoom;
                _contractSubmissionInProgress = tableInRoom && isContractSubmission;
                _spawnBodyCoroutine = StartCoroutine(SpawnBodySequence(
                    tableInRoom, exitAndEnter || !tableInRoom, isContractSubmission));
            }
        }

        public bool AssignBodyToContract(MorgueContract contract, BodyMorgueActor body = null)
        {
            if (contract == null || contract.Body != null)
            {
                Debug.LogError("Cannot assign a body to a missing or already assigned contract.", this);
                return false;
            }

            if (body == null)
            {
                body = GetUnassignedPooledBody();
                if (body == null)
                {
                    body = CreatePooledBody();
                }
            }
            else if (!_pendingHouseMorgueActors.Contains(body) && !_bodyContracts.ContainsKey(body))
            {
                Debug.LogError("Cannot assign a body that is not managed by the body pool.", this);
                return false;
            }

            if (body == null)
            {
                return false;
            }

            if (!_bodyContracts.TryGetValue(body, out HashSet<MorgueContract> contracts))
            {
                contracts = new HashSet<MorgueContract>();
                _bodyContracts.Add(body, contracts);
            }

            contracts.Add(contract);
            contract.Body = body;
            return true;
        }

        private BodyMorgueActor GetUnassignedPooledBody()
        {
            foreach (MorgueActor actor in _pendingHouseMorgueActors)
            {
                BodyMorgueActor body = actor as BodyMorgueActor;
                if (body != null && !_bodyContracts.ContainsKey(body))
                {
                    return body;
                }
            }

            return null;
        }

        private BodyMorgueActor CreatePooledBody()
        {
            BodyMorgueActor prefab = _morgueActor as BodyMorgueActor;
            if (prefab == null || _houseChuteRoot == null)
            {
                Debug.LogError("Cannot create a pooled body without a body prefab and chute root.", this);
                return null;
            }

            BodyMorgueActor body = Instantiate(prefab, _houseChuteRoot.transform, false);
            body.gameObject.SetActive(false);
            body.Setup();
            AddMorgueTickable(body);
            _pendingHouseMorgueActors.Add(body);
            body.transform.localPosition = Vector3.left * ((_pendingHouseMorgueActors.Count - 1) * 2.0f);
            return body;
        }

        private bool ReturnBodyToPool(BodyMorgueActor body)
        {
            if (body == null)
            {
                return false;
            }

            if (body.IsStored() && body.Stored.TryRemove(body) == null)
            {
                Debug.LogError("Cannot return body to the pool because it could not be removed from storage.", body);
                return false;
            }

            if (!_pendingHouseMorgueActors.Contains(body))
            {
                _pendingHouseMorgueActors.Add(body);
            }

            int index = _pendingHouseMorgueActors.IndexOf(body);
            body.transform.SetParent(_houseChuteRoot.transform);
            body.transform.localPosition = Vector3.left * (index * 2.0f);
            body.gameObject.SetActive(false);
            return true;
        }

        private void FinishBodySubmission(MorgueContract contract, BodyMorgueActor body, bool completed)
        {
            if (body == null)
            {
                return;
            }

            if (!completed)
            {
                ReturnBodyToPool(body);
                return;
            }

            if (contract == null || !_bodyContracts.TryGetValue(body, out HashSet<MorgueContract> contracts) ||
                !contracts.Contains(contract))
            {
                Debug.LogError("Cannot retire a body without its assigned contract.", body);
                return;
            }

            if (!ReturnBodyToPool(body))
            {
                return;
            }

            contracts.Remove(contract);
            contract.Body = null;
            if (contracts.Count > 0)
            {
                return;
            }

            _bodyContracts.Remove(body);
            _pendingHouseMorgueActors.Remove(body);
            RemoveMorgueTickable(body);
            Destroy(body.gameObject);
            CreatePooledBody();
        }

        //send table out the room
        public IEnumerator SendTable(bool contractSubmission)
        {
            if (GameStateManager.Instance.IsPlayingFullGame)
            {

                if (PlayerManager.Instance.CurrentPlayerController.PlayerControllerState == Player.Controller.EPlayerControllerState.Operating)
                {
                    PlayerManager.Instance.CurrentPlayerController.EndOperatingState(true);
                }

                ActionSequenceManager.Instance.TryPlayActionSequence(EActionSequenceEvent.Day0_TableExits);

                ////raise hook
                //if (_hooksStorage.IsAvailableToStore == true)
                //{
                //    _hooksStorage.ToggleAvailability();
                //}

                while (ActionSequenceManager.Instance.IsPlayingActionSequence(EActionSequenceEvent.Day0_TableExits))
                {
                    yield return null;
                }
                
                if (contractSubmission)
                {
                    //submit body - contract check
                    MorgueContract submittedContract = ContractsManager.Instance.PlayerChosenContract;
                    BodyMorgueActor submittedBody = OperationManager.Instance.OperatingTable.GetBody();
                    bool completedContract = ContractsManager.Instance.OnSubmission(OperationManager.Instance.OperatingTable);
                    FinishBodySubmission(submittedContract, submittedBody, completedContract);
                    if (!completedContract && submittedContract != null && !_isNightShift)
                    {
                        ContractsManager.Instance.MoveContractToNightShift(submittedContract);
                    }
                    ContractsManager.Instance.ClearSelectedContract(submittedContract);
                }

                //OperationManager

                yield return TaskManager.Instance.WaitForSecondsPool.Get(1.0f);
            }
        }

        //bring table into the room
        public IEnumerator CallTable()
        {
            //spawn new body
            SpawnBodyOnTable();

            if (GameStateManager.Instance.IsPlayingFullGame)
            {
                //table enter
                ActionSequenceManager.Instance.TryPlayActionSequence(EActionSequenceEvent.Day0_AssistantEnters);

                while (ActionSequenceManager.Instance.IsPlayingActionSequence(EActionSequenceEvent.Day0_AssistantEnters))
                {
                    yield return null;
                }

                ////lower hook
                //if (_hooksStorage.IsAvailableToStore == false)
                //{
                //    LowerHooksOnChain();
                //}

                Debug.Log("Body spawn finished");

                ContractsManager.Instance.Echo_ContractRequirements();
            }
        }

        private IEnumerator SpawnBodySequence(bool sendTable, bool callTable, bool isContractSubmission)
        {
            if (sendTable)
            {
                yield return SendTable(isContractSubmission);
            }

            if (callTable)
            {
                yield return CallTable();
            }

            _contractSubmissionInProgress = false;
            _spawnBodyCoroutine = null;
        }

        //Animation and spawning
        public void SpawnBodyOnTable()
        {
            OperationState currentOpState = PlayerManager.Instance.CurrentPlayerController.ChosenOperationState;
            bool isOperating = currentOpState != null;

            if (isOperating)
            {
                return;
            }

            bool playingFullGame = GameStateManager.Instance.IsPlayingFullGame;
            //if (playingFullGame)
            //{
            //    MorgueActor actorSpawned = TrySpawnHouseChuteMorgueActor();
            //}
            
            OperatingTable opTable = OperationManager.Instance.OperatingTable;
            if (opTable)
            {
                if (opTable.GetStorable<BodyMorgueActor>() != null)
                {
                    BodyMorgueActor oldBody = opTable.GetStorable<BodyMorgueActor>();
                    if (oldBody != null)
                    {
                        if (playingFullGame)
                        {
                            if (!ReturnBodyToPool(oldBody))
                            {
                                return;
                            }
                        }
                        else
                        {
                            RemoveMorgueTickable(oldBody);
                            Destroy(oldBody.gameObject);
                        }
                    }
                }

                if (playingFullGame)
                {
                    MorgueContract contract = ContractsManager.Instance.PlayerChosenContract;
                    BodyMorgueActor body = contract != null ? contract.Body : GetUnassignedPooledBody();
                    if (body != null)
                    {
                        TrySpawnHouseChuteMorgueActor(body);
                    }
                    else if (contract != null)
                    {
                        Debug.LogError("The selected contract has no body to bring to the table.", this);
                    }
                }
                else
                {
                    MorgueActor newBody = Instantiate<MorgueActor>(_morgueActor, this.transform, true);

                    if (newBody != null)
                    {
                        newBody.Setup();

                        AddMorgueTickable(newBody);

                        BodyMorgueActor bodyMorgueActor = (BodyMorgueActor)newBody;
                        //if (bodyMorgueActor != null)
                        //{
                        //    bodyMorgueActor.StoreIntoStorage(opTable);
                        //}
                        //else
                        {
                            IStorable storableBody = (IStorable)newBody;
                            if (opTable.TryStore(storableBody))
                            {
                                newBody.transform.SetParent(opTable.GetStorageSpace(storableBody));
                                newBody.transform.localPosition = Vector3.zero;
                                newBody.transform.localRotation = Quaternion.identity;
                            }
                        
                        }
                    
                    }
                }
            }
        }

        public bool AddMorgueTickable(IMorgueTickable morgueTickable)
        {
            if (_morgueTickables.Contains(morgueTickable))
            {
                return false;
            }

            _morgueTickables.Add(morgueTickable);
            return true;
        }

        public bool RemoveMorgueTickable(IMorgueTickable morgueTickable)
        {
            if (!_morgueTickables.Contains(morgueTickable))
            {
                return false;
            }

            _morgueTickables.Remove(morgueTickable);
            return true;
        }

        public MorgueActor TrySpawnHouseChuteMorgueActor(BodyMorgueActor body)
        {
            if (body == null || !_pendingHouseMorgueActors.Contains(body))
            {
                Debug.LogError("The selected contract's body is not available in the pool.", this);
                return null;
            }

            body.gameObject.SetActive(true);
            Animation animation = TryEnterHouseChuteAnimation(body);
            if (animation == null)
            {
                body.gameObject.SetActive(false);
                Debug.LogError("Cannot send the selected contract's body through the chute.", body);
                return null;
            }

            body.transform.localRotation = Quaternion.identity;
            body.CurrentAnimation = animation;
            _pendingHouseMorgueActors.Remove(body);
            return body;
        }
        public Animation TryEnterHouseChuteAnimation(MorgueActor actor)
        {
            Animation animation = null;
            if (actor == null)
            {
                return null;
            }

            if (actor.CurrentAnimation)
            {
                if (actor.CurrentAnimation.isPlaying)
                {
                    return null;
                }
            }

            animation = AnimationManager.Instance.GetMorgueAnimTypeAnimation(EMorgueAnimType.ChuteEnter);
            if (animation == null)
            {
                return null;
            }

            if (animation.isPlaying)
            {
                return null;
            }

            actor.ToggleProne(true);
            actor.transform.SetParent(animation.gameObject.transform, false);
            actor.transform.localPosition = Vector3.zero;
            animation.Play();

            return animation;
        }

        //Morgue bodies and body parts
        public void PopulateMorgueBody(BodyMorgueActor body, EMorgueBodyVariant bodyVariantType = EMorgueBodyVariant.None)
        {
            if (body == null)
            {
                return;
            }

            if (bodyVariantType == EMorgueBodyVariant.None || bodyVariantType == EMorgueBodyVariant.COUNT)
            {
                bodyVariantType = (EMorgueBodyVariant)Random.Range(0, (int)EMorgueBodyVariant.COUNT - 1);
            }
            //PopulateMorgueBodyPart(body.HeadMorgueActor, true, bodyVariantType);
            //PopulateMorgueBodyPart(body.TorsoMorgueActor, true, bodyVariantType);
            //PopulateMorgueBodyPart(body.LArmMorgueActor, true, bodyVariantType);
            //PopulateMorgueBodyPart(body.RArmMorgueActor, true, bodyVariantType);
            //PopulateMorgueBodyPart(body.LLegMorgueActor, true, bodyVariantType);
            //PopulateMorgueBodyPart(body.RLegMorgueActor, true, bodyVariantType);
        }
        public void PopulateMorgueBodyPart(BodyPartMorgueActor bodyPart, bool updateCollision = true, EMorgueBodyVariant variant = EMorgueBodyVariant.None)
        {
            if (bodyPart == null)
            {
                return;
            }

            HumanMorgueBodyVariant bodyVariant = _morgueBodyAtlas.GetHumanBodyVariant(variant);

            if (bodyVariant == null)
            {
                return;
            }

            FMeshPair meshPair = null;
            if (bodyPart is HeadMorgueActor)
            {
                meshPair = bodyVariant.GetHeadMeshes();
            }
            else if (bodyPart is TorsoMorgueActor)
            {
                meshPair = bodyVariant.GetTorsoMeshes();
            }
            else if (bodyPart is LegMorgueActor)
            {
                meshPair = bodyPart.gameObject.tag == "Human_LLeg" ? bodyVariant.GetLLegMeshes() : bodyVariant.GetRLegMeshes();
            }
            else if (bodyPart is ArmMorgueActor)
            {
                meshPair = bodyPart.gameObject.tag == "Human_LArm" ? bodyVariant.GetLArmMeshes() : bodyVariant.GetRArmMeshes();
            }

            if ( meshPair != null)
            {
                Material[] staticMeshMaterials = new Material[meshPair.StaticMeshMaterials.Count];
                for (int i = 0; i < meshPair.StaticMeshMaterials.Count; i++)
                {
                    staticMeshMaterials[i] = meshPair.StaticMeshMaterials[i];
                }

                bodyPart.MeshRenderer.materials = staticMeshMaterials;
                bodyPart.MeshFilter.mesh = meshPair.StaticMesh;

                Material[] skinnedMeshMaterials = new Material[meshPair.SkinnedMeshMaterials.Count];
                for (int i = 0; i < meshPair.SkinnedMeshMaterials.Count; i++)
                {
                    skinnedMeshMaterials[i] = meshPair.SkinnedMeshMaterials[i];
                }

                bodyPart.SkinnedMeshRenderer.materials = skinnedMeshMaterials;
                bodyPart.SkinnedMeshRenderer.sharedMesh = meshPair.SkinnedMesh;

                if (updateCollision)
                {
                    //bodyPart.BodyMorgueActor.
                }

            }
        }
        public BodyPartMorgueActor GetBodyPartActorParent(GameObject childGameObject) 
        {
            //T selected = default;
            BodyPartMorgueActor bodyPart = null;

            GameObject selectedGO = childGameObject;

            if (selectedGO != null)
            {
                BodyMorgueActor body = childGameObject.GetComponentInParent<BodyMorgueActor>();
                if (body == null)
                {
                    return null;
                }

                BodyPartMorgueActor[] bodyParts = body.GetComponentsInChildren<BodyPartMorgueActor>();

                for (int i = 0; i < bodyParts.Length; i++)
                {
                    BodyPartMorgueActor parentBodyPart = bodyParts[i];

                    if (parentBodyPart != null)
                    {
                        if (parentBodyPart.SkinnedMeshRenderer.gameObject == childGameObject)
                        {
                            bodyPart = parentBodyPart;
                            break;
                        }

                        //if (parentBodyPart.)
                    }
                }
            }

            return bodyPart;
        }

        //Morgue stimulus and reactions
        public void OnStimulusReceived(EMorgueStimulus stimulus, GameObject rootGO = null)
        {
            if (rootGO != null)
            {
                List<IMorgueReactable> morgueReactables = CTGlobal.FindAllObjectsOfType<IMorgueReactable>(rootGO);
                foreach(IMorgueReactable reactable in morgueReactables)
                {
                    reactable.OnReaction(stimulus);
                }
            }
            else
            {
                List<IMorgueReactable> morgueReactables = GameObject.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).OfType<IMorgueReactable>().ToList();
                foreach (IMorgueReactable reactable in morgueReactables)
                {
                    reactable.OnReaction(stimulus);
                }
            }
        }

        //timings
        public Color GetTimingColour(ETimingType timingType)
        {
            return _timingColours[(int)timingType];
        }

        public EAudioType GetTimingAudio(ETimingType timingType)
        {
            return EAudioType.SFX_Timing_None + (int)timingType;
        }


        //DayNight cycle
        public void InvokeDayNightTransition(EDayTimeline timeline = EDayTimeline.None, EDayTimeTransition transition = EDayTimeTransition.Timelapse_Normal)
        {
            _dayNightCycle.PlayDayNightTimeline(timeline, true, transition);
            UpdateDayState();
        }

        private void UpdateDayState()
        {
            bool measuredTransition = _timeTransition == EDayTimeTransition.Measured;

            if (_targetTimeline == EDayTimeline.Night_Start || (_targetTimeline == EDayTimeline.None && _currentTimeline == EDayTimeline.Night_Start))
            {
                if (!measuredTransition)
                {
                    LightingManager.Instance.StartNightTime();

                    if (IsTutorialDay)
                    {
                        if (ActionSequenceManager.Instance.PreviousMajorActionSequence <= EActionSequenceEvent.Day0_GoToSleep)
                        {
                            ActionSequenceManager.Instance.SetPreviousActionSequence(EActionSequenceEvent.Day0_FinishWork);
                            //ActionSequenceManager.Instance.TryPlayActionSequence(EActionSequenceEvent.Day0_OpenGate);
                        }
                    }
                    else
                    {
                        ActionSequenceManager.Instance.SetPreviousActionSequence(EActionSequenceEvent.DayAny_FinishWork);
                    }
                }
            }
            else
            {
                LightingManager.Instance.StopNightTime();
            }
        }
        // lose conditions and resetting
        public void OnDayQuotaFailed()
        {
            //for now just reset the game 
            Application.Unload();

            //TODO
            //reset day to start of day
            //reset time currency collected and banked
            //reset contracts completed and available
            //reset hourglasses submitted
            //reset state of operations, tool state of health.

            
        }

        public void OnDeadlineQuotaFailed()
        {
            //for now just reset the game
            Application.Unload();

        }

        public void LowerHooksOnChain()
        {
            _hooksStorage.ToggleAvailability();
        }

        #region Workday
        public bool EnterNightShift()
        {
            if (!GameStateManager.Instance.IsPlayingFullGame || !_workDoneForDay || _workTimeActive ||
                _endingWorkContracts || _isNightShift || ContractsManager.Instance.IsChoosingDeadline ||
                ContractsManager.Instance.IsClosingContractChoice)
            {
                Debug.LogWarning("Cannot enter the night shift while the day shift or a contract choice is in progress.", this);
                return false;
            }

            _isNightShift = true;
            ContractsManager.Instance.OnShiftChanged();
            
            return true;
        }

        public bool StartNightShift()
        {
            if (!_isNightShift || _workTimeActive || _endingWorkContracts)
            {
                Debug.LogWarning("Cannot start night shift work without entering the night shift first.", this);
                return false;
            }

            if (ContractsManager.Instance.PlayerChosenContract == null)
            {
                Debug.LogWarning("Cannot start night shift work without a selected contract.", this);
                return false;
            }

            _workTimeActive = true;
            _workTimeRemaining = _workDuration;
            AnimationManager.Instance.OnStimulusReceived(EMorgueStimulus.DayEvent_EndNightShift);
            UIManager.Instance.OnStartWorkday();
            return true;
        }

        //start the timer.
        public bool StartWorkingDay()
        {
            if (_workTimeActive)
            {
                return false;
            }

            _workTimeActive = true;
            _workDoneForDay = false;
            _workTimeRemaining = _workDuration;

            //lower hook
            if (_hooksStorage.IsAvailableToStore == false)
            {
                LowerHooksOnChain();
            }

            _dayNightCycle.StopTargetTimeline();
            InvokeDayNightTransition(EDayTimeline.Night_Start, EDayTimeTransition.Measured);

            UIManager.Instance.OnStartWorkday();
            return true;
        }

        private void TickWorkTime()
        {
            if (_workTimeActive)
            {
                _workTimeRemaining -= Time.deltaTime;

                if (_workTimeRemaining <= 0.0f)
                {
                    StopWorkingDay();
                }
            }
            
        }

        public bool StopWorkingDay()
        {
            bool wasWorking = _workTimeActive;
            bool wasNightShift = _isNightShift;
            _workTimeActive = false;

            // Leave any operation immediately; don't depend on the table-exit coroutine running.
            var player = PlayerManager.Instance.CurrentPlayerController;
            if (player.PlayerControllerState == Player.Controller.EPlayerControllerState.Operating)
            {
                player.EndOperatingState(true);
            }

            _workDoneForDay = true;
            if (!_endingWorkContracts)
            {
                _endingWorkContracts = true;
                StartCoroutine(FinishWorkingDayContracts(wasNightShift));
            }
            UIManager.Instance.OnStopWorkday();

            if (!wasNightShift)
            {
                _dayNightCycle.StopTargetTimeline();
                InvokeDayNightTransition(EDayTimeline.Night_Start, EDayTimeTransition.Timelapse_Normal);
                if (wasWorking && !IsTutorialDay)
                {
                    DialogueManager.Instance.TryPlayDialogue(EDialogueEvent.DayAny_EndWorkReceptionist_Speech);
                }
                AnimationManager.Instance.OnStimulusReceived(EMorgueStimulus.DayEvent_StartNightShift);
            }
            return true;
        }

        private IEnumerator FinishWorkingDayContracts(bool nightShift)
        {
            bool submissionInProgress = _contractSubmissionInProgress;
            while (_spawnBodyCoroutine != null)
            {
                yield return null;
            }

            if (!submissionInProgress && OperationManager.Instance.OperatingTable.TableInRoom)
            {
                SpawnBodySequenceCommand(false, true);
                while (_spawnBodyCoroutine != null)
                {
                    yield return null;
                }
            }

            if (nightShift)
            {
                ContractsManager.Instance.ClearSelectedContract(null, false);
                _isNightShift = false;
                ContractsManager.Instance.OnShiftChanged();
            }
            else
            {
                ContractsManager.Instance.MoveDisplayedContractsToNightShift();
            }
            _endingWorkContracts = false;
        }
        #endregion

        #region Quotas
        public IEnumerator EndOfWorkingDay_DailyBalanceCheck()
        {
            bool dailyQuotaMet = HourglassManager.Instance.MetDailyQuota();

            EDialogueEvent dialogueEvent = dailyQuotaMet
                ? EDialogueEvent.DayAny_Quota_DayMet_Speech
                : EDialogueEvent.DayAny_Quota_DayMissed_Speech;

            if (!DialogueManager.Instance.TryPlayDialogue(dialogueEvent))
            {
                Debug.LogError("Cannot start daily balance check dialogue " + dialogueEvent + " on " + name, this);
            }

            while (DialogueManager.Instance.IsPlayingDialogue(dialogueEvent))
            {
                yield return null;
            }

            if (dailyQuotaMet)
            {
                Debug.LogWarning("Congratulations you met your daily target - here's a reward");
            }

            ActionSequenceManager.Instance.TryUnpauseActionSequence(EActionSequencePauseReason.Dialogue);
        }
        
        public IEnumerator EndOfWorkingDay_DeadlineBalanceCheck()
        {
            if (!ContractsManager.Instance.IsDeadlineContractActive)
            {
                ActionSequenceManager.Instance.TryUnpauseActionSequence(EActionSequencePauseReason.Dialogue);
                yield break;
            }

            HourglassManager hourglassManager = HourglassManager.Instance;

            bool deadlineQuotaMet = hourglassManager.MetDeadlineQuota();

            if (hourglassManager.IsLastDayOfDeadline || deadlineQuotaMet)
            {
                EDialogueEvent dialogueEvent = deadlineQuotaMet
                    ? EDialogueEvent.DayAny_Quota_DeadlineMet_Speech
                    : EDialogueEvent.DayAny_Quota_DeadlineFailed_Speech;

                if (!DialogueManager.Instance.TryPlayDialogue(dialogueEvent))
                {
                    Debug.LogError("Cannot start deadline balance check dialogue " + dialogueEvent + " on " + name, this);
                }

                while (DialogueManager.Instance.IsPlayingDialogue(dialogueEvent))
                {       
                    yield return null;
                }      

                if (deadlineQuotaMet)
                {
                    PlayerController pc = PlayerManager.Instance.CurrentPlayerController;

                    StartCoroutine(pc.PlayerPickupItem(ContractsManager.Instance.ActiveDeadlineContract.DeadlineReward));

                    Debug.Log("Player received deadline reward: " + ContractsManager.Instance.ActiveDeadlineContract.DeadlineReward);

                    ContractsManager.Instance.CompleteDeadlineContract();
                    ProgressManager.Instance.OnDeadlineCompleted();

                    ContractsManager.Instance.ShowDeadlineReward(false);

                }   
                else
                {
                    // restart deadline - player loses progress
                }
                hourglassManager.ResetDeadline();
            }
            else
            {
                EDialogueEvent dialogueEvent = EDialogueEvent.DayAny_Quota_DeadlineProgress_Speech;

                if (!DialogueManager.Instance.TryPlayDialogue(dialogueEvent))
                {
                    Debug.LogError("Cannot start deadline progress dialogue " + dialogueEvent + " on " + name, this);
                }

                while (DialogueManager.Instance.IsPlayingDialogue(dialogueEvent))
                {
                    yield return null;
                }
            }
            
            ActionSequenceManager.Instance.TryUnpauseActionSequence(EActionSequencePauseReason.Dialogue);

            ProcessEndOfChapter();
        }

        private void ProcessEndOfChapter()
        {
            bool deadlinesCompleted = ProgressManager.Instance.CheckAllDeadlinesCompleted();
            if (deadlinesCompleted)
            {
                TimelineActionSequence.CompletedDeadlines_Event();
            }
        }
        #endregion

        #region Chapter 1
        private IEnumerator Chapter1_AllDeadlinesFinished_Explanation()
        {
            EDialogueEvent dialogueEvent = EDialogueEvent.Chapter1_AllDeadlinesFinished_Speech;

            if (!DialogueManager.Instance.TryPlayDialogue(dialogueEvent))
            {
                Debug.LogError("Cannot start chapter 1 reveal night shift explanation dialogue " + dialogueEvent + " on " + name, this);
            }

            while (DialogueManager.Instance.IsPlayingDialogue(dialogueEvent))
            {
                yield return null;
            }

            //show candle on floor and note


            ActionSequenceManager.Instance.TryUnpauseActionSequence(EActionSequencePauseReason.Dialogue);
        }
        #endregion
    }
}
