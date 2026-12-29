using System;
using UnityEngine;

namespace Roarilla
{
    /// <summary>
    /// How a monster thinks. It roams its own part of the building for ever. It hunts by ear: talk and it comes to look, talk close by or loudly and it chases.
    /// Go quiet and get out of sight and it searches where it last heard you, then goes back to where it belongs.
    /// </summary>
    [Serializable]
    public class CrawlerBrain
    {
        public enum Mood { Roam, Listen, Chase, Search, GoBack }

        [Header("Speed, in metres a second")]
        public float roamSpeed = 1.15f; public float listenSpeed = 2.3f, chaseSpeed = 4.4f, goBackSpeed = 1.7f;
        [Header("Hearing")]
        [Tooltip("How far away she hears a whisper, in metres")] public float whisperRange = 8f;
        [Tooltip("How far away she hears a shout, in metres")] public float shoutRange = 32f;
        [Tooltip("Rushing around right beside her is heard too, up to this far. 0 = she only hears talking")] public float footstepRange = 7f;
        [Header("Sight")]
        [Tooltip("How far she can see you once she is chasing")] public float sightRange = 20f;
        [Tooltip("She always knows you are there this close, whichever way she is facing")] public float touchRange = 1.6f;
        [Header("Giving up")]
        [Tooltip("Seconds of quiet, out of sight, before she loses you")] public float loseAfter = 4.5f;
        public float searchFor = 7f;
        [Tooltip("How close she has to get to catch you")] public float catchRange = .85f;

        [Tooltip("Seconds to get from a jog up to full chase speed. 0 = straight away")] public float windUp; public float chaseStart = 3f;
        [Tooltip("Spots you this far away in front, even if you are silent. Less than half as far behind. 0 = only by ear")] public float noticeRange = 12f;

        [HideInInspector, Tooltip("Goes to random stops instead of up and down a line")] public bool wander;

        public Mood State { get; private set; }
        public Vector3 Position { get; private set; }
        public float Yaw { get; private set; }
        public Vector3 Velocity { get; private set; }
        /// <summary>The spot she is interested in.</summary>
        public Vector3 Interest { get; private set; }
        /// <summary>True for one step when she catches you.</summary>
        public bool Caught { get; private set; }
        public float Suspicion { get { return alert; } }

        NavMap map; NavPath path; System.Random rnd; int step, dir = 1, node, spots; float alert, lost, timer, pause, repath, stuck, rest, boxed, chasing; Vector3 goal, last; bool have;
        float Rand(float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }

        public void Begin(NavMap m, int seed) { map = m; path = new NavPath(m); rnd = new System.Random(seed); step = m.route.Length / 4; Position = m.route[step]; Yaw = Turn.Yaw(m.route[step + 1] - m.route[step]); State = Mood.Roam; have = false; NextStop(); }

        /// <summary>Starts again from a place of your choosing.</summary>
        public void Place(Vector3 at, float yaw) { Position = last = at; Yaw = yaw; Velocity = Vector3.zero; alert = lost = rest = 0; Caught = false; Change(Mood.Roam); NextStop(); Interest = at; }
        void Change(Mood m) { State = m; timer = 0; boxed = 0; chasing = 0; lost = 0; pause = 0; repath = 0; have = false; }
        void Go(Vector3 to) { goal = to; have = false; repath = 0; }
        void NextStop() { if (wander) { for (int k = 0; k < 12; k++) { int i = rnd.Next(map.route.Length); float d = (map.route[i] - Position).magnitude; if (d > 6 && d < 34) { step = i; break; } } Go(map.route[step]); return; } if (step + dir < 0 || step + dir >= map.route.Length) dir = -dir; else if (Rand(0, 1) < .06f) dir = -dir; step = Mathf.Clamp(step + dir, 0, map.route.Length - 1); Go(map.route[step]); }

