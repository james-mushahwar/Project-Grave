using _Scripts._Game.Dialogue;
using _Scripts.Gameplay.Animate.Rig;
using _Scripts.Gameplay.Architecture.Contracts;
using _Scripts.Gameplay.General.Identification;
using _Scripts.Gameplay.General.Morgue;
using _Scripts.Gameplay.General.Morgue.Bodies;
using _Scripts.Gameplay.General.Morgue.Storage;
using _Scripts.Gameplay.Player.Controller;
using _Scripts.Org;
using MoreMountains.FeedbacksForThirdParty;
using NUnit.Framework;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.Contracts;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using static _Scripts.Gameplay.Architecture.Contracts.ScriptableContractsCollection;

namespace _Scripts.Gameplay.Architecture.Managers {
    
    public enum EContractType
    {
        None,
        Body,
        Parts
    }

    [Serializable]
    public struct FContractReward
    {
        public int _timeCurrency;
        //other rewards like items, unlocks, etc.
    }

    [Serializable]
    public struct FContractRequirement
    {
        public List<EMorgueBodyPart> _bodyPart;
    }

    public interface IMorgueContract
    {
        bool Active { get; }
        bool IsCompleted();
        void ActivateContract(bool set);
        void CompleteContract();
    }

    [Serializable]
    public abstract class MorgueContractBase : IMorgueContract
    {
        private bool _active;
        private bool _completed;

        public bool Active => _active;

        public bool IsCompleted() => _completed;

        public void ActivateContract(bool set) => _active = set;

        public void CompleteContract() => _completed = true;
    }

    [Serializable]
    public class MorgueContract : MorgueContractBase
    {
        private string _uid;
        [SerializeField]
        private EContractType _contractType;

        public EContractType ContractType { get { return _contractType; } }
        //requirements
        [SerializeField]
        private FContractRequirement _requirements;

        public FContractRequirement Requirements { get { return _requirements; } }

        //rewards
        [SerializeField]
        public FContractReward _reward;

        [SerializeField]
        private Texture2D _contractPicture;

        //runtime
        private FContractRequirement _submitted; //progress
        public FContractRequirement Submitted { get { return _submitted; } }

        public string UID
        {
            get { return _uid; }
        }

        public Texture2D ContractPicture { get { return _contractPicture; } }

        // Creates a copy of the base data
        public virtual MorgueContract Clone()
        {
            var clone = (MorgueContract)this.MemberwiseClone(); // Shallow copies fields
            return clone;
        }

        public MorgueContract()
        {
            _uid = Guid.NewGuid().ToString();
            _contractType = EContractType.None;
            _requirements = new FContractRequirement();
            _requirements._bodyPart = new List<EMorgueBodyPart>();
            _submitted = new FContractRequirement();
            _submitted._bodyPart = new List<EMorgueBodyPart>();
            _reward = new FContractReward();
        }

        public MorgueContract(MorgueContract other)
        {
            _uid = Guid.NewGuid().ToString();
            _contractType = other._contractType;
            ActivateContract(other.Active);
            _requirements = other._requirements;
            _submitted = other._submitted;
            _reward = other._reward;
            _contractPicture = other._contractPicture;
        }
    }


    [Serializable]
    public class BodyPartMorgueContract : MorgueContract
    {
        [SerializeField]
        private List<Texture2D> _contractPictures; //multiple textures

        public List<Texture2D> ContractPictures
        {
            get { return _contractPictures; }
        }

        public override MorgueContract Clone()
        {
            var clone = (BodyPartMorgueContract)base.Clone();
            // Deep copy reference types like lists so they don't share data
            clone._contractPictures = new List<Texture2D>(this._contractPictures);
            return clone;
        }
    }
    public interface IContractDisplay
    {
        public void DisplayContract(MorgueContract contract);
        public void HideContract();

        //selected
        public void OnContractSelected();
        public void OnContractUnselected();

