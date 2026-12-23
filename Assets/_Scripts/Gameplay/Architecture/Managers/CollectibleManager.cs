using _Scripts.Gameplay.Architecture.Contracts;
using _Scripts.Gameplay.Collectible;
using _Scripts.Org;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Scripts.Gameplay.Architecture.Managers {
    
    public enum ECollectibleItem : UInt16
    {
        None = 0,
        //Chapter 1 rewards
        TrapDoorKey,
        AssistantGift,
        HookGift,
        Candle,
    }

    public class CollectibleManager : GameManager<CollectibleManager>, IManager
    {
        private List<bool> _upgradesUnlocked;

        private List<BaseCollectible> _upgradesSpawned; // in the world, in the storage i.e. accessible to player

        private int _timeCurrency = 0;

        private int _bankedTimeCurrency = 0; // this is the amount submitted within hourglasses

        [SerializeField]
        private List<UpgradeScriptableObject> _upgrades;

        private List<BaseCollectible> _upgradeGOs;

        private List<UpgradeStorage> _upgradeStorages = new List<UpgradeStorage>();

        private Dictionary<ECollectibleItem, bool> _unlockedItems = new Dictionary<ECollectibleItem, bool>();
        [SerializeField]
        private CollectibleItemGODictionary _itemGODictionary = new CollectibleItemGODictionary();

        public int Currency
        {
            get { return _timeCurrency; }
        }

        public int BankTimeCurrency
        {
            get
            {
                return _bankedTimeCurrency;
            }
            set { _bankedTimeCurrency = value; }
        }

        public virtual void ManagedPreInGameLoad()
        {
            _unlockedItems.Add(ECollectibleItem.TrapDoorKey, false);
            _unlockedItems.Add(ECollectibleItem.AssistantGift, false);
            _unlockedItems.Add(ECollectibleItem.HookGift, false);
            _unlockedItems.Add(ECollectibleItem.Candle, false);

            _upgradesUnlocked = new List<bool>(_upgrades.Count);
            _upgradesSpawned = new List<BaseCollectible>(_upgrades.Count); 
            _upgradeGOs = new List<BaseCollectible>(_upgrades.Count);

            for (int i = 0; i < _upgrades.Count; i++)
            {
                _upgradesUnlocked.Add(false);
                BaseCollectible collectible = GameObject.Instantiate(_upgrades[i].UpgradePrefab);
                if (collectible != null)
                {
                    collectible.UpgradeSO = _upgrades[i];
                    Debug.Log("Added upgrade " + collectible.name);
                    _upgradeGOs.Add(collectible);
                }
            }

            //temp here for now
            RefreshCollectiblesAvailable();
        }

        public virtual void ManagedTick()
        {

        }

        public void AddCurrency(int amount, bool show = true) // can be + or -
        {
            _timeCurrency += amount;

            Debug.Log("Currency is now " + _timeCurrency);

            if (show)
            {
                UIManager.Instance.TryPlayParticleTrail(EUIClass.UICurrency, ContractsManager.Instance.PortableContract.gameObject);
                UIManager.Instance.OnCurrencyChanged(amount);
            }
        }

#region Upgrade
        public bool CanObtainUpgrade(BaseCollectible collectible)
        {
            if (collectible.UpgradeSO == null)
            {
                return false;
            }

            bool canAfford = collectible.UpgradeSO.CurrencyCost <= _timeCurrency;

            return canAfford && !IsUpgradeUnlocked(collectible);
        }

        public bool IsUpgradeUnlocked(BaseCollectible collectible)
        {
            int unlockIndex = _upgrades.IndexOf(collectible.UpgradeSO);

            if (unlockIndex == -1)
            {
                return true;
            }

            if (_upgradesUnlocked[unlockIndex] == true)
            {
                return true;
            }

            return false;
        }

        public bool UnlockUpgrade(UpgradeScriptableObject upgrade)
        {
            if (upgrade == null)
            {
                return false;
            }

            if (_timeCurrency - upgrade.CurrencyCost < 0)
            {
                Debug.Log("Not enough currency");
                return false;
            }

            AddCurrency(-upgrade.CurrencyCost);

            int unlockIndex = _upgrades.IndexOf(upgrade);

            _upgradesUnlocked[unlockIndex] = true;

            Debug.Log("Unlocked " + upgrade);

            return true;
        }
#endregion

#region Item Unlocks
        public bool IsItemUnlocked(ECollectibleItem item)
        {
            return _unlockedItems[item] == true;
        }

        public bool UnlockItem(ECollectibleItem item)
        {
            bool itemUnlocked = _unlockedItems[item] == false;
            if (itemUnlocked)
            {
                _unlockedItems[item] = true;

                //Player reaction
                PlayerManager.Instance.CurrentPlayerController.OnItemUnlocked(item);

                if (item == ECollectibleItem.TrapDoorKey)
                {
                    AnimationManager.Instance.OnStimulusReceived(EMorgueStimulus.Item_Unlock_TrapDoorKey);
                }
            }

            return itemUnlocked;
        }

        public GameObject GetItemActor(ECollectibleItem item)
        {
            if (_itemGODictionary.ContainsKey(item))
            {
                return _itemGODictionary[item];
            }

            return null;
        }
#endregion
        public void ReturnCollectibleToPool(BaseCollectible collectible)
        {
            _upgradesSpawned.Remove(collectible);

            collectible.gameObject.SetActive(false);
            collectible.transform.SetParent(transform, false);
            collectible.transform.localPosition = Vector3.zero;
        }

        public BaseCollectible SpawnCollectibleFromPool(UpgradeScriptableObject upgrade)
        {
            if (upgrade == false)
            {
                return null;
            }

            int unlockIndex = _upgrades.IndexOf(upgrade);

            BaseCollectible foundCollectible = _upgradeGOs[unlockIndex];

            if (foundCollectible == null)
            {
                return null;
            }

            foundCollectible.gameObject.SetActive(true);
            return foundCollectible;
        }

        public UpgradeScriptableObject GetUpgrade()
        {
            List<UpgradeScriptableObject> possibleUpgrades = new List<UpgradeScriptableObject>();

            for (int i = 0; i < _upgrades.Count; i++)
            {
                if (_upgradesUnlocked[i] == true)
                {
                    continue;
                }

                if (_upgradesSpawned.Contains(_upgradeGOs[i]))
                {
                    continue; 
                }

                possibleUpgrades.Add(_upgrades[i]);
            }


            if (possibleUpgrades.Count == 0)
            {
                return null;
            }

            return possibleUpgrades[UnityEngine.Random.Range(0, possibleUpgrades.Count - 1)];
        }

        public void RefreshCollectiblesAvailable()
        {
            for (int i = 0; i < _upgradeStorages.Count; i++)
            {
                RefreshStorageCollectible(_upgradeStorages[i]);
            }
        }

        private void RefreshStorageCollectible(UpgradeStorage storage)
        {
            if (storage != null)
            {
                if (storage.UpgradeStored != null)
                {
                    return;
                }

                
                UpgradeScriptableObject upgrade = GetUpgrade();

                if (upgrade != null)
                {
                    BaseCollectible collectible = SpawnCollectibleFromPool(upgrade);
                    if (collectible)
                    {
                        _upgradesSpawned.Add(collectible);
                        Debug.Log("Spawned storage collectable: " + collectible);
                        storage.UpgradeStored = collectible;
                    }
                }
            }
        }

        public void OnUpgradeTrigger(EGameplayEvents trigger)
        {
            for (int i = 0; i < _upgradesUnlocked.Count; i++)
            {
                if (_upgradesUnlocked[i])
                {
                    UpgradeScriptableObject upgrade = _upgrades[i];

                    if (upgrade != null)
                    {
                        if (upgrade.DoesReactToTrigger(trigger))
                        {
                            bool triggered = upgrade.TryTriggerUpgradeBehaviour();
                            if (triggered)
                            {

                            }
                        }
                    }
                }
            }
        }

        public void RegisterCollectibleStorage(UpgradeStorage upgradeStorage)
        {
            if (_upgradeStorages.Contains(upgradeStorage))
            {
                return;
            }
            _upgradeStorages.Add(upgradeStorage);
            RefreshStorageCollectible(upgradeStorage);
        }

        public bool ResolveDeadlineReward(ScriptableDeadlineContract activeDeadlineContract)
        {
            if (activeDeadlineContract == null)
            {
                return false;
            }

            ECollectibleItem reward = activeDeadlineContract.DeadlineReward;

            bool itemUnlocked = false;
            if (reward != ECollectibleItem.None)
            {
                itemUnlocked = UnlockItem(reward);
            }

            if (itemUnlocked)
            {
                Debug.Log("Deadline reward unlocked: " + reward);
            }
            return itemUnlocked;
        }

        public bool ResolveDeadlineReward(ECollectibleItem reward)
        {
            if (reward == ECollectibleItem.None)
            {
                return false;
            }

            bool itemUnlocked = UnlockItem(reward);

            if (itemUnlocked)
            {
                Debug.Log("Deadline reward unlocked: " + reward);
            }
            return itemUnlocked;
        }

    }
    
}
