using System.Collections;
using System.Collections.Generic;
using _Scripts._Game.Dialogue;
using _Scripts.Gameplay;
using _Scripts.Gameplay.Architecture.Managers;
using _Scripts.Gameplay.Player.Controller;
using UnityEngine;

namespace _Scripts.Gameplay.Animate
{
    public enum ETrapDoorInteraction
    {
        None,
        Reveal,
        Interact,
    }

    public class TrapDoorCharacterAnimator : BaseNPCAnimator
    {
        [SerializeField] private TrapDoor _trapDoor;

        [SerializeField] private GameObject _candleOnFloor;

        [SerializeField]
        private EDialogueEvent _revealDialogueEvent;

        private readonly Queue<ETrapDoorInteraction> _queuedInteractions = new Queue<ETrapDoorInteraction>();

        public Animator CurrentAnimator { get { return _animator; } }

        private bool _hasRevealed = false;

        public void QueueReveal()
        {
            if (!_trapDoor)
            {
                Debug.LogWarning("Cannot queue the trapdoor character reveal: no TrapDoor is assigned.", this);
                return;
            }

            if (_hasRevealed)
            {
                Debug.LogWarning("Cannot queue the trapdoor character reveal: already revealed.", this);
                return;
            }

            if (_trapDoor.RequestAction(this))
            {
                _queuedInteractions.Enqueue(ETrapDoorInteraction.Reveal);
            }
        }

        public bool OnInteract()
        {
            if (_queuedInteractions.Count == 0)
            {
                Debug.LogWarning("Cannot interact with the trapdoor character: no interaction is queued.", this);
                return false;
            }

            ETrapDoorInteraction interaction = _queuedInteractions.Dequeue();
            
            if (interaction == ETrapDoorInteraction.Reveal)
            {
                return OnRevealAction();
            }
            if (interaction == ETrapDoorInteraction.Interact)
            {
                OnInteractAction();
            }
            return true;
        }

        private bool OnRevealAction()
        {
            if (_hasRevealed)
            {
                return true;
            }

            if (!ActionSequenceManager.Instance ||
                !ActionSequenceManager.Instance.TryPlayActionSequence(EActionSequenceEvent.DayAny_TrapDoorCharacter_FirstReveal))
            {
                Debug.LogWarning("Cannot play the trapdoor character reveal action sequence.", this);
                return false;
            }

            return true;
        }

        public IEnumerator OnReveal_Event()
        {
            if (_revealDialogueEvent != EDialogueEvent.None)
            {
                DialogueManager.Instance.TryPlayDialogue(_revealDialogueEvent);

                while (DialogueManager.Instance.IsPlayingDialogue(_revealDialogueEvent))
                {       
                    yield return null;
                }                  
            }

            PlayerController pc = PlayerManager.Instance.CurrentPlayerController;

            StartCoroutine(pc.PlayerPickupItem(ECollectibleItem.Candle));

            Debug.Log("Player received candle");

            _hasRevealed = true;
            
            ActionSequenceManager.Instance.TryUnpauseActionSequence(EActionSequencePauseReason.PlayerInteraction);
        }
        
        private void OnInteractAction()
        {
            
        }

        public void ShowCandleOnFloor(bool set)
        {
            if (_candleOnFloor)
            {
                _candleOnFloor.SetActive(set);
            }
        }
    }
}