        //completed
        public void OnContractCompleted();

        //failed
        public void OnContractFailed();
    }

    public class ContractsManager : GameManager<ContractsManager>, IManager
    {
        private Stack<MorgueContract> _reserveContracts = new Stack<MorgueContract>(); // this is the amount of contracts per day e.g. 8
        private List<MorgueContract> _selectableContracts = new List<MorgueContract>(); // this is the list added from the reserves that stores what contracts are available to scroll through and select
      
        [SerializeField]
        private ScriptableContractsCollection _contractCollection;

        [SerializeField]
        private GameObject _deadlineRewardObject;

        private int _maxReserveContracts = 5;
        private int _maxSelectableContracts = 3; // e.g. only 3 pages at any given time to show up to 3 contracts maximum
        public int MaxSelectableContracts
        {
            get => _maxSelectableContracts;
        }
        public int SelectableContractsCount
        {
            get
            {
                return _selectableContracts.Count;
            }
        }

        private int _playerHighlightedContractIndex = 0;
        public int PlayerHighlightedContractIndex
        {
            get
            {
                if (_playerHighlightedContractIndex < 0)
                {
                    _playerHighlightedContractIndex = SelectableContractsMidpoint;
                }
                return _playerHighlightedContractIndex;
            }
        }

        public int SelectableContractsMidpoint
        {
            get => _selectableContracts.Count / 2;
        }

        public MorgueContract PlayerChosenContract
        {
            get
            {
                if (_isChoosingDeadline || _selectableContracts.Count == 0 || _playerHighlightedContractIndex < 0 || _playerHighlightedContractIndex >= _selectableContracts.Count)
                {
                    return null;
                }

                MorgueContract contract = _selectableContracts[_playerHighlightedContractIndex];

                if (contract == null)
                {
                    return null;
                }

                if (contract.Active == false)
                {
                    return null;
                }

                return contract;
            }
            //get
            //{
            //    if (_officeContractDisplays == null || _officeContractDisplays.Count == 0)
            //    {
            //        return null;
            //    }

            //    MorgueContract contract = _officeContractDisplays.First(x => x.Contract != null).Contract;
            //    return contract;
            //}
        }
        public ContractActor PlayerChosenContractDisplay
        {
            get
            {
                if (PlayerChosenContract != null)
                {
                    return _officeContractDisplays[_playerHighlightedContractIndex];
                }

                return null;
            }
        }

        private ContractBook _contractBook;

        public ContractBook ContractBook
        {
            get
            {
                return _contractBook;
            }
        }
        private List<ContractActor> _officeContractDisplays;
        private List<ContractActor> _deadlineContractDisplays;
        private ContractActor _portableContractDisplay;
        private ContractActor _hookContractDisplay;

        public ContractActor PortableContract
        {
            get { return _portableContractDisplay; }
        }

        public MorgueContract HookContract
        {
            get
            {
                return _hookContractDisplay.Contract;
            }
        }
        public ContractActor HookContractDisplay
        {
            get { return _hookContractDisplay; }
        } 

        #region Deadline Contract
        private ScriptableDeadlineContract _activeDeadlineContract;
        public ScriptableDeadlineContract ActiveDeadlineContract => _activeDeadlineContract;

        // last day (inclusive) to meet the active deadline, 0 when none is active
        private int _deadlineDay;
        public int DeadlineDay
        {
            get
            {
                return _deadlineDay;
            }
        }

        public int DaysRemainingToDeadline
        {
            get
            {
                if (!IsDeadlineContractActive)
                {
                    return 0;
                }
                return Mathf.Max(0, _deadlineDay - MorgueManager.Instance.DayCount + 1);
            }
        }
        public bool IsDeadlineContractActive
        {
            get
            {
                return _activeDeadlineContract != null;
            }
        }
        private List<ScriptableDeadlineContract> _availableDeadlineContracts = new List<ScriptableDeadlineContract>();
        private List<ScriptableDeadlineContract> _deadlineChoices = new List<ScriptableDeadlineContract>();
        private bool _isChoosingDeadline;
        private int _savedHighlightedContractIndex;

