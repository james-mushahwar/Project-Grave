using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Serialization;
using static _Scripts.Gameplay.Architecture.Contracts.ScriptableContractsCollection;

namespace _Scripts.Gameplay.Architecture.Managers
{
    public class RunSeedManager : GameManager<RunSeedManager>, IManager
    {
        [Serializable]
        private class ChapterContractSettings
        {
            [SerializeField, Min(0)] private int _reserveCount = 5;
            [SerializeField, Min(0)] private int _easyWeight = 1;
            [SerializeField, Min(0)] private int _mediumWeight;
            [SerializeField, Min(0)] private int _hardWeight;

            public int ReserveCount => _reserveCount;
            public int EasyWeight => _easyWeight;
            public int MediumWeight => _mediumWeight;
            public int HardWeight => _hardWeight;
        }

        [SerializeField] private bool _randomSeed = true;
        [FormerlySerializedAs("_seed")]
        [SerializeField] private int _master;

        [Header("Chapter Contract Settings")]
        [SerializeField] private ChapterContractSettings _prologueContracts = new ChapterContractSettings();
        [SerializeField] private ChapterContractSettings _chapter1Contracts = new ChapterContractSettings();
        [SerializeField] private ChapterContractSettings _chapter2Contracts = new ChapterContractSettings();

        private SeededRandom _runRandom;
        public int Seed { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            if (Instance != this)
            {
                return;
            }

            Seed = _randomSeed ? GenerateRandomSeed() : _master;
            _runRandom = new SeededRandom(Seed);
            Debug.Log("Run seed: " + Seed, this);
        }

        internal static int GenerateRandomSeed()
        {
            return BitConverter.ToInt32(Guid.NewGuid().ToByteArray(), 0);
        }

        // Use stable identifiers for each system and choice-dependent event.
        // Calling this again with the same identifier restarts that stream.
        public SeededRandom CreateStream(string identifier)
        {
            return _runRandom.CreateStream(identifier);
        }

        public int GetContractReserveCount(EChapter chapter)
        {
            int count = GetChapterContractSettings(chapter).ReserveCount;
            if (count < 0)
            {
                throw new InvalidOperationException("Contract reserve count cannot be negative for " + chapter + ".");
            }
            return count;
        }

        public SeededRandom CreateBodyContractStream(EChapter chapter, int day, int slot)
        {
            return CreateChapterContractStream(chapter, "body", day)
                .CreateStream("slot:" + slot.ToString(CultureInfo.InvariantCulture));
        }

        public SeededRandom CreateHookContractStream(EChapter chapter, int day)
        {
            return CreateChapterContractStream(chapter, "hook", day);
        }

        public EContractDifficulty GetContractDifficulty(EChapter chapter, SeededRandom random,
            bool hasEasyContracts, bool hasMediumContracts, bool hasHardContracts)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            ChapterContractSettings settings = GetChapterContractSettings(chapter);
            if (settings.EasyWeight < 0 || settings.MediumWeight < 0 || settings.HardWeight < 0)
            {
                throw new InvalidOperationException("Contract difficulty weights cannot be negative for " + chapter + ".");
            }

            int easyWeight = hasEasyContracts ? settings.EasyWeight : 0;
            int mediumWeight = hasMediumContracts ? settings.MediumWeight : 0;
            int hardWeight = hasHardContracts ? settings.HardWeight : 0;
            long totalWeight = (long)easyWeight + mediumWeight + hardWeight;
            if (totalWeight == 0 || totalWeight > int.MaxValue)
            {
                throw new InvalidOperationException("Contract difficulty weights for " + chapter +
                    " must include an available difficulty and total no more than " + int.MaxValue + ".");
            }

            int choice = random.Range(0, (int)totalWeight);
            if (choice < easyWeight)
            {
                return EContractDifficulty.Easy;
            }
            if (choice < (long)easyWeight + mediumWeight)
            {
                return EContractDifficulty.Medium;
            }
            return EContractDifficulty.Hard;
        }

        private SeededRandom CreateChapterContractStream(EChapter chapter, string contractType, int day)
        {
            GetChapterContractSettings(chapter);
            return CreateStream("contracts")
                .CreateStream("chapter:" + ((int)chapter).ToString(CultureInfo.InvariantCulture))
                .CreateStream(contractType)
                .CreateStream("day:" + day.ToString(CultureInfo.InvariantCulture));
        }

        private ChapterContractSettings GetChapterContractSettings(EChapter chapter)
        {
            switch (chapter)
            {
                case EChapter.Prologue: return _prologueContracts;
                case EChapter.Chapter1: return _chapter1Contracts;
                case EChapter.Chapter2: return _chapter2Contracts;
                default: throw new ArgumentOutOfRangeException(nameof(chapter), chapter, "No contract settings for chapter.");
            }
        }
    }
}
