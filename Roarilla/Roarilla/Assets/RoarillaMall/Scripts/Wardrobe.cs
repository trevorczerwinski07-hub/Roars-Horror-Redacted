using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roarilla
{
    /// <summary>
    /// The touch screen in the dressing room. Tap something you own to put it on, tap it again to take it off.
    /// Things you have not bought yet show up dark with their price. The grey buttons on the side really push in.
    /// </summary>
    public class Wardrobe : MonoBehaviour
    {
        public const float W = 1560, H = 920;           // screen size in millimetres
        public const int Cards = 6;

        /// <summary>Everything the picture depends on, kept apart from the game so it is easy to change the look.</summary>
        public class View
        {
            public class Entry { public string name; public CosmeticSlot slot; public int price, index; public bool owned, worn; }
            public List<Entry> all = new List<Entry>(), shown = new List<Entry>(); public int tab, page, coins, hover = -1, pressed = -1;
            public int Pages { get { return Mathf.Max(1, (shown.Count + Cards - 1) / Cards); } }
            public void Sort()
            {
                shown.Clear(); foreach (bool own in new[] { true, false }) foreach (Entry e in all) if (e.owned == own && (tab == 0 || (int)e.slot == tab - 1)) shown.Add(e);
                page = Mathf.Clamp(page, 0, Pages - 1);
            }
        }
        public struct Hot { public float x, y, w, h; public int id; }
        // what the parts you can touch are called: 0-4 kinds, 10-15 items, 20 back, 21 next, 40 take all off
        [Serializable] public class Key { public int id; public Vector2 at, size; public MeshFilter cap; public Mesh plain, chosen; }

        [Header("Filled in by the mall builder")]
        public GorillaRig player; public CosmeticShop shop; public Key[] keys;
        public MeshFilter screen; public MeshFilter[] icons; public Transform[] cursors;

        readonly SleekUi ui = new SleekUi(); readonly View view = new View(); readonly List<Hot> hot = new List<Hot>(); readonly bool[] down = new bool[2]; readonly int[] over = { -1, -1 };
        readonly float[] spin = new float[Cards], pop = new float[Cards]; Mesh mesh; MaterialPropertyBlock dark, lit; bool dirty = true, near = true; float pressUntil; int mouseOver = -1;
        static readonly int Bright = Shader.PropertyToID("_Bright");

        void OnEnable() { Wallet.Changed += Dirty; Locker.Changed += Dirty; dirty = true; }
        void OnDisable() { Wallet.Changed -= Dirty; Locker.Changed -= Dirty; }
        void OnDestroy() { if (mesh != null) Destroy(mesh); }
        void Dirty() { dirty = true; }

        void Update()
        {
            if (player == null || shop == null || shop.items == null) return;
            bool n = (player.head.position - transform.position).sqrMagnitude < 9 * 9; if (n != near) { near = n; screen.gameObject.SetActive(n); foreach (Key b in keys) b.cap.gameObject.SetActive(n); foreach (MeshFilter f in icons) f.gameObject.SetActive(n); dirty |= n; }
            if (!near) return;
            for (int i = 0; i < 2; i++) Touch(i, player.InHeadset, i == 0 ? player.LeftPos : player.RightPos);
            int h = over[1] >= 0 ? over[1] : over[0] >= 0 ? over[0] : mouseOver; if (h != view.hover) { view.hover = h; dirty = true; }
            if (view.pressed >= 0 && Time.time > pressUntil) { view.pressed = -1; dirty = true; }
            if (dirty) { dirty = false; Redraw(); }
            foreach (Key b in keys) { Transform t = b.cap.transform; Vector3 q = t.localPosition; q.z = Mathf.Lerp(q.z, view.pressed == b.id ? KeyIn : b.id < 5 && view.tab == b.id ? KeyIn * .45f : 0, 1 - Mathf.Exp(-30 * Time.deltaTime)); t.localPosition = q; }
            for (int i = 0; i < Cards; i++)
            {
                bool hover = view.hover == 10 + i; spin[i] += (hover ? 150f : 26f) * Time.deltaTime; pop[i] = Mathf.Lerp(pop[i], hover ? 1.10f : 1f, 1 - Mathf.Exp(-14 * Time.deltaTime));
                Place(i);
            }
        }


        const float KeyIn = .022f;
        void Place(int i)
        {
            Mesh m = icons[i].sharedMesh; if (m == null) return; Vector3 s = m.bounds.size; Vector2 c = WardrobePicture.CardAt(i); float k = .205f / Mathf.Max(s.x, Mathf.Max(s.y, s.z)) * pop[i];
            Quaternion r = Quaternion.Euler(-14, 180 + spin[i], 0); Transform t = icons[i].transform; t.localRotation = r; t.localScale = Vector3.one * k; t.localPosition = new Vector3(c.x * .001f, (c.y + 34) * .001f, -.125f) - r * m.bounds.center * k;
        }

        void Redraw()
        {
            view.all.Clear(); for (int i = 0; i < shop.items.Length; i++) { Cosmetic c = shop.items[i]; view.all.Add(new View.Entry { name = c.name.ToUpperInvariant(), slot = c.slot, price = c.price, index = i, owned = Locker.Owns(c.id), worn = Locker.Worn(c.slot) == c.id }); }
            view.coins = Wallet.Coins; view.Sort(); ui.Clear(); hot.Clear(); WardrobePicture.Draw(ui, view, hot);
            foreach (Key b in keys) { b.cap.sharedMesh = b.id < 5 && view.tab == b.id ? b.chosen : b.plain; if (b.id == 20 && view.page == 0 || b.id == 21 && view.page >= view.Pages - 1) continue; hot.Add(new Hot { id = b.id, x = b.at.x, y = b.at.y, w = b.size.x, h = b.size.y }); }
            if (mesh == null) { mesh = new Mesh { name = "Wardrobe screen" }; mesh.MarkDynamic(); screen.sharedMesh = mesh; } ui.Send(mesh);
            if (dark == null) { dark = new MaterialPropertyBlock(); dark.SetFloat(Bright, .10f); lit = new MaterialPropertyBlock(); lit.SetFloat(Bright, 1.15f); }
            for (int i = 0; i < Cards; i++) { int e = view.page * Cards + i; View.Entry x = e < view.shown.Count ? view.shown[e] : null; icons[i].sharedMesh = x == null ? null : shop.items[x.index].mesh; icons[i].GetComponent<Renderer>().SetPropertyBlock(x != null && !x.owned ? dark : lit); }
        }

        // ------------------------------------------------------------ touching
        int Find(float x, float y) { foreach (Hot h in hot) if (Mathf.Abs(x - h.x) < h.w * .5f && Mathf.Abs(y - h.y) < h.h * .5f) return h.id; return -1; }

        void Touch(int hand, bool on, Vector3 at)
        {
            Vector3 p = transform.InverseTransformPoint(at); float x = p.x * 1000, y = p.y * 1000; bool close = on && Mathf.Abs(x) < W / 2 + 40 && Mathf.Abs(y) < H / 2 + 40 && p.z > -.32f && p.z < .15f;
            over[hand] = close ? Find(x, y) : -1; Transform c = cursors[hand]; if (c.gameObject.activeSelf != close) c.gameObject.SetActive(close);
            if (close) { c.localPosition = new Vector3(Mathf.Clamp(p.x, -W / 2000, W / 2000), Mathf.Clamp(p.y, -H / 2000, H / 2000), -.004f); c.localScale = Vector3.one * Mathf.Lerp(.7f, 2.2f, Mathf.Clamp01(-p.z / .32f)); }
            if (!close || p.z < -.110f) { down[hand] = false; return; }         // lift your hand off before the next press counts
            if (down[hand] || p.z < -.080f) return;
            down[hand] = true; if (over[hand] >= 0) player.Buzz(hand == 0, Press(over[hand]) ? .45f : .9f, .05f);
        }

        /// <summary>Lets you use the screen with the mouse when testing without a headset.</summary>
        public void ClickRay(Ray r) { int id = Hit(r); if (id >= 0) Press(id); }
        public void HoverRay(Ray r) { mouseOver = Hit(r); }
        int Hit(Ray r)
        {
            if (!near) return -1; Vector3 o = transform.InverseTransformPoint(r.origin), d = transform.InverseTransformDirection(r.direction); if (d.z < 1e-4f || o.z > 0) return -1;
            Vector3 h = o + d * (-o.z / d.z); return (h - o).magnitude > 5 ? -1 : Find(h.x * 1000, h.y * 1000);
        }

        /// <summary>Returns false when nothing could be done, for example with something you don't own yet.</summary>
        bool Press(int id)
        {
            view.pressed = id; pressUntil = Time.time + .16f; dirty = true;
            if (id < 5) { view.tab = id; view.page = 0; return true; }
            if (id == 20 || id == 21) { int to = view.page + (id == 20 ? -1 : 1); if (to < 0 || to >= view.Pages) return false; view.page = to; return true; }
            if (id == 40) { for (int s = 0; s < 4; s++) if (Locker.Worn((CosmeticSlot)s).Length > 0) Locker.TakeOff((CosmeticSlot)s); return true; }
            int i = view.page * Cards + id - 10; if (i < 0 || i >= view.shown.Count) return false;
            View.Entry e = view.shown[i]; if (!e.owned) return false; Cosmetic c = shop.items[e.index]; pop[id - 10] = .8f;
            if (Locker.Worn(c.slot) == c.id) Locker.TakeOff(c.slot); else Locker.Wear(c.slot, c.id); return true;
        }
    }

    /// <summary>What the screen looks like: plain black, white pixel lettering, green for what you have on. It only draws, so it is safe to change.</summary>
    public static class WardrobePicture
    {
        const int Cards = Wardrobe.Cards;
        /// <summary>The black screen sits on the left of the box, the buttons on the right.</summary>
        public const float Left = -770, Right = 320, Top = 460;
        static readonly Color Black = new Color(.045f, .05f, .05f), White = new Color(.93f, .93f, .90f), Grey = new Color(.44f, .45f, .44f), Dim = new Color(.24f, .25f, .25f), Green = new Color(.25f, .92f, .35f), Yellow = new Color(1f, .82f, .22f);

        /// <summary>Middle of an item on the screen.</summary>
        public static Vector2 CardAt(int i) { return new Vector2(-586 + (i % 3) * 361, 128 - (i / 3) * 366); }

        public static void Draw(SleekUi ui, Wardrobe.View s, List<Wardrobe.Hot> hot)
        {
            const float mid = (Left + Right) / 2, w = 336, h = 342; ui.Box(mid, 0, Right - Left, Top * 2 - 10, 0, Black);
            ui.Pixels("WARDROBE", Left + 28, 394, 8.5f, White); string coins = s.coins.ToString(System.Globalization.CultureInfo.InvariantCulture); ui.Pixels(coins + " COINS", Right - 28, 394, 6f, Yellow, SleekUi.Side.Right, 420); ui.Box(mid, 340, Right - Left - 50, 4, 0, White);
            for (int i = 0; i < Cards; i++)
            {
                int at = s.page * Cards + i; if (at >= s.shown.Count) continue; Vector2 c = CardAt(i); Wardrobe.View.Entry e = s.shown[at]; bool over = s.hover == 10 + i; hot.Add(new Wardrobe.Hot { id = 10 + i, x = c.x, y = c.y, w = w + 16, h = h + 16 });
                Color line = e.worn ? Green : over ? White : e.owned ? Grey : Dim; ui.Box(c.x, c.y, w, h, 0, line, line, 0, e.worn || over ? 7 : 4);
                ui.Pixels(e.name, c.x, c.y - 106, 4.4f, e.owned ? White : Grey, SleekUi.Side.Middle, w - 36); ui.Pixels(e.worn ? "ON" : e.owned ? "OWNED" : e.price.ToString(System.Globalization.CultureInfo.InvariantCulture), c.x, c.y - 143, 3.4f, e.worn ? Green : e.owned ? Grey : Yellow, SleekUi.Side.Middle);
            }
            if (s.shown.Count == 0) ui.Pixels("NOTHING HERE", mid, 0, 7, Grey, SleekUi.Side.Middle);
            ui.Pixels("PAGE " + (s.page + 1) + "/" + s.Pages, mid, -434, 3.6f, Grey, SleekUi.Side.Middle);
        }
    }
}
