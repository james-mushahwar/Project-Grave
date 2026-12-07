using _Scripts._Game.Dialogue;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using _Scripts._Game.General;
using _Scripts.Gameplay.Architecture.Managers;
using TMPro;
using UnityEngine;
using _Scripts.Gameplay.Dialogue;

namespace _Scripts._Game.UI.Dialogue{
    
    public class TypewriterEffect : BaseWriterEffect
    {
        [SerializeField] private float _defaultCharPerSecond;

        public override IEnumerator TypeText(string textToType, TMP_Text textLabel, bool requireInput = false)
        {
            textLabel.text = "";
            float t = 0;
            int charIndex = 0;
            textToType = DialogueFlagProcessor.Process(textToType);

            while (charIndex < textToType.Length)
            {
                t += Time.fixedDeltaTime * _defaultCharPerSecond;
                int newcharIndex = Mathf.FloorToInt(t);

                if (newcharIndex > charIndex)
                {
                    charIndex = Mathf.Clamp(newcharIndex, 0, textToType.Length);

                    textLabel.text = textToType.Substring(0, charIndex);
                }

                yield return null;
            }
        }

        public override IEnumerator TypeText(Phrase phrase, TMP_Text textLabel, bool requireInput = false)
        {
            textLabel.text = "";
            float t = 0;
            int charIndex = 0;
            string textToType = DialogueFlagProcessor.Process(phrase.Text);

            //Debug.Log("Started typing text");

            if (phrase.StartOfPhraseWait > 0.0f)
            {
                //Debug.Log("Wait before");

                yield return TaskManager.Instance.WaitForSecondsPool.Get(phrase.StartOfPhraseWait);
            }

            if (phrase.InstantText)
            {
                //Debug.Log("Paste all text");

                textLabel.text = textToType;
            }
            else
            {
                while (charIndex < textToType.Length)
                {
                    t += Time.fixedDeltaTime * phrase.SecondsPerChar;

                    //int newcharIndex = Mathf.FloorToInt(t);

                    //if (newcharIndex > charIndex)
                    //{
                    //    charIndex = Mathf.Clamp(newcharIndex, 0, textToType.Length);

                    //    textLabel.text = textToType.Substring(0, charIndex);
                    //    Debug.Log(name + " text is: " + textLabel.text);
                    //}
                    int newcharIndex = charIndex;
                    newcharIndex++;
                    charIndex = Mathf.Clamp(newcharIndex, 0, textToType.Length);

                    textLabel.text = textToType.Substring(0, charIndex);
                    //Debug.Log(name + " text is: " + textLabel.text);

                    yield return TaskManager.Instance.WaitForSecondsPool.Get(phrase.SecondsPerChar);
                }
            }

            if (phrase.EndOfPhraseWait > 0.0f)
            {
                //Debug.Log("Wait after");
                yield return TaskManager.Instance.WaitForSecondsPool.Get(phrase.EndOfPhraseWait);
            }

            if (requireInput || phrase.RequireInputToFinish)
            {
                // Wait for a fresh A (south) press; the manager flag stops the player controller consuming it first
                DialogueManager.Instance.BeginWaitForInput();
                var inputController = InputManager.Instance.InputController;
                inputController.NullifyInput(EInputType.SButton);
                try
                {
                    while (!inputController.CheckAndNullifyInput(EInputType.SButton))
                    {
                        yield return null;
                    }
                }
                finally
                {
                    DialogueManager.Instance.EndWaitForInput();
                }
            }

            if (!phrase.IsAuto)
            {
                while (true) //(UIManager.Instance.IsSouthButtonPressed == false)
                {
                    //Debug.Log("South button is not pressed");
                    yield return null;
                }
                //UIManager.Instance.NullifyInput(EInputType.SButton);
            }

            textLabel.text = "";
            Debug.Log(name + " text is finished");

        }
    }
}
