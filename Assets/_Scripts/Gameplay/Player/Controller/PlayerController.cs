using System;
using _Scripts.Gameplay.Architecture.Managers;
using _Scripts.Gameplay.Input.InputController;
using _Scripts.Gameplay.Input.InputController.Game;
using System.Collections;
using System.Collections.Generic;
using System.Numerics;
using UnityEngine;
using _Scripts.Editortools.Draw;
using _Scripts.Gameplay.General.Morgue;
using _Scripts.Gameplay.General.Morgue.Operation.Tools;
using UnityEngine.InputSystem;
using Quaternion = UnityEngine.Quaternion;
using Vector2 = UnityEngine.Vector2;
using Vector3 = UnityEngine.Vector3;
using _Scripts.Org;
using _Scripts.Gameplay.General.Morgue.Bodies;
using Unity.VisualScripting;
using UnityEditor;
using Cinemachine;
using _Scripts.Gameplay.General.Morgue.Operation.OperationState;
using _Scripts.Gameplay.General.Morgue.Operation.OperationSite;
using IIdentifiable = _Scripts.Org.IIdentifiable;
using _Scripts.Gameplay.General.Identification;
using static UnityEngine.Rendering.DebugUI;
using _Scripts.Gameplay.Animate.Player;
using DG.Tweening;
using _Scripts.Gameplay.General.Morgue.Operation.Tools.Profiles;
using static SerializableDictionary;
using _Scripts.Gameplay.Animate.Rig;

namespace _Scripts.Gameplay.Player.Controller{

    public enum EPlayerControllerState
    {
        NONE = -1,

        Normal = 0,

        Operating = 100,

        OpenCoat = 200,

        Contracts = 300,

        Hourglass = 400,
    }

    public enum EOperationType
    {
        NONE = -1,

        Dismember = 0,

        Attaching = 100, //reattaching through stitching

        Stitching = 200, //cuts

        Forensic = 300,
    }

    public class PlayerController : MonoBehaviour, IPossess, IInteractor, IIdentifiable, IOperator, IToolUser
    {
        [Header("Movement Settings")]
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private float sprintSpeed = 10f;
        [SerializeField] private float jumpForce = 5f;
        [SerializeField] private float gravity = -9.81f;
        [SerializeField] private Transform groundCheck;
        [SerializeField] private LayerMask groundMask;

        [SerializeField]
        private CharacterController _characterController;
        private Vector3 _moveVector;
        private Vector3 _lookVector = Vector3.zero;
        private Vector3 _previousFacingDirection;
        private Vector3 velocity;
        private bool _isGrounded;
        private bool _isSprinting;
        private bool _isFirstMove = true;
        private bool _isClosingContractView;

        private float _operatingHorz;
        private float _operatingVert;

        private bool _inputLeftDirection;
        private bool _inputRightDirection;
        private bool _inputUpDirection;
        private bool _inputDownDirection;

        private EPlayerControllerState _playerControllerState = EPlayerControllerState.NONE;
        public EPlayerControllerState PlayerControllerState
        {
            get => _playerControllerState;
        }

        public EOperationType OperationType
        {
            get
            {
                if (ChosenOperationState != null)
                {
                    return ChosenOperationState.OperationType;
                }

                return EOperationType.NONE;
            }
        }

        [Header("Mouse Look Settings")]
        [SerializeField] private float mouseSensitivity = 100f;
        private float _xRotation = 0f;

        public InputController InputController { get; private set; }
        public void PrePossessState()
        {
            _characterController.detectCollisions = false;
            CharacterController.enabled = false;
        }

        public void PostPossessState()
        {
            CharacterController.enabled = true;
            _characterController.detectCollisions = true;
            _characterController.Move(Vector3.zero);

        }

        #region PlayerCharacter
        [SerializeField]
        private Transform _playerCharacterHolder;
        private Vector3 _initialPlayerHolderLocalPosition;
        private Quaternion _initialPlayerHolderLocalRotation;
        private bool _hasInitialPlayerHolderPose;
        private Transform _playerHolderSnapTarget;

        public Transform PlayerCharacterHolder
        {
            get { return _playerCharacterHolder; }
        }
        [SerializeField]
        private PlayerCharacterAnimator _playerCharacterAnimator;

        public PlayerCharacterAnimator PlayerCharacterAnimator
        {
            get { return _playerCharacterAnimator; }
        }

        private void SetArmsVisible(bool visible, bool leftArm)
        {
            Animator armAnimator = _playerCharacterAnimator == null
                ? null
                : leftArm ? _playerCharacterAnimator.LeftArmAnimator : _playerCharacterAnimator.CurrentAnimator;
            if (armAnimator == null)
            {
                Debug.LogError("Cannot set arm visibility: an arm animator is missing.", this);
                return;
            }

            armAnimator.gameObject.SetActive(visible);
        }

        public void SetBothArmsVisible(bool visible)
        {
            SetArmsVisible(visible, true);
            SetArmsVisible(visible, false);
        }

        public void SetLeftArmVisible(bool visible)
        {
            SetArmsVisible(visible, true);
        }

        public void SetRightArmVisible(bool visible)
        {
            SetArmsVisible(visible, false);
        }
        #endregion

        #region PlayerStorage
        [SerializeField] private PlayerStorage _playerStorage;
        public PlayerStorage PlayerStorage
        {
            get { return _playerStorage; }
        }

        #endregion

        #region Operating
        //private float _opScroll;
        private OperatingTable _operatingTable;
        public OperatingTable OperatingTable
        { 
            get { return _operatingTable; } 
        }

        private MorgueToolActor _equippedOperatingTool;
        private BodyPartMorgueActor _bodyPartMorgueActor;

        public BodyPartMorgueActor BodyPartMorgueActor { get => _bodyPartMorgueActor; }

        private OperationSite _highlightedOperationSite;
        private OperationSite _selectedOperationSite;

        private OperationState _chosenOperationState;
        public OperationState ChosenOperationState 
        { 
            get 
            {
                //if (_bodyPartMorgueActor != null && _playerControllerState == EPlayerControllerState.Operating)
                //{
                //    return _bodyPartMorgueActor.OperationState;
                //}

                return _chosenOperationState;
            } 
        }

        public MorgueToolActor EquippedOperatingTool
        {
            get { return _equippedOperatingTool; }
            set { _equippedOperatingTool = value; }
        }

        #endregion

        [SerializeField]
        private RuntimeID _runtimeID;
        public RuntimeID RuntimeID => _runtimeID;

        [SerializeField]
        private FVirtualCamera _firstPersonVCam;
        [SerializeField]
        private FVirtualCamera _vCamFreeFlowSawing;

        public FVirtualCamera FirstPersonVCam { get => _firstPersonVCam; }
        public FVirtualCamera VCamFreeFlowSawing { get => _vCamFreeFlowSawing; }

        public float OperatingSpeed
        {
            get 
            {
                return _playerCharacterAnimator.CurrentMomentum;
            }
        }