        public bool IsChoosingDeadline => _isChoosingDeadline;
        public bool HasAvailableDeadlineContracts => _availableDeadlineContracts.Count > 0;

        // number of contract options currently shown in the book (and by the UI markers)
        public int DisplayedContractsCount => _isChoosingDeadline ? _deadlineChoices.Count : _maxSelectableContracts;
        private int NavigableContractsCount => _isChoosingDeadline ? _deadlineChoices.Count : _selectableContracts.Count;
        #endregion

        private Coroutine _showPortableContractSequence;
        public bool IsClosingContractChoice { get; private set; }
        private EContractDifficulty[][] _contractDifficulty = new EContractDifficulty[5][];

        //Settings
        [SerializeField]
        private bool _usePremadeContracts;

        public bool CanTick
        {
            get
            {
                return gameObject.activeSelf && this.isActiveAndEnabled;
            }
            set => throw new System.NotImplementedException();
        }

        [SerializeField]
        private int _targetDeadlineTimeCurrency = 50;
        public int TargetDeadlineTimeCurrency
        {
            get { return _targetDeadlineTimeCurrency; }
        }

        public int DeadlineChoicesCount
        {
            get
            {
                EChapter currentChapter = ProgressManager.Instance.Chapter;
                int deadlinesDoneThisChapter = ProgressManager.Instance.DeadlinesCompletedThisChapter;

                if (currentChapter == EChapter.Prologue)
                {
                    return Mathf.Max(0, 3 - deadlinesDoneThisChapter);
                }
                if (currentChapter == EChapter.Chapter1)
                {
                    if (deadlinesDoneThisChapter == 0)
                    {
                        return 1;
                    }
                    else
                    {
                        return 2;
                    }
                }
                if (currentChapter == EChapter.Chapter2)
                {
                    return Mathf.Max(0, 3 - deadlinesDoneThisChapter);
                }
                return 0;
            }
        }

        private static ERigBehaviourType GetRigTypeForIndex(int index)
        {
            switch (index)
            {
                case 0: return ERigBehaviourType.Player_ContractPosition1;
                case 1: return ERigBehaviourType.Player_ContractPosition2;
                case 2: return ERigBehaviourType.Player_ContractPosition3;
                default: return ERigBehaviourType.None;
            }
        }

        public ERigBehaviourType ContractRigBehaviour
        {
            get
            {
                if (PlayerHighlightedContractIndex < 0)
                {
                    return ERigBehaviourType.None;
                }

                if (PlayerHighlightedContractIndex == 0)
                {
                    return ERigBehaviourType.Player_ContractPosition1;
                }
                if (PlayerHighlightedContractIndex == 1)
                {
                    return ERigBehaviourType.Player_ContractPosition2;
                }
                if (PlayerHighlightedContractIndex == 2)
                {
                    return ERigBehaviourType.Player_ContractPosition3;
                }
                return ERigBehaviourType.None;
            }
        }

