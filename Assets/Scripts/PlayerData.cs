using System.Collections.Generic;
using UnityEngine;

public class PlayerData
{
    [System.Serializable]
    public class RunSaveData
    {
        public int sharedCurrency;
        public List<string> LogUpgrades = new List<string>();
        public List<string> nailUpgrades;
        public List<PlayerRunStats> playerStates = new List<PlayerRunStats>();
    }

    [System.Serializable]
    public class PlayerRunStats
    {
        public string PlayerId; // Crucial for matching returning players
        public List<string> playerUpgrades;
        public List<string> inventoryItemIds;
    }
}