        public ETimingType OperatingTiming
        {
            get
            {
                return PlayerCharacterAnimator.OperationTimingZone;
            }
        }

        public CharacterController CharacterController
        {
            get
            {
                if (_characterController == null)
                {
                    _characterController = GetComponent<CharacterController>();
                }
                return _characterController;
            }
        }

        public float MoveSpeed { get => moveSpeed; }
        public Vector3 Velocity { get => velocity; }
        public Vector3 MoveVector { get => _moveVector; }

        public bool TrySnapPlayerHolderTo(Transform target)
        {
            if (target == null)
            {
                Debug.LogError("Cannot snap player holder: the target is missing.", this);
                return false;
            }

            if (_playerCharacterHolder == null)
            {
                Debug.LogError("Cannot snap player holder: the holder is missing.", this);
                return false;
            }

            if (target == _playerCharacterHolder || target.IsChildOf(_playerCharacterHolder))
            {
                Debug.LogError("Cannot snap player holder: the target is inside the holder.", this);
                return false;
            }

            _playerCharacterHolder.SetParent(target, false);
            _playerCharacterHolder.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            _playerHolderSnapTarget = target;
            return true;
        }

        public void SetPlayerHolderViewParent(Transform parent, bool preserveSnap = false)
        {
            if (_playerCharacterHolder == null)
            {
                Debug.LogError("Cannot reparent player holder: the holder is missing.", this);
                return;
            }

            if (preserveSnap && _playerHolderSnapTarget != null)
            {
                return;
            }

            bool wasSnapped = _playerHolderSnapTarget != null;
            if (_playerCharacterHolder.parent == parent && !wasSnapped)
            {
                return;
            }

            if (parent == null)
            {
                _playerCharacterHolder.SetParent(null, true);
                _playerHolderSnapTarget = null;
                return;
            }

            if (!_hasInitialPlayerHolderPose)
            {
                Debug.LogError("Cannot reparent player holder: its initial pose was not captured.", this);
                return;
            }

            _playerCharacterHolder.SetParent(parent, false);
            _playerCharacterHolder.localPosition = _initialPlayerHolderLocalPosition;
            _playerCharacterHolder.localRotation = _initialPlayerHolderLocalRotation;
            _playerHolderSnapTarget = null;

            SetBothArmsVisible(true);
        }

        public void TogglePlayerCharacterHolder(bool show)
        {
            if (_playerCharacterHolder == null)
            {
                Debug.LogError("Cannot toggle player holder: the holder is missing.", this);
                return;
            }

            _playerCharacterHolder.gameObject.SetActive(show);
        }

        public Vector3 FacingDirection { get => this.transform.forward; }
        public float FacingDirectionChange
        {
            get
            {
                if (PlayerControllerState != EPlayerControllerState.Normal)
                {
                    return 0.0f;
                }

                return Vector3.SignedAngle(FacingDirection, _previousFacingDirection, Vector3.up);
            }
        }

        private void Awake()
        {
            if (_playerCharacterHolder == null)
            {
                Debug.LogError("Cannot capture player holder pose: the holder is missing.", this);
                return;
            }

            _initialPlayerHolderLocalPosition = _playerCharacterHolder.localPosition;
            _initialPlayerHolderLocalRotation = _playerCharacterHolder.localRotation;
            _hasInitialPlayerHolderPose = true;
        }

        private void Start()
        {
            _lookVector = Vector3.zero;
            _isFirstMove = true;

            InputManager.Instance.PossessPlayer(this);
        }

        public void PossessTick()
        {
            _isGrounded = _characterController.isGrounded;
            //isGrounded = Physics.CheckSphere(groundCheck.position, 0.1f, groundMask);

            if (_isGrounded && velocity.y < 0)
            {
                velocity.y = -2f; // Reset the vertical velocity when grounded
            }

            IInteractable interactable = InputController.GetSelectedObject<IInteractable>(null, true);
            UIManager.Instance.ShowInteractReticle = interactable != null;
        }

        public void PossessLateTick()
        {
            if (PlayerControllerState == EPlayerControllerState.Normal)
            {
                _previousFacingDirection = FacingDirection;

                HandleRotation();
                HandleMovement();
                HandleJump();
                ApplyGravity();
            }
        }

        public void PossessFixedTick()
        {
            bool operating = OperationManager.Instance.IsInAnyOperatingMode();

            if (!DialogueManager.Instance.IsWaitingForInput && InputController.CheckAndNullifyInput(EInputType.SButton))
            {
                OnActionInput();
                return;
            }

            //scroll
            if (operating)
            {
                if (InputController.CheckAndNullifyInput(EInputType.LBumper))
                {
                    OperatingScroll(false);
                    return;
                }
                else if (InputController.CheckAndNullifyInput(EInputType.RBumper))
                {
                    OperatingScroll(true);
                    return;
                }

                Vector2 dpadDirection = InputController.DPadInput;
                if (InputController.CheckAndNullifyInput(EInputType.DPadN) || InputController.CheckAndNullifyInput(EInputType.DPadS) || InputController.CheckAndNullifyInput(EInputType.DPadE) || InputController.CheckAndNullifyInput(EInputType.DPadW))
                {
                    Operating_OnDPadInput(dpadDirection);
                }
            }
        }

        public void OnDrawGizmos()
        {
            //DrawGizmos.ForArrowGizmo()
        }

        public bool CanPlayerCharacterMove()
        {
            bool blocked = ActionSequenceManager.Instance.LockPlay || MorgueManager.Instance.IsCriticalCoroutinePlaying;
            return _characterController.enabled && Application.isPlaying && Application.isFocused && !blocked;
        }

        private void HandleMovement()
        {
            if (!CanPlayerCharacterMove())
            {
                return;
            }

            float moveX = _moveVector.x; // Horizontal movement
            float moveZ = _moveVector.y; // Forward movement

            // Sprinting
            //if (Keyboard.current.leftShiftKey.isPressed)
            //{
            //    _isSprinting = true;
            //}
            //else
            //{
            //    _isSprinting = false;
            //}

            // Calculate movement direction
            Vector3 move = transform.right * moveX + transform.forward * moveZ;
            float speed = _isSprinting ? sprintSpeed : moveSpeed;
            _characterController.Move(move * speed * Time.deltaTime);
        }

        private void HandleRotation()
        {
            if (_lookVector.sqrMagnitude <= Single.MinValue)
            {
                return;
            }

            if (CameraManager.Instance.CmBrain == null)
            {
                return;
            }

            if (CameraManager.Instance.IsCameraInTransition() || _playerControllerState != EPlayerControllerState.Normal)
            {
                return;
            }

            if (!CanPlayerCharacterMove())
            {
                return;
            }

            Vector2 mouseInput = _lookVector;
            float mouseX = mouseInput.x * mouseSensitivity * Time.deltaTime;
            float mouseY = mouseInput.y * mouseSensitivity * Time.deltaTime;

            RotateView(CameraManager.Instance.CmBrain.ActiveVirtualCamera, mouseX, mouseY);
        }

