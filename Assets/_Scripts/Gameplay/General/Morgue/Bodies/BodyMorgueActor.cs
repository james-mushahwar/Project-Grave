using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.SqlTypes;
using _Scripts.CautionaryTalesScripts;
using _Scripts.Gameplay.Animate.JitterAnimation;
using _Scripts.Gameplay.Architecture.Managers;
using _Scripts.Gameplay.General.Identification;
using _Scripts.Gameplay.General.Morgue.Operation.OperationState;
using _Scripts.Gameplay.General.Morgue.Storage;
using _Scripts.Gameplay.Input.InputController.Game;
using _Scripts.Gameplay.Player.Controller;
using _Scripts.Org;
using UnityEditor;
using UnityEngine;

namespace _Scripts.Gameplay.General.Morgue.Bodies{
    
    public class BodyMorgueActor : MorgueActor, IStorable, IInteractable
    {
        private Collider _collider;

        [SerializeField] private FStorable _bodyStorable;
        public EStorableSize StorableSize { get => _bodyStorable.StorableSize; }

        public IStorage Stored => _bodyStorable.Stored;

        private HeadMorgueActor _headMorgueActor;
        private TorsoMorgueActor _torsoMorgueActor;
        private ArmMorgueActor _lArmMorgueActor;
        private ArmMorgueActor _rArmMorgueActor;
        private LegMorgueActor _lLegMorgueActor;
        private LegMorgueActor _rLegMorgueActor;

        public HeadMorgueActor HeadMorgueActor { get => _headMorgueActor; }
        public TorsoMorgueActor TorsoMorgueActor { get => _torsoMorgueActor; }
        public ArmMorgueActor LArmMorgueActor { get => _lArmMorgueActor; }
        public ArmMorgueActor RArmMorgueActor { get => _rArmMorgueActor; }
        public LegMorgueActor LLegMorgueActor { get => _lLegMorgueActor; }
        public LegMorgueActor RLegMorgueActor { get => _rLegMorgueActor; }

        [SerializeField] private GameObject _headPlaceholderGO;
        [SerializeField] private GameObject _lArmPlaceholderGO;
        [SerializeField] private GameObject _rArmPlaceholderGO;
        [SerializeField] private GameObject _lLegPlaceholderGO;
        [SerializeField] private GameObject _rLegPlaceholderGO;

        [SerializeField] private SkinnedMeshRenderer _headSkinnedMesh;
        [SerializeField] private SkinnedMeshRenderer _rArmSkinnedMesh;
        [SerializeField] private SkinnedMeshRenderer _lArmSkinnedMesh;
        [SerializeField] private SkinnedMeshRenderer _rLegSkinnedMesh;
        [SerializeField] private SkinnedMeshRenderer _lLegSkinnedMesh;
        [SerializeField] private SkinnedMeshRenderer _torsoSkinnedMesh;

        [SerializeField] private JitterBehaviour _headJitter;
        [SerializeField] private JitterBehaviour _torsoJitter;
        [SerializeField] private JitterBehaviour _lArmJitter;
        [SerializeField] private JitterBehaviour _rArmJitter;
        [SerializeField] private JitterBehaviour _lLegJitter;
        [SerializeField] private JitterBehaviour _rLegJitter;

        [SerializeField]
        private GameObject _bodyGeometryGO;
        [SerializeField]
        private GameObject _bodyGeometryPlaceholder;
        [SerializeField]
        private GameObject _bodyRigGO;

        [SerializeField]
        private BodyMorgueActorAnimator _bodyAnimator;

        [SerializeField]
        private string _endOperation_AnimName;

        public string EndOperationAnimName
        {
            get { return _endOperation_AnimName; }
        }

        void OnDestroy()
        {
            MorgueManager.Instance?.RemoveMorgueTickable(this);
        }

        public bool IsStored()
        {
            return _bodyStorable.IsStored();
        }

        public IStorable StoreIntoStorage(IStorage storage)
        {
            IStorable storable = _bodyStorable.StoreIntoStorage(storage);
            if (storable != null)
            {
                if (_bodyStorable.GetStorableParent() != null)
                {
                    MonoBehaviour storableMono = _bodyStorable.GetStorableParent() as MonoBehaviour;
                    if (storableMono != null)
                    {
                        Vector3 localScale = storableMono.transform.localScale;
                        storableMono.gameObject.transform.SetParent(storage.GetStorageSpace(_bodyStorable), false);
                        //storableMono.gameObject.transform.localPosition = Vector3.zero;
                        //storableMono.gameObject.transform.rotation = StorageSpace.rotation;
                        //storableMono.gameObject.transform.localScale = localScale;

                        if (storage.GetStorageParent() is MorgueStorage)
                        {
                            MorgueStorage morgueStorage = (MorgueStorage)storage;
                            if (morgueStorage)
                            {
                                if (morgueStorage.IsHookStorage)
                                {
                                    ActionSequenceManager.Instance.OnStimulusReceived(EMorgueStimulus.Store_BodyPart);
                                }
                            }
                        }
                    }
                }
            }

            return storable;
        }

