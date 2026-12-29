using System;
using UnityEngine;

namespace Roarilla
{
    /// <summary>
    /// Keeps the mall fast. Small things on shelves are only drawn when you are near them, and side wings you cannot see are switched off.
    /// Only the models are hidden: walls and floors stay solid.
    /// </summary>
    public class ZoneCuller : MonoBehaviour
    {
        [Serializable] public class Zone { public string name; public Renderer[] parts; public Bounds area; [Tooltip("How close you have to be, in metres. 0 = always drawn")] public float far; [Tooltip("0 north, 1 east, 2 south, 3 west, -1 none")] public int wing = -1; [NonSerialized] public bool off; }

        public GorillaRig player;
        [Tooltip("Turn this down if the game runs slowly on your headset")] [Range(.3f, 2f)] public float detail = 1f;
        public Zone[] zones;
        [Tooltip("The shop and dressing room. No wing can be seen from in there")] public Bounds indoors;
        [Tooltip("The cinema. From in there only the hallway outside it can be seen")] public Bounds cinema;
        int next;

        void Update()
        {
            if (player == null || zones == null || zones.Length == 0) return;
            for (int i = 0; i < 12; i++) { next = (next + 1) % zones.Length; Check(zones[next], player.head.position); }
        }

        void Check(Zone z, Vector3 p)
        {
            bool show = true;
            // upstairs and the wrecked cinema underneath never see each other, except from the stairs
            bool under = z.name.StartsWith("Und"), stairs = z.name == "CinStairs";
            if (under && p.y > -8f || !under && !stairs && p.y < -6f) show = false;
            if (show && z.far > 0) { float d = z.far * detail + (z.off ? 0 : 1.5f); show = z.area.SqrDistance(p) < d * d; }
            // deep inside one wing, the two wings beside it cannot be seen
            if (show && z.wing >= 0) { bool alongZ = Mathf.Abs(p.z) > 32 && Mathf.Abs(p.x) < 14, alongX = Mathf.Abs(p.x) > 32 && Mathf.Abs(p.z) < 14; if (alongZ && z.wing % 2 == 1 || alongX && z.wing % 2 == 0 || indoors.Contains(p)) show = false; }
            if (show && z.wing >= 0 && z.wing != 3 && cinema.Contains(p)) show = false;
            if (show != z.off) return;
            z.off = !show; foreach (Renderer r in z.parts) if (r != null) r.enabled = show;
        }
    }
}
