using _Scripts.Gameplay.Animate;
using _Scripts.Gameplay.Architecture.Managers;
using _Scripts.Org;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace _Scripts.Gameplay
{
    public class TrapDoor : MonoBehaviour, IInteractable
    {
        [SerializeField]
        private Animator _doorAnimator;

        private MorgueManager _morgueManager;
        private ActionSequenceManager _actionSequenceManager;

        private readonly Queue<TrapDoorCharacterAnimator> _actionQueue = new Queue<TrapDoorCharacterAnimator>();

        private int _baseAnimLayer_Index;

        private int _state_ClosedDefault_Hash;
        private int _state_UnlockDoorCeremony_Hash;
        private int _state_Rattle_01_Hash;
        private int _state_OpenInteract_Hash;
        private int _state_OpenLoop_Hash;
        private int _state_Close_Hash;
        private int _state_ClosedUnlocked_Hash;

        private int _param_Rattle_Hash;
        private int _param_UnlockDoor_Hash;
        private int _param_Interact_Hash;
        private int _param_EndInteract_Hash;
        private int _param_Unlocked_Hash;

        private bool _isRattling;
        private bool _isUnlocking;
        private bool _isInteracting;
        private bool _isEndingInteraction;
        private bool _isUnlocked;

        private Animator CurrentAnimator
        {
            get
            {
                if (!_doorAnimator)
                {
                    return null;
                }

                return _doorAnimator;
            }
        }

        public bool IsRattling
        {
            get { return _isRattling; }
            set { SetAnimatorBool(ref _isRattling, _param_Rattle_Hash, value); }
        }

        public bool IsUnlocking
        {
            get { return _isUnlocking; }
            set { SetAnimatorBool(ref _isUnlocking, _param_UnlockDoor_Hash, value); }
        }

        public bool IsInteracting
        {
            get { return _isInteracting; }
            set { SetAnimatorBool(ref _isInteracting, _param_Interact_Hash, value); }
        }

        public bool IsEndingInteraction
        {
            get { return _isEndingInteraction; }
            set { SetAnimatorBool(ref _isEndingInteraction, _param_EndInteract_Hash, value); }
        }

        public bool IsUnlocked
        {
            get { return _isUnlocked; }
            set { SetAnimatorBool(ref _isUnlocked, _param_Unlocked_Hash, value); }
        }

        public bool IsAnimatingClosed
        {
            get
            {
                return IsCurrentState(_state_ClosedDefault_Hash) ||
                    IsCurrentState(_state_ClosedUnlocked_Hash);
            }
        }

        public bool IsAnimatingUnlocking { get { return IsCurrentState(_state_UnlockDoorCeremony_Hash); } }
        public bool IsAnimatingRattle { get { return IsCurrentState(_state_Rattle_01_Hash); } }
        public bool IsAnimatingInteraction { get { return IsCurrentState(_state_OpenInteract_Hash); } }
        public bool IsAnimatingOpen { get { return IsCurrentState(_state_OpenLoop_Hash); } }
        public bool IsAnimatingClose { get { return IsCurrentState(_state_Close_Hash); } }

        public bool IsInteractable(IInteractor interactor = null)
        {
            if (_actionQueue.Count == 0 || !_morgueManager || !_actionSequenceManager)
            {
                return false;
            }

            return !_morgueManager.WorkTimeActive &&
                !_actionSequenceManager.IsPlayingActionSequence(EActionSequenceEvent.Day0_GoToSleep) &&
                !_actionSequenceManager.IsPlayingActionSequence(EActionSequenceEvent.DayAny_GoToSleep);
        }

        public bool OnInteract(IInteractor interactor = null)
        {
            if (!IsInteractable(interactor))
            {
                return false;
            }

            TrapDoorCharacterAnimator characterAnimator = _actionQueue.Dequeue();
            if (!characterAnimator)
            {
                Debug.LogWarning("Cannot interact with a destroyed trapdoor character animator.", this);
                return false;
            }

            return characterAnimator.OnInteract();
        }

        public bool RequestAction(TrapDoorCharacterAnimator characterAnimator)
        {
            if (!characterAnimator)
            {
                Debug.LogWarning("Cannot queue a trapdoor action without a character animator.", this);
                return false;
            }

            _actionQueue.Enqueue(characterAnimator);
            return true;
        }

        private void Awake()
        {
            _state_ClosedDefault_Hash = Animator.StringToHash("closed_default");
            _state_UnlockDoorCeremony_Hash = Animator.StringToHash("unlockDoor_ceremony");
            _state_Rattle_01_Hash = Animator.StringToHash("rattle_01");
            _state_OpenInteract_Hash = Animator.StringToHash("open_interact");
            _state_OpenLoop_Hash = Animator.StringToHash("open_loop");
            _state_Close_Hash = Animator.StringToHash("close");
            _state_ClosedUnlocked_Hash = Animator.StringToHash("closedUnlocked");

            _param_Rattle_Hash = Animator.StringToHash("Rattle?");
            _param_UnlockDoor_Hash = Animator.StringToHash("unlockDoor");
            _param_Interact_Hash = Animator.StringToHash("interact");
            _param_EndInteract_Hash = Animator.StringToHash("end_interact");
            _param_Unlocked_Hash = Animator.StringToHash("unlocked");
        }

        private void Start()
        {
            _morgueManager = MorgueManager.Instance;
            _actionSequenceManager = ActionSequenceManager.Instance;

            if (!_morgueManager || !_actionSequenceManager || !_doorAnimator)
            {
                Debug.LogError("Trapdoor requires a MorgueManager, ActionSequenceManager, and door Animator.", this);
            }
        }

        private void Update()
        {
            bool canUpdateAnimationState = ActionSequenceManager.Instance != null && ActionSequenceManager.Instance.HasCriticalActionSequence == false;

            if (canUpdateAnimationState)
            {
                //update animation state
                bool shouldRattle = IsInteractable();

                IsRattling = shouldRattle;
            }
        }

        private bool IsCurrentState(int stateHash)
        {
            if (!CurrentAnimator)
            {
                return false;
            }

            AnimatorStateInfo baseAnimatorStateInfo =
                CurrentAnimator.GetCurrentAnimatorStateInfo(_baseAnimLayer_Index);
            return baseAnimatorStateInfo.shortNameHash.Equals(stateHash);
        }

        private void SetAnimatorBool(ref bool currentState, int parameterHash, bool value)
        {
            currentState = value;
            if (!CurrentAnimator)
            {
                return;
            }

            CurrentAnimator.SetBool(parameterHash, value);
        }

        public IEnumerator TryUnlockDoor(bool force)
        {
            bool inStateToUnlock = IsCurrentState(_state_ClosedDefault_Hash);
            if (force || inStateToUnlock)
            {
                // Logic to unlock the door
                SetAnimatorBool(ref _isRattling, _param_Rattle_Hash, false);
                SetAnimatorBool(ref _isUnlocking, _param_UnlockDoor_Hash, true);

                //unlock ceremony with key
                while (!IsCurrentState(_state_UnlockDoorCeremony_Hash))
                {
                    yield return null;
                }

                SetAnimatorBool(ref _isUnlocked, _param_Unlocked_Hash, true);

                while (!IsCurrentState(_state_ClosedUnlocked_Hash))
                {
                    yield return null;
                }
            }

            ActionSequenceManager.Instance.TryUnpauseActionSequence(EActionSequencePauseReason.PlayerInteraction);

        }
        public IEnumerator TryOpenDoor(bool force)
        {
            bool inStateToOpen = IsCurrentState(_state_ClosedDefault_Hash) || IsCurrentState(_state_ClosedUnlocked_Hash);
            if (force || inStateToOpen)
            {
                // Logic to open the door
                SetAnimatorBool(ref _isInteracting, _param_Interact_Hash, true);
                
                while (!IsCurrentState(_state_OpenLoop_Hash))
                {
                    yield return null;
                }

                SetAnimatorBool(ref _isInteracting, _param_Interact_Hash, false);
            }   

            ActionSequenceManager.Instance.TryUnpauseActionSequence(EActionSequencePauseReason.PlayerInteraction);

        }
        public IEnumerator TryCloseDoor(bool force)
        {
            bool inStateToClose = IsCurrentState(_state_OpenLoop_Hash) || IsCurrentState(_state_OpenInteract_Hash);
            if (force || inStateToClose)
            {
                // Logic to close the door

                SetAnimatorBool(ref _isEndingInteraction, _param_EndInteract_Hash, true);

                while (!IsCurrentState(_state_ClosedUnlocked_Hash))
                {
                    yield return null;
                }

                SetAnimatorBool(ref _isEndingInteraction, _param_EndInteract_Hash, false);
            }
            ActionSequenceManager.Instance.TryUnpauseActionSequence(EActionSequencePauseReason.PlayerInteraction);
        }
    }
}
