using System;
using System.Collections;
using System.Collections.Generic;
using _Scripts.Gameplay.Architecture.Managers;
using UnityEngine;

namespace _Scripts._Game.Dialogue{
    
    public enum EDialogueType
    {
        Speech,
        Narration,
        Overview,
        CharacterOverview,
        CharacterWorld,
        World,
        INVALID
    }

    public enum EDialogueEvent
    {
        None = 0,
//Day 0
        Day0_MeetReceptionist_Speech,
        Day0_SawBody_Prompt,
        Day0_StoreBody_Prompt,
        Day0_ReturnToReceptionist_Prompt,
        Day0_Exposition_Speech,
        Day0_Optional_FinishSawingBodyParts_Prompt,
        Day0_Optional_FinishStoringBodyParts_Prompt,
//Day 1
        Day1_ChooseContract_Prompt = 100,
        Day1_ReceptionistQuota_Speech,
        

//Day any
        DayAny_EndWorkReceptionist_Speech = 102,

        DayAny_TrapDoorCharacter_FirstReveal = 1000,

        DayAny_QuotaCheck_0 = 10000,
        DayAny_Quota_Assess_Speech,
        DayAny_Quota_Banking_Speech,
        DayAny_Quota_DayMet_Speech,
        DayAny_Quota_DayMissed_Speech,
        DayAny_Quota_DeadlineMet_Speech,
        DayAny_Quota_DeadlineFailed_Speech,
        DayAny_Quota_DeadlineProgress_Speech,

        DayAny_ChooseDeadline_Intro = 11000,
        DayAny_ChooseDeadline_ShowChoices,
        DayAny_ChooseDeadline_Summary,


//Chapters

        Chapter1_AllDeadlinesFinished_Speech = 100000,
        Chapter1_RevealNightShift_Explanation,

   
        COUNT
    }

    [Serializable]
    public class Phrase
    {
        [SerializeField] private string _text;
        [SerializeField] private bool _receiveInput; // can this phrase receive input
        [SerializeField] private bool _isSkipable; // can we skip to end of phrase with input
        [SerializeField] private bool _isAuto;      // does text move onto next or close automatically?
        [SerializeField] private bool _instantText; // post all text instantly
        [Header("Text speed properties")]
        [SerializeField] private float _textSpeed = 8.0f;
        [SerializeField] private float _fasterTextSpeed = 16.0f;
        [Header("Wait properties")]
        [SerializeField] private float _startOfPhraseWait = 0.5f;
        [SerializeField] private float _endOfPhraseWait = 2.0f;
        [SerializeField] private bool _closeTextBox = false;
        [SerializeField] private bool _requireInputToFinish = false; // wait for A press after text finishes, before the text box closes

        [Header("Speech Properties - to animate character")] 
        [SerializeField]
        private bool _playAnimAtEnd = false; // plays at start by default
        [SerializeField]
        private CharacterAnimation _characterAnimation;

        public Phrase()
        {
            _textSpeed = 48.0f; // chars per second
            _fasterTextSpeed = 64.0f;
            _startOfPhraseWait = 0.5f;
            _endOfPhraseWait = 2.0f;
        }

        public string Text { get { return _text; } }
        public bool ReceiveInput { get { return _receiveInput; } }
        public bool IsSkipable { get { return _isSkipable; } }
        public bool IsAuto { get { return _isAuto; } }
        public bool InstantText { get { return _instantText; } }

        public float TextSpeed { get { return _textSpeed; } }

        public float SecondsPerChar
        {
            get
            {
                return 1 / _textSpeed;
            }
        }
        public float FasterTextSpeed { get { return _fasterTextSpeed; } }
        public float StartOfPhraseWait { get { return _startOfPhraseWait; } }
        public float EndOfPhraseWait { get { return _endOfPhraseWait; } }
        public bool CloseTextBox { get { return _closeTextBox; } }
        public bool RequireInputToFinish { get { return _requireInputToFinish; } }

        public bool PlayAnimAtEnd
        {
            get { return _playAnimAtEnd; }
        }
        public CharacterAnimation CharacterAnimation
        {
            get { return _characterAnimation; }
        }

    }

    [CreateAssetMenu(menuName = "Dialogue/Dialogue")]
    public class ScriptableDialogue : ScriptableObject
    {
        [SerializeField] private EDialogueType _dialogueType;
        [SerializeField]
        private EDialogueEvent _dialogueEvent;

        [SerializeField] private Phrase[] _phrases = { new Phrase() };

        public EDialogueType DialogueType
        {
            get => _dialogueType;
        }
        public EDialogueEvent DialogueEvent { get => _dialogueEvent; }

        public Phrase GetPhrase(int index)
        {
            Phrase phrase = null;

            if (index < _phrases.Length)
            {
                phrase = _phrases[index];
            }

            return phrase;
        }
    }
    
}
