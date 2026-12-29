using System;
using UnityEngine;

namespace Roarilla
{
    public enum CosmeticSlot { Head, Face, Neck, Hands }

    [Serializable]
    public class Cosmetic
    {
        [Tooltip("Never change this once players own the item: it is what gets saved")] public string id;
        public string name;
        public CosmeticSlot slot;
        [Min(0)] public int price;
        public Mesh mesh;
        [Tooltip("Only for hand items that are different on the right")] public Mesh rightMesh;
    }

    /// <summary>Which cosmetics the player owns and is wearing, saved on the headset. Multiplayer can read Worn() to show them to others.</summary>
    public static class Locker
    {
        public static event Action Changed;
        static string OwnKey(string id) { return "Roarilla.Own." + id; }
        static string WearKey(CosmeticSlot s) { return "Roarilla.Wear." + s; }

        public static bool Owns(string id) { return PlayerPrefs.GetInt(OwnKey(id), 0) == 1; }
        /// <summary>The id of the item worn in this slot, or an empty string.</summary>
        public static string Worn(CosmeticSlot s) { return PlayerPrefs.GetString(WearKey(s), ""); }
        public static void Unlock(string id) { PlayerPrefs.SetInt(OwnKey(id), 1); Save(); }
        public static void Wear(CosmeticSlot s, string id) { if (!Owns(id)) return; PlayerPrefs.SetString(WearKey(s), id); Save(); }
        public static void TakeOff(CosmeticSlot s) { PlayerPrefs.DeleteKey(WearKey(s)); Save(); }
        /// <summary>Forgets one item (used by the reset menu).</summary>
        public static void Forget(Cosmetic c) { PlayerPrefs.DeleteKey(OwnKey(c.id)); if (Worn(c.slot) == c.id) PlayerPrefs.DeleteKey(WearKey(c.slot)); Save(); }
        static void Save() { PlayerPrefs.Save(); if (Changed != null) Changed(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() { Changed = null; }
    }
}
