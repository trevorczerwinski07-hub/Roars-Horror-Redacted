using System;
using UnityEngine;

namespace Roarilla
{
    /// <summary>
    /// The cosmetics shop. Press an item's button, then press it again to buy it.
    /// Items you own can be put on and taken off with the same button. Change names and prices in the Items list.
    /// </summary>
    public class CosmeticShop : MonoBehaviour
    {
        [Serializable] public class Station { public Vector3 position; public Quaternion rotation; public Vector3 size; public MeshFilter button; public Transform display; }

        public GorillaRig player;
        [Tooltip("Coins a brand new player starts with")] [Min(0)] public int startingCoins;
        [Tooltip("The name and price signs are part of the map, so change prices in MallMap.cs (Stock) and rebuild to keep them matching")] public Cosmetic[] items;
        [Header("Filled in by the mall builder")]
        public Station[] stations;
        public Mesh[] buttonLooks;                       // buy, not enough, sure?, wear, take off
        public GameObject displays;
        public MeshFilter playerLeft, playerRight;

        const float SureTime = 4f;
        readonly bool[] down = new bool[2];
        int asking = -1; float askUntil; bool near = true;

        void OnEnable() { Wallet.Changed += Refresh; Locker.Changed += Refresh; }
        void OnDisable() { Wallet.Changed -= Refresh; Locker.Changed -= Refresh; }

        void Start()
        {
            if (PlayerPrefs.GetInt("Roarilla.Started", 0) == 0) { PlayerPrefs.SetInt("Roarilla.Started", 1); Wallet.Add(startingCoins); }
            Refresh();
        }

        void Update()
        {
            if (player == null) return;
            bool n = (player.head.position - transform.position).sqrMagnitude < 16f * 16f;
            if (n != near) { near = n; displays.SetActive(n); }
            if (!near) return;
            for (int i = 0; i < stations.Length; i++) stations[i].display.Rotate(0, 28f * Time.deltaTime, 0, Space.World);
            if (asking >= 0 && Time.time > askUntil) { asking = -1; Refresh(); }
            if (player.InHeadset) { Poke(0, player.LeftPos); Poke(1, player.RightPos); }
        }

        void Poke(int hand, Vector3 p)
        {
            int hit = -1;
            for (int i = 0; i < stations.Length && hit < 0; i++)
            {
                Station s = stations[i]; Vector3 d = p - s.position; if (d.sqrMagnitude > .16f) continue; d = Quaternion.Inverse(s.rotation) * d;
                if (Mathf.Abs(d.x) < s.size.x * .5f + .02f && Mathf.Abs(d.y) < s.size.y * .5f + .025f && Mathf.Abs(d.z) < s.size.z * .5f + .065f) hit = i;
            }
            if (hit < 0) { down[hand] = false; return; }       // let go before the next press counts
            if (down[hand]) return;
            down[hand] = true; player.Buzz(hand == 0, Press(hit) ? .45f : .9f, .06f);
        }

        /// <summary>Lets you click the buttons with the mouse when testing without a headset.</summary>
        public void ClickRay(Ray r)
        {
            int best = -1; float close = 4f;
            for (int i = 0; i < stations.Length; i++)
            {
                Station s = stations[i]; Quaternion q = Quaternion.Inverse(s.rotation); Vector3 o = q * (r.origin - s.position), d = q * r.direction; if (Mathf.Abs(d.z) < 1e-5f) continue;
                float t = (-s.size.z * .5f - o.z) / d.z; Vector3 h = o + d * t; if (t > 0 && t < close && Mathf.Abs(h.x) < s.size.x * .5f && Mathf.Abs(h.y) < s.size.y * .5f) { close = t; best = i; }
            }
            if (best >= 0) Press(best);
        }

        /// <summary>Returns false when there are not enough coins.</summary>
        bool Press(int i)
        {
            Cosmetic c = items[i];
            if (Locker.Owns(c.id))
            {
                asking = -1;
                if (Locker.Worn(c.slot) == c.id) Locker.TakeOff(c.slot); else Locker.Wear(c.slot, c.id);
                return true;
            }
            if (Wallet.Coins < c.price) { asking = -1; Refresh(); return false; }
            if (asking != i) { asking = i; askUntil = Time.time + SureTime; Refresh(); return true; }
            asking = -1;
            if (Wallet.TrySpend(c.price)) { Locker.Unlock(c.id); Locker.Wear(c.slot, c.id); }
            return true;
        }

        Cosmetic Find(CosmeticSlot s)
        {
            string id = Locker.Worn(s); if (id.Length == 0) return null;
            foreach (Cosmetic c in items) if (c.id == id && c.slot == s) return c;
            return null;
        }
        static void Put(MeshFilter f, Cosmetic c, bool right) { if (f != null) f.sharedMesh = c == null ? null : right && c.rightMesh != null ? c.rightMesh : c.mesh; }

        void Refresh()
        {
            if (items == null || stations == null) return;
            for (int i = 0; i < stations.Length && i < items.Length; i++)
            {
                Cosmetic c = items[i];
                stations[i].button.sharedMesh = buttonLooks[Locker.Owns(c.id) ? (Locker.Worn(c.slot) == c.id ? 4 : 3) : asking == i ? 2 : Wallet.Coins < c.price ? 1 : 0];
            }
            Cosmetic h = Find(CosmeticSlot.Hands); Put(playerLeft, h, false); Put(playerRight, h, true);
        }
    }
}
