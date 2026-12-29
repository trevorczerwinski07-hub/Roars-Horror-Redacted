using UnityEngine;
using UnityEngine.XR;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Roarilla
{
    using InputDevice = UnityEngine.XR.InputDevice;
    using CommonUsages = UnityEngine.XR.CommonUsages;

    /// <summary>
    /// The player. In a headset: swing your arms to move, right stick turns, A toggles the headlamp.
    /// With no headset (testing on the PC): WASD, hold right mouse to look, Q/E down/up, Shift faster, F headlamp, click computer keys and shop buttons.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class GorillaRig : MonoBehaviour
    {
        [Header("Parts (filled in by the mall builder)")]
        public Transform head;
        public Transform leftHand, rightHand;
        public CapsuleCollider body;
        public Transform spawnPoint;

        [Header("Feel")]
        [Tooltip("How far your hands can be from your head")] public float armLength = 1.5f;
        [Tooltip("Higher = bigger jumps")] public float jumpBoost = 1.1f;
        [Tooltip("Fastest launch speed")] public float topSpeed = 6.5f;
        [Tooltip("Degrees per turn")] public float snapTurn = 45f;
        [Tooltip("How far your eyes are above the ground when sitting still")] public float eyeHeight = .72f;
        public LayerMask surfaces = ~(1 << 2);

        [Header("Headlamp")]
        public bool headlamp;
        [Range(0, 2)] public float headlampStrength = 1f;

        /// <summary>Where each hand actually is (stopped by walls).</summary>
        public Vector3 LeftPos { get { return arms.left.at; } }
        public Vector3 RightPos { get { return arms.right.at; } }
        public bool InHeadset { get; private set; }

        readonly ArmSwing arms = new ArmSwing();
        Rigidbody rb;
        bool turned, lampHeld, placed;
        float flyYaw, flyPitch;
        static readonly int TorchPos = Shader.PropertyToID("_RoarillaTorchPos"), TorchDir = Shader.PropertyToID("_RoarillaTorchDir");

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.freezeRotation = true; rb.useGravity = true; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            arms.sweep = Sweep;
        }

        void OnEnable() { Application.onBeforeRender += LateHead; }
        void OnDisable() { Application.onBeforeRender -= LateHead; Shader.SetGlobalVector(TorchPos, Vector4.zero); }

        bool Sweep(Vector3 start, float radius, Vector3 move, out Vector3 stop, out Vector3 normal)
        {
            stop = start; normal = Vector3.up; float d = move.magnitude; if (d < 1e-6f) return false;
            Vector3 dir = move / d; RaycastHit hit;
            // the ball is a hair smaller than the hand, so it can start flush against a wall
            if (Physics.SphereCast(start, radius * .95f, dir, out hit, d + radius * .05f, surfaces, QueryTriggerInteraction.Ignore) && hit.distance > 0f)
            { normal = hit.normal; stop = hit.point + hit.normal * radius; return true; }
            if (Physics.Raycast(start, dir, out hit, d + radius * .9f, surfaces, QueryTriggerInteraction.Ignore))
            { normal = hit.normal; stop = hit.point + hit.normal * radius; return true; }
            return false;
        }

        static bool Pose(XRNode node, out Vector3 p, out Quaternion r)
        {
            p = Vector3.zero; r = Quaternion.identity; InputDevice d = InputDevices.GetDeviceAtXRNode(node); if (!d.isValid) return false;
            bool eye = node == XRNode.Head && d.TryGetFeatureValue(CommonUsages.centerEyePosition, out p) && d.TryGetFeatureValue(CommonUsages.centerEyeRotation, out r);
            return eye || (d.TryGetFeatureValue(CommonUsages.devicePosition, out p) && d.TryGetFeatureValue(CommonUsages.deviceRotation, out r));
        }

        void LateHead()
        {
            Vector3 p; Quaternion r;
            if (InHeadset && Pose(XRNode.Head, out p, out r)) { head.localPosition = p; head.localRotation = r; Torch(); }
        }

        Vector3 Reach(Vector3 world) { Vector3 d = world - head.position; return d.magnitude > armLength ? head.position + d.normalized * armLength : world; }

        void Update()
        {
            Vector3 hp, lp, rp; Quaternion hr, lr, rr;
            InHeadset = Pose(XRNode.Head, out hp, out hr);
            if (!InHeadset) { Desktop(); Torch(); return; }
            head.localPosition = hp; head.localRotation = hr;
            bool l = Pose(XRNode.LeftHand, out lp, out lr), r = Pose(XRNode.RightHand, out rp, out rr);
            if (!l) { lp = hp + hr * new Vector3(-.2f, -.35f, .2f); lr = hr; }
            if (!r) { rp = hp + hr * new Vector3(.2f, -.35f, .2f); rr = hr; }
            if (!placed) { Respawn(); placed = true; }

            Turn();
            Vector3 lw = Reach(transform.TransformPoint(lp)), rw = Reach(transform.TransformPoint(rp)), v; bool stop, launch;
            arms.jumpBoost = jumpBoost; arms.topSpeed = topSpeed;
            Vector3 move = arms.Step(transform.position, head.position, lw, rw, Time.deltaTime, out stop, out launch, out v);
            if (move.sqrMagnitude > 0) transform.position += move;
            if (stop) rb.linearVelocity = Vector3.zero;
            if (launch) rb.linearVelocity = v;

            leftHand.SetPositionAndRotation(arms.left.at, transform.rotation * lr); rightHand.SetPositionAndRotation(arms.right.at, transform.rotation * rr);
            FitBody(); Torch();
            if (transform.position.y < -20f) Respawn();
        }

        void FitBody()
        {
            body.height = eyeHeight - .10f; body.center = Vector3.zero;
            body.transform.SetPositionAndRotation(head.position + Vector3.down * (eyeHeight + .10f) * .5f, Quaternion.identity);
        }

        void Turn()
        {
            InputDevice d = InputDevices.GetDeviceAtXRNode(XRNode.RightHand); Vector2 s; bool a;
            if (d.TryGetFeatureValue(CommonUsages.primary2DAxis, out s))
            {
                if (!turned && Mathf.Abs(s.x) > .7f) { turned = true; transform.RotateAround(head.position, Vector3.up, Mathf.Sign(s.x) * snapTurn); Snap(); }
                else if (Mathf.Abs(s.x) < .4f) turned = false;
            }
            if (d.TryGetFeatureValue(CommonUsages.primaryButton, out a)) { if (a && !lampHeld) headlamp = !headlamp; lampHeld = a; }
        }

        void Snap()
        {
            Vector3 p; Quaternion r; Vector3 l = Pose(XRNode.LeftHand, out p, out r) ? Reach(transform.TransformPoint(p)) : head.position, q = Pose(XRNode.RightHand, out p, out r) ? Reach(transform.TransformPoint(p)) : head.position;
            arms.Moved(transform.position, head.position, l, q);
        }

        /// <summary>Puts your head at the spawn point, facing the right way.</summary>
        public void Respawn()
        {
            if (spawnPoint != null)
            {
                transform.rotation = Quaternion.Euler(0, spawnPoint.eulerAngles.y - head.localEulerAngles.y, 0);
                transform.position += spawnPoint.position + Vector3.up * (eyeHeight + .15f) - head.position;
            }
            if (!rb.isKinematic) rb.linearVelocity = Vector3.zero;
            Snap(); arms.Reset(transform.position, head.position, arms.left.at, arms.right.at);
        }

        void Torch()
        {
            Vector3 p = head.position, f = head.forward;
            Shader.SetGlobalVector(TorchPos, new Vector4(p.x, p.y, p.z, headlamp ? headlampStrength : 0)); Shader.SetGlobalVector(TorchDir, new Vector4(f.x, f.y, f.z, 0));
        }

        public void Buzz(bool left, float strength, float seconds)
        { InputDevice d = InputDevices.GetDeviceAtXRNode(left ? XRNode.LeftHand : XRNode.RightHand); if (d.isValid) d.SendHapticImpulse(0, strength, seconds); }

        // ------------------------------------------------ looking around without a headset
        void Desktop()
        {
#if ENABLE_INPUT_SYSTEM
            if (!rb.isKinematic || !placedDesk)
            {
                rb.isKinematic = true; placedDesk = true; leftHand.gameObject.SetActive(false); rightHand.gameObject.SetActive(false);
                if (spawnPoint != null) { head.position = spawnPoint.position + Vector3.up * 1.2f; flyYaw = spawnPoint.eulerAngles.y; }
                body.enabled = false;
            }
            Keyboard k = Keyboard.current; Mouse m = Mouse.current; if (k == null || m == null) return;
            if (m.rightButton.isPressed) { Vector2 d = m.delta.ReadValue() * .12f; flyYaw += d.x; flyPitch = Mathf.Clamp(flyPitch - d.y, -88, 88); }
            head.rotation = Quaternion.Euler(flyPitch, flyYaw, 0);
            Vector3 w = new Vector3((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), 0, (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
            Vector3 go = Quaternion.Euler(0, flyYaw, 0) * w + Vector3.up * ((k.eKey.isPressed ? 1 : 0) - (k.qKey.isPressed ? 1 : 0));
            go = Vector3.ClampMagnitude(go, 1) * ((k.leftShiftKey.isPressed ? 9f : 3.5f) * Time.deltaTime);
            Vector3 stop, n; for (int i = 0; i < 2 && go.sqrMagnitude > 1e-9f; i++) { if (!Sweep(head.position, .2f, go, out stop, out n)) { head.position += go; break; } go -= n * Vector3.Dot(go, n); }
            if (k.fKey.wasPressedThisFrame) headlamp = !headlamp;
            Camera eye = head.GetComponent<Camera>(); if (wardrobe == null && !looked) { looked = true; wardrobe = FindAnyObjectByType<Wardrobe>(); radio = FindAnyObjectByType<LobbyRadio>(); } if (wardrobe != null && eye != null) wardrobe.HoverRay(eye.ScreenPointToRay(m.position.ReadValue()));
            if (m.leftButton.wasPressedThisFrame)
            {
                Camera c = eye; RoomComputer pc = FindAnyObjectByType<RoomComputer>();
                CosmeticShop shop = FindAnyObjectByType<CosmeticShop>();
                if (c != null) { Ray r = c.ScreenPointToRay(m.position.ReadValue()); if (pc != null) pc.ClickRay(r); if (shop != null) shop.ClickRay(r); if (wardrobe != null) wardrobe.ClickRay(r); if (radio != null) radio.ClickRay(r); }
            }
#endif
        }
        bool placedDesk, looked; Wardrobe wardrobe; LobbyRadio radio;
    }
}
