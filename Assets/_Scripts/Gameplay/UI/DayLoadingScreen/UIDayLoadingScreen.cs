using _Scripts.Gameplay.Architecture.Managers;
using System.Text;
using TMPro;
using UnityEngine;

namespace _Scripts.Gameplay.UI.DayLoadingScreen {
    
    public class UIDayLoadingScreen : UIBase, IManaged
    {
        public bool CanTick { get; set; }

        [SerializeField] private TextMeshProUGUI _dayText;
        [SerializeField] private TextMeshProUGUI _deadlineSummaryText;

        private StringBuilder _sb = new StringBuilder();
        private int _currentDay = -1;
        private (int day, int deadline, int target, int banked)? _deadlineState;

        public void Disable()
        {

        }

        public void Enable()
        {

        }

        public void ManagedLateTick()
        {
            if (_currentDay != MorgueManager.Instance.DayCount)
            {
                _currentDay = MorgueManager.Instance.DayCount;
                _sb.Clear();
                _sb.Append("Day ");
                _sb.Append(_currentDay);
                _dayText.text = _sb.ToString();
            }

            var contracts = ContractsManager.Instance;
            if (!contracts.IsDeadlineContractActive)
            {
                _deadlineState = null;
                _deadlineSummaryText.text = string.Empty;
                return;
            }

            var state = (_currentDay, contracts.DeadlineDay, contracts.TargetDeadlineTimeCurrency,
                CollectibleManager.Instance.BankTimeCurrency);
            if (_deadlineState == state)
            {
                return;
            }

            _deadlineState = state;
            _sb.Clear();
            if (_currentDay == contracts.DeadlineDay)
            {
                _sb.Append("Deadline... TONIGHT!");
            }
            else
            {
                _sb.Append("Days to deadline... ");
                _sb.Append(contracts.DeadlineDay - _currentDay);
            }
            _sb.Append("\nTarget... ");
            _sb.Append(contracts.TargetDeadlineTimeCurrency);
            _sb.Append("\nTime banked... ");
            _sb.Append(CollectibleManager.Instance.BankTimeCurrency);
            _deadlineSummaryText.text = _sb.ToString();
        }

        protected override void Pulse()
        {
            throw new System.NotImplementedException();
        }

        protected override void StopPulse()
        {
            throw new System.NotImplementedException();
        }

        protected override void Feedback()
        {
            throw new System.NotImplementedException();
        }

        protected override void StopFeedback()
        {
            throw new System.NotImplementedException();
        }
    }
    
}
