using _Scripts.Gameplay.Architecture.Hourglass;
using _Scripts.Gameplay.Player.Controller;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace _Scripts.Gameplay.Architecture.Managers {
    
    public class HourglassManager : GameManager<HourglassManager>, IManager
    {
        [SerializeField]
        private HourglassSelector _hourglassSelector;

        public HourglassSelector HourglassSelector { get { return _hourglassSelector; } }

        private int _hourglassesSubmitted = 0;
        public int HourglassesSubmitted
        {
            get { return _hourglassesSubmitted; }
            set { _hourglassesSubmitted = value;}
        }

        #region Quota
        private int[] _firstDeadlineMinimumQuotas = { 2, 2, 3, 3, 4, 4, 5 };

        private int _deadlineStartDay = 1;

        public int DayOfDeadline => Mathf.Max(0, MorgueManager.Instance.DayCount - _deadlineStartDay + 1);

        // Day 0 is the tutorial, so the first quota day is DayCount 1
        public int MinimumDaySubmission
        {
            get
            {
                int dayIndex = Mathf.Clamp(DayOfDeadline - 1, 0, _firstDeadlineMinimumQuotas.Length - 1);
                return _firstDeadlineMinimumQuotas[dayIndex];
            }
        }

        public bool IsLastDayOfDeadline
        {
            get
            {
                return ContractsManager.Instance.IsDeadlineContractActive && MorgueManager.Instance.DayCount == ContractsManager.Instance.DeadlineDay;
            }
        }

        public bool MetDailyQuota()
        {
            return HourglassesSubmitted >= MinimumDaySubmission;
        }

        public bool MetDeadlineQuota()
        {
            return CollectibleManager.Instance.BankTimeCurrency >= ContractsManager.Instance.TargetDeadlineTimeCurrency;
        }

        public void StartNewDay()
        {
            _hourglassesSubmitted = 0;
        }

        public void ResetDeadline()
        {
            _hourglassesSubmitted = 0;
            CollectibleManager.Instance.BankTimeCurrency = 0;
            ContractsManager.Instance.ResetDeadline();
        }
        #endregion

        public virtual void ManagedPostInGameLoad()
        {
            _hourglassSelector = FindAnyObjectByType<HourglassSelector>();

            ActionSequenceManager.Instance.TryAssignEventRoutine(EActionSequenceEvent.DayAny_EndOfWorkingDay_Banking, EndOfWorkingDayBanking);

        }

        public IEnumerator EndOfWorkingDayBanking()
        {
            if (!ContractsManager.Instance.IsDeadlineContractActive)
            {
                ActionSequenceManager.Instance.TryUnpauseActionSequence(EActionSequencePauseReason.Banking);
                yield break;
            }

            PlayerController pc = PlayerManager.Instance.CurrentPlayerController;

            bool anythingToFill = CollectibleManager.Instance.Currency > 0;
            
            //only transition to banking if there's any currency left to fill
            if (anythingToFill)
            {
                _hourglassSelector.IsScriptedControl = true;
                pc.RequestPlayerControllerState(EPlayerControllerState.Hourglass);

                CameraManager.Instance.ActivateVirtualCamera(_hourglassSelector.RuntimeID, EVirtualCameraType.Hourglass_Selection_Overview);

                yield return TaskManager.Instance.WaitForSecondsPool.Get(1.0f);

                while (CameraManager.Instance.IsCameraInTransition())
                {
                    yield return null;
                }

                yield return _hourglassSelector.WaitForBankingComplete();

                _hourglassSelector.IsScriptedControl = false;
                pc.RequestPlayerControllerState(EPlayerControllerState.Normal);

                CameraManager.Instance.ActivateVirtualCamera(_hourglassSelector.ReceptionistCamera.VirtualCamera);

                yield return TaskManager.Instance.WaitForSecondsPool.Get(1.0f);

                while (CameraManager.Instance.IsCameraInTransition())
                {
                    yield return null;
                }
            }
            else
            {
                yield return TaskManager.Instance.WaitForSecondsPool.Get(0.1f);
            }

            ActionSequenceManager.Instance.TryUnpauseActionSequence(EActionSequencePauseReason.Banking);
        }

        public virtual void ManagedTick() 
        {
            _hourglassSelector.Tick();

        }

    }

}
