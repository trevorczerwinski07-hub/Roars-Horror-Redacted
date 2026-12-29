using System;
using UnityEngine;

namespace Roarilla
{
    /// <summary>
    /// The player's coins, saved on the headset. To pay the player from any script later on, call:
    ///     Wallet.Add(25);
    /// </summary>
    public static class Wallet
    {
        const string Key = "Roarilla.Coins";
        public const int Most = 9999999;
        static int coins = -1;

        /// <summary>Runs whenever the number of coins changes.</summary>
        public static event Action Changed;

        public static int Coins { get { if (coins < 0) coins = Mathf.Clamp(PlayerPrefs.GetInt(Key, 0), 0, Most); return coins; } }

        /// <summary>Gives the player coins.</summary>
        public static void Add(int amount) { if (amount > 0) Set(Mathf.Min(Most, Coins + Mathf.Min(amount, Most))); }

        /// <summary>Takes coins if the player has enough. Returns false, and takes nothing, if they don't.</summary>
        public static bool TrySpend(int amount) { if (amount < 0 || amount > Coins) return false; Set(Coins - amount); return true; }

        public static void Clear() { Set(0); }

        static void Set(int value) { coins = value; PlayerPrefs.SetInt(Key, value); PlayerPrefs.Save(); if (Changed != null) Changed(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() { coins = -1; Changed = null; }
    }
}
