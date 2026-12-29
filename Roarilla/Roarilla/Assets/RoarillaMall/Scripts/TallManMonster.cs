using UnityEngine;

namespace Roarilla
{
    using S = RunSkeleton;

    /// <summary>
    /// The tall man. He walks round the wrecked lobby and its two hallways, follows voices, and never makes a sound of his own: only his chase music gives him away.
    /// CrawlerBrain decides where he goes and RunPose moves his body. Blood creeps in from the edges of your view as he gets near.
    /// </summary>
    public class TallManMonster : MonoBehaviour
    {
        [Header("Parts (filled in by the mall builder)")]
        public GorillaRig player; public PlayerVoice voice; public NavMapAsset ground; public Transform[] bones; public SkinnedMeshRenderer closeUp, farAway; public Renderer screen; public AudioClip music; public float scale = 1.28f;

        [Header("How he behaves")]
        public CrawlerBrain brain = new CrawlerBrain { wander = true, roamSpeed = 1.35f, listenSpeed = 2.4f, chaseSpeed = 6.8f, windUp = 2.6f, chaseStart = 2.8f, goBackSpeed = 1.5f, noticeRange = 15, touchRange = 1.8f, catchRange = 1.0f, sightRange = 22, loseAfter = 4 };
        [Tooltip("He only bothers with you below this height, so the stairs are the way out")] public float hisLevel = -9.5f;
        [Tooltip("Send the player back to the spawn point when he catches them")] public bool sendBack = true;

        [Header("Chase music")]
        [Range(0, 1)] public float musicVolume = .85f; [Tooltip("The music has faded to nothing this far from him")] public float musicReach = 34;

        [Header("Blood round the edge of your view")]
        [Tooltip("Starts this far away while he is just wandering")] public float dreadReach = 11; [Tooltip("Starts this far away while he is chasing")] public float chaseReach = 26; [Range(0, 1)] public float blood = .85f; [Tooltip("How solid the blood is: lower = more see-through")] [Range(0, 1)] public float bloodSolid = .24f;

        public bool Hunting { get { return brain.State == CrawlerBrain.Mood.Chase; } }

        static readonly int Blood = Shader.PropertyToID("_RoarillaBlood"), See = Shader.PropertyToID("_See"); const float Below = -5f;
        readonly RunPose pose = new RunPose(); AudioSource song; Vector3 root, lastHead, grabFrom; float yaw, rush, tension, dread, fade, grabbing = -1; bool shown; MaterialPropertyBlock tint;

        void Start()
        {
            if (ground == null || ground.map == null || ground.map.route == null || ground.map.route.Length < 2 || player == null) { enabled = false; Debug.LogWarning("The tall man has no floor map. Run Roarilla > Build Abandoned Mall again."); return; }
            brain.Begin(ground.map, Random.Range(1, 100000)); pose.scale = scale; pose.floor = p => grabbing >= 0 ? root.y : ground.map.Height(p, root.y); root = brain.Position; yaw = brain.Yaw; pose.Reset(root, yaw); lastHead = player.head.position; song = Hunted.Speaker("Chase music", bones[S.Chest], music, musicReach); Show(false);
        }
        void OnDisable() { Hunted.Clear(1); Shader.SetGlobalVector(Blood, Vector4.zero); if (screen != null) screen.enabled = false; }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; Vector3 head = player.head.position; float v = new Vector2(head.x - lastHead.x, head.z - lastHead.z).magnitude / dt; lastHead = head; rush = Mathf.Lerp(rush, v > 15 ? 0 : v, Turn.Soft(6, dt)); bool below = head.y < Below; Vector3 speed = Vector3.zero;
            if (grabbing < 0)
            {
                brain.Think(head, head.y < hisLevel && !Hunted.Taken, voice != null ? voice.Loudness : 0, rush, dt); root = brain.Position; yaw = brain.Yaw; speed = brain.Velocity;
                if (brain.Caught && !Hunted.Taken) { Hunted.Taken = true; grabbing = 0; grabFrom = root; player.Buzz(true, 1, .8f); player.Buzz(false, 1, .8f); }
            }
            if (grabbing >= 0) Grab(head, dt); bool hunting = Hunting || grabbing >= 0; tension = Mathf.MoveTowards(tension, hunting ? 1 : 0, dt * (hunting ? 2.2f : below ? .30f : .8f)); float far = Vector3.Distance(head, root + Vector3.up * 1.4f); Body(head, speed, below, far, dt);
            Hunted.Play(song, tension, musicVolume, below || grabbing >= 0); Hunted.Say(1, below ? tension * Mathf.Clamp01(1.2f - far / musicReach) : 0);
            float calm = Mathf.Pow(Mathf.Clamp01(1 - far / dreadReach), 1.4f) * .45f, hunt = tension * Mathf.Pow(Mathf.Clamp01(1 - far / chaseReach), .75f), want = below ? Mathf.Max(calm, hunt) * blood : 0; if (grabbing >= 0) want = 1.35f; dread = Mathf.Lerp(dread, want, Turn.Soft(want > dread ? 3 : 1.3f, dt)); if (grabbing < 0) fade = Mathf.MoveTowards(fade, 0, dt * .9f);
            bool on = dread > .01f || fade > .004f; if (screen != null) { if (screen.enabled != on) screen.enabled = on; if (on) { if (tint == null) tint = new MaterialPropertyBlock(); tint.SetFloat(See, bloodSolid); screen.SetPropertyBlock(tint); } } Shader.SetGlobalVector(Blood, new Vector4(dread, fade, .5f + .5f * Mathf.Sin(Time.time * Mathf.Lerp(3.2f, 7f, tension)), 0));
        }

