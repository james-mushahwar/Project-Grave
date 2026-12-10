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

                _deadlineSummaryText.text = "Deadline: " + ContractsManager.Instance.TargetDeadlineTimeCurrency.ToString();
            }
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