        private void RotateView(ICinemachineCamera activeCamera, float mouseX, float mouseY)
        {
            CinemachineVirtualCamera playerCamera = _firstPersonVCam.VirtualCamera;
            if (playerCamera == null || activeCamera != playerCamera)
            {
                return;
            }

            playerCamera.transform.localRotation = Quaternion.Euler(_xRotation, 0f, 0f); // Rotate the camera
            _xRotation -= mouseY;
            _xRotation = Mathf.Clamp(_xRotation, -90f, 90f); // Clamp the vertical rotation
            transform.Rotate(Vector3.up * mouseX); // Rotate the player
        }

        private void HandleJump()
        {
            return;

            if (_isGrounded && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                velocity.y += Mathf.Sqrt(jumpForce * -2f * gravity); // Calculate jump force
            }
        }

        private void ApplyGravity()
        {
            if (!CanPlayerCharacterMove())
            {
                return;
            }

            velocity.y += gravity * Time.deltaTime; // Apply gravity to the velocity
            _characterController.Move(velocity * Time.deltaTime); // Move the character with gravity
            velocity.y = _characterController.velocity.y;
        }

        public void OnMove(InputAction.CallbackContext context)
        {
            if (!CanPlayerCharacterMove() || _playerCharacterAnimator.IsAnimationBlockingMovement())
            {
                _moveVector = Vector3.zero;
                return;
            }

            if (PlayerCharacterAnimator.IsAnimationBlockingInput())
            {
                _moveVector = Vector2.zero;
                return;
            }
            _moveVector = context.ReadValue<Vector2>();
        }
        public void OnLook(InputAction.CallbackContext context)
        {
            if (!CanPlayerCharacterMove())
            {
                return;
            }

            if (PlayerCharacterAnimator.IsAnimationBlockingInput())
            {
                _lookVector = Vector2.zero;
                return;
            }
            //Debug.Log("Look Vec is: " + _lookVector);

            if (_isFirstMove)
            {
                _isFirstMove = false;
                return;
            }

            _lookVector = context.ReadValue<Vector2>();
        }
        public void OnInventory(InputAction.CallbackContext context)
        {
            ContractsManager.Instance.ShowPortableContract();

            return;
            bool openCoat = _playerControllerState == EPlayerControllerState.Normal;

            EPlayerControllerState nextState = openCoat ? EPlayerControllerState.OpenCoat : EPlayerControllerState.Normal;
            RequestPlayerControllerState(nextState);

            _playerStorage.ToggleCoatStorage(openCoat);
        }

        #region Contract select mode
        public void OnContracts_Navigate(InputAction.CallbackContext context)
        {
            bool inTransition = CameraManager.Instance.IsCameraInTransition();
            if (inTransition || _isClosingContractView || ContractsManager.Instance.ContractBook.PageLayout.IsAnimating || ContractsManager.Instance.IsClosingContractChoice)
            {
                return;
            }

            Vector2 leftStickInput = context.ReadValue<Vector2>();
            _inputLeftDirection = leftStickInput.x < -0.1f;
            _inputRightDirection = leftStickInput.x > 0.1f;

            _inputUpDirection = leftStickInput.y > 0.5f;
            _inputDownDirection = leftStickInput.y < -0.5f;

            if (_inputLeftDirection)
            {
                Debug.Log("Go left");
                ContractsManager.Instance.SelectNextContract(false);
            }
            else if ( _inputRightDirection) 
            {
                Debug.Log("Go right");
                ContractsManager.Instance.SelectNextContract(true);

            }
            else if (_inputUpDirection)
            {
                if (!ContractsManager.Instance.IsChoosingDeadline)
                {
                    BeginClosingContractView(EPlayerControllerState.Hourglass);
                }
            }
            else if (_inputDownDirection)
            {

            }
        }

        public void OnContracts_Select(InputAction.CallbackContext context)
        {
            bool inTransition = CameraManager.Instance.IsCameraInTransition();
            if (inTransition || _isClosingContractView || ContractsManager.Instance.ContractBook.PageLayout.IsAnimating || ContractsManager.Instance.IsClosingContractChoice)
            {
                return;
            }
            ContractsManager.Instance.ChooseContract();
        }

        private void OnContracts_Back(InputAction.CallbackContext context)
        {
            if (ContractsManager.Instance.IsChoosingDeadline || _isClosingContractView || ContractsManager.Instance.ContractBook.PageLayout.IsAnimating || ContractsManager.Instance.IsClosingContractChoice)
            {
                return;
            }

            LeaveContractView();
        }

        public void LeaveContractView()
        {
            bool inTransition = CameraManager.Instance.IsCameraInTransition();
            if (inTransition)
            {
                return;
            }

            //leave camera view
            //leave input control mode
            if (ContractsManager.Instance.ContractBook.PageLayout.Alpha > 0f)
            {
                BeginClosingContractView(EPlayerControllerState.Normal);
            }
            else
            {
                RequestPlayerControllerState(EPlayerControllerState.Normal);
            }
        }

        private void BeginClosingContractView(EPlayerControllerState nextState)
        {
            if (_isClosingContractView)
            {
                return;
            }
            _isClosingContractView = true;
            StartCoroutine(LeaveContractViewAfterClosing(nextState));
        }

        private IEnumerator LeaveContractViewAfterClosing(EPlayerControllerState nextState)
        {
            yield return ContractsManager.Instance.ContractBook.PageLayout.ClosePages();
            _isClosingContractView = false;
            RequestPlayerControllerState(nextState);
        }
        #endregion

        #region Hourglass control mode
        public void OnHourglass_Navigate(InputAction.CallbackContext context)
        {
            if (HourglassManager.Instance.HourglassSelector.IsScriptedControl)
            {
                return;
            }

            bool inTransition = CameraManager.Instance.IsCameraInTransition();
            if (inTransition)
            {
                return;
            }

            Vector2 leftStickInput = context.ReadValue<Vector2>();
            _inputLeftDirection = leftStickInput.x < -0.1f;
            _inputRightDirection = leftStickInput.x > 0.1f;

            _inputUpDirection = leftStickInput.y > 0.5f;
            _inputDownDirection = leftStickInput.y < -0.5f;

            if (_inputLeftDirection)
            {
                Debug.Log("Go left");
            }
            else if (_inputRightDirection)
            {
                Debug.Log("Go right");
            }
            else if (_inputUpDirection)
            {
            }
            else if (_inputDownDirection)
            {
                RequestPlayerControllerState(EPlayerControllerState.Contracts);
            }
        }

        public void OnHourglass_Select(InputAction.CallbackContext context)
        {
            if (HourglassManager.Instance.HourglassSelector.IsScriptedControl)
            {
                return;
            }

            bool inTransition = CameraManager.Instance.IsCameraInTransition();
            if (inTransition)
            {
                return;
            }

            //todo

        }

        private void OnHourglass_Back(InputAction.CallbackContext context)
        {
            if (HourglassManager.Instance.HourglassSelector.IsScriptedControl)
            {
                return;
            }

            if (HourglassManager.Instance.HourglassSelector.IsFillingHourglass == false)
            {
                LeaveHourglassView();
            }
        }

