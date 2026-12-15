using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using _Scripts._Game.Dialogue;
using _Scripts._Game.Sequencer;
using _Scripts._Game.Sequencer.Dialogue;
using _Scripts._Game.UI.Dialogue;
using _Scripts.Gameplay.Architecture.Managers;
using _Scripts.Gameplay.Dialogue;
using _Scripts.Gameplay.General.Identification;
using _Scripts.Org;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

public class DialogueManagerTests
{
    [Test]
    public void DialogueFlagsReplaceOnlySlashPrefixedMatches()
    {
        var gameObject = new GameObject("Dialogue flag test");
        try
        {
            gameObject.AddComponent<ContractsManager>();
            string text = "DAYS_REMAINING /DAYS_REMAININ /DAYS_REMAINING//" +
                          "DAYS_REMAINING /TARGET_TIME_BANKED /DEADLINE_TITLE end";

            Assert.AreEqual("DAYS_REMAINING /DAYS_REMAININ 0/0 50  end", DialogueFlagProcessor.Process(text));
        }
        finally
        {
            Object.DestroyImmediate(gameObject);
        }
    }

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

    [Test]
    public void FailedStandaloneStartUnregistersSequence()
    {
        var objects = new GameObject("Failed standalone dialogue test");
        var dialogue = ScriptableObject.CreateInstance<ScriptableDialogue>();
        try
        {
            var manager = objects.AddComponent<DialogueManager>();
            var sequencer = objects.AddComponent<SequencerManager>();
            var sequenceId = objects.AddComponent<RuntimeID>();
            var sequence = objects.AddComponent<TextSequenceable>();
            SetField(sequence, "_runtimeID", sequenceId);
            SetField(sequence, "_scriptableDialogue", dialogue);
            SetField(dialogue, "_dialogueEvent", EDialogueEvent.Day0_SawBody_Prompt);
            ((Dictionary<EDialogueEvent, List<TextSequenceable>>)GetField(manager, "_dialoguesDictionary"))
                [EDialogueEvent.Day0_SawBody_Prompt] = new List<TextSequenceable> { sequence };

            LogAssert.Expect(LogType.Error, "Cannot post dialogue: no text box is registered for Speech");
            LogAssert.Expect(LogType.Error, "Could not start dialogue on Failed standalone dialogue test");
            Assert.IsFalse(manager.TryPlayDialogue(EDialogueEvent.Day0_SawBody_Prompt));
            Assert.IsFalse(sequence.IsStarted());
            Assert.IsFalse(sequencer.IsSequenceActive);
        }
        finally
        {
            Object.DestroyImmediate(objects);
            Object.DestroyImmediate(dialogue);
        }
    }

