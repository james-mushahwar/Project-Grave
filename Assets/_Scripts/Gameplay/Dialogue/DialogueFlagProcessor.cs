using System.Text;
using _Scripts.Gameplay.Architecture.Managers;
using UnityEngine;

namespace _Scripts.Gameplay.Dialogue
{
    // Replaces flags such as /DAYS_REMAINING in dialogue text with runtime values
    public static class DialogueFlagProcessor
    {
        #region Deadline
        public const string DaysRemaining = "/DAYS_REMAINING";
        public const string TargetTimeBanked = "/TARGET_TIME_BANKED";
        #endregion
        #region Receptionist
        #endregion

        public static string Process(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('/') < 0)
            {
                return text;
            }

            var sb = new StringBuilder(text);
            Replace(sb, DaysRemaining);
            Replace(sb, TargetTimeBanked);
            return sb.ToString();
        }

        private static void Replace(StringBuilder sb, string flag)
        {
            string current = sb.ToString();
            if (current.IndexOf(flag, System.StringComparison.Ordinal) < 0)
            {
                return;
            }

            if (TryGetValue(flag, out string value))
            {
                sb.Replace(flag, value);
            }
            else
            {
                Debug.LogWarning("Dialogue flag could not be resolved: " + flag);
            }
        }

        private static bool TryGetValue(string flag, out string value)
        {
            value = null;
            switch (flag)
            {
                case DaysRemaining:
                    if (ContractsManager.Instance == null)
                    {
                        return false;
                    }
                    value = ContractsManager.Instance.DaysRemainingToDeadline.ToString();
                    return true;
                case TargetTimeBanked:
                    if (ContractsManager.Instance == null)
                    {
                        return false;
                    }
                    value = ContractsManager.Instance.TargetDeadlineTimeCurrency.ToString();
                    return true;
            }
            return false;
        }
    }
}