        public void ManagedPostInGameLoad()
        {
            _reserveContracts = new Stack<MorgueContract>();
            _selectableContracts = new List<MorgueContract>();
            _officeContractDisplays = new List<ContractActor>();
            _deadlineContractDisplays = new List<ContractActor>();
            _availableDeadlineContracts.Clear();

            if (_contractCollection == null)
            {
                Debug.LogError("No contract collection assigned on " + name, this);
            }
            else
            {
                foreach (var contract in _contractCollection.GetDeadlineContracts())
                {
                    if (contract == null)
                    {
                        Debug.LogWarning("Missing deadline contract in collection on " + name, this);
                        continue;
                    }

                    _availableDeadlineContracts.Add(contract);
                }

                if (_availableDeadlineContracts.Count == 0)
                {
                    Debug.LogError("No deadline contracts configured on " + name, this);
                }
            }

            for (int i = 0; i < _contractDifficulty.Length; i++)
            {
                _contractDifficulty[i] = new EContractDifficulty[10]; // Each row gets 10 columns
            }

            _contractDifficulty[0][0] = EContractDifficulty.Easy;
            _contractDifficulty[0][1] = EContractDifficulty.Easy;
            _contractDifficulty[0][2] = EContractDifficulty.Easy;
            _contractDifficulty[0][3] = EContractDifficulty.Easy;
            _contractDifficulty[0][4] = EContractDifficulty.Easy;

            _contractDifficulty[1] = _contractDifficulty[0];
            _contractDifficulty[2] = _contractDifficulty[0];
            _contractDifficulty[3] = _contractDifficulty[0];
            _contractDifficulty[4] = _contractDifficulty[0];

            List<ContractActor> contractDisplays = FindObjectsByType<ContractActor>(FindObjectsSortMode.None).ToList();
            foreach (var contractDisplay in contractDisplays)
            {
                if (contractDisplay.tag == "Contract_Portable")
                {
                    contractDisplay.Setup();
                    _portableContractDisplay = contractDisplay;
                }

                if (contractDisplay.tag == "Contract_Hook")
                {
                    contractDisplay.Setup();
                    _hookContractDisplay = contractDisplay;
                }
            }

            _deadlineRewardObject = GameObject.FindGameObjectWithTag("Deadline_Reward");
            if (_deadlineRewardObject != null)
            {
                _deadlineRewardObject.SetActive(false);
            }

            _contractBook = FindAnyObjectByType<ContractBook>();
            if (_contractBook)
            {
                foreach(var page in _contractBook.ContractPages) 
                {
                    page.RigType = GetRigTypeForIndex(_officeContractDisplays.Count);
                    page.Setup();
                    _officeContractDisplays.Add(page);
                }
                foreach (var page in _contractBook.DeadlineContractPages)
                {
                    page.RigType = GetRigTypeForIndex(_deadlineContractDisplays.Count);
                    page.Setup();
                    _deadlineContractDisplays.Add(page);
                }
                _contractBook.Disable();
            }

            //if (GameStateManager.Instance.IsPlayingFullGame && _officeContractDisplays.Count > 0)
            //{
            //    //GenerateContracts();
            //}
            ActionSequenceManager.Instance.TryAssignEventRoutine(EActionSequenceEvent.DayAny_ChooseDeadline_Intro, ChooseDeadline_Intro);
            ActionSequenceManager.Instance.TryAssignEventRoutine(EActionSequenceEvent.DayAny_ChooseDeadline_ShowChoices, ChooseDeadline_ShowChoices);
            ActionSequenceManager.Instance.TryAssignEventRoutine(EActionSequenceEvent.DayAny_ChooseDeadline_Summary, ChooseDeadline_Summary);
        }

