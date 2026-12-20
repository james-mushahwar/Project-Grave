using _Scripts.Gameplay;
using System.Collections.Generic;
using UnityEngine;

namespace _Scripts.Gameplay.Animate
{
    public enum EAssistantInteraction
    {
        None,
        Interact,
    }

    public class AssistantCharacterAnimator : BaseNPCAnimator
    {
        [SerializeField] private AssistantDoor _assistantDoor;

        private readonly Queue<EAssistantInteraction> _queuedInteractions = new Queue<EAssistantInteraction>();

        public void QueueInteraction()
        {
            if (!_assistantDoor)
            {
                Debug.LogWarning("Cannot queue an assistant character interaction: no AssistantDoor is assigned.", this);
                return;
            }

            if (_assistantDoor.RequestAction(this))
            {
                _queuedInteractions.Enqueue(EAssistantInteraction.Interact);
            }
        }

        public bool OnInteract()
        {
            if (_queuedInteractions.Count == 0)
            {
                Debug.LogWarning("Cannot interact with the assistant character: no interaction is queued.", this);
                return false;
            }

            _queuedInteractions.Dequeue();
            return true;
        }
    }
}