        /// <summary>One step. voice = how loud you are, 0 to 1. rush = how fast you are moving. reachable = you are on her level.</summary>
        public void Think(Vector3 player, bool reachable, float voice, float rush, float dt)
        {
            Caught = false; rest -= dt; Vector3 to = player - Position; float flat = new Vector2(to.x, to.z).magnitude; bool here = reachable && rest <= 0;
            // a wall between you counts: the nearest bit of floor has to be right by your feet, not round the other side
            bool sameSide = map.Sees(Position, player);
            // ears
            float range = voice > .06f ? Mathf.Lerp(whisperRange, shoutRange, Mathf.Clamp01((voice - .06f) / .74f)) : 0; bool heard = here && flat < range, steps = here && rush > 1.6f && flat < footstepRange, near = here && flat < touchRange && Mathf.Abs(to.y) < 1.8f && sameSide; if (heard) alert += dt * (1.1f + 3.5f * voice) * (1.25f - flat / range); if (steps) alert += dt * .9f; float ahead = Mathf.Abs(Turn.Gap(Yaw, Turn.Yaw(to))), eye = noticeRange * (ahead < 75 ? 1 : ahead < 115 ? .6f : .4f); bool spotted = here && flat < eye && sameSide; if (spotted) alert += dt * Mathf.Lerp(5f, 1.5f, flat / eye); alert = Mathf.Clamp(alert - dt * .10f, 0, 1.4f); if (!here) alert = 0;
            bool sees = here && State == Mood.Chase && flat < sightRange && sameSide;
            if (State != Mood.Chase)
            {
                if (near || alert > .95f || heard && flat < 8 && alert > .45f) { Interest = Spot(player); Change(Mood.Chase); }
                else if (heard && alert > .22f || steps && alert > .4f || spotted && alert > .35f) { if (State != Mood.Listen) Change(Mood.Listen); if ((Interest - player).sqrMagnitude > .5f || !have) { Interest = Spot(player); Go(Interest); } timer = 0; }
            }
            float speed = 0; switch (State)
            {
                case Mood.Roam:
                    speed = roamSpeed; if (pause > 0) { pause -= dt; speed = 0; } else if (Arrived(.7f)) { NextStop(); if (Rand(0, 1) < .16f) pause = Rand(.8f, 2.6f); } break;
                case Mood.Listen:
                    speed = listenSpeed; if (Arrived(1.0f)) { speed = 0; timer += dt; if (timer > 2.2f) { spots = 0; Change(Mood.Search); Go(Interest); } } break;
                case Mood.Chase:
                    chasing += dt; speed = windUp > 0 ? Mathf.Lerp(chaseStart, chaseSpeed, Mathf.SmoothStep(0, 1, chasing / windUp)) : chaseSpeed; if (sees || heard || steps || near) { Interest = Spot(player); lost = 0; } else lost += dt; if (!here) lost += dt * 3; if (lost > loseAfter) { alert = 0; spots = 0; Change(Mood.Search); Go(Interest); break; }
                    if ((goal - Interest).sqrMagnitude > .16f) { goal = Interest; repath = Mathf.Min(repath, .25f); } boxed = Velocity.magnitude < .3f ? boxed + dt : 0; if (boxed > 4.5f) { alert = 0; rest = 3; Change(Mood.GoBack); Home(); break; }   // cannot get to you: loses interest and wanders off
                    // if you are squeezed into a gap or up on something, she reaches in for you
                    if (here && sameSide && flat < catchRange + Mathf.Clamp(boxed - .4f, 0, .8f) && Mathf.Abs(to.y) < 1.7f + Mathf.Clamp(boxed - .4f, 0, .8f)) { Caught = true; rest = 6; alert = 0; Change(Mood.GoBack); Home(); return; } break;
                case Mood.Search:
                    speed = listenSpeed * .75f; timer += dt; if (timer > searchFor) { Change(Mood.GoBack); Home(); } else if (Arrived(.7f)) { speed = 0; pause += dt; if (pause > 1.1f && spots < 3) { pause = 0; spots++; int i = map.Nearest(Interest + new Vector3(Rand(-3, 3), 0, Rand(-3, 3)), 1.5f); if (i >= 0) Go(map.Point(i)); } } break;
                case Mood.GoBack:
                    speed = goBackSpeed; if (Arrived(.7f)) { Change(Mood.Roam); NextStop(); } break;
            }
            Move(speed, sees && flat < 7 ? (Vector3?)Spot(player) : null, dt);
        }
        void Home() { float best = 1e9f; for (int i = 0; i < map.route.Length; i++) { float d = (map.route[i] - Position).sqrMagnitude; if (d < best) { best = d; step = i; } } Go(map.route[step]); }
        /// <summary>The floor point nearest to somebody.</summary>
        Vector3 Spot(Vector3 p) { int i = map.At(p); if (!map.Open(i)) i = map.Nearest(p, 2.5f); return i >= 0 ? new Vector3(map.Open(map.At(p)) ? p.x : map.Point(i).x, map.Point(i).y, map.Open(map.At(p)) ? p.z : map.Point(i).z) : p; }
        bool Arrived(float near) { Vector3 d = goal - Position; return d.x * d.x + d.z * d.z < near * near; }

