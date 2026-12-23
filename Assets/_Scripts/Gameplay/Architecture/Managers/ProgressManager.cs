using System;

namespace _Scripts.Gameplay.Architecture.Managers
{
    public enum EChapter
    {
        None = -1,
        Prologue = 0,
        Chapter1,
        Chapter2
    }

    public class ProgressManager : GameManager<ProgressManager>, IManager
    {
        private EChapter _chapter = EChapter.Prologue;
        public EChapter Chapter { get => _chapter; }

        private int _deadlinesCompleted;
        public int DeadlinesCompleted { get => _deadlinesCompleted;  }

        private int _deadlinesCompletedThisChapter;
        public int DeadlinesCompletedThisChapter { get => _deadlinesCompletedThisChapter;  }

        public void OnDeadlineCompleted()
        {
            _deadlinesCompleted++;
            _deadlinesCompletedThisChapter++;
        }
        internal void UpdateChapter()
        {
            EChapter newChapter = _chapter;
            
            int dayCount = MorgueManager.Instance.DayCount;
            if (dayCount > 0)
            {
                newChapter = EChapter.Chapter1;
            }

            if (newChapter != _chapter)
            {
                _chapter = newChapter;
                _deadlinesCompletedThisChapter = 0;
            }
        }

        public bool CheckAllDeadlinesCompleted()
        {
            bool completed = false;
            if (ProgressManager.Instance != null)
            {
                if (ProgressManager.Instance.Chapter == EChapter.Chapter1)
                {
                    completed = ProgressManager.Instance.DeadlinesCompletedThisChapter >= 3;
                }
            }
            return completed;
        }
    }
}