        #region Event routines
        private IEnumerator ChooseDeadline_Intro()
        {
            EDialogueEvent dialogueEvent = EDialogueEvent.DayAny_ChooseDeadline_Intro;

            if (!DialogueManager.Instance.TryPlayDialogue(dialogueEvent))
            {
                Debug.LogError("Cannot start daily balance check dialogue " + dialogueEvent + " on " + name, this);
            }

            while (DialogueManager.Instance.IsPlayingDialogue(dialogueEvent))
            {
                yield return null;
            }

            ActionSequenceManager.Instance.TryUnpauseActionSequence(EActionSequencePauseReason.Dialogue);
        }
        private IEnumerator ChooseDeadline_ShowChoices()
        {
            PlayerController pc = PlayerManager.Instance.CurrentPlayerController;

            if (!BeginDeadlineChoice())
            {
                yield break;
            }

            pc.RequestPlayerControllerState(EPlayerControllerState.Contracts);
            CameraManager.Instance.ActivateVirtualCamera(_contractBook.RuntimeID, EVirtualCameraType.Contract_Book_Overview);
            
            yield return TaskManager.Instance.WaitForSecondsPool.Get(1.0f);

            while (CameraManager.Instance.IsCameraInTransition())
            {
                yield return null;
            }

            while (_isChoosingDeadline)
            {
                // keep the player in the book until they pick a deadline
                if (pc.PlayerControllerState != EPlayerControllerState.Contracts && !CameraManager.Instance.IsCameraInTransition())
                {
                    pc.RequestPlayerControllerState(EPlayerControllerState.Contracts);
                }
                yield return null;
            }

            pc.RequestPlayerControllerState(EPlayerControllerState.Normal);

            pc.TogglePlayerCharacterHolder(false); // hide

            CameraManager.Instance.ActivateVirtualCamera(HourglassManager.Instance.HourglassSelector.ReceptionistCamera.VirtualCamera);

            yield return TaskManager.Instance.WaitForSecondsPool.Get(1.0f);

            while (CameraManager.Instance.IsCameraInTransition())
            {                    
                yield return null;
            }

            ActionSequenceManager.Instance.TryUnpauseActionSequence(EActionSequencePauseReason.PlayerChoice);

        }

        private bool BeginDeadlineChoice()
        {
            _deadlineChoices.Clear();

            if (_deadlineContractDisplays.Count == 0)
            {
                Debug.LogError("No deadline contract displays assigned on " + name, this);
                return false;
            }

            if (_contractCollection == null)
            {
                Debug.LogError("No contract collection assigned on " + name, this);
                return false;
            }

            if (Mathf.Min(_availableDeadlineContracts.Count, DeadlineChoicesCount) > _deadlineContractDisplays.Count)
            {
                Debug.LogWarning("Not enough deadline contract displays for all configured choices on " + name, this);
            }
            for (int i = 0; i < _availableDeadlineContracts.Count && _deadlineChoices.Count < DeadlineChoicesCount && _deadlineChoices.Count < _deadlineContractDisplays.Count; i++)
            {
                _deadlineChoices.Add(_availableDeadlineContracts[i]);
            }

            if (_deadlineChoices.Count == 0)
            {
                Debug.LogError("No deadline contracts available to choose from on " + name, this);
                return false;
            }

            _savedHighlightedContractIndex = _playerHighlightedContractIndex;
            _playerHighlightedContractIndex = 0;
            _isChoosingDeadline = true;
            _contractBook.Enable();
            RefreshContracts();
            return true;
        }

        private void ChooseDeadlineContract()
        {
            if (_playerHighlightedContractIndex < 0 || _playerHighlightedContractIndex >= _deadlineChoices.Count)
            {
                return;
            }

            ScriptableDeadlineContract chosen = _deadlineChoices[_playerHighlightedContractIndex];
            _activeDeadlineContract = chosen;
            _targetDeadlineTimeCurrency = chosen.TargetTimeBanked;
            _deadlineDay = MorgueManager.Instance.DayCount + chosen.DeadlineDays - 1;

            _isChoosingDeadline = false;
            _deadlineChoices.Clear();
            _playerHighlightedContractIndex = _savedHighlightedContractIndex;
            RefreshContracts();

            if (PlayerManager.Instance.CurrentPlayerController != null)
            {
                PlayerManager.Instance.CurrentPlayerController.LeaveContractView();
            }
        }
        private IEnumerator ChooseDeadline_Summary()
        {
            EDialogueEvent dialogueEvent = EDialogueEvent.DayAny_ChooseDeadline_Summary;

            if (!DialogueManager.Instance.TryPlayDialogue(dialogueEvent))
            {
                Debug.LogError("Cannot start daily balance check dialogue " + dialogueEvent + " on " + name, this);
            }

            while (DialogueManager.Instance.IsPlayingDialogue(dialogueEvent))
            {
                yield return null;
            }

            CharacterAnimation anim = new CharacterAnimation(EMorgueCharacter.Receptionist, EMorgueCharacterAnimationType.None, true);
            AnimationManager.Instance.AnimateCharacter(anim);

            PlayerController pc = PlayerManager.Instance.CurrentPlayerController;
            if (pc != null)
            {
                pc.TogglePlayerCharacterHolder(true);
            }

            ShowDeadlineReward(false);
            ActionSequenceManager.Instance.TryUnpauseActionSequence(EActionSequencePauseReason.Dialogue);
        }