        public void LeaveHourglassView()
        {
            bool inTransition = CameraManager.Instance.IsCameraInTransition();
            if (inTransition)
            {
                return;
            }

            //leave camera view
            //leave input control mode
            RequestPlayerControllerState(EPlayerControllerState.Normal);
        }
        #endregion

        #region Operating

        public void Operating_OnNavigate(InputAction.CallbackContext context)
        {
            Vector2 input = context.ReadValue<Vector2>();

            _operatingHorz = input.x;
            _operatingVert = input.y;
        }

        public void Operating_OnBack(InputAction.CallbackContext callbackContext)
        {
            if (CameraManager.Instance.IsCameraInTransition())
            {
                return;
            }

            if (PlayerCharacterAnimator.IsAnimationBlockingInput())
            {
                return;
            }

            bool operating = OperationManager.Instance.IsInAnyOperatingMode();

            Debug.Log("Attempt leave");

            if (operating)
            {
                //if (CameraManager.Instance.CmBrain.ActiveVirtualCamera != (ICinemachineCamera)CameraManager.Instance.GetVirtualCamera(EVirtualCameraType.OperatingTable_Above))
                //{
                //    // attempt leave focused body part
                //    bool backToOperatingAbove = CameraManager.Instance.ActivateVirtualCamera(EVirtualCameraType.OperatingTable_Above);
                //    if (backToOperatingAbove)
                //    {
                //        Debug.Log("Back to above operating cameraview");

                //    }
                //}
                //else
                EndOperatingState();

                //if (CameraManager.Instance.ActivateVirtualCamera(EVirtualCameraType.FirstPersonView_Normal))
                //{
                //    RequestPlayerControllerState(EPlayerControllerState.Normal);

                //    BodyMorgueActor storedBody = _operatingTable.GetStorable<BodyMorgueActor>();
                //    if (storedBody != null)
                //    {
                //        storedBody.ToggleCollision(true);
                //    }

                //    if (EquippedOperatingTool != null)
                //    {
                //        //ReturnOperatingToolToSlot(EquippedOperatingTool);
                //    }
                //    _operatingTable = null;
                //}
            }
            else
            {
                //Debug.Log("Leaving Operating on body");
            }
            
            
        }

        public void Operating_OnAction(InputAction.CallbackContext callbackContext)
        {
            if (CameraManager.Instance.IsCameraInTransition())
            {
                return;
            }

            if (PlayerCharacterAnimator.IsAnimationBlockingInput())
            {
                return;
            }
        }

        public void Operating_OnScroll(InputAction.CallbackContext callbackContext)
        {
            if (CameraManager.Instance.IsCameraInTransition())
            {
                return;
            }

            if (PlayerCharacterAnimator.IsAnimationBlockingInput())
            {
                return;
            }

            float opScroll = callbackContext.ReadValue<float>();

            //Debug.Log("Playercontroller: scroll = " + opScroll);
        }

        public void OperatingScroll(bool forward = true)
        {
            return;

            if (CameraManager.Instance.IsCameraInTransition())
            {
                return;
            }

            if (PlayerCharacterAnimator.IsAnimationBlockingInput())
            {
                return;
            }

            if (_operatingTable == null)
            {
                return;
            }

            int toolsCount = _operatingTable.OperatingToolsCount;
            int toolIndex = _operatingTable.GetOperatingToolIndex(EquippedOperatingTool);

            int newIndex = EquippedOperatingTool == null ? (forward ? 0 : toolsCount - 1) : toolIndex + (forward ? -1 : 1);

            if (newIndex < 0)
            {
                newIndex = toolsCount - 1;
            }
            else if (newIndex == toolsCount)
            {
                newIndex = 0;
            }

            MorgueToolActor newTool = _operatingTable.GetOperatingTool(newIndex);

            if (newTool != null)
            {
                IStorage nextStorage = _playerStorage.GetNextBestStorage();
                if (nextStorage != null)
                {
                    IStorable prevStored = nextStorage.TryRemove(null);
                    if (prevStored != null)
                    {
                        MorgueToolActor oldTool = prevStored.GetStorableParent() as MorgueToolActor;
                        if (oldTool != null)
                        {
                            ReturnOperatingToolToSlot(oldTool);
                        }
                    }

                    bool stored = nextStorage.TryStore(newTool);
                    if (stored)
                    {
                        EquippedOperatingTool = newTool;
                    }
                }
            }

            //Debug.Log("Index is now : " + newIndex);
        }

        public void Operating_ActionLPressed(InputAction.CallbackContext callbackContext)
        {
            Debug.LogWarning("Action");

            //if (PlayerCharacterAnimator.IsAnimationBlockingInput())
            //{
            //    return;
            //}

            ActionL(callbackContext);

        }

        public void Operating_ActionLReleased(InputAction.CallbackContext callbackContext)
        {
            //if (PlayerCharacterAnimator.IsAnimationBlockingInput())
            //{
            //    return;
            //}

            ActionL(callbackContext);
        }

        private void ActionL(InputAction.CallbackContext callbackContext)
        {
            if (CameraManager.Instance.IsCameraInTransition())
            {
                return;
            }

            //if (PlayerCharacterAnimator.IsAnimationBlockingInput())
            //{
            //    return;
            //}

            bool operating = OperationManager.Instance.IsInAnyOperatingMode();
            bool pressed = callbackContext.started;
            if (operating)
            {
                if (_bodyPartMorgueActor != null)
                {
                    if (ChosenOperationState != null)
                    {
                        ChosenOperationState.OnActionLInput(pressed);
                        _playerCharacterAnimator.OnActionLInput(pressed);
                    }
                }
            }
        }

        public void Operating_ActionRPressed(InputAction.CallbackContext callbackContext)
        {
            ActionR(callbackContext);
        }

        public void Operating_ActionRReleased(InputAction.CallbackContext callbackContext)
        {
            ActionR(callbackContext);
        }

        public void ActionR(InputAction.CallbackContext callbackContext)
        {
            if (CameraManager.Instance.IsCameraInTransition())
            {
                return;
            }

            if (PlayerCharacterAnimator.IsAnimationBlockingInput())
            {
                return;
            }

            bool operating = OperationManager.Instance.IsInAnyOperatingMode();
            bool pressed = callbackContext.ReadValueAsButton();

            if (operating)
            {
                if (_bodyPartMorgueActor != null)
                {
                    if (ChosenOperationState != null)
                    {
                        ChosenOperationState.OnActionRInput(pressed);
                        //_playerCharacterAnimator.OnActionLInput(pressed);
                    }
                }
            }
        }

