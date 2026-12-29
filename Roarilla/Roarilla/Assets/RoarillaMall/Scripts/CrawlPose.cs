using System;
using UnityEngine;

namespace Roarilla
{
    using S = CrawlSkeleton;

    /// <summary>
    /// Makes the crawl, live, with no recorded animation. Each hand and foot is planted on the floor and stays there until its turn to reach forward,
    /// so nothing ever slides. The body, neck, eyes and hair follow on from that.
    /// </summary>
    public class CrawlPose
    {
        public readonly Vector3[] pos = new Vector3[S.Count]; public readonly Quaternion[] rot = new Quaternion[S.Count];
        public float scale = 1.2f;
        /// <summary>Gives the floor height under a point.</summary>
        public Func<Vector3, float> floor;
        /// <summary>Called when a hand (0, 1) or foot (2, 3) lands: which one, where, how hard.</summary>
        public Action<int, Vector3, float> landed;
        /// <summary>Overrides for the moment she grabs you: how far both hands reach up, 0 to 1.</summary>
        public float grab;

        class Limb { public Vector3 plant, from, now; public float yaw, fromYaw, phase, lift; public bool swinging; }
        readonly Limb[] limbs = { new Limb(), new Limb(), new Limb(), new Limb() };   // hand L, hand R, foot L, foot R
        static readonly float[] Lag = { 0, .5f, .60f, .10f };
        readonly System.Random rnd = new System.Random(5);
        float cycle, back, frontY, rearY, breath, tiltNow, tiltWant, nextTilt, headYaw, headPitch, eyeX, eyeY, nextDart, dartX, dartY, crouch; Vector3 hairOff, hairVel; Quaternion lastHead; bool ready;
        float Rand(float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }

        static Vector3 Home(int i) { Vector3 v = i < 2 ? S.Wrist : S.Ankle; if (i % 2 == 0) v.x = -v.x; if (i < 2) v.z += .02f; v.y = 0; return v; }

        public void Reset(Vector3 root, float yaw)
        {
            Quaternion q = Turn.Y(yaw); back = yaw; for (int i = 0; i < 4; i++) { Limb l = limbs[i]; l.plant = l.now = l.from = Ground(root + q * (Home(i) * scale)); l.yaw = l.fromYaw = yaw; l.swinging = false; } frontY = rearY = floor(root); lastHead = q; hairOff = hairVel = Vector3.zero; headYaw = headPitch = 0; ready = true;
        }
        Vector3 Ground(Vector3 p) { p.y = floor(p); return p; }

