using _Scripts.Gameplay.Architecture.Managers;
using UnityEngine;

namespace _Scripts.Gameplay.Architecture.Contracts
{
    [CreateAssetMenu(menuName = "Contracts/Deadline Contract", fileName = "DeadlineContractSO_")]
    public class ScriptableDeadlineContract : ScriptableObject
    {
        [SerializeField] private string _deadlineTitle;
        [SerializeField] private int _deadlineDays;
        [SerializeField] private int _targetTimeBanked;
        [SerializeField] private Texture2D _contractPicture;

        #region Rewards
        [SerializeField] private ECollectibleItem _deadlineReward = ECollectibleItem.None;
        #endregion

        public string DeadlineTitle => _deadlineTitle;
        public int DeadlineDays => _deadlineDays;
        public int TargetTimeBanked => _targetTimeBanked;
        public Texture2D ContractPicture => _contractPicture;
        public ECollectibleItem DeadlineReward => _deadlineReward;
    }
}
