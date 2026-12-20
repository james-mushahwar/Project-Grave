using _Scripts.Gameplay.Animate;
using _Scripts.Org;
using System.Collections.Generic;
using UnityEngine;

namespace _Scripts.Gameplay
{
    public class AssistantDoor : MonoBehaviour, IInteractable
    {
        private readonly Queue<AssistantCharacterAnimator> _actionQueue = new Queue<AssistantCharacterAnimator>();

        public bool IsInteractable(IInteractor interactor = null)
        {
            return false;
        }

        public bool OnInteract(IInteractor interactor = null)
        {
            return false;
        }

        public bool RequestAction(AssistantCharacterAnimator characterAnimator)
        {
            if (!characterAnimator)
            {
                Debug.LogWarning("Cannot queue an assistant door action without an assistant character animator.", this);
                return false;
            }

            _actionQueue.Enqueue(characterAnimator);
            return true;
        }
    }
}