        /// <summary>root = floor point under her middle. look = what she is staring at. mood 0 = calm, 1 = hunting. jaw 0 to 1.</summary>
        public void Step(Vector3 root, float yaw, Vector3 vel, Vector3 look, bool staring, float mood, float jaw, float dt)
        {
            if (!ready) Reset(root, yaw); dt = Mathf.Min(dt, .05f); float s = scale; Quaternion q = Turn.Y(yaw); vel.y = 0; float speed = vel.magnitude, lag = Turn.Gap(back, yaw); back += lag * Turn.Soft(7, dt);
            // ------------------------------------------------ hands and feet
            float off = 0; for (int i = 0; i < 4; i++) { Vector3 e = limbs[i].plant - (root + q * (Home(i) * s)); e.y = 0; if (!limbs[i].swinging) off = Mathf.Max(off, e.magnitude); }
            float go = speed + Mathf.Abs(lag) * .012f; if (go < .35f && off > .15f * s) go = .55f; float hurry = Mathf.Clamp01((go - .8f) / 3.4f), duty = Mathf.Lerp(.72f, .52f, hurry), travel = Mathf.Lerp(.40f, .70f, hurry) * s, period = travel / Mathf.Max(.35f, go) / duty; if (go > .12f) cycle = Mathf.Repeat(cycle + dt / period, 1);
            for (int i = 0; i < 4; i++)
            {
                Limb l = limbs[i]; float ph = Mathf.Repeat(cycle + Lag[i], 1); bool swing = ph >= duty && (go > .12f || l.swinging); if (swing && !l.swinging) { l.swinging = true; l.from = l.now; l.fromYaw = l.yaw; } float t = Mathf.Clamp01((ph - duty) / (1 - duty));
                if (l.swinging && !swing) { l.swinging = false; l.plant = Ground(l.now); if (landed != null) landed(i, l.plant, Mathf.Lerp(.25f, 1f, hurry) * (i < 2 ? 1 : .6f)); }
                if (l.swinging)
                {
                    Vector3 to = Ground(root + q * (Home(i) * s) + vel * (period * (1 - duty) * (1 - t)) + (speed > .05f ? vel * (travel * .5f / speed) : Vector3.zero)); float e = t * t * (3 - 2 * t); l.now = Vector3.Lerp(l.from, to, e); l.lift = Mathf.Sin(Mathf.Pow(t, .8f) * 3.14159f) * (i < 2 ? Mathf.Lerp(.085f, .15f, hurry) : Mathf.Lerp(.055f, .10f, hurry)) * s; l.now.y = Mathf.Max(Mathf.Lerp(l.from.y, to.y, e), floor(l.now)) + l.lift; l.yaw = l.fromYaw + Turn.Gap(l.fromYaw, yaw + (i % 2 == 0 ? 5 : -5)) * e; l.phase = t;
                }
                else { l.now = l.plant; l.lift = 0; l.phase = 0; }
            }
            // ------------------------------------------------ trunk
            float gf = (floor(root + q * new Vector3(0, 0, .16f * s)) + limbs[0].plant.y + limbs[1].plant.y) / 3, gr = (floor(root + Turn.Y(back) * new Vector3(0, 0, -.55f * s)) + limbs[2].plant.y + limbs[3].plant.y) / 3; frontY = Mathf.Lerp(frontY, gf, Turn.Soft(9, dt)); rearY = Mathf.Lerp(rearY, gr, Turn.Soft(9, dt));
            breath += dt * Mathf.Lerp(1.5f, 5.5f, mood); crouch = Mathf.Lerp(crouch, mood, Turn.Soft(4, dt)); float w = cycle * 6.2831853f, moving = Mathf.Clamp01(go / .8f), pitch = Mathf.Atan2(rearY - frontY, .62f * s) * 57.29578f + 5 * crouch, sway = Mathf.Sin(w), bob = Mathf.Cos(w * 2 + .6f) * .016f * moving * (1 + hurry);
            Quaternion hips = Turn.Y(back - lag * .15f - 5 * sway * moving) * Turn.X(pitch) * Turn.Z(6 * Mathf.Sin(w + 1.1f) * moving), chest = Turn.Y(yaw + 8 * sway * moving) * Turn.X(pitch * .85f + 1.2f * Mathf.Sin(breath)) * Turn.Z(-7 * sway * moving);
            Vector3 mid = root; mid.y = (frontY + rearY) * .5f + (bob - .035f * crouch) * s; Vector3 centre = new Vector3(0, S.Rest[S.Spine].y, S.Rest[S.Spine].z); Vector3 pivot = mid + Turn.Y(back + lag * .5f) * (centre * s);
            Quaternion spine = Turn.Blend(hips, chest, .5f); pos[S.Spine] = pivot; rot[S.Spine] = spine; Put(S.Pelvis, S.Spine, Turn.Blend(hips, spine, .5f), hips); Put(S.Chest, S.Spine, Turn.Blend(chest, spine, .5f), chest);
            // ------------------------------------------------ head: stares, and every so often it jerks to one side
            nextTilt -= dt; if (nextTilt < 0) { tiltWant = Rand(0, 1) < .45f ? 0 : Rand(-26, 26); nextTilt = Rand(.7f, 4.5f) * Mathf.Lerp(1, .45f, mood); } tiltNow = Mathf.Lerp(tiltNow, tiltWant, Turn.Soft(22, dt));
            Put(S.Neck, S.Chest, chest, chest); Vector3 aim = staring ? look : pos[S.Neck] + q * new Vector3(Mathf.Sin(breath * .31f) * .9f, .05f, 1.6f), d = Turn.Undo(chest) * (aim - (pos[S.Neck] + chest * (new Vector3(0, .13f, .13f) * s))); float hy = Mathf.Clamp(Turn.Yaw(d), -78, 78), hp = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * 57.29578f, -52, 38); float quick = Turn.Soft(staring ? 11 : 3.2f, dt); headYaw = Mathf.Lerp(headYaw, hy, quick); headPitch = Mathf.Lerp(headPitch, hp, quick);
            float shake = mood > .6f ? 1.5f * Mathf.Sin(breath * 7.3f) * Mathf.Sin(breath * 1.9f) : 0; Quaternion neck = chest * Turn.Y(headYaw * .45f) * Turn.X(headPitch * .40f + 7 * crouch), head = chest * Turn.Y(headYaw + shake) * Turn.X(headPitch + shake) * Turn.Z(tiltNow); rot[S.Neck] = neck; Put(S.Head, S.Neck, neck, head); Put(S.Jaw, S.Head, head, head * Turn.X(26 * Mathf.Clamp01(jaw)));
            nextDart -= dt; if (nextDart < 0) { nextDart = Rand(.25f, 2.2f); dartX = Rand(-5, 5); dartY = Rand(-3, 3); if (staring && mood > .5f) dartX = dartY = 0; } Vector3 g = Turn.Undo(head) * (aim - pos[S.Head]); float ex = Mathf.Clamp(Turn.Yaw(g) + dartX, -24, 24), ey = Mathf.Clamp(-Mathf.Atan2(g.y, new Vector2(g.x, g.z).magnitude) * 57.29578f + dartY, -16, 16); eyeX = Mathf.Lerp(eyeX, ex, Turn.Soft(30, dt)); eyeY = Mathf.Lerp(eyeY, ey, Turn.Soft(30, dt)); foreach (int e in Eyes) Put(e, S.Head, head, head * Turn.Y(eyeX) * Turn.X(eyeY));
            // ------------------------------------------------ hair swings a little behind the head
            Quaternion moved = Turn.Undo(lastHead) * head; if (moved.w < 0) moved = new Quaternion(-moved.x, -moved.y, -moved.z, -moved.w); lastHead = head; hairOff -= new Vector3(moved.x, moved.y, moved.z) * 1.1f; hairVel += (hairOff * -95f - hairVel * 7f) * dt; hairOff += hairVel * dt; hairOff.x += bob * .06f; float hm = hairOff.magnitude; if (hm > .28f) hairOff *= .28f / hm;
            Quaternion fall = Turn.Blend(head, Turn.Y(yaw + headYaw), .45f) * new Quaternion(hairOff.x, hairOff.y, hairOff.z, Mathf.Sqrt(Mathf.Max(.1f, 1 - hairOff.sqrMagnitude))); foreach (int h in Hairs) Put(h, S.Head, head, fall);
            // ------------------------------------------------ arms and legs
            for (int i = 0; i < 4; i++)
            {
                Limb l = limbs[i]; bool arm = i < 2, left = i % 2 == 0; int a = arm ? (left ? S.ArmL : S.ArmR) : (left ? S.ThighL : S.ThighR); int from = arm ? S.Chest : S.Pelvis; Put(a, from, rot[from], rot[from]); Vector3 end = l.now + new Vector3(0, S.Rest[a + 2].y * s, 0); Quaternion hold = Turn.Y(l.yaw);
                if (l.swinging) hold *= Turn.X(arm ? Mathf.Sin(l.phase * 3.14159f) * 34 - Mathf.Sin(l.phase * 6.2831f) * 14 : Mathf.Sin(l.phase * 3.14159f) * 30);
                if (arm && grab > 0) { Vector3 reach = look + q * (new Vector3(left ? -.19f : .19f, -.13f, -.12f) * s); end = Vector3.Lerp(end, reach, grab); hold = Turn.Blend(hold, Turn.Y(yaw + (left ? 28 : -28)) * Turn.X(-58), grab); }
                Bend(a, end, rot[from], hold); if (arm) { float curl = l.swinging ? Mathf.Lerp(30, -20, Mathf.Clamp01((l.phase - .45f) / .5f)) * Mathf.Sin(Mathf.Min(1, l.phase * 2.2f) * 1.5708f) : 0; curl = Mathf.Lerp(curl, -14 + 16 * Mathf.Sin(breath * 2 + i), grab); Put(a + 3, a + 2, rot[a + 2], rot[a + 2] * Turn.X(curl)); }
            }
        }
        static readonly int[] Eyes = { S.EyeL, S.EyeR }, Hairs = { S.HairL, S.HairR, S.HairB };