        public void Operating_OnDPadInput(Vector2 dPadInput)
        {
            if (dPadInput.SqrMagnitude() == 0.0f)
            {
                return;
            }

            float direction = dPadInput.x != 0.0f ? dPadInput.x : dPadInput.y;
            bool vertInput = dPadInput.y != 0.0f;

            bool operatingOverview = OperationManager.Instance.IsInOperationOverview();

            if (operatingOverview)
            {
                if (direction > 0.0f)
                {
                    // positive - north and east
                    if (vertInput)
                    {
                        //Debug.Log("Hey I'm North");
                        OperationManager.Instance.ScrollOperationSite(true);
                    }
                    else
                    {
                        //Debug.Log("Hey I'm East");
                        OperationManager.Instance.ScrollOperationState(true);
                    }
                }
                else
                {
                    // negative - south and west
                    if (vertInput)
                    {
                        //Debug.Log("Hey I'm South");
                        OperationManager.Instance.ScrollOperationSite(false);
                    }
                    else
                    {
                        //Debug.Log("Hey I'm West");
                        OperationManager.Instance.ScrollOperationState(false);
                    }
                }
            }
        }

        public bool ReturnOperatingToolToSlot(MorgueToolActor opTool)
        {
            if (opTool == null)
            {
                return false;
            }

            //int oldToolIndex = _operatingTable.GetOperatingToolIndex(opTool);
            //FStorageSlot opTableToolSlot = _operatingTable.GetOperatingToolStorageSlot(oldToolIndex);
            //bool storedOldTool = opTableToolSlot.TryStore(opTool);

            bool storedOldTool = _playerStorage.TryStore(opTool, EPlayerControllerState.OpenCoat);

            //Debug.Log("Stored old tool =  " + (storedOldTool ? "YES" : "NO"));
            if (storedOldTool && EquippedOperatingTool == opTool)
            {
                EquippedOperatingTool = null;
            }

            return storedOldTool;
        }
        #endregion

        public bool AttemptPossess(InputController controller)
        {
            if (controller is GameInputController == false)
            {
                return false;
            }
            Possess(controller);
            return true;
        }

        public bool AttemptUnpossess(InputController controller)
        {
            if (controller.Possessed != this)
            {
                return false;
            }
            Unpossess(controller);
            return true;
        }

        protected void Possess(InputController controller)
        {
            InputController = controller;

            if (InputManager.Instance != null)
            {
                EnterPlayerControllerState(EPlayerControllerState.Normal);
            }
        }

        protected void Unpossess(InputController controller)
        {
            if (InputManager.Instance != null)
            {
                ExitPlayerControllerState();
            }

            InputController = null;
        }

        public void ClearInput()
        {
            _moveVector = Vector3.zero;
            _lookVector = Vector3.zero;
            velocity = Vector3.zero;
            _characterController.Move(Vector3.zero);
        }

        public T GetInputController<T>() where T : InputController
        {
            T inputController = null;

            if (InputController as T)
            {
                inputController = InputController as T;
            }

            return inputController;
        }

        public void OnActionInput()
        {
            if (ActionSequenceManager.Instance.LockPlay || MorgueManager.Instance.IsCriticalCoroutinePlaying)
            {
                return;
            }

            if (CameraManager.Instance.IsCameraInTransition())
            {
                return;
            }

            if (PlayerCharacterAnimator.IsAnimationBlockingInput())
            {
                return;
            }

            //Debug.Log("Action input");
            bool operating = OperationManager.Instance.IsInAnyOperatingMode();

            //if (operating)
            //{
            //    BodyPartMorgueActor bodyPart = GetSelectedObject<BodyPartMorgueActor>();
            //    if (bodyPart == null)
            //    {
            //        bodyPart = GetSelectedObjectParent<BodyPartMorgueActor>();
            //    }

            //    if (bodyPart != null)
            //    {
            //        Debug.Log("Found body part = " + bodyPart.gameObject.name);
            //        if (CameraManager.Instance.CmBrain.ActiveVirtualCamera != (ICinemachineCamera)bodyPart.VirtualCamera)
            //        {
            //            Debug.Log("Activating body part cinecam = " + bodyPart.gameObject.name);

            //            CameraManager.Instance.ActivateVirtualCamera(bodyPart.RuntimeID);
            //            return;
            //        }

            //        OperationDismemberMorgueTool dismemberTool = EquippedOperatingTool as OperationDismemberMorgueTool;
            //        if (dismemberTool != null)
            //        {
            //            if (bodyPart.IsConnected())
            //            {
            //                IConnectable disconnectedPart = bodyPart.TryDisconnect(null);

            //                if (disconnectedPart != null)
            //                {
            //                    if (CameraManager.Instance.CmBrain.ActiveVirtualCamera == (ICinemachineCamera)bodyPart.VirtualCamera)
            //                    {
            //                        bool backToOperatingAbove = CameraManager.Instance.ActivateVirtualCamera(EVirtualCameraType.OperatingTable_Above);
            //                        if (backToOperatingAbove)
            //                        {
            //                            Debug.Log("Back to above operating cameraview");

            //                        }
            //                    }

            //                    IStorage nextPlayerStorage = _playerStorage.GetNextBestStorage(true, EPlayerControllerState.Normal);
            //                    if (nextPlayerStorage != null)
            //                    {
            //                        IStorable prevStored = nextPlayerStorage.TryRemove(null);
            //                        if (prevStored != null)
            //                        {
            //                            //MorgueToolActor oldTool = prevStored.GetStorableParent() as MorgueToolActor;
            //                            //if (oldTool != null)
            //                            //{
            //                            //    ReturnOperatingToolToSlot(oldTool);
            //                            //}
            //                        }

            //                        bool stored = nextPlayerStorage.TryStore(bodyPart);
            //                        if (stored)
            //                        {
            //                            Debug.Log("Stored disconnected part successfully");
            //                        }
            //                    }
            //                }
            //            }
            //        }
            //    }
            //    else
            //    {
            //        GameObject selectedObject = InputController.SelectedObject;

            //        if (selectedObject != null)
            //        {
            //            if (selectedObject.layer == LayerMask.NameToLayer("MorgueCollision"))
            //            {
            //                BodyMorgueActor bodyMorgueActor = selectedObject.GetComponentInParent<BodyMorgueActor>();

            //                if (bodyMorgueActor != null)
            //                {
            //                    IStorage hands = PlayerStorage.GetPlayerHands();
            //                    BodyPartMorgueActor heldBodyPart = hands.GetStorable<BodyPartMorgueActor>();
            //                    if (heldBodyPart != null && EquippedOperatingTool as OperationAttachmentMorgueTool)
            //                    {
            //                        if (selectedObject.tag == heldBodyPart.gameObject.tag)
            //                        {
            //                            IStorable removed = hands.TryRemove(heldBodyPart);
            //                            if (removed != null)
            //                            {
            //                                heldBodyPart.TryConnect(bodyMorgueActor.TorsoMorgueActor);
            //                            }
            //                        }
            //                    }

            //                }


            //            }
            //        }
            //    }

            //}
            if (operating)
            {
                if (OperationManager.Instance.CurrentOperationSite != null)
                {
                    if (_chosenOperationState == null)
                    {
                        BeginOperatingState();
                        return;
                    }
                }
            }
            else 
            {
                // empty handed
                BodyPartMorgueActor bodyPart = InputController.GetSelectedObject<BodyPartMorgueActor>();
                BodyMorgueActor bodyMorgueActor = null;
                if (bodyPart == null)
                {
                    bodyPart = InputController.GetSelectedObjectParent<BodyPartMorgueActor>();

                    if (bodyPart == null)
                    {
                        bodyPart = MorgueManager.Instance.GetBodyPartActorParent(InputController.SelectedObject);
                    }
                }

                if (bodyPart != null)
                {
                    bodyMorgueActor = bodyPart.BodyMorgueActor;
                    // is it a body part that can be inspected? - on operating table?
                    if (bodyPart.IsConnected() && bodyPart.OperationState != null)
                    {
                        OperatingTable opTable = bodyPart.BodyMorgueActor.Stored.GetStorageParent() as OperatingTable;
                        if (opTable != null)
                        {
                            BeginOperatingOverview(opTable, bodyPart);
                            return;
                        }
                    }

                    //OperationDismemberMorgueTool dismemberTool = EquippedOperatingTool as OperationDismemberMorgueTool;
                    //if (dismemberTool != null)
                    //{
                    //    if (bodyPart.IsConnected() && bodyPart.OperationState != null)
                    //    {
                    //        //OperatingTable opTable = bodyPart.BodyMorgueActor.Stored.GetStorageParent() as OperatingTable;
                    //        BeginOperatingState(opTable, bodyPart);
                    //        return;
                    //    }
                    //}
                }

                //holding body parts
                //attach back to body
                GameObject selectedObject = InputController.SelectedObject;

                if (selectedObject != null)
                {
                    if (selectedObject.layer == LayerMask.NameToLayer("MorgueActor"))
                    {
                        if (bodyMorgueActor == null)
                        {
                            bodyMorgueActor = selectedObject.GetComponentInParent<BodyMorgueActor>();
                        }

                        if (bodyMorgueActor != null)
                        {
                            TorsoMorgueActor torsoBodyPart = bodyMorgueActor.TorsoMorgueActor;

                            if (torsoBodyPart != null)
                            {
                                IStorage hands = PlayerStorage.GetPlayerHands();
                                BodyPartMorgueActor heldBodyPart = hands.GetStorable<BodyPartMorgueActor>();
                                if (heldBodyPart != null)//&& EquippedOperatingTool as OperationAttachmentMorgueTool)
                                {
                                    //if (selectedObject.tag == heldBodyPart.gameObject.tag)
                                    {
                                        IStorable removed = hands.TryRemove(heldBodyPart);
                                        if (removed != null)
                                        {
                                            heldBodyPart.TryConnect(bodyMorgueActor.TorsoMorgueActor);
                                        }
                                    }
                                }
                            }
                        }


                    }
                }

                IInteractable interactable = InputController.GetSelectedObject<IInteractable>();
                if (interactable == null)
                {
                    interactable = InputController.GetSelectedObjectParent<IInteractable>();
                }

                if (interactable != null)
                {
                    if (interactable.IsInteractable(this))
                    {
                        interactable.OnInteract(this);
                        return;
                    }
                }

                IStorable storable = InputController.GetSelectedObject<IStorable>();
                if (storable == null)
                {
                    storable = InputController.GetSelectedObjectParent<IStorable>();
                }

                if (storable != null)
                {
                    if (storable.IsStored() == false)
                    {
                        IStorage nextStorage = PlayerStorage.GetNextBestStorage();
                        if (nextStorage != null)
                        {
                            IStorable prevStored = nextStorage.TryRemove(null);
                            if (prevStored != null)
                            {
                                MorgueToolActor oldTool = prevStored.GetStorableParent() as MorgueToolActor;
                                if (oldTool != null)
                                {
                                    ReturnOperatingToolToSlot(oldTool);
                                }
                            }

                            bool stored = nextStorage.TryStore(storable);
                        }
                        return;
                    }
                }

            }
        }

