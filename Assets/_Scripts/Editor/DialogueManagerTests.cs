using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using _Scripts._Game.Dialogue;
using _Scripts._Game.Sequencer;
using _Scripts._Game.Sequencer.Dialogue;
using _Scripts.Gameplay.Architecture.Managers;
using _Scripts.Gameplay.General.Identification;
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

    [TestCase(false)]
    [TestCase(true)]
    public void InterruptStopsDialogueAndUnregistersItsOwner(bool grouped)
    {
        var objects = new GameObject("Dialogue interruption test");
        var dialogueObject = new GameObject("Dialogue UI");
        try
        {
            var manager = objects.AddComponent<DialogueManager>();
            var sequencer = objects.AddComponent<SequencerManager>();
            var sequenceObject = new GameObject("Dialogue sequence");
            sequenceObject.transform.SetParent(objects.transform);
            var sequenceId = sequenceObject.AddComponent<RuntimeID>();
            var sequence = sequenceObject.AddComponent<TextSequenceable>();
            SetField(sequence, "_runtimeID", sequenceId);
            SetField(sequence, "_isStarted", true);
            var task = new Task(EmptyRoutine(), false);
            SetField(sequence, "_taskRef", task);

            var tasks = (Dictionary<EDialogueType, Task>)GetField(manager, "_dialogueTasks");
            var sequences = (Dictionary<EDialogueType, TextSequenceable>)GetField(manager, "_dialogueTaskSequences");
            var dialogueObjects = (Dictionary<EDialogueType, GameObject>)GetField(manager, "_textGameObjectDictionary");
            tasks[EDialogueType.Overview] = task;
            sequences[EDialogueType.Overview] = sequence;
            dialogueObjects[EDialogueType.Overview] = dialogueObject;

            Sequenceable owner = sequence;
            if (grouped)
            {
                var groupObject = new GameObject("Dialogue group");
                groupObject.transform.SetParent(objects.transform);
                var groupId = groupObject.AddComponent<RuntimeID>();
                var group = groupObject.AddComponent<SequenceableGroup>();
                SetField(group, "_runtimeID", groupId);
                group._sequenceables.Add(sequence);
                group.Begin();
                owner = group;
            }

            Assert.IsTrue(sequencer.TryRegisterSequence(owner, new SequenceSettings { _freezePlayer = true }));
            manager.StopActiveDialogue();

            Assert.IsFalse(sequence.IsStarted());
            Assert.IsFalse(owner.IsStarted());
            Assert.IsFalse(sequencer.IsSequenceActive);
            Assert.IsFalse(sequencer.FreezeMovement);
            Assert.IsFalse(dialogueObject.activeSelf);
            Assert.IsNull(tasks[EDialogueType.Overview]);
            Assert.IsFalse(sequences.ContainsKey(EDialogueType.Overview));
            Assert.IsNull(GetField(sequence, "_taskRef"));
            sequencer.ManagedTick();
            Assert.IsFalse(sequence.IsStarted());
        }
        finally
        {
            Object.DestroyImmediate(objects);
            Object.DestroyImmediate(dialogueObject);
        }
    }

    [Test]
    public void InterruptAlsoStopsDialogueStartedOutsideTheSequencer()
    {
        var objects = new GameObject("Direct dialogue interruption test");
        try
        {
            var manager = objects.AddComponent<DialogueManager>();
            var sequence = objects.AddComponent<TextSequenceable>();
            var task = new Task(EmptyRoutine(), false);
            task.Finished += sequence.Finished;
            SetField(sequence, "_isStarted", true);
            SetField(sequence, "_taskRef", task);
            ((Dictionary<EDialogueType, Task>)GetField(manager, "_dialogueTasks"))[EDialogueType.Speech] = task;
            ((Dictionary<EDialogueType, TextSequenceable>)GetField(manager, "_dialogueTaskSequences"))[EDialogueType.Speech] = sequence;
            var speechObject = new GameObject("Speech UI");
            speechObject.transform.SetParent(objects.transform);
            ((Dictionary<EDialogueType, GameObject>)GetField(manager, "_textGameObjectDictionary"))[EDialogueType.Speech] = speechObject;

            manager.StopActiveDialogue();

            Assert.IsFalse(sequence.IsStarted());
            Assert.IsNull(GetField(sequence, "_taskRef"));
            speechObject.SetActive(true);
            typeof(Task).GetMethod("TaskFinished", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(task, new object[] { true });
            Assert.IsTrue(speechObject.activeSelf);
        }
        finally
        {
            Object.DestroyImmediate(objects);
        }
    }

    private static IEnumerator EmptyRoutine()
    {
        yield break;
    }

    private static object GetField(object target, string field)
    {
        return target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    }

    private static void SetField(object target, string field, object value)
    {
        target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }
}