        public void CompleteDeadlineContract()
        {
            if (_activeDeadlineContract == null || !_availableDeadlineContracts.Remove(_activeDeadlineContract))
            {
                Debug.LogError("Cannot complete an unavailable deadline contract on " + name, this);
            }
        }

        public void ResetDeadline()
        {
            _activeDeadlineContract = null;
        }
        #endregion

        public void ManagedTick()
        { 
            foreach(var contractDisplay in _officeContractDisplays) 
            {
                contractDisplay.ManagedTick();
            }
            foreach (var contractDisplay in _deadlineContractDisplays)
            {
                contractDisplay.ManagedTick();
            }

            if (_portableContractDisplay)
            {
                _portableContractDisplay.ManagedTick();
            }
        }

        public void ShowPortableContract()
        {
            if (MorgueManager.Instance.IsTutorialDay)
            {
                return;
            }

            if (PlayerChosenContract == null)
            {
                Debug.LogWarning("No contract to show right now :O");
            }

            if (_showPortableContractSequence == null)
            {
                _showPortableContractSequence = StartCoroutine(ShowPortableContractSequence());
            }
        }

        private System.Collections.IEnumerator ShowPortableContractSequence()
        {
            _portableContractDisplay.Enable();
            _portableContractDisplay.DisplayContract(PlayerChosenContract);

            yield return TaskManager.Instance.WaitForSecondsPool.Get(5.0f);

            _portableContractDisplay.Disable();
            _showPortableContractSequence = null;

            yield return null;
        }

        public void GenerateContracts(bool clearReservedContracts = true)
        {
            if (_usePremadeContracts)
            {
                int dayCount = MorgueManager.Instance.DayCount - 1;

                for (int i = _reserveContracts.Count; i < _maxReserveContracts; i++)
                {
                    int index = i;

                    UnityEngine.Random.InitState(i * MorgueManager.Instance.DayCount);

                    EContractDifficulty difficulty = _contractDifficulty[dayCount][index];

                    //get full body contracts
                    MorgueContract newContract = _contractCollection.GetMorgueContract<MorgueContract>(difficulty);

                    if (newContract != null)
                    {
                        _reserveContracts.Push(newContract);
                    }
                }

                while (_selectableContracts.Count < _maxSelectableContracts && _reserveContracts.Count > 0)
                {
                    _reserveContracts.TryPop(out MorgueContract contract);

                    if (contract != null)
                    {
                        _selectableContracts.Add(contract);
                    }
                }

                // generate hook contract
                if (_hookContractDisplay != null)
                {
                    if (_hookContractDisplay.Contract == null || _hookContractDisplay.Contract.IsCompleted())
                    {
                        // new hook contract
                        UnityEngine.Random.InitState(MorgueManager.Instance.DayCount);

                        EContractDifficulty difficulty = _contractDifficulty[dayCount][0];
                        BodyPartMorgueContract newContract = _contractCollection.GetMorgueContract<BodyPartMorgueContract>(difficulty);

                        _hookContractDisplay.DisplayContract(newContract);
                    }
                }
            }

            RefreshContracts();
        }

