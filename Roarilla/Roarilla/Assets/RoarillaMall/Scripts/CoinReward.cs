using UnityEngine;

namespace Roarilla
{
    /// <summary>Put this on anything that should pay the player, then call Give() from a button, trigger or event.</summary>
    public class CoinReward : MonoBehaviour
    {
        [Min(0)] public int coins = 10;
        public void Give() { Wallet.Add(coins); }
    }
}
