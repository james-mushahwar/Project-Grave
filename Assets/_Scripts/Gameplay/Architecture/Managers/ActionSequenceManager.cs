using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices.WindowsRuntime;
using _Scripts._Game.Dialogue;
using _Scripts.CautionaryTalesScripts;
using _Scripts.Gameplay.General.Identification;
using _Scripts.Org;
using UnityEngine;

namespace _Scripts.Gameplay.Architecture.Managers {

    public enum EActionSequenceEvent : uint
    {
        // these are the names unique events that play in the game such as cutscenes
        None = 0,
        //Day 0
        Day0_PickupSaw = 100,
        Day0_TableExits,
        Day0_MeetReceptionist,
        Day0_AssistantEnters,
        Day0_AssistantExits,
        Day0_SawBodyPart0,
        Day0_FinishWork,
        Day0_FinishWork_Receptionist,
        Day0_GoToSleep,

        //Day 0 - anytime 
        Day0_OpenGate = 1000,
        Day0_CloseGate,

        //Day 1 
        Day1_QuotaExplanation = 1100,

        //DayLoop - can happen multiple times any day 
        DayAny_WakeUp = 10000,
        DayAny_GoToSleep,
        DayAny_FinishWork, 
        DayAny_EndOfDayQuotaCheck,

        DayAny_EndOfWorkingDay_Banking,

        DayAny_EndOfWorkingDay_DailyQuota,
        DayAny_EndOfWorkingDay_DeadlineQuota,

        DayAny_ChooseDeadline,
        DayAny_ChooseDeadline_Intro,
        DayAny_ChooseDeadline_ShowChoices,
        DayAny_ChooseDeadline_Summary,

        DayAny_UsePulley = 10100,
        DayAny_LightCandle,

        //Trap door action sequences
        DayAny_TrapDoorCharacter_FirstReveal = 11000,
        DayAny_TrapDoorCharacter_Reveal,
        DayAny_TrapDoorCharacter_Hide,
        DayAny_TrapDoor_Unlock = 11100,
        DayAny_TrapDoor_Open,
        DayAny_TrapDoor_Close,

        //Chapter 1

        Chapter1_AllDeadlinesFinished = 12000,
        Chapter1_AllDeadlinesFinished_Summary,
        Chapter1_NightShiftReveal = 13000,
        Chapter1_NightShiftReveal_Reveal,
    }

    public enum EActionSequencePauseReason : uint
    {
        None = 0,
        Dialogue,
        Banking,
        PlayerChoice,
        PlayerInteraction,
    }

    // this is the manager that deals with all the animation timelines and cutscenes that can be triggered
    // we must ensure anything triggered is done so safely and also ended safely, allowing player control or disabling it if necessary.
    public class ActionSequenceManager : GameManager<ActionSequenceManager>, IManager
    {
        private EActionSequenceEvent _previousMajorActionSequence = EActionSequenceEvent.None;
        private EActionSequenceEvent _previousAnyActionSequence = EActionSequenceEvent.None;
        private int _actionSequenceEventCounter = 0;
        private int _quotaCheckCompletedDay = -1;
        private List<EActionSequenceEvent> _majorActionSequenceHistory;

        private List<IActionSequence> _currentMajorActionSequences = new List<IActionSequence>();

        private Dictionary<RuntimeID, IActionSequence> _runtimeActionSequences = new Dictionary<RuntimeID, IActionSequence>();

        private Dictionary<EActionSequenceEvent, IActionSequence> _eventActionSequences = new Dictionary<EActionSequenceEvent, IActionSequence>();

        private Dictionary<EActionSequenceEvent, System.Func<IEnumerator>> _routineActionSequences = new Dictionary<EActionSequenceEvent, System.Func<IEnumerator>>();

        private Dictionary<EActionSequencePauseReason, IActionSequence> _actionSequencePauseDictionary = new Dictionary<EActionSequencePauseReason, IActionSequence>();

        public bool LockPlay
        {
            get
            {
                if (_currentMajorActionSequences.Count > 0)
                {
                    foreach (var actionSequence in _currentMajorActionSequences)
                    {
                        if (actionSequence.ActionSequenceSettings.LockPlay)
                        {
                            return true;
                        }
                    }
                }
                return false;
            }
        }

