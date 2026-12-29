using System;
using UnityEngine;
using UnityEngine.Events;

namespace Roarilla
{
    /// <summary>
    /// The spawn shop computer. Poke the keys to type a room code, then JOIN.
    /// When multiplayer is added, connect it to the "On Join" event: it hands over the typed code.
    /// </summary>
    public class RoomComputer : MonoBehaviour
    {
        [Serializable] public class CodeEvent : UnityEvent<string> { }
        [Serializable] public class KeySpot { public string label; public Vector3 position; public Quaternion rotation; public Vector3 size; }

        public GorillaRig player;
        public Renderer screen;
        public KeySpot[] keys;
        [Range(3, 16)] public int maxLetters = 10;
        public CodeEvent onJoin = new CodeEvent();

        public string Code { get; private set; }
        /// <summary>The bottom line of the screen. Multiplayer code can use this to say "JOINED" and so on.</summary>
        public string Status { get { return status; } set { status = value; Draw(); } }

        const int TW = 176, TH = 104;
        string status = "TYPE A CODE AND PRESS JOIN";
        Texture2D tex; Color32[] px; readonly bool[] down = new bool[2]; float blink; bool cursor;

        void Awake()
        {
            Code = "";
            tex = new Texture2D(TW, TH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; px = new Color32[TW * TH];
            if (screen != null) screen.material.mainTexture = tex;
            Draw();
        }
        void OnDestroy() { if (tex != null) Destroy(tex); }

        void Update()
        {
            blink += Time.deltaTime; if (blink > .5f) { blink = 0; cursor = !cursor; Draw(); }
            if (player == null || !player.InHeadset || keys == null) return;
            Poke(0, player.LeftPos + player.leftHand.forward * .07f); Poke(1, player.RightPos + player.rightHand.forward * .07f);
        }

        void Poke(int hand, Vector3 tip)
        {
            int best = -1; float near = 1e9f; bool low = false;
            for (int i = 0; i < keys.Length; i++)
            {
                KeySpot k = keys[i]; Vector3 p = Quaternion.Inverse(k.rotation) * (tip - k.position);
                float dx = Mathf.Max(0, Mathf.Abs(p.x) - k.size.x * .5f), dz = Mathf.Max(0, Mathf.Abs(p.z) - k.size.z * .5f), d = dx + dz;
                if (d > .03f || p.y < -.12f) continue;
                if (p.y < .075f) low = true;
                if (p.y < .05f && d < near) { near = d; best = i; }
            }
            if (!low) down[hand] = false;                       // lift the hand before the next press counts
            else if (best >= 0 && !down[hand]) { down[hand] = true; player.Buzz(hand == 0, .4f, .04f); Press(keys[best].label); }
        }

        /// <summary>Lets you click the keys with the mouse when testing without a headset.</summary>
        public void ClickRay(Ray r)
        {
            int best = -1; float near = 4f; if (keys == null) return;
            for (int i = 0; i < keys.Length; i++)
            {
                KeySpot k = keys[i]; Quaternion q = Quaternion.Inverse(k.rotation); Vector3 o = q * (r.origin - k.position), d = q * r.direction; if (Mathf.Abs(d.y) < 1e-5f) continue;
                float t = (.0175f - o.y) / d.y; Vector3 h = o + d * t; if (t > 0 && t < near && Mathf.Abs(h.x) < k.size.x * .5f && Mathf.Abs(h.z) < k.size.z * .5f) { near = t; best = i; }
            }
            if (best >= 0) Press(keys[best].label);
        }

        public void Press(string key)
        {
            if (key == "DEL") { if (Code.Length > 0) Code = Code.Substring(0, Code.Length - 1); status = "TYPE A CODE AND PRESS JOIN"; }
            else if (key == "JOIN")
            {
                if (Code.Length == 0) status = "TYPE A CODE FIRST";
                else
                {
                    status = onJoin.GetPersistentEventCount() == 0 && !Listening ? "SAVED. ONLINE COMES LATER" : "JOINING " + Code + "...";
                    onJoin.Invoke(Code);
                }
            }
            else if (Code.Length < maxLetters) { Code += key; status = "TYPE A CODE AND PRESS JOIN"; }
            Draw();
        }

        /// <summary>Set this to true from multiplayer code that listens to onJoin.</summary>
        public bool Listening { get; set; }

        void Put(int x, int y, string s, int scale, Color32 c)
        {
            foreach (char ch in s) { for (int r = 0; r < PixelFont.H * scale; r++) for (int q = 0; q < PixelFont.W * scale; q++) if (PixelFont.On(ch, q / scale, r / scale)) { int X = x + q, Y = TH - 1 - (y + r); if (X >= 0 && X < TW && Y >= 0 && Y < TH) px[Y * TW + X] = c; } x += 6 * scale; }
        }

        void Draw()
        {
            if (tex == null) return;
            for (int y = 0; y < TH; y++) for (int x = 0; x < TW; x++) { byte g = (byte)(y % 2 == 0 ? 34 : 24); px[y * TW + x] = new Color32(4, g, 12, 255); }
            Color32 hi = new Color32(130, 255, 150, 255), lo = new Color32(50, 165, 80, 255);
            Put(6, 6, "ROARILLA MALL SECURITY", 1, hi); for (int x = 6; x < TW - 6; x++) px[(TH - 1 - 17) * TW + x] = lo;
            Put(6, 24, "ROOM CODE:", 1, lo); int sc = maxLetters <= 12 ? 2 : 1; Put(8, 38, Code + (cursor && Code.Length < maxLetters ? "_" : ""), sc, hi);
            Put(6, 62, status, 1, hi.Equals(lo) ? lo : hi);
            Put(6, 80, "A BUTTON: HEADLAMP", 1, lo); Put(6, 91, "RIGHT STICK: TURN", 1, lo);
            tex.SetPixels32(px); tex.Apply(false);
        }
    }
}
