using UnityEngine;

namespace Roarilla
{
    /// <summary>
    /// The maths behind arm movement: hands stick to surfaces, and pushing against them moves your body.
    /// The technique follows Another Axiom's open source GorillaLocomotion (MIT licence).
    /// </summary>
    public class ArmSwing
    {
        /// <summary>Sweeps a ball from start along move. Returns true, and where the ball stops, if it hits something.</summary>
        public delegate bool Sweep(Vector3 start, float radius, Vector3 move, out Vector3 stop, out Vector3 normal);

        public class Hand { public Vector3 at; public bool touching; }

        public readonly Hand left = new Hand(), right = new Hand();
        public float handRadius = .05f, headRadius = .15f, slip = .03f, launchSpeed = .4f, jumpBoost = 1.1f, topSpeed = 6.5f;
        public Sweep sweep;

        Vector3 lastHead, lastRig;
        readonly Vector3[] speeds = new Vector3[8];
        int next;

        public void Reset(Vector3 rig, Vector3 head, Vector3 l, Vector3 r)
        {
            lastHead = head; lastRig = rig; left.at = l; right.at = r; left.touching = right.touching = false;
            for (int i = 0; i < speeds.Length; i++) speeds[i] = Vector3.zero;
        }

        bool Slide(Vector3 start, float radius, Vector3 move, out Vector3 end)
        {
            Vector3 n, n2, end2;
            if (!sweep(start, radius, move, out end, out n)) return false;
            // slide a little along the surface with whatever movement is left over
            Vector3 left = start + move - end; left = (left - n * Vector3.Dot(left, n)) * slip;
            if (left.sqrMagnitude > 1e-10f) end = sweep(end, radius, left, out end2, out n2) ? end2 : end + left;
            return true;
        }

        /// <summary>One frame. Give it where the head and hands really are; it returns how far the body should move.</summary>
        public Vector3 Step(Vector3 rig, Vector3 head, Vector3 l, Vector3 r, float dt, out bool stopFall, out bool launch, out Vector3 launchVelocity)
        {
            stopFall = false;
            Vector3 dl = Push(left, l, dt, ref stopFall), dr = Push(right, r, dt, ref stopFall);
            bool lt = left.touching || dl.sqrMagnitude > 0, rt = right.touching || dr.sqrMagnitude > 0;
            Vector3 body = lt && rt ? (dl + dr) * .5f : dl + dr;

            // never let the head go through a wall
            Vector3 stop, n;
            if (sweep(lastHead, headRadius, head + body - lastHead, out stop, out n)) body = stop - head;

            Finish(left, l + body, head + body); Finish(right, r + body, head + body);

            if (dt > 1e-5f) { speeds[next] = (rig + body - lastRig) * (1f / dt); next = (next + 1) % speeds.Length; }
            lastRig = rig + body; lastHead = head + body;

            Vector3 avg = Vector3.zero; for (int i = 0; i < speeds.Length; i++) avg += speeds[i]; avg = avg * (1f / speeds.Length);
            launch = (left.touching || right.touching) && avg.magnitude > launchSpeed;
            launchVelocity = avg * jumpBoost; float m = launchVelocity.magnitude; if (m > topSpeed) launchVelocity = launchVelocity * (topSpeed / m);
            return body;
        }

        Vector3 Push(Hand h, Vector3 target, float dt, ref bool stopFall)
        {
            Vector3 end;
            if (!Slide(h.at, handRadius, target - h.at + Vector3.down * (2f * 9.8f * dt * dt), out end)) return Vector3.zero;
            stopFall = true;
            return (h.touching ? h.at : end) - target;
        }

        void Finish(Hand h, Vector3 target, Vector3 head)
        {
            Vector3 end;
            if (Slide(h.at, handRadius, target - h.at, out end)) { h.at = end; h.touching = true; }
            else { h.at = target; h.touching = false; }
            // free a hand that got left behind
            Vector3 s, n; if (h.touching && (target - h.at).sqrMagnitude > 1f && !sweep(head, handRadius, target - head, out s, out n)) { h.at = target; h.touching = false; }
        }

        /// <summary>Call after turning, so the hands swing round with you.</summary>
        public void Moved(Vector3 rig, Vector3 head, Vector3 l, Vector3 r) { lastRig = rig; lastHead = head; left.at = l; right.at = r; left.touching = right.touching = false; }
    }
}