    [UnityTest]
    public IEnumerator StandaloneDialoguePlaysAllPhrasesAndReplacementStopsThePreviousSequence()
    {
        yield return new EnterPlayMode();

        var objects = new GameObject("Standalone dialogue test");
        var firstDialogue = ScriptableObject.CreateInstance<ScriptableDialogue>();
        var secondDialogue = ScriptableObject.CreateInstance<ScriptableDialogue>();
        var dialogueSingleton = typeof(Singleton<DialogueManager>).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
        var sequencerSingleton = typeof(Singleton<SequencerManager>).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
        var taskSingleton = typeof(Singleton<TaskManager>).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
        object previousDialogueManager = dialogueSingleton.GetValue(null);
        object previousSequencer = sequencerSingleton.GetValue(null);
        object previousTaskManager = taskSingleton.GetValue(null);
        float previousTimeScale = Time.timeScale;
        try
        {
            dialogueSingleton.SetValue(null, null);
            sequencerSingleton.SetValue(null, null);
            taskSingleton.SetValue(null, null);
            Time.timeScale = 1f;

            var manager = objects.AddComponent<DialogueManager>();
            manager.enabled = false;
            var sequencer = objects.AddComponent<SequencerManager>();
            var taskManager = objects.AddComponent<TaskManager>();
            taskManager.ManagedPreInGameLoad();
            var writer = objects.AddComponent<TypewriterEffect>();
            SetField(manager, "_writerEffects", new BaseWriterEffect[] { writer });

            var textObject = new GameObject("Dialogue text");
            textObject.transform.SetParent(objects.transform);
            var text = textObject.AddComponent<TextMeshPro>();
            ((Dictionary<EDialogueType, GameObject>)GetField(manager, "_textGameObjectDictionary"))[EDialogueType.Speech] = textObject;
            ((Dictionary<EDialogueType, TMP_Text>)GetField(manager, "_textBoxDictionary"))[EDialogueType.Speech] = text;

            var firstSequence = CreateSequence(objects, firstDialogue, EDialogueEvent.Day0_SawBody_Prompt, "First one", "First two");
            var secondSequence = CreateSequence(objects, secondDialogue, EDialogueEvent.Day0_StoreBody_Prompt, "Second one", "Second two");
            var dialogues = (Dictionary<EDialogueEvent, List<TextSequenceable>>)GetField(manager, "_dialoguesDictionary");
            dialogues[EDialogueEvent.Day0_SawBody_Prompt] = new List<TextSequenceable> { firstSequence };
            dialogues[EDialogueEvent.Day0_StoreBody_Prompt] = new List<TextSequenceable> { secondSequence };

            Assert.IsTrue(manager.TryPlayDialogue(EDialogueEvent.Day0_SawBody_Prompt));
            Assert.IsTrue(manager.IsPlayingDialogue(EDialogueEvent.Day0_SawBody_Prompt));
            LogAssert.Expect(LogType.Warning, "Cannot start dialogue: the sequence is already playing on First one");
            Assert.IsFalse(manager.TryPlayDialogue(EDialogueEvent.Day0_SawBody_Prompt));

            float timeout = Time.realtimeSinceStartup + 5f;
            while (text.text != "First two" && Time.realtimeSinceStartup < timeout)
            {
                sequencer.ManagedTick();
                yield return null;
            }
            Assert.AreEqual("First two", text.text);
            Assert.IsTrue(manager.IsPlayingDialogue(EDialogueEvent.Day0_SawBody_Prompt));

            Assert.IsTrue(manager.TryPlayDialogue(EDialogueEvent.Day0_StoreBody_Prompt));
            Assert.IsFalse(firstSequence.IsStarted());
            Assert.IsFalse(manager.IsPlayingDialogue(EDialogueEvent.Day0_SawBody_Prompt));
            Assert.IsTrue(manager.IsPlayingDialogue(EDialogueEvent.Day0_StoreBody_Prompt));

            bool sawFirst = false;
            bool sawSecond = false;
            timeout = Time.realtimeSinceStartup + 5f;
            while (manager.IsPlayingDialogue(EDialogueEvent.Day0_StoreBody_Prompt) && Time.realtimeSinceStartup < timeout)
            {
                sequencer.ManagedTick();
                sawFirst |= text.text == "Second one";
                sawSecond |= text.text == "Second two";
                yield return null;
            }
            Assert.IsTrue(sawFirst);
            Assert.IsTrue(sawSecond);
            Assert.IsFalse(manager.IsPlayingDialogue(EDialogueEvent.Day0_StoreBody_Prompt));
            Assert.IsFalse(sequencer.IsSequenceActive);
        }
        finally
        {
            Object.DestroyImmediate(objects);
            Object.DestroyImmediate(firstDialogue);
            Object.DestroyImmediate(secondDialogue);
            dialogueSingleton.SetValue(null, previousDialogueManager);
            sequencerSingleton.SetValue(null, previousSequencer);
            taskSingleton.SetValue(null, previousTaskManager);
            Time.timeScale = previousTimeScale;
        }

        yield return new ExitPlayMode();
    }

    private static TextSequenceable CreateSequence(GameObject parent, ScriptableDialogue dialogue, EDialogueEvent dialogueEvent, string first, string second)
    {
        var sequenceObject = new GameObject(first);
        sequenceObject.transform.SetParent(parent.transform);
        sequenceObject.AddComponent<RuntimeID>();
        var sequence = sequenceObject.AddComponent<TextSequenceable>();
        SetField(dialogue, "_dialogueEvent", dialogueEvent);
        SetField(dialogue, "_phrases", new[] { CreatePhrase(first), CreatePhrase(second) });
        SetField(sequence, "_scriptableDialogue", dialogue);
        return sequence;
    }

    private static Phrase CreatePhrase(string text)
    {
        var phrase = new Phrase();
        SetField(phrase, "_text", text);
        SetField(phrase, "_instantText", true);
        SetField(phrase, "_isAuto", true);
        SetField(phrase, "_startOfPhraseWait", 0f);
        SetField(phrase, "_endOfPhraseWait", 0.2f);
        return phrase;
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