        public IStorable RemoveFromStorage(IStorage storage)
        {
            return _bodyStorable.RemoveFromStorage(storage);
        }

        private Collider Collider
        {
            get
            {
                if (_collider == null)
                {
                    _collider = GetComponent<Collider>();
                }

                return _collider;
            }
        }

        public override void EnterHouseThroughChute()
        {
            Animation anim = MorgueManager.Instance.TryEnterHouseChuteAnimation(this);
            if (anim != null)
            {
                CurrentAnimation = anim;
            }
        }

        public override void Setup()
        {
            RuntimeID = GetComponent<RuntimeID>();
            if (RuntimeID != null)
            {
                RuntimeID.GenerateRuntimeId();
            }

            _torsoMorgueActor = GetBodyPartByTag("Human_Torso") as TorsoMorgueActor;
            _headMorgueActor = GetBodyPartByTag("Human_Head") as HeadMorgueActor;
            _lArmMorgueActor = GetBodyPartByTag("Human_LArm") as ArmMorgueActor;
            _rArmMorgueActor = GetBodyPartByTag("Human_RArm") as ArmMorgueActor;
            _lLegMorgueActor = GetBodyPartByTag("Human_LLeg") as LegMorgueActor;
            _rLegMorgueActor = GetBodyPartByTag("Human_RLeg") as LegMorgueActor;

            //if (_torsoMorgueActor != null)
            //{
            //    MorgueManager.Instance.PopulateMorgueBodyPart(_torsoMorgueActor);
            //}
            //if (_headMorgueActor != null)
            //{
            //    MorgueManager.Instance.PopulateMorgueBodyPart(_headMorgueActor);
            //}

            MorgueManager.Instance.PopulateMorgueBody(this);

            _bodyStorable.StorableParent = this;

            _bodyAnimator.BodyMorgueActor = this;
            _bodyAnimator.Setup();
        }

        public override void Tick()
        {
            if (!gameObject.activeInHierarchy)
            {
                return;
            }

            _torsoMorgueActor = _bodyGeometryGO.GetComponentInChildren<TorsoMorgueActor>();

            _headPlaceholderGO.SetActive(GetBodyPartByTag("Human_Head") == null);
            _lArmPlaceholderGO.SetActive(GetBodyPartByTag("Human_LArm") == null);
            _rArmPlaceholderGO.SetActive(GetBodyPartByTag("Human_RArm") == null);
            _lLegPlaceholderGO.SetActive(GetBodyPartByTag("Human_LLeg") == null);
            _rLegPlaceholderGO.SetActive(GetBodyPartByTag("Human_RLeg") == null);

            bool showBodyPart = _headMorgueActor && _headMorgueActor.IsConnected();
            _headSkinnedMesh.gameObject.SetActive(showBodyPart);

            showBodyPart = _lArmMorgueActor && _lArmMorgueActor.IsConnected();
            _lArmSkinnedMesh.gameObject.SetActive(showBodyPart);
            
            showBodyPart = _rArmMorgueActor && _rArmMorgueActor.IsConnected();
            _rArmSkinnedMesh.gameObject.SetActive(showBodyPart);

            showBodyPart = _lLegMorgueActor && _lLegMorgueActor.IsConnected();
            _lLegSkinnedMesh.gameObject.SetActive(showBodyPart);

            showBodyPart = _rLegMorgueActor && _rLegMorgueActor.IsConnected();
            _rLegSkinnedMesh.gameObject.SetActive(showBodyPart);

            showBodyPart = _torsoMorgueActor && _torsoMorgueActor.IsConnected();
            _torsoSkinnedMesh.gameObject.SetActive(showBodyPart);

            OperationState currentOp = PlayerManager.Instance.CurrentPlayerController.ChosenOperationState;

            if (_bodyAnimator)
            {
                _bodyAnimator.ManagedTick();
            }
        }

        public void OnOperationChangeDirection()
        {
            _bodyAnimator.TriggerSkinJiggle();
        }

        public override void ToggleProne(bool set)
        {
            if (Collider != null)
            {
                Collider.isTrigger = set;
            }
        }

        public bool GetIsFullyAmputated()
        {
                return (_headMorgueActor == null || _headMorgueActor.BodyMorgueActor == null) && 
                (_lArmMorgueActor == null || _lArmMorgueActor.BodyMorgueActor == null) && 
                (_rArmMorgueActor == null || _rArmMorgueActor.BodyMorgueActor == null) && 
                (_lLegMorgueActor == null || _lLegMorgueActor.BodyMorgueActor == null) && 
                (_rLegMorgueActor == null || _rLegMorgueActor.BodyMorgueActor == null);
        }

