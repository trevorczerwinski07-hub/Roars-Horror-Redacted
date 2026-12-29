using System;
using UnityEngine;

namespace Roarilla
{
    using S = RunSkeleton;

    /// <summary>
    /// How something on two legs moves, worked out live: a plain human walk when it is slow and a driving sprint when it is not.
    /// Each foot lands, stays exactly where it landed while the weight goes over it, then swings through. Used by the tall man and the counter worker.
    /// </summary>
    public class RunPose
    {
        public readonly Vector3[] pos = new Vector3[S.Count]; public readonly Quaternion[] rot = new Quaternion[S.Count]; public float scale = 1.28f;
        public Func<Vector3, float> floor; public Vector3[] rest = S.Rest;
        /// <summary>0 = arms pump, 1 = both hands stretched out for you.</summary>
        public float reach;
        /// <summary>Extra bend forward from the waist, and how far the eyes point apart, in degrees.</summary>
        public float stoop = 3, wallEye = 1.5f;

        class Foot { public Vector3 plant, from, at; public float yaw, fromYaw, t, toe, off; public bool air; }
        readonly Foot[] feet = { new Foot(), new Foot() }; readonly System.Random rnd = new System.Random(8);
        float cycle, hips, ground, run, breath, tilt, tiltWant, nextTilt, headYaw, headPitch, tailX, tailV, tailZ, tailW, lastYaw, push, wild, gait, burst, lastSpeed; readonly float[] flop = new float[2], flopV = new float[2]; bool ready;
        float Rand(float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }

        public void Reset(Vector3 root, float yaw) { hips = lastYaw = yaw; ground = floor(root); for (int i = 0; i < 2; i++) { Foot f = feet[i]; f.plant = f.at = f.from = Down(root + Turn.Y(yaw) * Home(i)); f.yaw = f.fromYaw = yaw; f.air = false; f.toe = 0; } headYaw = headPitch = tailX = tailV = tailZ = tailW = 0; run = gait = burst = lastSpeed = 0; ready = true; }
        Vector3 Down(Vector3 p) { p.y = floor(p); return p; }
        Vector3 Home(int i) { return new Vector3((i == 0 ? -1 : 1) * S.Ankle.x * scale * Mathf.Lerp(1, Mathf.Lerp(.72f, .42f, gait), run), 0, S.Ankle.z * scale); }

