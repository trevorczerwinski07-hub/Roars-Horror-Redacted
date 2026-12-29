using UnityEngine;

namespace Roarilla
{
    /// <summary>The 8-bit number in the shop that shows how many coins you have.</summary>
    public class CoinCounter : MonoBehaviour
    {
        public MeshFilter[] digits;
        public Mesh[] numerals;
        public float spacing = .27f;

        float shown = -1;

        void OnEnable() { shown = Wallet.Coins; Show(Wallet.Coins); }

        void Update()
        {   // roll up or down to the new number, like an arcade score
            float goal = Wallet.Coins; if (shown == goal) return;
            shown = Mathf.MoveTowards(shown, goal, Mathf.Max(30f, Mathf.Abs(goal - shown) * 5f) * Time.deltaTime); Show(Mathf.RoundToInt(shown));
        }

        void Show(int coins)
        {
            if (digits == null || numerals == null || numerals.Length < 10) return;
            string s = coins.ToString(System.Globalization.CultureInfo.InvariantCulture); int n = Mathf.Min(s.Length, digits.Length);
            for (int i = 0; i < digits.Length; i++)
            {
                digits[i].gameObject.SetActive(i < n); if (i >= n) continue;
                digits[i].sharedMesh = numerals[s[i] - '0']; digits[i].transform.localPosition = new Vector3((i - (n - 1) * .5f) * spacing, 0, 0);
            }
        }
    }
}
