using _Scripts.Gameplay.Architecture.Contracts;
using _Scripts.Gameplay.Architecture.Managers;
using NUnit.Framework;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public class MorgueContractTests
{
    [Test]
    public void ContractTypesShareIndependentLifecycleState()
    {
        IMorgueContract job = new MorgueContract();
        IMorgueContract deadline = new DeadlineContract();

        Assert.IsFalse(job.Active);
        Assert.IsFalse(job.IsCompleted());
        Assert.IsFalse(deadline.Active);
        Assert.IsFalse(deadline.IsCompleted());

        job.ActivateContract(true);
        job.CompleteContract();
        Assert.IsFalse(deadline.Active);
        Assert.IsFalse(deadline.IsCompleted());

        deadline.ActivateContract(true);
        deadline.CompleteContract();
        job.ActivateContract(false);

        Assert.IsFalse(job.Active);
        Assert.IsTrue(job.IsCompleted());
        Assert.IsTrue(deadline.Active);
        Assert.IsTrue(deadline.IsCompleted());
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
    public void SerializedContractFieldsRemainOnTheirConcreteTypes()
    {
        var job = JsonUtility.FromJson<MorgueContract>(
            "{\"_reward\":{\"_timeCurrency\":17}}");
        var deadline = JsonUtility.FromJson<DeadlineContract>(
            "{\"_deadlineDays\":5,\"_targetTimeBanked\":50}");

        Assert.AreEqual(17, job._reward._timeCurrency);
        Assert.AreEqual(5, deadline.DeadlineDays);
        Assert.AreEqual(50, deadline.TargetTimeBanked);
    }

    [Test]
    public void DeadlineChoiceSwitchesDisplaysAndLimitsChoicesToAvailablePages()
    {
        var root = new GameObject("Contract display test");
        try
        {
            var manager = root.AddComponent<ContractsManager>();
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
            SetManagerField(manager, "_deadlineContractPool", new List<DeadlineContract> { new DeadlineContract(), new DeadlineContract() });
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

            SetManagerField(manager, "_isChoosingDeadline", false);
            manager.RefreshContracts();
            Assert.IsFalse(deadlineDisplay.Visible);
            Assert.IsTrue(bodyDisplay.Visible);
            Assert.AreSame(body, bodyDisplay.Contract);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void ContractBookPrefabHasSeparateDeadlinePagesAndIndependentCamera()
    {
        var book = Resources.Load<ContractBook>("Prefabs/Gameplay/World/Contract/ContractBook");
        Assert.IsNotNull(book);
        Assert.AreEqual(2, book.DeadlineContractPages.Count);
        foreach (ContractActor deadlinePage in book.DeadlineContractPages)
        {
            Assert.IsNotNull(deadlinePage);
            CollectionAssert.DoesNotContain(book.ContractPages, deadlinePage);
        }
        Assert.IsNotNull(book.transform.Find("ContractBook_Overview_VCam"));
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

    public override void DisplayDeadlineContract(DeadlineContract contract)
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
