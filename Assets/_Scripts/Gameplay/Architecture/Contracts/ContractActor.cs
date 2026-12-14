using _Scripts.Gameplay.Animate.Rig;
using _Scripts.Gameplay.Architecture.Managers;
using _Scripts.Gameplay.Player.Controller;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;


namespace _Scripts.Gameplay.Architecture.Contracts {

    public abstract class ContractActor : MonoBehaviour, IContractDisplay, IManaged
    {
        public bool CanTick { get => throw new System.NotImplementedException(); set => throw new System.NotImplementedException(); }

        private MorgueContract _morgueContract;
        [SerializeField]
        private Transform _pointTransform;

        [SerializeField]
        private ERigBehaviourType _rigType = ERigBehaviourType.None;

        // Assigned by ContractsManager from the page's slot index
        public ERigBehaviourType RigType
        {
            get => _rigType;
            set => _rigType = value;
        }

        // Parents the player's IK control to this contract's point transform, zeroed, so it can be pointed at
        protected void MoveRigTargetToPoint()
        {
            if (_rigType == ERigBehaviourType.None || _pointTransform == null || PlayerManager.Instance == null)
            {
                return;
            }

            PlayerController pc = PlayerManager.Instance.CurrentPlayerController;
            if (pc != null && pc.PlayerCharacterAnimator != null)
            {
                pc.PlayerCharacterAnimator.MoveRigTargetTransform(_rigType, _pointTransform);
            }
        }

        public MorgueContract Contract
        {
            get => _morgueContract;
            protected set => _morgueContract = value;
        }

        public Transform GetPointTransform
        {
            get => _pointTransform;
        }

        public abstract void Disable();


        public abstract void DisplayContract(MorgueContract contract);

        public virtual void DisplayDeadlineContract(ScriptableDeadlineContract contract) { }

        public abstract void Enable();

        public abstract void Setup();

        public abstract void ManagedTick();

        public abstract void HideContract();

        public abstract void RemoveContract();

        public abstract void OnContractCompleted();

        public abstract void OnContractFailed();

        public abstract void OnContractSelected();

        public abstract void OnContractUnselected();
    }

}