        public void RefreshContracts()
        {
            if (PlayerChosenContract == null)
            {
                _contractBook.Enable();
            }
            if (_isChoosingDeadline)
            {
                foreach (var display in _officeContractDisplays)
                {
                    display.HideContract();
                }
                for (int i = 0; i < _deadlineContractDisplays.Count; i++)
                {
                    _deadlineContractDisplays[i].DisplayDeadlineContract(i < _deadlineChoices.Count ? _deadlineChoices[i] : null);
                }
                return;
            }

            foreach (var display in _deadlineContractDisplays)
            {
                display.HideContract();
            }

            int displayCount = _officeContractDisplays.Count;
            if (displayCount == 0)
            {
                Debug.LogError("No body contract displays assigned on " + name, this);
                return;
            }

            int startingIndex = _playerHighlightedContractIndex / displayCount;

            for (int i = 0; i < displayCount; i++)
            {
                ContractActor display = _officeContractDisplays[i];

                MorgueContract indexedContract = null;
                int index = (startingIndex * displayCount) + i;
                if (index < _selectableContracts.Count)
                {
                    indexedContract = _selectableContracts[index];
                }

                if (display != null)
                {
                    if (indexedContract != null)
                    {
                        display.DisplayContract(indexedContract);   
                    }
                    else
                    {
                        display.DisplayContract(null);
                        Debug.LogWarning("No more contracts left for " + display.name);
                    }
                }
            }
        }

        public Transform GetContractPointingTransform()
        {
            if (_playerHighlightedContractIndex < 0)
            {
                return null;
            }

            List<ContractActor> displays = _isChoosingDeadline ? _deadlineContractDisplays : _officeContractDisplays;
            return _playerHighlightedContractIndex < displays.Count ? displays[_playerHighlightedContractIndex].GetPointTransform : null;
        }

        public void NextContractHighlighted()
        {

        }

        public ContractActor GetContractActor(MorgueContract contract)
        {
            if (contract == null)
            {
                return null;
            }

            ContractActor contractActor = _officeContractDisplays.First(x => x.Contract == contract);

            return contractActor;
        }

        public bool OnSubmission(ISubmission submissionObj)
        {
            if (submissionObj == null)
            {
                return false;
            }

            bool hookSubmission = submissionObj is GroupMorgueStorage;

            bool correctSubmission = submissionObj.OnSubmitted(hookSubmission ? HookContract : PlayerChosenContract);
            if (!correctSubmission)
            {
                Debug.Log("Incorrect submission for " + submissionObj.ToString());
                return false;
            }

            Debug.Log("Correct submission for " + submissionObj.ToString());
            submissionObj.ClearSubmission();
            CompleteContract(hookSubmission);
            return true;
        }

        public void CompleteContract(bool hookContract)
        {
            if (hookContract)
            {
                HookContract.CompleteContract();

                CollectibleManager.Instance.AddCurrency(HookContract._reward._timeCurrency);
            }
            else
            {
                if (PlayerChosenContract != null)
                {
                    ShowPortableContract();

                    PlayerChosenContract.CompleteContract();

                    // pay/reward player
                    CollectibleManager.Instance.AddCurrency(PlayerChosenContract._reward._timeCurrency);

                    //remove old contract
                    _selectableContracts.Remove(PlayerChosenContract);
                    _playerHighlightedContractIndex = SelectableContractsMidpoint;
                    //ContractActor contractActor = GetContractActor(PlayerChosenContract);

                    //if (contractActor != null)
                    //{
                    //    contractActor.RemoveContract();
                    //}
                }
            }

            //target next contract
            RefreshContracts();
        }

        public void Echo_ContractRequirements()
        {
            if (PlayerChosenContract != null)
            {
                Debug.Log("Contract type: " + PlayerChosenContract.ContractType);
                foreach (EMorgueBodyPart bodyPartType in PlayerChosenContract.Requirements._bodyPart)
                {
                    Debug.Log("Required: " + bodyPartType.ToString());

                }
            }
        }

