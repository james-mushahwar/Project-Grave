using _Scripts.Gameplay.Architecture.Managers;
using NUnit.Framework;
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
}
