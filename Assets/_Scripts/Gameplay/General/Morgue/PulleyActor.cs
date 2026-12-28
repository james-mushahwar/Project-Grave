using _Scripts.Gameplay.ActionSequence;
using _Scripts.Gameplay.Animate.Player;
using _Scripts.Gameplay.Animate.Rig;
using _Scripts.Gameplay.Architecture.Managers;
using _Scripts.Gameplay.Player.Controller;
using _Scripts.Org;
using System.Collections;
using UnityEngine;

namespace _Scripts.Gameplay.General.Morgue{

    public class PulleyActor : MonoBehaviour, ISelect, IInteractable
    {

        #region Blocks
        [Header("Interaction blocks")]
        [SerializeField]
        private OperatingTable _operatingTable;
        [SerializeField]
        private RoutineActionSequence _pulleySequence;
        #endregion

        #region Animations
        [SerializeField] private Animation _pulleyAnimation;

        [SerializeField] private EMorgueAnimType _triggerAnimType;

        [SerializeField]
        private Transform _handleTransfrom;
        #endregion

        private PlayerCharacterAnimator _activeAnimator;
        private bool _sequenceConfigured;

        private void OnEnable()
        {
            if (_pulleySequence == null ||
                _pulleySequence.ActionSequenceSettings == null ||
                _pulleySequence.ActionSequenceSettings.ActionSequenceEvent != EActionSequenceEvent.DayAny_UsePulley ||
                !_pulleySequence.ActionSequenceSettings.LockPlay ||
                _pulleySequence.ActionSequenceSettings.IsCritical)
            {
                Debug.LogError("Pulley requires a non-critical, locking pulley action sequence.", this);
                return;
            }

            if (ActionSequenceManager.Instance.TryAssignEventRoutine(EActionSequenceEvent.DayAny_UsePulley, OnInteractRoutine))
            {
                _pulleySequence.Stopped += OnPulleySequenceStopped;
                _sequenceConfigured = true;
            }
        }

        private void OnDisable()
        {
            if (_sequenceConfigured)
            {
                _pulleySequence.Stop();
                _pulleySequence.Stopped -= OnPulleySequenceStopped;
                ActionSequenceManager.Instance?.UnassignEventRoutine(EActionSequenceEvent.DayAny_UsePulley, OnInteractRoutine);
                _sequenceConfigured = false;
            }
        }

        public void OnDeselected()
        {
            transform.localScale = Vector3.one;
        }

        public void OnSelected()
        {
            transform.localScale = Vector3.one * 1.05f;
        }

        public bool IsInteractable(IInteractor interactor = null)
        {
            if (!_sequenceConfigured || _pulleySequence.IsPlaying() || _pulleyAnimation == null || _pulleyAnimation.isPlaying)
            {
                return false;
            }

            if (ContractsManager.Instance.PlayerChosenContract == null)
            {
                return false;
            }

            if (OperationManager.Instance.OperatingTable.TableInRoom == false)
            {
                return false;
            }

            if (MorgueManager.Instance.SpawnBodyCororutine != null)
            {
                return false;
            }

            //if (_operatingTable != null)
            //{
            //    if (_operatingTable.IsFull())
            //    {
            //        return false;
            //    }
            //}

            //Animation anim = AnimationManager.Instance.GetMorgueAnimTypeAnimation(_triggerAnimType);
            //if (anim == null)
            //{
            //    return false;
            //}

            //if (anim.isPlaying)
            //{
            //    return false;
            //}

            return true;
        }

        public bool OnInteract(IInteractor interactor = null)
        {
            if (IsInteractable() == false) return false;

            PlayerController pc = PlayerManager.Instance.CurrentPlayerController;
            if (pc == null || pc.PlayerCharacterAnimator == null || _handleTransfrom == null ||
                pc.PlayerCharacterAnimator.GetRigTargetTransform(ERigBehaviourType.Player_PulleyHandle) == null)
            {
                Debug.LogError("Cannot use pulley: the player, pulley rig target, or handle is missing.", this);
                return false;
            }

            return ActionSequenceManager.Instance.TryPlayActionSequence(_pulleySequence.ActionSequenceSettings.ActionSequenceEvent);
        }

        private IEnumerator OnInteractRoutine()
        {
            PlayerController pc = PlayerManager.Instance.CurrentPlayerController;
            pc.ClearInput();
            PlayerCharacterAnimator pcAnimator = _activeAnimator = pc.PlayerCharacterAnimator;
            pcAnimator.SetRigTargetTransform(ERigBehaviourType.Player_PulleyHandle, _handleTransfrom);

            bool rigBlendFinished = false;

            if (!pcAnimator.TriggerRigTransition(ERigBehaviourType.Player_PulleyHandle, onComplete: () =>
            {
                rigBlendFinished = true;
            }, 1.0f, 2.5f))
            {
                DetachRigTarget();
                _activeAnimator = null;
                yield break;
            }

            yield return new WaitUntil(() => rigBlendFinished);

            float animationDuration = 0f;
            if (_pulleyAnimation != null)
            {
                _pulleyAnimation.Play();
                if (_pulleyAnimation.clip != null)
                {
                    animationDuration = _pulleyAnimation.clip.length;
                }
            }

            if (!MorgueManager.Instance.WorkdDoneForDay ||
                (MorgueManager.Instance.IsNightShift && MorgueManager.Instance.WorkTimeActive))
            {
                MorgueManager.Instance.SpawnBodySequenceCommand(false, true);
            }

            if (animationDuration > 0f)
            {
                yield return new WaitForSeconds(animationDuration);
            }

            rigBlendFinished = false;
            if (pcAnimator != null && pcAnimator.TriggerRigTransition(ERigBehaviourType.Player_PulleyHandle,
                    () => rigBlendFinished = true, 0.0f, 1.0f))
            {
                DetachRigTarget();
                yield return new WaitUntil(() => rigBlendFinished);
            }
            else
            {
                DetachRigTarget();
            }
            _activeAnimator = null;
        }

        private void OnPulleySequenceStopped()
        {
            if (_activeAnimator != null)
            {
                DetachRigTarget();
                _activeAnimator.TriggerRigTransition(ERigBehaviourType.Player_PulleyHandle, null, 0.0f, 1.0f);
                _activeAnimator = null;
            }
        }

        private void DetachRigTarget()
        {
            Transform target = _activeAnimator != null
                ? _activeAnimator.GetRigTargetTransform(ERigBehaviourType.Player_PulleyHandle)
                : null;
            if (target != null)
            {
                target.SetParent(null);
            }
        }
    }

}