        public void ChooseContract()
        {
            if (IsClosingContractChoice)
            {
                return;
            }

            if (_isChoosingDeadline)
            {
                if (_playerHighlightedContractIndex < 0 || _playerHighlightedContractIndex >= _deadlineChoices.Count)
                {
                    return;
                }
            }
            else
            {
                if (_playerHighlightedContractIndex == -1)
                {
                    _playerHighlightedContractIndex = SelectableContractsMidpoint;
                }

                if (_playerHighlightedContractIndex < 0 ||
                    _playerHighlightedContractIndex >= _selectableContracts.Count ||
                    _selectableContracts[_playerHighlightedContractIndex] == null ||
                    _selectableContracts[_playerHighlightedContractIndex].Active)
                {
                    return;
                }
            }

            IsClosingContractChoice = true;
            StartCoroutine(ChooseContractAfterClosing());
        }

        private IEnumerator ChooseContractAfterClosing()
        {
            yield return _contractBook.PageLayout.ClosePages();
            FinishChoosingContract();
            IsClosingContractChoice = false;
        }

        private void FinishChoosingContract()
        {
            if (_isChoosingDeadline)
            {
                ChooseDeadlineContract();
                return;
            }

            if (_playerHighlightedContractIndex == -1)
            {
                _playerHighlightedContractIndex = SelectableContractsMidpoint;
            }

            if (_playerHighlightedContractIndex >= 0 && _playerHighlightedContractIndex < _selectableContracts.Count)
            {
                MorgueContract contract = _selectableContracts[_playerHighlightedContractIndex];

                if (contract != null)
                {
                    if (contract.Active == false)
                    {
                        MorgueContract beforeContract = PlayerChosenContract;
                        if (beforeContract != null)
                        {
                            beforeContract.ActivateContract(false);
                        }

                        contract.ActivateContract(true);
                        RefreshContracts();
                        Echo_ContractRequirements();

                        if (PlayerManager.Instance.CurrentPlayerController != null)
                        {
                            //leave book, show chosen contract
                            PlayerManager.Instance.CurrentPlayerController.LeaveContractView();
                            ShowPortableContract();
                        }

                        if (MorgueManager.Instance.WorkTimeActive == false)
                        {
                            MorgueManager.Instance.StartWorkingDay();
                        }

                        MorgueManager.Instance.SpawnBodySequenceCommand(true, false);
                    }
                }
            }
        }

        public void SelectNextContract(bool goRight)
        {
            int attempts = 0;
            int increment = goRight ? 1 : -1;            

            _playerHighlightedContractIndex += increment;

            if (_playerHighlightedContractIndex < 0)
            {
                _playerHighlightedContractIndex = NavigableContractsCount - 1;

            }
            else if (_playerHighlightedContractIndex >= NavigableContractsCount)
            {
                _playerHighlightedContractIndex = 0;
            }

            Debug.Log("Chosen contract display is: " + _playerHighlightedContractIndex);
                //ContractActor contractActor = _selectableContracts[_playerHighlightedContractIndex];
                //if (contractActor != null)
                //{
                //    if (contractActor.Contract != null)
                //    {
                //        break;
                //    }
                //}
            RefreshContracts();
            Echo_ContractRequirements();
        }

        public void ClearSelectedContract(MorgueContract specificContract = null, bool refreshContracts = true)
        {
            MorgueContract beforeContract = specificContract != null ? specificContract : PlayerChosenContract;
            if (beforeContract != null)
            {
                beforeContract.ActivateContract(false);
            }
            _playerHighlightedContractIndex = -1;

            if (refreshContracts)
            {
                RefreshContracts();
            }
        }

#region DeadlineReward
        public void ShowDeadlineReward(bool show)
        {
            if (_deadlineRewardObject != null)
            {
                _deadlineRewardObject.SetActive(show);
            }
        }
#endregion
    }
    
}
