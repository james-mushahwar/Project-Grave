using _Scripts.Gameplay.Architecture.Managers;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace _Scripts.Gameplay.Architecture.Contracts {

    [CreateAssetMenu(menuName = "Contracts/ContractCollection", fileName = "ContractColectionSO_")]
    public class ScriptableContractsCollection : ScriptableObject
    {
        public enum EContractDifficulty
        {
            None = -1,
            Easy = 0,
            Medium = 1,
            Hard,
        }

        [Header("Deadline Contracts")]
        [SerializeField]
        private List<ScriptableDeadlineContract> _premadeDeadlineContracts = new List<ScriptableDeadlineContract>();

        [Header("Body Contracts")]
        [SerializeField]
        private List<MorgueContract> _premadeContracts_Easy;
        [SerializeField]
        private List<MorgueContract> _premadeContracts_Medium;
        [SerializeField]
        private List<MorgueContract> _premadeContracts_Hard;

        [Header("Body Part Contracts")]
        [SerializeField]
        private List<BodyPartMorgueContract> _premadeBodyPartContracts_Easy;
        [SerializeField]
        private List<BodyPartMorgueContract> _premadeBodyPartContracts_Medium;
        [SerializeField]
        private List<BodyPartMorgueContract> _premadeBodyPartContracts_Hard;

        public T GetMorgueContract<T>(SeededRandom random, EContractDifficulty difficulty = EContractDifficulty.None) where T : MorgueContract, new()
        {
            if (random == null)
            {
                throw new System.ArgumentNullException(nameof(random));
            }
            if (difficulty == EContractDifficulty.None)
            {
                return null;
            }

            List<T> contracts = GetContracts<T>(difficulty);
            if (contracts.Count == 0)
            {
                return null;
            }

            int randomIndex = random.Range(0, contracts.Count);
            Debug.Log("Chosen contract index is:" + randomIndex);

            T contract = (contracts[randomIndex]);

            return (T)contract.Clone();
        }

        public bool HasMorgueContracts<T>(EContractDifficulty difficulty) where T : MorgueContract
        {
            return GetContracts<T>(difficulty).Count > 0;
        }

        public List<ScriptableDeadlineContract> GetDeadlineContracts()
        {
            return _premadeDeadlineContracts;
        }

        private List<T> GetContracts<T>(EContractDifficulty difficulty) where T : MorgueContract
        {
            // Fix 1: Check the type using typeof(T) instead of a null variable
            bool isBodyPart = typeof(T) == typeof(BodyPartMorgueContract);

            // Fix 2: Cast the elements of the list, not the list wrapper itself
            switch (difficulty)
            {
                case EContractDifficulty.Easy:
                    return isBodyPart
                        ? _premadeBodyPartContracts_Easy.Cast<T>().ToList()
                        : _premadeContracts_Easy.Cast<T>().ToList();

                case EContractDifficulty.Medium:
                    return isBodyPart
                        ? _premadeBodyPartContracts_Medium.Cast<T>().ToList()
                        : _premadeContracts_Medium.Cast<T>().ToList();

                case EContractDifficulty.Hard:
                    return isBodyPart
                        ? _premadeBodyPartContracts_Hard.Cast<T>().ToList()
                        : _premadeContracts_Hard.Cast<T>().ToList();

                default:
                    // Return an empty list instead of null to prevent NullReferenceExceptions later
                    return new List<T>();
            }
        }

    }
    
}
