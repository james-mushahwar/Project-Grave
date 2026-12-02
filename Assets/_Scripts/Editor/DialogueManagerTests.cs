using System.Collections.Generic;
using System.Reflection;
using _Scripts._Game.Dialogue;
using _Scripts._Game.Sequencer.Dialogue;
using _Scripts.Gameplay.Architecture.Managers;
using NUnit.Framework;
using UnityEngine;

public class DialogueManagerTests
{
    [Test]
    public void IsPlayingDialogueChecksTheRequestedEvent()
    {
        var gameObject = new GameObject("DialogueManagerTests");
        var dialogue = ScriptableObject.CreateInstance<ScriptableDialogue>();
        try
        {
            var manager = gameObject.AddComponent<DialogueManager>();
            var sequences = (Dictionary<EDialogueType, TextSequenceable>)typeof(DialogueManager)
                .GetField("_dialogueTaskSequences", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(manager);
            var sequence = gameObject.AddComponent<TextSequenceable>();
            SetField(dialogue, "_dialogueEvent", EDialogueEvent.Day0_SawBody_Prompt);
            SetField(sequence, "_scriptableDialogue", dialogue);
            sequences[EDialogueType.Speech] = sequence;

            Assert.IsFalse(manager.IsPlayingDialogue(EDialogueEvent.Day0_SawBody_Prompt));

            SetField(sequence, "_isStarted", true);
            Assert.IsTrue(manager.IsPlayingDialogue(EDialogueEvent.Day0_SawBody_Prompt));
            Assert.IsFalse(manager.IsPlayingDialogue(EDialogueEvent.Day0_StoreBody_Prompt));
            Assert.IsFalse(manager.IsPlayingDialogue(EDialogueEvent.None));

            SetField(dialogue, "_dialogueEvent", EDialogueEvent.Day0_StoreBody_Prompt);
            Assert.IsFalse(manager.IsPlayingDialogue(EDialogueEvent.Day0_SawBody_Prompt));
            Assert.IsTrue(manager.IsPlayingDialogue(EDialogueEvent.Day0_StoreBody_Prompt));

            SetField(sequence, "_isComplete", true);
            Assert.IsFalse(manager.IsPlayingDialogue(EDialogueEvent.Day0_StoreBody_Prompt));

            SetField(sequence, "_isComplete", false);
            sequence.Stop();
            Assert.IsFalse(manager.IsPlayingDialogue(EDialogueEvent.Day0_StoreBody_Prompt));

            SetField(sequence, "_isStarted", true);
            sequences[EDialogueType.Speech] = null;
            Assert.IsFalse(manager.IsPlayingDialogue(EDialogueEvent.Day0_StoreBody_Prompt));
        }
        finally
        {
            Object.DestroyImmediate(gameObject);
            Object.DestroyImmediate(dialogue);
        }
    }

    private static void SetField(object target, string field, object value)
    {
        target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }
}
