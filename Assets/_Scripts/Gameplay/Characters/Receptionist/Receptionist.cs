using _Scripts.Gameplay.Architecture.Managers;
using _Scripts.Gameplay.General.Identification;
using _Scripts.Gameplay.General.Morgue;
using _Scripts.Org;
using UnityEngine;

namespace _Scripts.Gameplay.Characters.Receptionist {

    public class Receptionist : MorgueActor, IInteractable
    {
        [SerializeField]
        private GameObject _receptionChair;

        public bool IsInteractable(IInteractor interactor = null)
        {
            ActionSequenceManager actionSequenceManager = ActionSequenceManager.Instance;

            if (actionSequenceManager.CanPlayActionSequence(EActionSequenceEvent.Day0_MeetReceptionist, null))
            {
                return true;
            }

            if (actionSequenceManager.CanPlayActionSequence(EActionSequenceEvent.Day0_FinishWork_Receptionist, null))
            {
                return true;
            }

            if (actionSequenceManager.CanPlayActionSequence(EActionSequenceEvent.DayAny_EndOfDayQuotaCheck, null))
            {
                return true;
            }

            return actionSequenceManager.CanPlayActionSequence(EActionSequenceEvent.DayAny_ChooseDeadline, null);
        }

        public bool OnInteract(IInteractor interactor = null)
        {
            ActionSequenceManager actionSequenceManager = ActionSequenceManager.Instance;

            if (actionSequenceManager.TryPlayActionSequence(EActionSequenceEvent.Day0_MeetReceptionist))
            {
                return true;
            }

            if (actionSequenceManager.TryPlayActionSequence(EActionSequenceEvent.Day0_FinishWork_Receptionist))
            {
                return true;
            }

            if (actionSequenceManager.TryPlayActionSequence(EActionSequenceEvent.DayAny_EndOfDayQuotaCheck))
            {
                return true;
            }

            return actionSequenceManager.TryPlayActionSequence(EActionSequenceEvent.DayAny_ChooseDeadline);
        }

        public override void EnterHouseThroughChute()
        {
        }

        public override void Setup()
        {
            RuntimeID = GetComponent<RuntimeID>();
        }

        public override void Tick()
        {
        }

        public override void ToggleCollision(bool set)
        {
        }

        public override void ToggleProne(bool set)
        {
        }

        public void ToggleHidden(bool hide, bool includeChair)
        {
            gameObject.SetActive(!hide);
            if (includeChair)
            {
                _receptionChair.SetActive(!hide);
            }
        }
    }

}
