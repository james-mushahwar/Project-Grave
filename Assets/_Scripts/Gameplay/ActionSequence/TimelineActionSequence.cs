using System.Collections.Generic;
using _Scripts._Game.Dialogue;
using _Scripts._Game.Sequencer;
using _Scripts._Game.Sequencer.Dialogue;
using _Scripts.Gameplay.Animate.JitterAnimation;
using _Scripts.Gameplay.Architecture.Managers;
using _Scripts.Gameplay.General.Identification;
using _Scripts.Gameplay.General.Morgue.Bodies;
using _Scripts.Gameplay.General.Morgue.Operation.Tools;
using _Scripts.Org;
using Cinemachine;
using UnityEngine;
using UnityEngine.Animations.Rigging;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace _Scripts.Gameplay.ActionSequence {

    [RequireComponent(typeof(RuntimeID))]
    public class TimelineActionSequence : MonoBehaviour, IActionSequence
    {
        [Header("Start options")] 
        [SerializeField]
        private CinemachineVirtualCamera _startTimelineCamera;

        [SerializeField] private ActionSequenceSettings _actionSequenceSettings;
        [SerializeField] private PlayableDirector _playableDirector;
        [SerializeField] private RuntimeID _runtimeId;

        //[Header("Optional")] [SerializeField] private EDialogueType _dialogueType;

        [Header("Post action sequence")]
        [SerializeField]
        private EActionSequenceEvent _onFinishedActionSequence;
        [SerializeField]
        private float _onFinishedActionSequenceInvokeDelay;

        private bool _isPlaying;
        private bool _isPaused;

        private void Start()
        {
            //_playableDirector.stopped += OnCompleted();
        }

        public bool Play()
        {
            if (CanPlay())
            {
                if (_playableDirector == null || _playableDirector.playableAsset == null)
                {
                    Debug.LogError("Cannot start action sequence: the playable director or timeline is missing.", this);
                    return false;
                }

                if (!_isPaused)
                {
                    ActionSequenceManager.Instance.TrySnapPlayerOnSequenceStart(_actionSequenceSettings);
                }

                _playableDirector.Play();
                _isPaused = false;
                return true;
            }

            return false;
        }

        public bool Stop()
        {
            if (_isPlaying)
            {
                _playableDirector.Stop();
                return true;
            }

            return false;
        }

        public bool Pause()
        {
            if (_isPlaying)
            {
                _isPaused = true;
                _playableDirector.Pause();
                return true;
            }

            return false;
        }

        public bool IsPlaying()
        {
            return _isPlaying;
        }

        public bool CanPlay()
        {
            return _isPlaying == false || _isPaused == true;
        }

        public ActionSequenceSettings ActionSequenceSettings
        {
            get { return _actionSequenceSettings; }
        }

        public RuntimeID RuntimeId
        {
            get { return _runtimeId; }
        }

        public void OnStarted()
        {
            _isPlaying = true;

            if (_startTimelineCamera)
            {
                _startTimelineCamera.enabled = true;
            }
        }

        public void OnPaused()
        {
            _isPlaying = false;
        }

        public void OnCompleted()
        {
            _isPlaying = false;

            if (_startTimelineCamera)
            {
                _startTimelineCamera.enabled = false;
            }

            ActionSequenceManager.Instance.OnActionSequenceCompleted(_actionSequenceSettings.ActionSequenceEvent);

            if (_onFinishedActionSequence != EActionSequenceEvent.None)
            {
                if (ActionSequenceManager.Instance.CanPlayPostActionSequence(_onFinishedActionSequence))
                {
                    Invoke("InvokeFinishedActionSequence", _onFinishedActionSequenceInvokeDelay);
                }
            }
        }

        private void InvokeFinishedActionSequence()
        {
            ActionSequenceManager.Instance.TryPlayActionSequence(_onFinishedActionSequence);
        }

        void OnEnable()
        {
            ActionSequenceManager.Instance.TryRegisterActionSequence(this);
            
            _playableDirector.played += OnPlayableDirectorPlayed;
            _playableDirector.stopped += OnPlayableDirectorStopped;
        }

        void OnDisable()
        {
            ActionSequenceManager.Instance?.TryUnregisterActionSequence(this);

            _playableDirector.played -= OnPlayableDirectorPlayed;
            _playableDirector.stopped -= OnPlayableDirectorStopped;
        }

        void OnPlayableDirectorPlayed(PlayableDirector aDirector)
        {
            OnStarted();
        }

        void OnPlayableDirectorStopped(PlayableDirector aDirector)
        {
            OnCompleted();
        }

        public void StartTimelineActionSequence_Event()
        {
            if (_startTimelineCamera)
            {
                _startTimelineCamera.enabled = true;
            }
        }

        public void EndTimelineActionSequence_Event()
        {
            if (_startTimelineCamera)
            {
                _startTimelineCamera.enabled = false;
            }
        }

        // Scene specific actions and functions -- for cross scene comms.
        public void Player_ExamineSaw_Pickup_Event()
        {
            PlayerManager.Instance.CurrentPlayerController.Event_ExamineTool_Pickup();
        }

        public void Player_ExamineSaw_Equip_Event(MorgueToolActor tool)
        {
            PlayerManager.Instance.CurrentPlayerController.Event_TryEquipTool(tool);
        }

        public void Player_ExamineSaw_Unequip_Event()
        {
            PlayerManager.Instance.CurrentPlayerController.Event_TryUnequipTool();
        }

        //Receptionist
        public void Receptionist_TurnToPlayer_Event()
        {
            CharacterAnimation anim = new CharacterAnimation(EMorgueCharacter.Receptionist, EMorgueCharacterAnimationType.Speech_1, true);

            AnimationManager.Instance.AnimateCharacter(anim);
        }

        public void Receptionist_TurnFromPlayer_Event()
        {
            CharacterAnimation anim = new CharacterAnimation(EMorgueCharacter.Receptionist, EMorgueCharacterAnimationType.None, true);

            AnimationManager.Instance.AnimateCharacter(anim);
        }

        
        //Asistant
        public void Assistant_EnterWithBody_Event()
        {
            if (MorgueManager.Instance.SpawnBodyCororutine == null)
            {
                MorgueManager.Instance.SpawnBodyOnTable();
            }
        }

        //Dialogue events
        public void Dialogue_StartSequenceable_Event(bool pause = false)
        {
            Sequenceable seq = GetComponent<Sequenceable>();
            Dialogue_StartSequenceable_Event(seq, pause);
        }


        public void Dialogue_StartSequenceable_Event(Sequenceable seq, bool pause = false)
        {
            if (seq == null)
            {
                Debug.LogError("Cannot start dialogue: no Sequenceable is attached to " + name, this);
                return;
            }

            if (pause && (!(seq is SequenceableGroup group) || group.OnFinishedPauseReason != EActionSequencePauseReason.Dialogue))
            {
                Debug.LogError("Cannot pause for dialogue: the Sequenceable must be a group configured to resume dialogue.", this);
                return;
            }

            if (!SequencerManager.Instance.TryRegisterSequence(seq, new SequenceSettings()))
            {
                Debug.LogError("Cannot start dialogue: the Sequenceable is already registered on " + name, this);
                return;
            }

            DialogueManager.Instance.StopActiveDialogue();

            if (pause)
            {
                if (!ActionSequenceManager.Instance.TryPauseActionSequence(ActionSequenceSettings.ActionSequenceEvent, EActionSequencePauseReason.Dialogue))
                {
                    Debug.LogError("Cannot pause the action sequence for dialogue on " + name, this);
                    SequencerManager.Instance.TryUnregisterSequence(seq, null);
                    return;
                }
            }
        }

        public void DIalogue_SawBodyPrompt_Event()
        {
            if (MorgueManager.Instance.IsTutorialDay)
            {
                DialogueManager.Instance.TryPlayDialogue(EDialogueEvent.Day0_SawBody_Prompt);
            }
        }

#region Deadline Events
        public void DayAny_ChooseDeadline_Intro_Event()
        {
            if (!ActionSequenceManager.Instance.TryPauseActionSequence(EActionSequenceEvent.DayAny_ChooseDeadline, EActionSequencePauseReason.Dialogue))
            {
                Debug.LogError("Cannot pause the action sequence for banking on " + name, this);
                return;
            }

            if (!ActionSequenceManager.Instance.TryPlayActionSequence(EActionSequenceEvent.DayAny_ChooseDeadline_Intro))
            {
                Debug.LogError("Cannot start the Choose Deadline Intro sequence on " + name, this);
            }
        }

        public void DayAny_ChooseDeadline_ShowChoices_Event()
        {
            if (!ActionSequenceManager.Instance.TryPauseActionSequence(EActionSequenceEvent.DayAny_ChooseDeadline, EActionSequencePauseReason.PlayerChoice))
            {
                Debug.LogError("Cannot pause the action sequence for player choice on " + name, this);
                return;
            }

            if (!ActionSequenceManager.Instance.TryPlayActionSequence(EActionSequenceEvent.DayAny_ChooseDeadline_ShowChoices))
            {
                Debug.LogError("Cannot start the Choose Deadline Show Choices sequence on " + name, this);
            }
        }

        public void DayAny_ChooseDeadline_Summary_Event()
        {
            if (!ActionSequenceManager.Instance.TryPauseActionSequence(EActionSequenceEvent.DayAny_ChooseDeadline, EActionSequencePauseReason.Dialogue))
            {
                Debug.LogError("Cannot pause the action sequence for banking on " + name, this);
                return;
            }

            if (!ActionSequenceManager.Instance.TryPlayActionSequence(EActionSequenceEvent.DayAny_ChooseDeadline_Summary))
            {
                Debug.LogError("Cannot start the Choose Deadline Summary sequence on " + name, this);
            }
        }
#endregion

        //Day any/loop events
        public void DayAny_EndOfWorkingDayBanking_Event()
        {
            if (!ActionSequenceManager.Instance.TryPauseActionSequence(ActionSequenceSettings.ActionSequenceEvent, EActionSequencePauseReason.Banking))
            {
                Debug.LogError("Cannot pause the action sequence for banking on " + name, this);
                return;
            }

            if (!ActionSequenceManager.Instance.TryPlayActionSequence(EActionSequenceEvent.DayAny_EndOfWorkingDay_Banking))
            {
                 Debug.LogError("Cannot start the banking sequence on " + name, this);
                 ActionSequenceManager.Instance.TryUnpauseActionSequence(EActionSequencePauseReason.Banking);
            }
        }

        public void DayAny_EndOfWorkingDay_DailyBalanceCheck_Event()
        {
            return; // Skip the rest of the method for now
            if (!ActionSequenceManager.Instance.TryPauseActionSequence(ActionSequenceSettings.ActionSequenceEvent, EActionSequencePauseReason.Dialogue))
            {
                Debug.LogError("Cannot pause the action sequence for banking on " + name, this);
                return;
            }

            if (!ActionSequenceManager.Instance.TryPlayActionSequence(EActionSequenceEvent.DayAny_EndOfWorkingDay_DailyQuota))
            {
                Debug.LogError("Cannot start the banking sequence on " + name, this);
                ActionSequenceManager.Instance.TryUnpauseActionSequence(EActionSequencePauseReason.Dialogue);
            }
        }

        public void DayAny_EndOfWorkingDay_DeadlineBalanceCheck_Event()
        {
            if (!ActionSequenceManager.Instance.TryPauseActionSequence(ActionSequenceSettings.ActionSequenceEvent, EActionSequencePauseReason.Dialogue))
            {
                Debug.LogError("Cannot pause the action sequence for banking on " + name, this);
                return;
            }

            if (!ActionSequenceManager.Instance.TryPlayActionSequence(EActionSequenceEvent.DayAny_EndOfWorkingDay_DeadlineQuota))
            {
                Debug.LogError("Cannot start the banking sequence on " + name, this);
                ActionSequenceManager.Instance.TryUnpauseActionSequence(EActionSequencePauseReason.Dialogue);
            }
        }

        #region Trap Door Events
        public void TrapDoor_Unlock_Event()
        {
            if (!ActionSequenceManager.Instance.TryPauseActionSequence(ActionSequenceSettings.ActionSequenceEvent, EActionSequencePauseReason.PlayerInteraction))
            {
                Debug.LogError("Cannot pause the action sequence for trap door reveal on " + name, this);
                return;
            }

            if (!ActionSequenceManager.Instance.TryPlayActionSequence(EActionSequenceEvent.DayAny_TrapDoor_Unlock))
            {
                Debug.LogError("Cannot start the trap door unlock sequence on " + name, this);
                ActionSequenceManager.Instance.TryUnpauseActionSequence(EActionSequencePauseReason.PlayerInteraction);
            }
        }
        public void TrapDoor_Open_Event()
        {
            if (!ActionSequenceManager.Instance.TryPauseActionSequence(ActionSequenceSettings.ActionSequenceEvent, EActionSequencePauseReason.PlayerInteraction))
            {
                Debug.LogError("Cannot pause the action sequence for trap door open on " + name, this);
                return;
            }

            if (!ActionSequenceManager.Instance.TryPlayActionSequence(EActionSequenceEvent.DayAny_TrapDoor_Open))
            {
                Debug.LogError("Cannot start the trap door open sequence on " + name, this);
                ActionSequenceManager.Instance.TryUnpauseActionSequence(EActionSequencePauseReason.PlayerInteraction);
            }
        }
        public void TrapDoor_Close_Event()
        {
            if (!ActionSequenceManager.Instance.TryPauseActionSequence(ActionSequenceSettings.ActionSequenceEvent, EActionSequencePauseReason.PlayerInteraction))
            {
                Debug.LogError("Cannot pause the action sequence for trap door close on " + name, this);
                return;
            }

            if (!ActionSequenceManager.Instance.TryPlayActionSequence(EActionSequenceEvent.DayAny_TrapDoor_Close))
            {
                Debug.LogError("Cannot start the trap door close sequence on " + name, this);
                ActionSequenceManager.Instance.TryUnpauseActionSequence(EActionSequencePauseReason.PlayerInteraction);
            }
        }
        public void TrapDoorCharacter_Reveal_Event()
        {
            if (!ActionSequenceManager.Instance.TryPauseActionSequence(ActionSequenceSettings.ActionSequenceEvent, EActionSequencePauseReason.PlayerInteraction))
            {
                Debug.LogError("Cannot pause the action sequence for trap door character first reveal on " + name, this);
                return;
            }

            if (!ActionSequenceManager.Instance.TryPlayActionSequence(EActionSequenceEvent.DayAny_TrapDoorCharacter_Reveal))
            {
                Debug.LogError("Cannot start the trap door character reveal sequence on " + name, this);
                ActionSequenceManager.Instance.TryUnpauseActionSequence(EActionSequencePauseReason.PlayerInteraction);
            }
        }
        #endregion

        #region Chapter 1 Events
        public static void CompletedDeadlines_Event()
        {
            if (ProgressManager.Instance == null || ProgressManager.Instance.Chapter != EChapter.Chapter1)
                return;

            if (!ActionSequenceManager.Instance.TryPlayActionSequence(EActionSequenceEvent.Chapter1_AllDeadlinesFinished))
            {
                Debug.LogWarning("Cannot start the Chapter 1 completed deadlines sequence");
            }
        }

        public void Chapter1_CompletedDeadlines_Event()
        {
            if (!ActionSequenceManager.Instance.TryPauseActionSequence(ActionSequenceSettings.ActionSequenceEvent, EActionSequencePauseReason.Dialogue))
            {
                Debug.LogError("Cannot pause the Chapter 1 all deadlines finished sequence for the event");
                return;
            }

            if (!ActionSequenceManager.Instance.TryPlayActionSequence(EActionSequenceEvent.Chapter1_AllDeadlinesFinished_Summary))
            {
                Debug.LogError("Cannot start the Chapter 1 all deadlines finished summary sequence");
                ActionSequenceManager.Instance.TryUnpauseActionSequence(EActionSequencePauseReason.Dialogue);
            }
        }
        #endregion

        public void Player_Drowsy_Event()
        {
            PlayerManager.Instance.CurrentPlayerController.TriggerDrowsy();
        }

        //Jitter
        public void Jitter_SetJitterBehaviour_Standard(GameObject go)
        {
            if (go == null)
            {
                return;
            }

            JitterBehaviour jitter = go.GetComponent<JitterBehaviour>();

            if (jitter)
            {
                jitter.SetJitter(EJitteryType.Standard);
            }
        }
        public void Jitter_SetJitterBehaviour_Interest(GameObject go)
        {
            if (go == null)
            {
                return;
            }

            JitterBehaviour jitter = go.GetComponent<JitterBehaviour>();

            if (jitter)
            {
                jitter.SetJitter(EJitteryType.ItemOfInterest);
            }
        }
        public void Jitter_SetJitterBehaviour_Focus(GameObject go)
        {
            if (go == null)
            {
                return;
            }

            JitterBehaviour jitter = go.GetComponent<JitterBehaviour>();

            if (jitter)
            {
                jitter.SetJitter(EJitteryType.Focus);
            }
        }

        //Operation
        public void Operation_BodyPartJitter_Head_Standard() { }
        public void Operation_BodyPartJitter_Head_Interest() { }
        public void Operation_BodyPartJitter_Head_Focus() { }

        public void Operation_BodyPartJitter_Torso_Standard() { }
        public void Operation_BodyPartJitter_Torso_Interest() { }
        public void Operation_BodyPartJitter_Torso_Focus() { }

        public void Operation_BodyPartJitter_RArm_Standard() 
        {
            BodyMorgueActor body = OperationManager.Instance.BodyOnTable;

            if (body)
            {
                body.SetBodPartJitter(EMorgueBodyPart.RArm, EJitteryType.Standard);
            }
        }
        public void Operation_BodyPartJitter_RArm_Interest()
        {
            BodyMorgueActor body = OperationManager.Instance.BodyOnTable;

            if (body)
            {
                body.SetBodPartJitter(EMorgueBodyPart.RArm, EJitteryType.ItemOfInterest);
            }
        }
        public void Operation_BodyPartJitter_RArm_Focus()
        {
            BodyMorgueActor body = OperationManager.Instance.BodyOnTable;

            if (body)
            {
                body.SetBodPartJitter(EMorgueBodyPart.RArm, EJitteryType.Focus);
            }
        }

        public void Operation_BodyPartJitter_LArm(EJitteryType jitterType) { }
        public void Operation_BodyPartJitter_LLeg(EJitteryType jitterType) { }
        public void Operation_BodyPartJitter_RLeg(EJitteryType jitterType) { }
    }

}