        public void Event_ExamineTool_Pickup()
        {
            _moveVector = Vector3.zero;
            velocity.x = 0f;
            velocity.z = 0f;
            PlayerCharacterAnimator.PlayExamineToolAnimation();
        }

        public void Event_TryEquipTool(MorgueToolActor tool)
        {
            IStorage nextStorage = PlayerStorage.GetNextBestStorage();
            if (nextStorage != null)
            {
                IStorable prevStored = nextStorage.TryRemove(null);
                if (prevStored != null)
                {
                    MorgueToolActor oldTool = prevStored.GetStorableParent() as MorgueToolActor;
                    if (oldTool != null)
                    {
                        ReturnOperatingToolToSlot(oldTool);
                    }
                }

                bool stored = nextStorage.TryStore(tool);

                if (stored)
                {
                    EquippedOperatingTool = tool;
                    tool.gameObject.SetActive(true);
                    tool.transform.localEulerAngles = Vector3.zero;
                }
            }
        }

        public void Event_TryUnequipTool()
        {
            MorgueToolActor tool = EquippedOperatingTool;
            if (tool)
            {
                if (ReturnOperatingToolToSlot(tool))
                {
                    tool.gameObject.SetActive(false);
                }
                else
                {
                    Debug.LogError("Could not return equipped tool to inventory: " + tool.name, tool);
                }
            }
            PlayerCharacterAnimator.PlayExamineSawEndAnimation();
        }

        public IEnumerator PlayerPickupItem(ECollectibleItem collectibleItem)
        {
            //give reward
            bool unlocked = CollectibleManager.Instance.ResolveDeadlineReward(collectibleItem);

            if (unlocked)
            {
                //pause for player animating
                PlayerController pc = PlayerManager.Instance.CurrentPlayerController;
                PlayerCharacterAnimator pca = pc.PlayerCharacterAnimator;

                yield return TaskManager.Instance.WaitForSecondsPool.Get(1.0f);
                
                while (pca.IsAnimationBlockingMovement() || pca.IsAnimationBlockingInput())
                {
                    yield return null;
                }

                pc.Event_TryUnequipTool();
            }
        }

        public void BeginOperatingOverview(OperatingTable opTable, BodyPartMorgueActor bodyPart)
        {
            //EVirtualCameraType cameraType = EVirtualCameraType.OperatingTable_Above;
            //if (bodyPart.OperationCameraType != EVirtualCameraType.NONE)
            //{
            //    cameraType = bodyPart.OperationCameraType;
            //}

            //if (CameraManager.Instance.ActivateVirtualCamera(cameraType))
            //{
                
            //}

            _operatingTable = opTable;

            _bodyPartMorgueActor = bodyPart;

            _chosenOperationState = null;

            OperationManager.Instance.OnStartBodyPartOperationOverview(bodyPart);

            //bodyPart.OperationState.BeginOperationState();

            RequestPlayerControllerState(EPlayerControllerState.Operating);

            //AnimationManager.Instance.StartOperationState(bodyPart);

            BodyMorgueActor storedBody = _operatingTable.GetStorable<BodyMorgueActor>();
            if (storedBody != null)
            {
                storedBody.ToggleCollision(false);
            }
        }

