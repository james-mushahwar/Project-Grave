using System.Collections;
using System.Collections.Generic;
using _Scripts.Gameplay.Architecture.Managers;
using _Scripts.Gameplay.General.Morgue.Operation.Tools;
using _Scripts.Gameplay.General.Morgue.Storage;
using _Scripts.Org;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _Scripts.Gameplay.Player.Controller{
    
    public class PlayerStorage : MonoBehaviour, IMorgueTickable
    {
        [SerializeField]
        private bool _leftHanded = false;
        [SerializeField]
        private PlayerHands _hands;
        //[SerializeField] 
        //private PlayerHands _operatingHands;
        [SerializeField]
        private Transform _operatingHandsRoot;

        [SerializeField] private float _operatingHandsRootOffset;

        [SerializeField] private List<CoatStorage> _coatStorages;

        private List<IStorage> _pockets = new List<IStorage>();

        void Start()
        {
            if (GameStateManager.Instance.IsPlayingFullGame == false)
            {
                if (GetToolOfType(EOperationType.Dismember) == null)
                {
                    OperationDismemberMorgueTool startSaw = OperationManager.Instance.StarterSaw;

                    if (startSaw != null)
                    {
                        PlayerManager.Instance.CurrentPlayerController.Event_TryEquipTool(startSaw);
                        PlayerManager.Instance.CurrentPlayerController.Event_TryUnequipTool();

                    }
                }
            }
        }

        public FStorageSlot GetPrimaryHand(EPlayerControllerState forceState = EPlayerControllerState.NONE)
        {
            PlayerController pc = PlayerManager.Instance.CurrentPlayerController;

            if (pc == null)
            {
                return null;
            }

            EPlayerControllerState playerState = forceState != EPlayerControllerState.NONE ? forceState : pc.PlayerControllerState;

            bool isOperating = OperationManager.Instance.IsInAnyOperatingMode();

            //if (isOperating)
            //{
            //    return (_leftHanded ? _operatingHands.LHand : _operatingHands.RHand);
            //}
            //else
            {
                return (_leftHanded ? _hands.LHand : _hands.RHand);
            }
        }
        public FStorageSlot GetSecondaryHand(EPlayerControllerState forceState = EPlayerControllerState.NONE)
        {
            PlayerController pc = PlayerManager.Instance.CurrentPlayerController;

            if (pc == null)
            {
                return null;
            }

            EPlayerControllerState playerState = forceState != EPlayerControllerState.NONE ? forceState : pc.PlayerControllerState;

            bool isOperating = OperationManager.Instance.IsInAnyOperatingMode();

            //if (isOperating)
            //{
            //    return (_leftHanded ? _operatingHands.RHand : _operatingHands.LHand);
            //}
            //else
            {
                return (_leftHanded ? _hands.RHand : _hands.LHand);
            }
        }

        public IStorage GetNextBestStorage(bool singleHand = true, EPlayerControllerState forceState = EPlayerControllerState.NONE)
        {
            FStorageSlot hand = GetPrimaryHand(forceState);

            if (singleHand)
            {
                return hand;
            }
            else
            {
                if (hand.IsFull())
                {
                    return GetSecondaryHand(forceState);
                }
            }

            return null;
        }

        public IStorage GetNextBestStorageInInventory()
        {
            FStorageSlot pocket = null;

            for (int i = 0; i < _coatStorages.Count; i++)
            {
                if (_coatStorages[i].IsFull() == false)
                {
                    pocket = _coatStorages[i].StorageSlot;
                    break;
                }

            }
            return pocket;
        }

        public IStorage GetPlayerHands(EStorableType force = EStorableType.None)
        {
            if (force == EStorableType.None)
            {
                return _hands;
            }

            //if (force == EStorableType.Operation)
            //{
            //    return _operatingHands;
            //}

            return null;
        }

        public void Setup()
        {
            

        }

        public void Tick()
        {
            // operating hands position
            PlayerController pc = PlayerManager.Instance.CurrentPlayerController;

            if (pc == null)
            {
                return ;
            }

            bool isOperating = OperationManager.Instance.IsInAnyOperatingMode();

            //_operatingHandsRoot.gameObject.SetActive(isOperating);

            if (isOperating)
            {
                Vector3 cameraDir = CameraManager.Instance.CentreCameraRay.direction;

                Vector2 mousePos = Mouse.current.position.ReadValue();
                //Ray ray = Camera.main.ScreenPointToRay(mousePos);
                Vector3 displacement = CameraManager.Instance.MainCamera.ScreenPointToRay(mousePos).origin;

                //Vector3 newPosition = (CameraManager.Instance.MainCamera.transform.position + displacement) + (cameraDir * _operatingHandsRootOffset);
                Vector3 newPosition = (displacement) + (cameraDir * _operatingHandsRootOffset);

                if (_operatingHandsRoot != null)
                {
                    _operatingHandsRoot.position = newPosition;

                    _operatingHandsRoot.rotation = Quaternion.LookRotation(new Vector3(cameraDir.x, 0.0f, cameraDir.z), CameraManager.Instance.MainCamera.transform.forward);
                }
            }
            //If you get an error with the above line, replace it with this:
            //mousePosition = new Vector3(mousePosition.x, mousePosition.y, zAxis);
        }

        public bool TryStore(IStorable storable, EPlayerControllerState stateType)
        {
            bool stored = false;

            if (storable == null)
            {
                return false;
            }

            if (stateType == EPlayerControllerState.OpenCoat)
            {
                IStorage bestInventoryStorage = GetNextBestStorageInInventory();
                if (bestInventoryStorage != null) 
                {
                    stored = bestInventoryStorage.TryStore(storable);
                }
            }

            return stored;
        }

        public bool TryRemove(IStorable storable, EPlayerControllerState stateType)
        {
            bool stored = false;
            if (storable == null)
            {
                return false;
            }
            return stored;
        }

        public void ToggleCoatStorage(bool show)
        {
            for (int i = 0; i < _coatStorages.Count; i++)
            {
                _coatStorages[i].gameObject.SetActive(show);
            }
        }

        public MorgueToolActor GetToolOfType(EOperationType opType)
        {
            MorgueToolActor tool = null;

            for (int i = 0; i < _coatStorages.Count; i++)
            {
                MorgueToolActor nextTool = _coatStorages[i].OperatingTool;

                if (nextTool == null)
                {
                    continue;
                }

                if (opType == OperationManager.Instance.GetToolOperationType(nextTool))
                {
                    tool = nextTool;
                    break;
                }
            }

            return tool;
        }

        public T IsCarrying<T>() where T : class, IStorable
        {
            T carried = _hands.GetStorable<T>();

            return carried;
        }

        public T InPossession<T>() where T : class, IStorable
        {
            T item = _hands.LHand.GetStorable<T>();
            if (item != null)
            {
                return item;
            }

            item = _hands.RHand.GetStorable<T>();
            if (item != null)
            {
                return item;
            }

            for (int i = 0; i < _coatStorages.Count; i++)
            {
                item = _coatStorages[i].GetStorable<T>();
                if (item != null)
                {
                    return item;
                }
            }

            return null;
        }

        public bool TryMovePossessedItem(IStorable item, IStorage newStorage)
        {
            if (item == null || newStorage == null)
            {
                Debug.LogError("Cannot move a possessed item without an item and destination storage.", this);
                return false;
            }

            IStorage currentStorage = item.Stored;
            bool inPossession = currentStorage == _hands.LHand || currentStorage == _hands.RHand;

            for (int i = 0; i < _coatStorages.Count && !inPossession; i++)
            {
                inPossession = currentStorage == _coatStorages[i].StorageSlot;
            }

            if (!inPossession || !currentStorage.TryFind(item))
            {
                return false;
            }

            PlayerManager playerManager = PlayerManager.Instance;
            if (playerManager == null || playerManager.CurrentPlayerController == null)
            {
                Debug.LogError("Cannot move a possessed item without a player controller.", this);
                return false;
            }

            if (!newStorage.TryStore(item))
            {
                if (item.Stored == null && !currentStorage.TryStore(item))
                {
                    Debug.LogError("Failed to return the item to its original storage after a failed transfer.", this);
                }
                return false;
            }

            PlayerController pc = playerManager.CurrentPlayerController;
            if (pc.PlayerStorage == this && pc.EquippedOperatingTool == item &&
                item.Stored != _hands.LHand && item.Stored != _hands.RHand)
            {
                pc.EquippedOperatingTool = null;
            }

            return true;
        }
    }
    
}
