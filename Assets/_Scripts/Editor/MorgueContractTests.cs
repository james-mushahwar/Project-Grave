using _Scripts.Gameplay.Architecture.Contracts;
using _Scripts.Gameplay.Architecture.Managers;
using _Scripts.Gameplay.UI.DayLoadingScreen;
using NUnit.Framework;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;

public class MorgueContractTests
{
    [Test]
    public void DayLoadingScreenShowsCurrentDeadlineSummary()
    {
        var root = new GameObject("Day loading summary test");
        var deadline = ScriptableObject.CreateInstance<ScriptableDeadlineContract>();
        try
        {
            var morgue = root.AddComponent<MorgueManager>();
            var contracts = root.AddComponent<ContractsManager>();
            var collectibles = root.AddComponent<CollectibleManager>();
            var screen = root.AddComponent<UIDayLoadingScreen>();
            var dayText = new GameObject("Day", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            var summaryText = new GameObject("Summary", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            dayText.transform.SetParent(root.transform);
            summaryText.transform.SetParent(root.transform);
            typeof(UIDayLoadingScreen).GetField("_dayText", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(screen, dayText);
            typeof(UIDayLoadingScreen).GetField("_deadlineSummaryText", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(screen, summaryText);
            typeof(MorgueManager).GetField("_dayCount", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(morgue, 2);

            summaryText.text = "Old summary";
            screen.ManagedLateTick();
            Assert.AreEqual("Day 2", dayText.text);
            Assert.AreEqual(string.Empty, summaryText.text);

            SetManagerField(contracts, "_activeDeadlineContract", deadline);
            SetManagerField(contracts, "_deadlineDay", 5);
            SetManagerField(contracts, "_targetDeadlineTimeCurrency", 50);
            collectibles.BankTimeCurrency = 12;
            screen.ManagedLateTick();
            Assert.AreEqual("Days to deadline... 3\nTarget... 50\nTime banked... 12", summaryText.text);

            collectibles.BankTimeCurrency = 24;
            screen.ManagedLateTick();
            Assert.AreEqual("Days to deadline... 3\nTarget... 50\nTime banked... 24", summaryText.text);

            typeof(MorgueManager).GetField("_dayCount", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(morgue, 5);
            screen.ManagedLateTick();
            Assert.AreEqual("Day 5", dayText.text);
            Assert.AreEqual("Deadline... TONIGHT!\nTarget... 50\nTime banked... 24", summaryText.text);

            contracts.ResetDeadline();
            screen.ManagedLateTick();
            Assert.AreEqual(string.Empty, summaryText.text);
        }
        finally
        {
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(deadline);
        }
    }

    [Test]
    public void MorgueContractsHaveIndependentLifecycleState()
    {
        IMorgueContract job = new MorgueContract();
        IMorgueContract otherJob = new MorgueContract();

        Assert.IsFalse(job.Active);
        Assert.IsFalse(job.IsCompleted());
        Assert.IsFalse(otherJob.Active);
        Assert.IsFalse(otherJob.IsCompleted());

        job.ActivateContract(true);
        job.CompleteContract();
        Assert.IsFalse(otherJob.Active);
        Assert.IsFalse(otherJob.IsCompleted());

        otherJob.ActivateContract(true);
        otherJob.CompleteContract();
        job.ActivateContract(false);

        Assert.IsFalse(job.Active);
        Assert.IsTrue(job.IsCompleted());
        Assert.IsTrue(otherJob.Active);
        Assert.IsTrue(otherJob.IsCompleted());
    }

    [Test]
    public void JobCloneAndCopyPreserveTheirExistingLifecycleBehavior()
    {
        var job = new MorgueContract();
        job.ActivateContract(true);
        job.CompleteContract();

        MorgueContract clone = job.Clone();
        var copy = new MorgueContract(job);

        Assert.IsTrue(clone.Active);
        Assert.IsTrue(clone.IsCompleted());
        Assert.IsTrue(copy.Active);
        Assert.IsFalse(copy.IsCompleted());

        clone.ActivateContract(false);
        Assert.IsTrue(job.Active);
    }

    [Test]
    public void SerializedJobContractRetainsReward()
    {
        var job = JsonUtility.FromJson<MorgueContract>(
            "{\"_reward\":{\"_timeCurrency\":17}}");
        Assert.AreEqual(17, job._reward._timeCurrency);
    }

    [Test]
    public void StarterCollectionRetainsMigratedDeadlineDefinitions()
    {
        var collection = AssetDatabase.LoadAssetAtPath<ScriptableContractsCollection>(
            "Assets/_Scripts/Gameplay/Architecture/Contracts/ContractCollectionSO_Starter.asset");
        Assert.IsNotNull(collection);
        var definitions = collection.GetDeadlineContracts();
        Assert.AreEqual(3, definitions.Count);
        string[] titles = { "A Key Finding", "Banquet For One", "A Pointless Prize" };
        int[] days = { 3, 3, 4 };
        int[] targets = { 10, 15, 20 };
        string[] textureGuids = { "c3bc8045ccf4123478b5a6b5176bff7d", "e68d60206d8d88248b104f26702f0d24", "e68d60206d8d88248b104f26702f0d24" };
        for (int i = 0; i < definitions.Count; i++)
        {
            Assert.IsNotNull(definitions[i]);
            Assert.AreEqual(titles[i], definitions[i].DeadlineTitle);
            Assert.AreEqual(days[i], definitions[i].DeadlineDays);
            Assert.AreEqual(targets[i], definitions[i].TargetTimeBanked);
            Assert.IsNotNull(definitions[i].ContractPicture);
            Assert.AreEqual(textureGuids[i], AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(definitions[i].ContractPicture)));
        }
    }

    [Test]
    public void DeadlineChoiceSwitchesDisplaysAndLimitsChoicesToAvailablePages()
    {
        var root = new GameObject("Contract display test");
        var collection = ScriptableObject.CreateInstance<ScriptableContractsCollection>();
        var firstDeadline = ScriptableObject.CreateInstance<ScriptableDeadlineContract>();
        var secondDeadline = ScriptableObject.CreateInstance<ScriptableDeadlineContract>();
        try
        {
            var manager = root.AddComponent<ContractsManager>();
            var morgue = root.AddComponent<MorgueManager>();
            root.AddComponent<PlayerManager>();
            typeof(MorgueManager).GetField("_dayCount", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(morgue, 2);
            foreach (var deadline in new[] { firstDeadline, secondDeadline })
            {
                typeof(ScriptableDeadlineContract).GetField("_deadlineDays", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(deadline, 4);
                typeof(ScriptableDeadlineContract).GetField("_targetTimeBanked", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(deadline, 20);
            }
            var book = root.AddComponent<ContractBook>();
            var bodyDisplay = new GameObject("Body").AddComponent<TestContractActor>();
            var deadlineDisplay = new GameObject("Deadline").AddComponent<TestContractActor>();
            bodyDisplay.transform.SetParent(root.transform);
            deadlineDisplay.transform.SetParent(root.transform);

            var body = new MorgueContract();
            body.ActivateContract(true);
            SetManagerField(manager, "_contractBook", book);
            SetManagerField(manager, "_officeContractDisplays", new List<ContractActor> { bodyDisplay });
            SetManagerField(manager, "_deadlineContractDisplays", new List<ContractActor> { deadlineDisplay });
            SetManagerField(manager, "_selectableContracts", new List<MorgueContract> { body });
            typeof(ScriptableContractsCollection)
                .GetField("_premadeDeadlineContracts", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(collection, new List<ScriptableDeadlineContract> { firstDeadline, secondDeadline });
            SetManagerField(manager, "_contractCollection", collection);
            SetManagerField(manager, "_deadlineChoicesCount", 2);

            manager.RefreshContracts();
            Assert.AreSame(body, bodyDisplay.Contract);
            Assert.IsFalse(deadlineDisplay.Visible);

            var beginChoice = typeof(ContractsManager).GetMethod("BeginDeadlineChoice", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsTrue((bool)beginChoice.Invoke(manager, null));
            Assert.AreEqual(1, manager.DisplayedContractsCount);
            Assert.IsFalse(bodyDisplay.Visible);
            Assert.IsNull(bodyDisplay.Contract);
            Assert.IsTrue(deadlineDisplay.Visible);
            var choices = (List<ScriptableDeadlineContract>)typeof(ContractsManager)
                .GetField("_deadlineChoices", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(manager);
            Assert.AreEqual(1, choices.Count);
            CollectionAssert.Contains(collection.GetDeadlineContracts(), choices[0]);

            var selected = choices[0];
            typeof(ContractsManager).GetMethod("ChooseDeadlineContract", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(manager, null);
            Assert.AreSame(selected, manager.ActiveDeadlineContract);
            Assert.IsTrue(manager.IsDeadlineContractActive);
            Assert.AreEqual(5, manager.DeadlineDay);
            Assert.AreEqual(20, manager.TargetDeadlineTimeCurrency);
            Assert.IsFalse(deadlineDisplay.Visible);
            Assert.IsTrue(bodyDisplay.Visible);
            Assert.AreSame(body, bodyDisplay.Contract);
            manager.ResetDeadline();
            Assert.IsNull(manager.ActiveDeadlineContract);
            Assert.IsFalse(manager.IsDeadlineContractActive);
            Assert.AreEqual(4, selected.DeadlineDays);
        }
        finally
        {
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(collection);
            Object.DestroyImmediate(firstDeadline);
            Object.DestroyImmediate(secondDeadline);
        }
    }

    [Test]
    public void ContractBookPrefabHasSeparateDeadlinePagesAndIndependentCamera()
    {
        var book = Resources.Load<ContractBook>("Prefabs/Gameplay/World/Contract/ContractBook");
        Assert.IsNotNull(book);
        Assert.IsNotNull(book.PageLayout);
        Assert.AreEqual(2, book.DeadlineContractPages.Count);
        foreach (ContractActor deadlinePage in book.DeadlineContractPages)
        {
            Assert.IsNotNull(deadlinePage);
            CollectionAssert.DoesNotContain(book.ContractPages, deadlinePage);
            Assert.AreEqual("DeadlineGroup", deadlinePage.transform.parent.name);
        }
        Assert.IsNotNull(book.transform.Find("ContractBook_Overview_VCam"));
    }

    [Test]
    public void DeadlineContractPageDisplaysOnlyItsTexture()
    {
        var prefab = Resources.Load<ContractBook>("Prefabs/Gameplay/World/Contract/ContractBook");
        Assert.IsNotNull(prefab);

        var book = Object.Instantiate(prefab);
        var texture = new Texture2D(1, 1);
        var deadline = ScriptableObject.CreateInstance<ScriptableDeadlineContract>();
        try
        {
            typeof(ScriptableDeadlineContract).GetField("_contractPicture", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(deadline, texture);

            var page = book.DeadlineContractPages[0] as PageContractActor;
            Assert.IsNotNull(page);
            page.DisplayDeadlineContract(deadline);

            var timeCurrencyText = typeof(PageContractActor)
                .GetField("_timeCurrencyTMP", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(page) as TextMeshPro;
            Assert.IsFalse(timeCurrencyText.enabled);

            bool textureApplied = false;
            foreach (var material in page.TargetRenderer.materials)
            {
                if (material.GetTexture("_BaseMap") == texture)
                {
                    textureApplied = true;
                    break;
                }
            }
            Assert.IsTrue(textureApplied);
        }
        finally
        {
            Object.DestroyImmediate(book);
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(deadline);
        }
    }

    [Test]
    public void ContractPageLayoutStacksAndSpreadsActiveMeshesAndActors()
    {
        var root = new GameObject("Layout test");
        root.SetActive(false);
        try
        {
            var group = new GameObject("Contracts").transform;
            group.SetParent(root.transform, false);
            group.localScale = Vector3.one * 2f;
            var deadlineGroup = new GameObject("Deadlines").transform;
            deadlineGroup.SetParent(root.transform, false);
            var actors = new PageContractActor[3];
            var meshes = new Transform[3];
            for (int i = 0; i < actors.Length; i++)
            {
                var actorObject = new GameObject("Page " + i);
                actorObject.transform.SetParent(group, false);
                actorObject.transform.localPosition = Vector3.right * (i - 1);
                actors[i] = actorObject.AddComponent<PageContractActor>();

                var meshObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
                meshObject.transform.SetParent(root.transform, false);
                meshObject.transform.localPosition = Vector3.right * (i - 1) * 2f;
                meshes[i] = meshObject.transform;
                typeof(PageContractActor).GetField("_targetRenderer", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(actors[i], meshObject.GetComponent<MeshRenderer>());
            }

            var layout = root.AddComponent<ContractPageLayout>();
            SetLayoutField(layout, "_contractGroup", group);
            SetLayoutField(layout, "_deadlineGroup", deadlineGroup);
            root.SetActive(true);
            typeof(ContractPageLayout).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(layout, null);

            ApplyContractLayout(layout, group);
            Assert.That(meshes[0].position.x, Is.EqualTo(meshes[2].position.x).Within(0.001f));

            layout.Alpha = 1f;
            ApplyContractLayout(layout, group);
            Assert.That(meshes[1].position.x - meshes[0].position.x, Is.EqualTo(0.25f).Within(0.001f));
            Assert.That(meshes[2].position.x - meshes[1].position.x, Is.EqualTo(0.25f).Within(0.001f));
            for (int i = 0; i < actors.Length; i++)
            {
                Assert.That(actors[i].transform.position.x, Is.EqualTo(meshes[i].position.x).Within(0.001f));
            }

            actors[1].gameObject.SetActive(false);
            ApplyContractLayout(layout, group);
            Assert.That(meshes[2].position.x - meshes[0].position.x, Is.EqualTo(0.25f).Within(0.001f));
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void ContractPageLayoutCoroutinesReachTheirEndpoints()
    {
        var root = new GameObject("Layout animation test");
        root.SetActive(false);
        try
        {
            var layout = root.AddComponent<ContractPageLayout>();
            SetLayoutField(layout, "_openDuration", 0f);
            SetLayoutField(layout, "_closeDuration", 0f);

            var opening = layout.OpenPages();
            Assert.IsTrue(opening.MoveNext());
            Assert.IsTrue(layout.IsAnimating);
            Assert.AreEqual(1f, layout.Alpha);
            Assert.IsFalse(opening.MoveNext());
            Assert.IsFalse(layout.IsAnimating);

            var closing = layout.ClosePages();
            Assert.IsTrue(closing.MoveNext());
            Assert.AreEqual(0f, layout.Alpha);
            Assert.IsFalse(closing.MoveNext());
            Assert.IsFalse(layout.IsAnimating);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void ContractPageLayoutEvaluatesOpeningAndClosingCurvesInSeconds()
    {
        var evaluate = typeof(ContractPageLayout).GetMethod("EvaluateAnimationAlpha", BindingFlags.Static | BindingFlags.NonPublic);
        var openCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.5f, 0.2f), new Keyframe(2f, 1f));
        var closeCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.5f, 0.7f), new Keyframe(2f, 0f));

        Assert.That((float)evaluate.Invoke(null, new object[] { openCurve, 0.5f, 0f, 1f }), Is.EqualTo(0.2f).Within(0.001f));
        Assert.That((float)evaluate.Invoke(null, new object[] { closeCurve, 0.5f, 1f, 0f }), Is.EqualTo(0.7f).Within(0.001f));
        Assert.That((float)evaluate.Invoke(null, new object[] { openCurve, 0.5f, 0.5f, 1f }), Is.EqualTo(0.6f).Within(0.001f));
        Assert.That((float)evaluate.Invoke(null, new object[] { closeCurve, 0.5f, 0.5f, 0f }), Is.EqualTo(0.35f).Within(0.001f));
    }

    [Test]
    public void ContractPageLayoutUsesSeparateOpenAndCloseDurations()
    {
        var root = new GameObject("Layout duration test");
        root.SetActive(false);
        try
        {
            var layout = root.AddComponent<ContractPageLayout>();
            SetLayoutField(layout, "_openDuration", 0f);
            SetLayoutField(layout, "_closeDuration", 1f);

            var opening = layout.OpenPages();
            Assert.IsTrue(opening.MoveNext());
            Assert.AreEqual(1f, layout.Alpha);
            Assert.IsFalse(opening.MoveNext());

            var closing = layout.ClosePages();
            Assert.IsTrue(closing.MoveNext());
            Assert.AreEqual(1f, layout.Alpha);

            SetLayoutField(layout, "_openDuration", 1f);
            SetLayoutField(layout, "_closeDuration", 0f);
            layout.Alpha = 0f;
            opening = layout.OpenPages();
            Assert.IsTrue(opening.MoveNext());
            Assert.AreEqual(0f, layout.Alpha);
            layout.Alpha = 1f;
            closing = layout.ClosePages();
            Assert.IsTrue(closing.MoveNext());
            Assert.AreEqual(0f, layout.Alpha);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void ContractPageLayoutCoroutinesUseTheirOwnCurves()
    {
        var root = new GameObject("Layout curve test");
        root.SetActive(false);
        try
        {
            var layout = root.AddComponent<ContractPageLayout>();
            SetLayoutField(layout, "_openCurve", AnimationCurve.Linear(0f, 0.2f, 1f, 1f));
            SetLayoutField(layout, "_closeCurve", AnimationCurve.Linear(0f, 0.7f, 1f, 0f));

            var opening = layout.OpenPages();
            Assert.IsTrue(opening.MoveNext());
            Assert.That(layout.Alpha, Is.EqualTo(0.2f).Within(0.001f));

            layout.Alpha = 1f;
            var closing = layout.ClosePages();
            Assert.IsTrue(closing.MoveNext());
            Assert.That(layout.Alpha, Is.EqualTo(0.7f).Within(0.001f));
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void SetLayoutField(ContractPageLayout layout, string name, object value)
    {
        typeof(ContractPageLayout).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(layout, value);
    }

    private static void ApplyContractLayout(ContractPageLayout layout, Transform group)
    {
        var pages = typeof(ContractPageLayout).GetField("_contractPages", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(layout);
        typeof(ContractPageLayout).GetMethod("ApplyLayout", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(layout, new[] { (object)group, Vector3.right, pages });
    }

    private static void SetManagerField(ContractsManager manager, string name, object value)
    {
        typeof(ContractsManager).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(manager, value);
    }
}

public class TestContractActor : ContractActor
{
    public bool Visible { get; private set; }

    public override void DisplayContract(MorgueContract contract)
    {
        Contract = contract;
        Visible = contract != null;
    }

    public override void DisplayDeadlineContract(ScriptableDeadlineContract contract)
    {
        Visible = contract != null;
    }

    public override void HideContract()
    {
        Contract = null;
        Visible = false;
    }

    public override void Enable() => Visible = true;
    public override void Disable() => Visible = false;
    public override void Setup() { }
    public override void ManagedTick() { }
    public override void RemoveContract() => Contract = null;
    public override void OnContractCompleted() { }
    public override void OnContractFailed() { }
    public override void OnContractSelected() { }
    public override void OnContractUnselected() { }
}