        void Show(bool on) { shown = on; if (closeUp != null) closeUp.enabled = false; if (farAway != null) farAway.enabled = false; }
        void Body(Vector3 head, Vector3 speed, bool below, float far, float dt)
        {
            bool on = below && far < 60; if (on != shown) { Show(on); if (on) pose.Reset(root, yaw); } if (!on) return;
            bool stare = grabbing >= 0 || brain.State != CrawlerBrain.Mood.Roam && brain.State != CrawlerBrain.Mood.GoBack; pose.reach = Mathf.MoveTowards(pose.reach, grabbing >= 0 || Hunting && far < 8 ? 1 : Hunting ? .30f : 0, dt * 2.5f); pose.Step(root, yaw, speed, Hunting && far < 16 || grabbing >= 0 ? head : brain.Interest + Vector3.up * .9f, stare, dt);
            for (int i = 0; i < bones.Length; i++) bones[i].SetPositionAndRotation(pose.pos[i], pose.rot[i]); bool near = far < (closeUp.enabled ? 10f : 9f) || grabbing >= 0; if (closeUp.enabled != near) closeUp.enabled = near; if (farAway.enabled == near) farAway.enabled = !near;
        }
        /// <summary>His face stops a hand's width from yours, the blood closes over, and you wake up at the start.</summary>
        void Grab(Vector3 head, float dt)
        {
            grabbing += dt; Vector3 f = player.head.forward; f.y = 0; f = f.sqrMagnitude < .01f ? Vector3.forward : f.normalized; float t = Mathf.Clamp01(grabbing / .2f); Vector3 at = head + f * (Mathf.Lerp(1.05f, .55f, Mathf.Clamp01(grabbing / .7f)) + S.Face.z * scale); at.y = head.y - S.Face.y * scale + .03f; root = Vector3.Lerp(grabFrom, at, t * t); yaw = Turn.Yaw(-f); fade = Mathf.Clamp01((grabbing - .85f) / .4f);
            if (grabbing < 1.3f) return; if (sendBack) player.Respawn(); lastHead = player.head.position; grabbing = -1; Hunted.Taken = false; tension = 0; dread = 0; fade = 1; root = brain.Position; yaw = brain.Yaw; pose.Reset(root, yaw);
        }
        /// <summary>For testing: puts you in the lobby, a little way from him.</summary>
        public void BringPlayer()
        { Vector3 a = brain.Position, best = ground.map.route[0]; float miss = 1e9f; foreach (Vector3 r in ground.map.route) { float m = Mathf.Abs((r - a).magnitude - 10); if (m < miss) { miss = m; best = r; } } Vector3 to = best + Vector3.up; if (player.InHeadset) player.transform.position += to - player.head.position; else player.head.position = to; lastHead = player.head.position; }
    }
}