        public bool IsInteractable(IInteractor interactor = null)
        {
            bool interact = false;

            bool normal = PlayerManager.Instance.CurrentPlayerController.PlayerControllerState ==
                          EPlayerControllerState.Normal;
            bool operating = OperationManager.Instance.IsInAnyOperatingMode();

            if (_bodyStorable.Stored != null)
            {
                OperatingTable opTable = _bodyStorable.Stored.GetStorageParent() as OperatingTable;
                if (opTable != null)
                {
                    interact = true;
                }
            }

            return interact;
        }

        public bool OnInteract(IInteractor interactor = null)
        {
            //Debug.Log("Interact with body");

            bool normal = PlayerManager.Instance.CurrentPlayerController.PlayerControllerState ==
                          EPlayerControllerState.Normal;
            bool operating = PlayerManager.Instance.CurrentPlayerController.PlayerControllerState ==
                             EPlayerControllerState.Operating;
            OperatingTable opTable = _bodyStorable.Stored.GetStorageParent() as OperatingTable;

            if (normal)
            {
                //if (CameraManager.Instance.ActivateVirtualCamera(EVirtualCameraType.OperatingTable_Above))
                //{
                //    PlayerManager.Instance.CurrentPlayerController.BeginOperatingState(opTable);
                //}
            }
            else if (operating)
            {
                
            }
            
            return true;
        }

        public IStorable GetStorableParent()
        {
            return this;
        }

        public override void ToggleCollision(bool set)
        {
            if (Collider != null)
            {
                //Collider.enabled = set;
            }
        }

        public BodyPartMorgueActor GetBodyPartByTag(string tag)
        {
            BodyPartMorgueActor[] bodyParts = _bodyGeometryGO.GetComponentsInChildren<BodyPartMorgueActor>(true);
            foreach (var bodyPart in bodyParts)
            {
                if (String.Equals(bodyPart.tag, tag, StringComparison.CurrentCultureIgnoreCase))
                {
                    return bodyPart;
                }
            }

            return null;
        }

        public bool AttachBodyPart(BodyPartMorgueActor bodyPart)
        {
            if (bodyPart == null)
            {
                return false;
            }

            if (GetBodyPartByTag(bodyPart.tag) == true)
            {
                return false;
            }

            bodyPart.gameObject.transform.SetParent(_bodyGeometryGO.transform, false);
            bodyPart.gameObject.transform.localPosition = Vector3.zero;
            bodyPart.MeshRenderer.transform.localPosition = bodyPart.MeshRendererDefaultBodyOffset;
            bodyPart.MeshRenderer.transform.localEulerAngles = bodyPart.MeshRendererDefaultBodyRotation;

            switch (bodyPart.BodyPartType)
            {
                case EMorgueBodyPart.Head:
                    _headMorgueActor = bodyPart as HeadMorgueActor;
                    break;
                case EMorgueBodyPart.LArm:
                    _lArmMorgueActor = bodyPart as ArmMorgueActor;
                    break;
                case EMorgueBodyPart.RArm:
                    _rArmMorgueActor = bodyPart as ArmMorgueActor;
                    break;
                case EMorgueBodyPart.LLeg:
                    _lLegMorgueActor = bodyPart as LegMorgueActor;
                    break;
                case EMorgueBodyPart.RLeg:
                    _rLegMorgueActor = bodyPart as LegMorgueActor;
                    break;
                default:
                    _torsoMorgueActor = bodyPart as TorsoMorgueActor;
                    break;
            }

            bodyPart.DismemberOperationState?.ResetOperationState();

            RefreshBones(bodyPart.SkinnedMeshRenderer);

            return true;
        }

        public bool DetachBodyPart(BodyPartMorgueActor bodyPart)
        {
            if (bodyPart == null)
            {
                return false;
            }

            switch (bodyPart.BodyPartType)
            {
                case EMorgueBodyPart.Head:
                    _headSkinnedMesh.gameObject.SetActive(false);
                    _headMorgueActor = null;
                    break;
                case EMorgueBodyPart.LArm:
                    _lArmSkinnedMesh.gameObject.SetActive(false);
                    _lArmMorgueActor = null;
                    break;
                case EMorgueBodyPart.RArm:
                    _rArmSkinnedMesh.gameObject.SetActive(false);
                    _rArmMorgueActor =  null;
                    break;
                case EMorgueBodyPart.LLeg:
                    _lLegSkinnedMesh.gameObject.SetActive(false);
                    _lLegMorgueActor = null;
                    break;
                case EMorgueBodyPart.RLeg:
                    _rLegSkinnedMesh.gameObject.SetActive(false);
                    _rLegMorgueActor = null;
                    break;
                default:
                    _torsoSkinnedMesh.gameObject.SetActive(false);
                    _torsoMorgueActor = null;
                    break;
            }

            return true;
        }