        /// <summary>Places a bone where its parent carries it.</summary>
        void Put(int b, int parent, Quaternion carry, Quaternion r) { pos[b] = pos[parent] + carry * ((S.Rest[b] - S.Rest[parent]) * scale); rot[b] = r; }

        /// <summary>Bends an elbow or knee so the hand or foot ends up exactly where it should be.</summary>
        void Bend(int a, Vector3 end, Quaternion body, Quaternion hold)
        {
            Vector3 r0 = S.Rest[a], r1 = S.Rest[a + 1], r2 = S.Rest[a + 2]; float la = (r1 - r0).magnitude * scale, lb = (r2 - r1).magnitude * scale; Vector3 p = pos[a], d = end - p; float D = d.magnitude, far = (la + lb) * .992f; if (D > far) { d *= far / D; D = far; } D = Mathf.Max(D, Mathf.Abs(la - lb) * 1.05f + .01f); Vector3 dir = d.normalized;
            Vector3 rd = (r2 - r0).normalized, bend = r1 - r0 - rd * Vector3.Dot(r1 - r0, rd), pole = body * bend; pole -= dir * Vector3.Dot(pole, dir); if (pole.sqrMagnitude < 1e-7f) pole = body * new Vector3(bend.x, 0, 0); pole = pole.normalized;
            float x = (la * la - lb * lb + D * D) / (2 * D), y = Mathf.Sqrt(Mathf.Max(0, la * la - x * x)); Vector3 el = p + dir * x + pole * y, wr = p + dir * D; Vector3 rn = Vector3.Cross(rd, bend.normalized), n = Vector3.Cross(dir, pole);
            rot[a] = Turn.Face(el - p, n) * Turn.Undo(Turn.Face(r1 - r0, rn)); pos[a + 1] = el; rot[a + 1] = Turn.Face(wr - el, n) * Turn.Undo(Turn.Face(r2 - r1, rn)); pos[a + 2] = wr; rot[a + 2] = hold;
        }
        /// <summary>Where a limb is on the floor right now (for testing).</summary>
        public Vector3 Contact(int i, out bool down) { down = !limbs[i].swinging; return limbs[i].now; }
    }
}
