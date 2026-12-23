using System.Collections.Generic;
using System.Text;
using _Scripts.Gameplay.Architecture.Managers;
using UnityEngine;

namespace _Scripts.Gameplay.Dialogue
{
    // Replaces flags such as /DAYS_REMAINING in dialogue text with runtime values
    public static class DialogueFlagProcessor
    {
        #region Deadline
        private const string _daysRemaining = "DAYS_REMAINING";
        private const string _targetTimeBanked = "TARGET_TIME_BANKED";
        private const string _deadlineTitle = "DEADLINE_TITLE";
        private const string _showDeadlineReward = "DEADLINE_REWARD_SHOW";
        private const string _hideDeadlineReward = "DEADLINE_REWARD_HIDE";
        private const string _timeBankedSoFar = "TIME_BANKED";
        private const string _remainingTimeBanked = "TIME_BANK_DIFFERENCE";
        #endregion
        #region Chapter 1
        private const string _showRewardCandle = "SHOW_REWARD_CANDLE";
        private const string _showRewardCandleLowercase = "show_reward_candle";
        #endregion
        #region Receptionist
        private const string _receptionistDeadlineSummary = "RECEPTIONIST_DEADLINE_SUMMARY";
        #endregion

        private static char _flagPrefix = '/';
        private static List<string> _receptionistSummaryLines = new List<string>()
        {
            "I see, your fate looks clear to me...",
            "Interesting... a twist not to be missed",
            "A toil for certain, draw back the curtain!"
        };
        
        public static string Process(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf(_flagPrefix) < 0)
            {
                return text;
            }

            var sb = new StringBuilder(text);
            Replace(sb, _daysRemaining);
            Replace(sb, _targetTimeBanked);
            Replace(sb, _deadlineTitle);
            Replace(sb, _timeBankedSoFar);
            Replace(sb, _remainingTimeBanked);
            Replace(sb, _showDeadlineReward);
            Replace(sb, _hideDeadlineReward);
            Replace(sb, _showRewardCandle);
            Replace(sb, _showRewardCandleLowercase);
            Replace(sb, _receptionistDeadlineSummary);
            return sb.ToString();
        }

        private static void Replace(StringBuilder sb, string flag)
        {
            string value = null;
            bool resolved = false;
            for (int i = 0; i < sb.Length; i++)
            {
                if (sb[i] != _flagPrefix || flag.Length > sb.Length - i - 1)
                {
                    continue;
                }

                int j = 0;
                while (j < flag.Length && sb[i + j + 1] == flag[j])
                {
                    j++;
                }
                if (j != flag.Length)
                {
                    continue;
                }

                if (!resolved)
                {
                    if (!TryGetValue(flag, out value))
                    {
                        Debug.LogWarning("Dialogue flag could not be resolved: " + _flagPrefix + flag);
                        return;
                    }
                    resolved = true;
                }

                sb.Remove(i, flag.Length + 1);
                sb.Insert(i, value);
                i += value.Length - 1;
            }
        }

        private static bool TryGetValue(string flag, out string value)
        {
            value = null;
            switch (flag)
            {
                case _daysRemaining:
                    if (ContractsManager.Instance == null)
                    {
                        return false;
                    }
                    value = ContractsManager.Instance.DaysRemainingToDeadline.ToString();
                    return true;
                case _timeBankedSoFar:
                    value = CollectibleManager.Instance.BankTimeCurrency.ToString();
                    return true;
                case _remainingTimeBanked:
                    int difference = ContractsManager.Instance.TargetDeadlineTimeCurrency - CollectibleManager.Instance.BankTimeCurrency;
                    value = difference.ToString();
                    return true;
                case _targetTimeBanked:
                    if (ContractsManager.Instance == null)
                    {
                        return false;
                    }
                    value = ContractsManager.Instance.TargetDeadlineTimeCurrency.ToString();
                    return true;
                case _deadlineTitle:
                    if (ContractsManager.Instance == null)
                    {
                        return false;
                    }
                    value = ContractsManager.Instance.ActiveDeadlineContract?.DeadlineTitle ?? "";
                    return true;
                case _receptionistDeadlineSummary:

                    if (ContractsManager.Instance == null)
                    {
                        return false;
                    }
                    int index = Random.Range(0, _receptionistSummaryLines.Count);
                    value = _receptionistSummaryLines[index];
                    return true;
                case _showDeadlineReward:
                    if (ContractsManager.Instance == null)
                    {
                        return false;
                    }
                    value = "";
                    ContractsManager.Instance.ShowDeadlineReward(true);
                    return true;
                case _hideDeadlineReward:
                    if (ContractsManager.Instance == null)
                    {
                        return false;
                    }
                    value = "";
                    ContractsManager.Instance.ShowDeadlineReward(false);
                    return true;
                case _showRewardCandle:
                case _showRewardCandleLowercase:
                    value = "";
                    // Show the candle reward here.
                    return true;
            }
            return false;
        }
    }
}