        public bool HasPlayerSnapSequence
        {
            get
            {
                foreach (var actionSequence in _currentMajorActionSequences)
                {
                    if (actionSequence.ActionSequenceSettings.PlayerSnapTarget != null)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public bool HasCriticalActionSequence
        {
            get
            {
                foreach (var actionSequence in _currentMajorActionSequences)
                {
                    if (actionSequence.ActionSequenceSettings.IsCritical)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        // best effort: a failed snap never stops the sequence from playing
        public void TrySnapPlayerOnSequenceStart(ActionSequenceSettings settings)
        {
            if (settings.PlayerSnapTarget == null)
            {
                return;
            }

            var playerManager = PlayerManager.Instance;
            if (playerManager == null || playerManager.CurrentPlayerController == null)
            {
                Debug.LogError("Cannot snap player for action sequence: no player is available.", this);
                return;
            }

            playerManager.CurrentPlayerController.TrySnapPlayerHolderTo(settings.PlayerSnapTarget);
        }

        public bool JustStartedDay
        {
            get
            {
                return (_previousMajorActionSequence == EActionSequenceEvent.DayAny_WakeUp || _previousMajorActionSequence == EActionSequenceEvent.DayAny_GoToSleep || _previousMajorActionSequence == EActionSequenceEvent.Day0_GoToSleep);
            }
        }

        public EActionSequenceEvent PreviousMajorActionSequence { get => _previousMajorActionSequence; }

        public void ManagedPostInGameLoad()
        {
            //Invoke("Debug_EnterAssistant", 5.0f);
        }

        // tick for playing game 
        public void ManagedTick()
        {

        }

        // late update tick for playing game 
        public void ManagedLateTick()
        {

        }

        // late update tick for playing game 
        public void ManagedFixedTick()
        {

        }

        //Morgue stimulus and reactions
        public void OnStimulusReceived(EMorgueStimulus stimulus, GameObject rootGO = null)
        {
            if (MorgueManager.Instance.IsTutorialDay)
            {
                if (EMorgueStimulus.Operation_Completed == stimulus)
                {

                    if (_previousMajorActionSequence == EActionSequenceEvent.Day0_AssistantEnters)
                    {
                        _actionSequenceEventCounter++;
                        if (_actionSequenceEventCounter == 1)
                        {
                            DialogueManager.Instance.TryPlayDialogue(EDialogueEvent.Day0_StoreBody_Prompt);
                            MorgueManager.Instance.LowerHooksOnChain();

                            //MorgueManager.Instance.InvokeDayNightTransition();
                        }
                        else if (_actionSequenceEventCounter % 3 == 0)
                        {

                        }
                    }
                }
                else if (EMorgueStimulus.Store_BodyPart == stimulus)
                {
                    if (_previousMajorActionSequence == EActionSequenceEvent.Day0_AssistantEnters)
                    {
                        _actionSequenceEventCounter++;
                        if (_actionSequenceEventCounter % 3 == 0)
                        {
                            //MorgueManager.Instance.InvokeDayNightTransition();
                        }
                    }
                }
                else if (EMorgueStimulus.Body_FullAmputation == stimulus)
                {
                    if (_previousMajorActionSequence == EActionSequenceEvent.Day0_AssistantEnters)
                    {
                        MorgueManager.Instance.InvokeDayNightTransition();

                        if (MorgueManager.Instance.GetDayTimeline() == EDayTimeline.Evening_Start)
                        {
                            DialogueManager.Instance.TryPlayDialogue(EDialogueEvent.Day0_Optional_FinishStoringBodyParts_Prompt);
                        }
                    }
                }
                else if (EMorgueStimulus.Store_HooksComplete == stimulus)
                {
                    if (_previousMajorActionSequence == EActionSequenceEvent.Day0_AssistantEnters)
                    {
                        MorgueManager.Instance.InvokeDayNightTransition();

                        if (MorgueManager.Instance.GetDayTimeline() == EDayTimeline.Evening_Start)
                        {
                            DialogueManager.Instance.TryPlayDialogue(EDialogueEvent.Day0_Optional_FinishSawingBodyParts_Prompt);
                        }
                    }
                }
            }
        }

        public void SetPreviousActionSequence(EActionSequenceEvent newEvent)
        {
            if (_currentMajorActionSequences.Count > 0)
            {
                Debug.LogWarning("Setting the Action sequence event manually when currently there are more than 0");
            }
            bool changed = _previousMajorActionSequence != newEvent;
            _previousMajorActionSequence = newEvent;

            if (changed &&
                (_previousMajorActionSequence == EActionSequenceEvent.Day0_FinishWork ||
                 _previousMajorActionSequence == EActionSequenceEvent.DayAny_FinishWork) &&
                OperationManager.Instance.OperatingTable.TableInRoom)
            {
                TryPlayActionSequence(EActionSequenceEvent.Day0_TableExits);
            }
        }

        private void Debug_EnterAssistant()
        {
            TryPlayActionSequence(EActionSequenceEvent.Day0_AssistantEnters);
        }

        public void TryRegisterActionSequence(IActionSequence actionSeq)
        {
            if (_runtimeActionSequences.ContainsKey(actionSeq.RuntimeId) == false)
            {
                _runtimeActionSequences.Add(actionSeq.RuntimeId, actionSeq);
                if (actionSeq.ActionSequenceSettings.ActionSequenceEvent != EActionSequenceEvent.None)
                {
                    _eventActionSequences.Add(actionSeq.ActionSequenceSettings.ActionSequenceEvent, actionSeq);
                }
            }
            else
            {
                Debug.LogError("Duplicate attempt to Register " + (actionSeq as MonoBehaviour).name);
            }
        }
        public bool TryAssignEventRoutine(EActionSequenceEvent seqEvent, System.Func<IEnumerator> routineFunc)
        {
            if (_routineActionSequences.ContainsKey(seqEvent) == false)
            {
                _routineActionSequences.Add(seqEvent, routineFunc);
                return true;
            }

            Debug.LogError("Duplicate attempt to Register routine" + (routineFunc).Target);
            return false;
        }
        public System.Func<IEnumerator> TryGetRoutine(EActionSequenceEvent actionSequenceEvent)
        {
            if (_routineActionSequences.TryGetValue(actionSequenceEvent, out var routine) == false)
            {
                Debug.LogError("No routine found for " + actionSequenceEvent);
                return null;
            }
            return routine;
        }

        public void UnassignEventRoutine(EActionSequenceEvent seqEvent, System.Func<IEnumerator> routineFunc)
        {
            if (_routineActionSequences.TryGetValue(seqEvent, out var registeredRoutine) &&
                registeredRoutine == routineFunc)
            {
                _routineActionSequences.Remove(seqEvent);
            }
        }

        public void TryUnregisterActionSequence(IActionSequence actionSeq)
        {
            if (_runtimeActionSequences.ContainsKey(actionSeq.RuntimeId))
            {
                _runtimeActionSequences.Remove(actionSeq.RuntimeId);
                if (actionSeq.ActionSequenceSettings.ActionSequenceEvent != EActionSequenceEvent.None)
                {
                    _eventActionSequences.Remove(actionSeq.ActionSequenceSettings.ActionSequenceEvent);
                }
            }
            else
            {
                Debug.LogError("Duplicate attempt to Unregister " + (actionSeq as MonoBehaviour).name);
            }
        }

        public bool IsPlayingActionSequence(IActionSequence actionSeq)
        {
            return _currentMajorActionSequences.Contains(actionSeq);
        }

        public bool IsPlayingActionSequence(EActionSequenceEvent actionSequenceEvent)
        {
            if (!GameStateManager.Instance.IsPlayingFullGame)
            {
                return false;
            }

            IActionSequence actionSeq = null;
            if (_eventActionSequences.TryGetValue(actionSequenceEvent, out actionSeq))
            {
                return IsPlayingActionSequence(actionSeq);
            }

            return false;
        }

        public bool CanPlayActionSequence(EActionSequenceEvent seqEvent, IActionSequence actionSeq)
        {
            bool canPlay = true;

            bool isTutorialDay = MorgueManager.Instance.IsTutorialDay;

            //Day 0 
            if (seqEvent == EActionSequenceEvent.Day0_PickupSaw)
            {
                canPlay = _previousMajorActionSequence == EActionSequenceEvent.DayAny_WakeUp;
            }
            else if (seqEvent == EActionSequenceEvent.Day0_MeetReceptionist)
            {
                canPlay = _previousMajorActionSequence == EActionSequenceEvent.Day0_PickupSaw;
            }
            else if (seqEvent == EActionSequenceEvent.Day0_AssistantEnters)
            {
                canPlay = _previousMajorActionSequence == EActionSequenceEvent.Day0_MeetReceptionist || (!isTutorialDay);
            }
            else if (seqEvent == EActionSequenceEvent.Day0_FinishWork_Receptionist)
            {
                canPlay = _previousMajorActionSequence == EActionSequenceEvent.Day0_FinishWork;
            }
            else if (seqEvent == EActionSequenceEvent.DayAny_EndOfDayQuotaCheck)
            {
                canPlay = !isTutorialDay && MorgueManager.Instance.WorkdDoneForDay &&
                    _previousMajorActionSequence == EActionSequenceEvent.DayAny_FinishWork &&
                    _quotaCheckCompletedDay != MorgueManager.Instance.DayCount;
            }
            else if (seqEvent == EActionSequenceEvent.Chapter1_NightShiftReveal)
            {
                canPlay = ProgressManager.Instance.Chapter == EChapter.Chapter1;
            }
            else if ((seqEvent == EActionSequenceEvent.DayAny_GoToSleep || seqEvent == EActionSequenceEvent.DayAny_ChooseDeadline) && isTutorialDay)
            {
                canPlay = false;
            }
            else if (isTutorialDay == false)
            {
                //Day any
                if (seqEvent == EActionSequenceEvent.DayAny_GoToSleep)
                {
                    canPlay = MorgueManager.Instance.WorkdDoneForDay;
                }
                else if (seqEvent == EActionSequenceEvent.DayAny_ChooseDeadline)
                {
                    canPlay = !isTutorialDay && 
                    ContractsManager.Instance.IsDeadlineContractActive == false && 
                    ContractsManager.Instance.HasAvailableDeadlineContracts &&
                    MorgueManager.Instance.WorkdDoneForDay == false;
                }
            }
            //Day 1
            else if (seqEvent == EActionSequenceEvent.Day1_QuotaExplanation)
            {
                canPlay = MorgueManager.Instance.DayCount == 1 && (JustStartedDay);
            }

            return canPlay && !IsPlayingActionSequence(seqEvent) && GameStateManager.Instance.IsPlayingFullGame;
        }

        public bool TryPlayActionSequence(EActionSequenceEvent actionSeqEvent)
        {
            if (!GameStateManager.Instance.IsPlayingFullGame)
            {
                return false;
            }

            IActionSequence actionSeq = null;
            if (_eventActionSequences.TryGetValue(actionSeqEvent, out actionSeq))
            {
                if (CanPlayActionSequence(actionSeqEvent, actionSeq) &&
                    !_currentMajorActionSequences.Contains(actionSeq) && actionSeq.CanPlay())
                {
                    EActionSequenceEvent previousMajor = _previousMajorActionSequence;
                    EActionSequenceEvent previousAny = _previousAnyActionSequence;
                    int previousCounter = _actionSequenceEventCounter;

                    if (actionSeq.ActionSequenceSettings.IsCritical)
                    {
                        _previousMajorActionSequence = actionSeqEvent;

                        GameStateManager.Instance.OnPlayCriticalActionSequence();
                    }

                    _previousAnyActionSequence = actionSeqEvent;
                    _actionSequenceEventCounter = 0;

                    _currentMajorActionSequences.Add(actionSeq);

                    if (actionSeq.Play())
                    {
                        return true;
                    }

                    _currentMajorActionSequences.Remove(actionSeq);
                    _previousMajorActionSequence = previousMajor;
                    _previousAnyActionSequence = previousAny;
                    _actionSequenceEventCounter = previousCounter;
                    Debug.LogWarning("Failed to play action sequence " + actionSeqEvent, this);
                }
            }

            return false;
        }

        public bool TryPauseActionSequence(EActionSequenceEvent actionSeqEvent, EActionSequencePauseReason pauseReason)
        {
            if (pauseReason == EActionSequencePauseReason.None ||
                _actionSequencePauseDictionary.ContainsKey(pauseReason))
            {
                return false;
            }

            if (!_eventActionSequences.TryGetValue(actionSeqEvent, out IActionSequence actionSeq) ||
                !actionSeq.Pause())
            {
                return false;
            }

            _actionSequencePauseDictionary.Add(pauseReason, actionSeq);
            return true;
        }

        public bool TryUnpauseActionSequence(EActionSequencePauseReason pauseReason)
        {
            IActionSequence actionSeq = null;
            if (_actionSequencePauseDictionary.TryGetValue(pauseReason, out actionSeq))
            {
                if (actionSeq != null)
                {
                    _actionSequencePauseDictionary.Remove(pauseReason);
                    if (actionSeq.Play())
                    {
                        return true;
                    }

                    if (!_actionSequencePauseDictionary.TryAdd(pauseReason, actionSeq))
                    {
                        Debug.LogError("Could not restore the action sequence pause for " + pauseReason);
                    }
                }
            }

            return false;
        }

        public void OnActionSequenceCompleted(EActionSequenceEvent actionSeqEvent)
        {
            IActionSequence actionSeq = null;
            if (_eventActionSequences.TryGetValue(actionSeqEvent, out actionSeq))
            {
                if (_currentMajorActionSequences.Contains(actionSeq))
                {
                    _currentMajorActionSequences.Remove(actionSeq);
                    if (actionSeqEvent == EActionSequenceEvent.DayAny_EndOfDayQuotaCheck)
                    {
                        _quotaCheckCompletedDay = MorgueManager.Instance.DayCount;
                    }
                }
            }

            if (actionSeqEvent == EActionSequenceEvent.Day0_TableExits)
            {
                OperationManager.Instance.OperatingTable.TableInRoom = false;
            }
            if (actionSeqEvent == EActionSequenceEvent.Day0_AssistantEnters)
            {
                OperationManager.Instance.OperatingTable.TableInRoom = true;
            }
        }

        public void OnActionSequenceStopped(IActionSequence actionSeq)
        {
            _currentMajorActionSequences.Remove(actionSeq);
        }

        public bool CanPlayPostActionSequence(EActionSequenceEvent actionSequenceEvent)
        {
            bool canPlay = true;
            if (_previousAnyActionSequence == EActionSequenceEvent.Day0_TableExits ||
                _previousAnyActionSequence == EActionSequenceEvent.Day0_AssistantEnters ||
                _previousAnyActionSequence == EActionSequenceEvent.Day0_AssistantExits)
            {
                if (actionSequenceEvent == EActionSequenceEvent.Day0_OpenGate || actionSequenceEvent == EActionSequenceEvent.Day0_CloseGate)
                {
                    canPlay = MorgueManager.Instance.IsTutorialDay;
                }
            }

            return canPlay;
        }

        public bool IsActionSequencePausedForReason(EActionSequencePauseReason pauseReason)
        {
            IActionSequence actionSeq = null;
            if (_actionSequencePauseDictionary.TryGetValue(pauseReason, out actionSeq))
            {
                return true;
            }

            return false;
        }
    }

    [System.Serializable]
    public class ActionSequenceSettings
    {
        [SerializeField] private bool _isCritical;
        [SerializeField] private bool _lockPlay = true;
        [SerializeField] private EActionSequenceType _actionSequenceType;
        [SerializeField] private EActionSequencePriority _actionSequencePriority;
        [SerializeField] private EActionSequenceEvent _actionSequenceEvent;
        [Tooltip("Optional parent transform for the player holder on a new sequence start.")]
        [SerializeField] private Transform _playerSnapTarget;

        public Transform PlayerSnapTarget => _playerSnapTarget;

        public bool IsCritical
        {
            get => _isCritical;
        }

        public bool LockPlay
        {
            get => _lockPlay;
        }

        public EActionSequenceType ActionSequenceType
        {
            get { return _actionSequenceType; }
        }

        public EActionSequencePriority ActionSequencePriority
        {
            get { return _actionSequencePriority; }
        }

        public EActionSequenceEvent ActionSequenceEvent
        {
            get { return _actionSequenceEvent; }
        }
    }
}