        public void RefreshBones(SkinnedMeshRenderer skinnedMesh)
        {
            if (skinnedMesh == null)
            {
                return;
            }


            string rootBoneTag = "";

            if (skinnedMesh.rootBone != null)
            {
                rootBoneTag = skinnedMesh.rootBone.tag;
            }

            Dictionary<string, Transform> boneDictionary = new Dictionary<string, Transform>();
            Transform[] rootBoneChildren = _bodyRigGO.GetComponentsInChildren<Transform>();
            foreach (Transform child in rootBoneChildren)
            {
                boneDictionary[child.name] = child;
            }

            Transform[] newBones = new Transform[skinnedMesh.bones.Length];
            for (int i = 0; i < skinnedMesh.bones.Length; i++)
            {
                if (skinnedMesh.bones[i] != null)
                {
                    if (boneDictionary.TryGetValue(skinnedMesh.bones[i].name, out Transform newBone))
                    {
                        newBones[i] = newBone;
                    }
                }
                else
                {
                    Debug.LogWarning("Null bone found in skinnedMesh: " + skinnedMesh.name + " and gameobject: " + gameObject.name);
                }
            }

            skinnedMesh.bones = newBones;
            skinnedMesh.rootBone = null;
            GameObject rootBoneGO = CTGlobal.FindGameObjectInChildWithTag(_bodyRigGO, rootBoneTag);
            if (rootBoneGO != null)
            {
                skinnedMesh.rootBone = rootBoneGO.transform;
            }
        }

        public SkinnedMeshRenderer GetSkinnedMesh(EMorgueBodyPart bodyPartType)
        {
            SkinnedMeshRenderer skinnedMesh = null;
            switch (bodyPartType) 
            {
                case EMorgueBodyPart.Head:
                    skinnedMesh = _headSkinnedMesh;
                    break;
                case EMorgueBodyPart.RArm:
                    skinnedMesh = _rArmSkinnedMesh;
                    break;
                case EMorgueBodyPart.LArm:
                    skinnedMesh = _lArmSkinnedMesh;
                    break;
                case EMorgueBodyPart.RLeg:
                    skinnedMesh = _rLegSkinnedMesh;
                    break;
                case EMorgueBodyPart.LLeg:
                    skinnedMesh = _lLegSkinnedMesh;
                    break;
                default:
                    skinnedMesh = _torsoSkinnedMesh;
                    break;
            }

            return skinnedMesh;
        }

        public void BeginOperation()
        {
            OperationState currentOp = PlayerManager.Instance.CurrentPlayerController.ChosenOperationState;
            if (currentOp != null)
            {
                //_bodyAnimator.PlayAnimation(EBodyMorgueActorAnimation.Operating_Position_RArm, 1.0f , 0.0f, true);
                if (currentOp.BodyPartMorgueActor.BodyPartType == EMorgueBodyPart.Head)
                {
                    _bodyAnimator.Set_Animation_OperationPositionHead(true);
                }

                if (currentOp.BodyPartMorgueActor.BodyPartType == EMorgueBodyPart.RArm)
                {
                    _bodyAnimator.Set_Animation_OperationPositionRArm(true);
                }

                if (currentOp.BodyPartMorgueActor.BodyPartType == EMorgueBodyPart.LArm)
                {
                    _bodyAnimator.Set_Animation_OperationPositionLArm(true);
                }

                if (currentOp.BodyPartMorgueActor.BodyPartType == EMorgueBodyPart.RLeg)
                {
                    _bodyAnimator.Set_Animation_OperationPositionRLeg(true);
                }

                if (currentOp.BodyPartMorgueActor.BodyPartType == EMorgueBodyPart.LLeg)
                {
                    _bodyAnimator.Set_Animation_OperationPositionLLeg(true);
                }
            }
        }

        public void TickOperation(float elapsedTime)
        {
            //_bodyAnimator.SetAnimPoistion(elapsedTime);
        }

        public void StopOperation()
        {
            //_bodyAnimator.PlayAnimation(_endOperation_AnimName, 1.0f, 0.0f, true);
            _bodyAnimator.Set_Animation_StopOperationPosition();
        }

        #region Jitter
        public void SetBodPartJitter(EMorgueBodyPart bodyPart, EJitteryType jitterType)
        {
            JitterBehaviour jitterBehaviour = null;

            switch (bodyPart) 
            { 
                case EMorgueBodyPart.RArm:
                    jitterBehaviour = _rArmJitter;
                    break;
                default:
                    break;
            }

            if (jitterBehaviour)
            {
                jitterBehaviour.SetJitter(jitterType);
            }
        }
        #endregion
    }

}