        public void BeginOperatingState()
        {
            //if (CameraManager.Instance.ActivateVirtualCamera(EVirtualCameraType.OperatingTable_Above))
            //{
                
            //}
            if (OperationManager.Instance.CurrentOperationState == null)
            {
                Debug.LogError("No chosen operation state, can't begin op state");
                return;
            }
            MorgueToolActor toolToUse = _playerStorage.GetToolOfType(OperationManager.Instance.CurrentOperationState.OperationType);

            if (toolToUse == null)
            {
                Debug.LogError("No valid tool to equip for operation state! Operation type is: " + OperationManager.Instance.CurrentOperationState.OperationType);
                return;
            }

            if (!toolToUse.OnInteract(this))
            {
                Debug.LogError("Could not equip tool for operation state: " + toolToUse.name, toolToUse);
                return;
            }

            EquippedOperatingTool = toolToUse;
            toolToUse.gameObject.SetActive(true);
            toolToUse.SetVisible(true);

            _chosenOperationState = OperationManager.Instance.CurrentOperationState;

            _bodyPartMorgueActor.StartOperation(_chosenOperationState, this);

            ClearInput();

            AudioManager.Instance.TransitionToSnapshot(EAudioSnapshot.Operation_Calm, 0.5f);
            //_bodyPartMorgueActor.OperationState.BeginOperationState();

            //RequestPlayerControllerState(EPlayerControllerState.Operating);

            AnimationManager.Instance.StartOperationState(_bodyPartMorgueActor);

            //play equip saw animation
            PlayerCharacterAnimator.PlayPickupToolAnimation();

            //BodyMorgueActor storedBody = _operatingTable.GetStorable<BodyMorgueActor>();
            //if (storedBody != null)
            //{
            //    storedBody.ToggleCollision(false);
            //}
        }

        public void EndOperatingState(bool leaveOpEntirely = false)
        {
            //if (CameraManager.Instance.ActivateVirtualCamera(EVirtualCameraType.FirstPersonView_Normal))
            //{

            //}
            FeedbackManager.Instance.StopFeedbackPattern();

            AudioManager.Instance.TransitionToSnapshot(EAudioSnapshot.Default, 0.5f);

            bool leaveOpTable = false;

            if (_bodyPartMorgueActor != null)
            {
                _bodyPartMorgueActor.StopOperation(_chosenOperationState);
                if (_bodyPartMorgueActor.BodyMorgueActor == null)
                {
                    _bodyPartMorgueActor = null;
                    leaveOpTable = true;
                }
            }
            
            if (_chosenOperationState == null)
            {
                leaveOpTable = true;
            }

            if (_chosenOperationState != null)
            {
                _chosenOperationState = null;
                AnimationManager.Instance.EndOperationState(_bodyPartMorgueActor);
            }

            ReturnOperatingToolToSlot(EquippedOperatingTool);

            if (leaveOpTable || leaveOpEntirely)
            {
                if (_operatingTable != null)
                {
                    BodyMorgueActor storedBody = _operatingTable.GetStorable<BodyMorgueActor>();
                    if (storedBody != null)
                    {
                        storedBody.ToggleCollision(true);
                    }
                }

                ClearInput();

                _operatingTable = null;

                //_chosenOperationState = null;

                //AnimationManager.Instance.EndOperationState(_bodyPartMorgueActor);

                _bodyPartMorgueActor = null;

                RequestPlayerControllerState(EPlayerControllerState.Normal);
            }
        }

        public void RequestPlayerControllerState(EPlayerControllerState state)
        {
            if (_playerControllerState != EPlayerControllerState.NONE)
            {
                ExitPlayerControllerState();
            }

            EnterPlayerControllerState(state);
        }

        private void EnterPlayerControllerState(EPlayerControllerState state)
        {
            if (state == EPlayerControllerState.NONE)
            {
                return;
            }

            bool criticalActionSequencePlaying = ActionSequenceManager.Instance.HasCriticalActionSequence;

            CursorLockMode cursorLock = CursorLockMode.Locked;

            MasterPlayerInput mpi = InputManager.Instance.MasterPlayerInput;

            GameInputController gameIC = InputManager.Instance.GetInputController<GameInputController>();

            if (mpi != null)
            {
                switch (state)
                {
                    case EPlayerControllerState.Normal:
                        
                        mpi.Game.Movement.performed += OnMove;
                        mpi.Game.Movement.canceled += OnMove;

                        mpi.Game.Look.performed += OnLook;
                        mpi.Game.Look.canceled += OnLook;

                        mpi.Game.Inventory.performed += OnInventory;
                        break;

                    case EPlayerControllerState.Operating:
                        cursorLock = CursorLockMode.Confined;
                        //mpi.Game.Action.RemoveAllBindingOverrides();
                        mpi.Game.Back.started += Operating_OnBack;

                        mpi.Game.Operating_ActionL.started += Operating_ActionLPressed;
                        mpi.Game.Operating_ActionL.canceled += Operating_ActionLReleased;

                        mpi.Game.Operating_ActionR.started += Operating_ActionRPressed;
                        mpi.Game.Operating_ActionR.canceled += Operating_ActionRReleased;

                        mpi.Game.Operating_Cycle.Enable();
                        //mpi.Game.Operating_Scroll.started += Operating_OnScroll;
                        if (gameIC)
                        {
                            mpi.Game.Operating_Cycle.started += gameIC.Operating_OnCycle;
                        }
                        //mpi.Game.Operating_Scroll.canceled += ctx => _opScroll = 0.0f;

                        
                        mpi.Game.Operating_Navigate.Enable();
                        mpi.Game.Operating_Navigate.performed += Operating_OnNavigate;
                        mpi.Game.Operating_Navigate.canceled += Operating_OnNavigate;

                        if (gameIC)
                        {
                            mpi.Game.Operating_ScrollVert.Enable();
                            mpi.Game.Operating_ScrollHorz.Enable();
                            mpi.Game.Operating_ScrollVert.performed += gameIC.Operating_ScrollVert;
                            mpi.Game.Operating_ScrollVert.canceled += gameIC.Operating_ScrollVert;
                            mpi.Game.Operating_ScrollHorz.performed += gameIC.Operating_ScrollHorz;
                            mpi.Game.Operating_ScrollHorz.canceled += gameIC.Operating_ScrollHorz;
                        }

                        break;
                    case EPlayerControllerState.OpenCoat:
                        cursorLock = CursorLockMode.Confined;

                        mpi.Game.Inventory.performed += OnInventory;
                        mpi.Game.Back.started += OnInventory;
                        break;
                    case EPlayerControllerState.Contracts:
                        cursorLock = CursorLockMode.Confined;

                        Transform contractSnapTarget = ContractsManager.Instance.ContractBook.PlayerSnapTarget;
                        if (!criticalActionSequencePlaying && contractSnapTarget != null)
                        {
                            TrySnapPlayerHolderTo(contractSnapTarget);
                        }

                        StartCoroutine(ContractsManager.Instance.ContractBook.PageLayout.OpenPages());
                        mpi.Game.Movement.performed += OnContracts_Navigate;
                        mpi.Game.Select.started += OnContracts_Select;
                        mpi.Game.Back.started += OnContracts_Back;

                        //ContractsManager.Instance.RefreshContracts();
                        // Resets the active rig back to zero weight smoothly
                        ERigBehaviourType rigBehaviourType = ContractsManager.Instance.ContractRigBehaviour;
                        PlayerCharacterAnimator.TriggerRigTransition(rigBehaviourType, null, 1.0f, 1.5f);

                        SetLeftArmVisible(false);
                        break;

                    case EPlayerControllerState.Hourglass:
                        cursorLock = CursorLockMode.Confined;

                        Transform hourglassSnapTarget = HourglassManager.Instance.HourglassSelector.PlayerSnapTarget;
                        if (!criticalActionSequencePlaying && hourglassSnapTarget != null)
                        {
                            TrySnapPlayerHolderTo(hourglassSnapTarget);
                        }

                        mpi.Game.Movement.performed += OnHourglass_Navigate;
                        mpi.Game.Select.started += OnHourglass_Select;
                        mpi.Game.Back.started += OnHourglass_Back;

                        MorgueManager.Instance.Receptionist.ToggleHidden(true, true);

                        SetLeftArmVisible(false);

                        break;
                    default:
                        break;
                }
            }

            _playerControllerState = state;

            Cursor.lockState = cursorLock; // Lock the cursor to the center of the screen
        }