        public void Step(Vector3 root, float yaw, Vector3 vel, Vector3 look, bool staring, float dt)
        {
            if (!ready) Reset(root, yaw); dt = Mathf.Min(dt, .05f); float s = scale; vel.y = 0; float speed = vel.magnitude, turn = Turn.Gap(lastYaw, yaw) / Mathf.Max(dt, 1e-4f); lastYaw = yaw; Quaternion q = Turn.Y(yaw);
            // run = moving at all, gait = 0 walking to 1 running, fast = how flat out the run is
            run = Mathf.Lerp(run, Mathf.Clamp01(speed / .9f), Turn.Soft(6, dt)); gait = Mathf.Lerp(gait, Smooth(1.7f, 3.0f, speed), Turn.Soft(5, dt)); float fast = Mathf.Clamp01((speed - 2.8f) / 3.8f); burst = Mathf.Lerp(burst, Mathf.Clamp((speed - lastSpeed) / Mathf.Max(dt, 1e-4f), -4, 4), Turn.Soft(3, dt)); lastSpeed = speed;
            // ------------------------------------------------ feet
            float wrong = 0; for (int i = 0; i < 2; i++) if (!feet[i].air) { Vector3 e = feet[i].plant - (root + q * Home(i)); e.y = 0; wrong = Mathf.Max(wrong, e.magnitude); } bool go = speed > .2f || wrong > .22f * s || feet[0].air || feet[1].air;
            float duty = Mathf.Lerp(.61f, Mathf.Lerp(.40f, .29f, fast), gait), rate = speed < .2f ? .85f : Mathf.Lerp(.52f + .22f * speed, Mathf.Lerp(1.38f, 1.92f, fast), gait), ahead = Mathf.Lerp(.47f, .37f, gait); if (go) cycle = Mathf.Repeat(cycle + dt * rate, 1);
            for (int i = 0; i < 2; i++)
            {
                Foot f = feet[i]; float ph = Mathf.Repeat(cycle + i * .5f, 1); bool air = go && ph >= duty; if (air && !f.air) { f.air = true; f.from = f.at; f.fromYaw = f.yaw; f.off = f.toe; } if (f.air && !air) { f.air = false; f.plant = Down(f.at); }
                if (f.air)
                {
                    float t = f.t = Mathf.Clamp01((ph - duty) / (1 - duty)), left = (1 - duty) * (1 - t) / rate; Vector3 to = Down(root + q * Home(i) + vel * (left + duty * ahead / rate)); float e = t * t * (3 - 2 * t); f.at = Vector3.Lerp(f.from, to, e);
                    // walking barely clears the floor; running whips the heel up behind and drives the knee through
                    float arc = Mathf.Lerp(.055f * Mathf.Sin(t * 3.14159f), Mathf.Lerp(.30f, .52f, fast) * Mathf.Sin(Mathf.Pow(t, .70f) * 3.14159f), gait); f.at.y = Mathf.Lerp(f.from.y, to.y, e) + arc * s * Mathf.Lerp(1, .9f, run); f.yaw = f.fromYaw + Turn.Gap(f.fromYaw, yaw) * e;
                    float curl = Mathf.Lerp(30, 62 + 26 * fast, gait), land = Mathf.Lerp(-17 * run, -5, gait), a = Mathf.Lerp(.16f, .28f, gait); f.toe = t < a ? Mathf.Lerp(f.off, curl, Smooth(0, 1, t / a)) : Mathf.Lerp(curl, land, Smooth(0, 1, (t - a) / (.93f - a)));
                }
                else { f.at = f.plant; f.t = ph / duty; f.toe = go ? Mathf.Lerp(-17 * run, -5, gait) * (1 - Mathf.Clamp01(f.t * Mathf.Lerp(7, 5, gait))) + Mathf.Lerp(26, 46, gait) * run * Mathf.Pow(Mathf.Clamp01((f.t - .58f) / .42f), 1.6f) : Mathf.Lerp(f.toe, 0, Turn.Soft(10, dt)); }
            }
            // ------------------------------------------------ body
            // sw is +1 with the left foot under him and -1 with the right. lead is +1 with the left leg out in front, -1 with the right
            ground = Mathf.Lerp(ground, floor(root), Turn.Soft(8, dt)); float w = cycle * 6.2831853f, mid = duty * 3.14159f, sw = Mathf.Cos(w - mid) * run, lead = -Mathf.Sin(w - mid) * run, dip = Mathf.Cos(2 * (w - mid)) * run; hips += Turn.Gap(hips, yaw) * Turn.Soft(10, dt); breath += dt; wild = 1 + .05f * Mathf.Sin(breath * 1.7f) + .04f * Mathf.Sin(breath * 4.3f + 1);
            push = Mathf.Lerp(push, Mathf.Lerp(2, Mathf.Lerp(4.5f, Mathf.Lerp(11, 17, fast), gait), run) + Mathf.Max(0, burst) * 2.4f, Turn.Soft(5, dt)); float lean = Mathf.Clamp(-turn * .05f, -12, 12) * gait, bounce = dip * Mathf.Lerp(.016f, -Mathf.Lerp(.030f, .040f, fast), gait);
            // the hip goes forward with its own leg and the shoulders answer the other way: small amounts, or it turns into a dance
            Quaternion hip = Turn.Y(hips + Mathf.Lerp(4.5f, 6.5f, gait) * lead) * Turn.X(push * .5f) * Turn.Z(lean * .5f - Mathf.Lerp(2.6f, 2.0f, gait) * sw), chest = Turn.Y(yaw - Mathf.Lerp(3.5f, 9f, gait) * lead * wild) * Turn.X(push + stoop + .7f * Mathf.Sin(breath * 1.3f) + 1.6f * dip * gait) * Turn.Z(lean + 1.0f * sw), spine = Turn.Blend(hip, chest, .5f);
            pos[S.Pelvis] = new Vector3(root.x, ground, root.z) + Vector3.up * ((rest[S.Pelvis].y - Mathf.Lerp(.012f, Mathf.Lerp(.036f, Mathf.Lerp(.070f, .092f, fast), gait), run) + bounce) * s) + q * new Vector3(-Mathf.Lerp(.014f, .005f, gait) * sw * s, 0, -.012f * run * s); rot[S.Pelvis] = hip; Put(S.Spine, S.Pelvis, spine); Put(S.Chest, S.Spine, chest);
            // ------------------------------------------------ head: level and locked on, however hard he runs
            nextTilt -= dt; if (nextTilt < 0) { tiltWant = Rand(0, 1) < .6f ? 0 : Rand(-15, 15); nextTilt = Rand(2, 7); } tilt = Mathf.Lerp(tilt, tiltWant * (1 - .8f * gait), Turn.Soft(2.2f, dt)); Put(S.Neck, S.Chest, chest); Quaternion level = Turn.Y(yaw); Vector3 aim = staring ? look : pos[S.Neck] + q * new Vector3(Mathf.Sin(breath * .43f) * 1.2f, .05f, 2.2f), d = Turn.Undo(level) * (aim - pos[S.Neck] - Vector3.up * (.2f * s)); headYaw = Mathf.Lerp(headYaw, Mathf.Clamp(Turn.Yaw(d), -80, 80), Turn.Soft(staring ? 9 : 2.5f, dt)); headPitch = Mathf.Lerp(headPitch, Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * 57.29578f, -35, 48), Turn.Soft(staring ? 9 : 2.5f, dt));
            Quaternion head = level * Turn.Y(headYaw) * Turn.X(headPitch + 3 + 1.2f * dip * gait) * Turn.Z(tilt); rot[S.Neck] = Turn.Blend(chest, head, .5f); Put(S.Head, S.Neck, head); foreach (int e in new[] { S.EyeL, S.EyeR }) { Vector3 g = Turn.Undo(head) * (aim - pos[S.Head]); float far = e == S.EyeL ? -wallEye : wallEye * 1.2f; Put(e, S.Head, head * Turn.Y(Mathf.Clamp(Turn.Yaw(g), -20, 20) + far) * Turn.X(Mathf.Clamp(-Mathf.Atan2(g.y, new Vector2(g.x, g.z).magnitude) * 57.29578f, -14, 14) + (e == S.EyeL ? .5f : 2f))); }
            // ------------------------------------------------ legs
            for (int i = 0; i < 2; i++)
            {
                Foot f = feet[i]; int a = i == 0 ? S.ThighL : S.ThighR; Put(a, S.Pelvis, hip); Quaternion hold = Turn.Y(f.yaw) * Turn.X(f.toe); Vector3 ball = (rest[a + 3] - rest[a + 2]) * s, end = f.at + Vector3.up * (S.Ankle.y * s);
                // rolling up onto the toes: the ball of the foot stays put and the heel comes up round it. landing: the heel touches first and the foot rolls down
                Quaternion flat = Turn.Y(f.yaw); if (f.toe > 0) end += flat * ball - hold * ball; else { Vector3 heel = new Vector3(0, -S.Ankle.y, -.045f) * s; end += flat * heel - hold * heel; } Bend(a, end, hip, hold); float toes = f.air ? Mathf.Clamp(f.toe * .30f, 0, 20) : f.toe; Put(a + 3, a + 2, hold * Turn.X(-Mathf.Max(0, toes)));
            }
            // ------------------------------------------------ arms: each one swings with the opposite leg
            float armLead = -Mathf.Sin(w - mid - .22f) * run * wild; for (int i = 0; i < 2; i++)
            {
                int a = i == 0 ? S.ArmL : S.ArmR; float side = i == 0 ? -1 : 1, swing = side * armLead, late = side * -Mathf.Sin(w - mid - .55f) * run, wide = Mathf.Lerp(17, Mathf.Lerp(30, 42, fast), gait); Put(a, S.Chest, chest);
                // the sculpted arm hangs a little out from the body: bring it in, more for walking than for running
                Quaternion pump = chest * Turn.Y(-side * 12 * gait * (.4f + .6f * Mathf.Max(0, swing))) * Turn.X(-(swing > 0 ? .9f : 1.1f) * wide * swing + 5 * gait) * Turn.Z(-side * Mathf.Lerp(13, 19, gait)); float bend = Mathf.Lerp(8, Mathf.Lerp(13 + 9 * Mathf.Max(0, late), 88 + 22 * late, gait), run), sway = (1 - run) * 1.2f * Mathf.Sin(breath * 1.1f + i);
                Quaternion upper = pump * Turn.X(sway), fore = upper * Turn.X(-bend);
                // running: the forearm folds straight ahead, never out to the side
                if (gait > .001f) { Quaternion flat = chest * Turn.X(-(swing > 0 ? .9f : 1.1f) * wide * swing + 5); float bs = Mathf.Sin(bend * .0174533f), bc = Mathf.Cos(bend * .0174533f); fore = Turn.Blend(fore, Turn.Face(flat * new Vector3(-side * .07f, -bc, bs), flat * new Vector3(0, bs, bc)) * Turn.Undo(Turn.Face(rest[a + 2] - rest[a + 1], Vector3.forward)), gait); }
                Vector3 el = pos[a] + upper * ((rest[a + 1] - rest[a]) * s); if (reach > .001f)
                { Quaternion out1 = Turn.Face(Vector3.Lerp(look - pos[a], q * Vector3.forward, .25f) + q * new Vector3(-side * .05f, .04f + .05f * swing, 0), Vector3.up), hang = Turn.Face(rest[a + 1] - rest[a], Vector3.forward), hang2 = Turn.Face(rest[a + 2] - rest[a + 1], Vector3.forward); upper = Turn.Blend(upper, out1 * Turn.X(16 + 10 * swing) * Turn.Undo(hang), reach); fore = Turn.Blend(fore, out1 * Turn.X(-9) * Turn.Undo(hang2), reach); el = pos[a] + upper * ((rest[a + 1] - rest[a]) * s); }
                float whip = Mathf.Lerp(5, 13, gait) * side * Mathf.Cos(w - mid - .55f) * run; flopV[i] += ((whip - flop[i]) * 130 - flopV[i] * 14) * dt; flop[i] += flopV[i] * dt; rot[a] = upper; pos[a + 1] = el; rot[a + 1] = fore; Quaternion hand = fore * Turn.X((Mathf.Lerp(-6, 4, gait) + flop[i]) * (1 - reach) - 46 * reach); Put(a + 2, a + 1, hand); Put(a + 3, a + 2, hand * Turn.X(flop[i] * .4f * (1 - reach)) * Turn.Z(side * Mathf.Lerp(8 + 3 * Mathf.Sin(breath * .9f + i * 2), 4, reach)));
            }
            // ------------------------------------------------ coat tails: pushed back by speed, lifted a little by each stride
            float wantX = Mathf.Lerp(1, Mathf.Lerp(4, 12 + 20 * fast, gait), run) - 5 * dip * gait, wantZ = Mathf.Clamp(turn * .06f, -16, 16); tailV += ((wantX - tailX) * 90 - tailV * 11) * dt; tailX += tailV * dt; tailW += ((wantZ - tailZ) * 60 - tailW * 8) * dt; tailZ += tailW * dt; for (int i = 0; i < 2; i++) Put(S.TailL + i, S.Pelvis, hip * Turn.X(Mathf.Max(tailX - (i == 0 ? 1 : -1) * Mathf.Lerp(3, 5, gait) * lead, -4)) * Turn.Z(tailZ + (i == 0 ? -1 : 1) * 3 * gait));
        }
        static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        void Put(int b, int parent, Quaternion r) { pos[b] = pos[parent] + rot[parent] * ((rest[b] - rest[parent]) * scale); rot[b] = r; }
        void Bend(int a, Vector3 end, Quaternion body, Quaternion hold)
        {
            Vector3 r0 = rest[a], r1 = rest[a + 1], r2 = rest[a + 2]; float la = (r1 - r0).magnitude * scale, lb = (r2 - r1).magnitude * scale; Vector3 p = pos[a], d = end - p; float D = d.magnitude, far = (la + lb) * .996f; if (D > far) { d *= far / D; D = far; } D = Mathf.Max(D, .12f); Vector3 dir = d.normalized, rd = (r2 - r0).normalized, bend = (r1 - r0 - rd * Vector3.Dot(r1 - r0, rd)).normalized, pole = body * new Vector3(0, .25f, 1); pole = (pole - dir * Vector3.Dot(pole, dir)).normalized;
            float x = Mathf.Clamp((la * la - lb * lb + D * D) / (2 * D), -la, la), y = Mathf.Sqrt(Mathf.Max(0, la * la - x * x)); Vector3 k = p + dir * x + pole * y, e = p + dir * D, rn = Vector3.Cross(rd, bend), n = Vector3.Cross(dir, pole); rot[a] = Turn.Face(k - p, n) * Turn.Undo(Turn.Face(r1 - r0, rn)); pos[a + 1] = k; rot[a + 1] = Turn.Face(e - k, n) * Turn.Undo(Turn.Face(r2 - r1, rn)); pos[a + 2] = e; rot[a + 2] = hold;
        }
        public Vector3 Contact(int i, out bool down) { down = !feet[i].air; return feet[i].at; }
    }
}