        void Move(float speed, Vector3? straight, float dt)
        {
            Vector3 aim = Position; bool go = speed > .01f; if (go)
            {
                if (straight.HasValue) { aim = straight.Value; have = false; repath = 0; }
                else
                {
                    repath -= dt; if (!path.Busy && repath <= 0) { path.Begin(map.Nearest(Position, 1.5f), map.Nearest(goal, 2.5f)); repath = State == Mood.Chase ? .45f : 2.5f; } if (path.Busy && path.Work(1400)) { have = path.Found; node = 0; }
                    if (have) { for (int k = 0; k < 5 && node + 1 < path.points.Count; k++) if (map.Clear(Position, path.points[Mathf.Min(node + 2, path.points.Count - 1)])) node = Mathf.Min(node + 2, path.points.Count - 1); else { Vector3 e = path.points[node] - Position; if (e.x * e.x + e.z * e.z < .09f) node++; break; } aim = path.points[Mathf.Min(node, path.points.Count - 1)]; } else go = false;
                }
            }
            Vector3 d = aim - Position; d.y = 0; float far = d.magnitude, want = 0; if (go && far > .05f) { float gap = Turn.Gap(Yaw, Turn.Yaw(d)), rate = Mathf.Lerp(130, 330, Mathf.Clamp01((speed - 1) / 3.4f)); Yaw += Mathf.Clamp(gap, -rate * dt, rate * dt); want = speed * Mathf.Clamp01(1.15f - Mathf.Abs(gap) / 80f); if (straight.HasValue) want = Mathf.Min(want, far * 7); }
            float now = Mathf.MoveTowards(Velocity.magnitude, want, dt * (State == Mood.Chase ? windUp > 0 ? 7 : 11 : 4.5f)); Vector3 f = new Vector3(Mathf.Sin(Yaw * .0174533f), 0, Mathf.Cos(Yaw * .0174533f)), move = f * (now * dt), at = Position + move; int c = map.At(at), o = map.At(Position);
            if (!map.Open(c) || map.Open(o) && c != o && !map.Clear(Position, at))
            {   // slide along whatever is in the way
                Vector3 ax = Position + new Vector3(move.x, 0, 0), az = Position + new Vector3(0, 0, move.z); if (map.Clear(Position, ax)) at = ax; else if (map.Clear(Position, az)) at = az; else { int i = map.Nearest(Position, 2); at = i >= 0 ? Vector3.MoveTowards(Position, map.Point(i), now * dt + .2f * dt) : Position; }
            }
            at.y = map.Height(at, Position.y); Velocity = dt > 0 ? new Vector3(at.x - Position.x, 0, at.z - Position.z) * (1 / dt) : Vector3.zero; Position = at;
            // never stay wedged
            if (go && now > .2f && (Position - last).sqrMagnitude < .0004f * dt * dt * 3600) { stuck += dt; if (stuck > 1.5f) { stuck = 0; have = false; repath = 0; if (State == Mood.Roam) NextStop(); } } else stuck = 0; last = Position;
        }
    }
}