        private void ExitPlayerControllerState()
        {
            if (_playerControllerState == EPlayerControllerState.NONE)
            {
                return;
            }

            MasterPlayerInput mpi = InputManager.Instance.MasterPlayerInput;

            GameInputController gameIC = InputManager.Instance.GetInputController<GameInputController>();

            if (mpi != null)
            {
                switch (_playerControllerState)
                {
                    case EPlayerControllerState.Normal:
                        
                        mpi.Game.Movement.performed -= OnMove;
                        mpi.Game.Movement.canceled -= OnMove;

                        mpi.Game.Look.performed -= OnLook;
                        mpi.Game.Look.canceled -= OnLook;

                        mpi.Game.Inventory.performed -= OnInventory;
                        break;

                    case EPlayerControllerState.Operating:
                        mpi.Game.Back.started -= Operating_OnBack;

                        mpi.Game.Operating_ActionL.started -= Operating_ActionLPressed;
                        mpi.Game.Operating_ActionL.canceled -= Operating_ActionLReleased;

                        mpi.Game.Operating_ActionR.started -= Operating_ActionRPressed;
                        mpi.Game.Operating_ActionR.canceled -= Operating_ActionRReleased;
                        
                        mpi.Game.Operating_Cycle.Disable();
                        //mpi.Game.Operating_Scroll.started -= Operating_OnScroll;
                        if (gameIC)
                        {
                            mpi.Game.Operating_Cycle.started -= gameIC.Operating_OnCycle;
                        }
                        
                        mpi.Game.Operating_Navigate.Disable();
                        mpi.Game.Operating_Navigate.performed -= Operating_OnNavigate;
                        mpi.Game.Operating_Navigate.canceled -= Operating_OnNavigate;

                        mpi.Game.Operating_ScrollVert.Disable();
                        mpi.Game.Operating_ScrollHorz.Disable();

                        if (gameIC)
                        {
                            mpi.Game.Operating_ScrollVert.performed -= gameIC.Operating_ScrollVert;
                            mpi.Game.Operating_ScrollVert.canceled -= gameIC.Operating_ScrollVert;
                            mpi.Game.Operating_ScrollHorz.performed -= gameIC.Operating_ScrollHorz;
                            mpi.Game.Operating_ScrollHorz.canceled -= gameIC.Operating_ScrollHorz;
                        }

                        break;

                    case EPlayerControllerState.OpenCoat:
                        mpi.Game.Inventory.performed -= OnInventory;
                        mpi.Game.Back.started -= OnInventory;
                        break;

                    case EPlayerControllerState.Contracts:
                        mpi.Game.Movement.performed -= OnContracts_Navigate;
                        mpi.Game.Select.started -= OnContracts_Select;
                        mpi.Game.Back.started -= OnContracts_Back;
                        ERigBehaviourType rigBehaviourType = ContractsManager.Instance.ContractRigBehaviour;
                        //PlayerCharacterAnimator.TriggerRigTransition(rigBehaviourType, null, 0.0f, 1.0f);
                        PlayerCharacterAnimator.SetAllRigWeights();

                        SetLeftArmVisible(true);

                        break;

                    case EPlayerControllerState.Hourglass:
                        mpi.Game.Movement.performed -= OnHourglass_Navigate;
                        mpi.Game.Select.started -= OnHourglass_Select;
                        mpi.Game.Back.started -= OnHourglass_Back;

                        MorgueManager.Instance.Receptionist.ToggleHidden(false, true);

                        SetLeftArmVisible(true);

                        break;

                    default:
                        break;
                }

            }

            _playerControllerState = EPlayerControllerState.NONE;
        }

        public EOperationMinigameState GetToolUserState()
        {
            bool inFreeFlow = ChosenOperationState.OpMinigame.GetInFreeFlow();

            return inFreeFlow ? EOperationMinigameState.FreeFlow : EOperationMinigameState.BuildingMomentum;
        }

        public int GetBuildMomentumCounts()
        {
            bool isOperating = ChosenOperationState != null;
            return isOperating && ChosenOperationState.OpMinigame.CheckOperationState(EOperationMinigameState.BuildingMomentum) ? ChosenOperationState.OpMinigame.GetMomentumChecks() : -1;
        }

        public void TriggerDrowsy()
        {
            VolumeManager.Instance.SetPlayerDrowsy(true);
        }

#region Collectible Item Unlocks
        public void OnItemUnlocked(ECollectibleItem item)
        {
            if (item == ECollectibleItem.TrapDoorKey)
            {
                // Handle TrapDoorKey unlock logic here
                
                GameObject trapDoorKeyActor = CollectibleManager.Instance.GetItemActor(ECollectibleItem.TrapDoorKey);
                MorgueToolActor keyTool = trapDoorKeyActor != null ? trapDoorKeyActor.GetComponent<MorgueToolActor>() : null;

                if (keyTool != null)
                {
                    Event_TryEquipTool(keyTool);
                    Event_ExamineTool_Pickup();
                }
            }
            else if (item == ECollectibleItem.AssistantGift)
            {
                // Handle AssistantGift unlock logic here
                GameObject assistantGiftActor = CollectibleManager.Instance.GetItemActor(ECollectibleItem.AssistantGift);
                MorgueToolActor giftTool = assistantGiftActor != null ? assistantGiftActor.GetComponent<MorgueToolActor>() : null;

                if (giftTool != null)
                {
                    Event_TryEquipTool(giftTool);
                    Event_ExamineTool_Pickup();
                }
            }
        }
#endregion
    }
}

