using UnityEngine;

namespace ChemBench
{
    /// <summary>
    /// Touch / mouse interaction on the bench:
    ///  * drag glassware            -> slides along the bench
    ///  * tap glassware             -> picks it up; it floats above the bench and follows your aim
    ///                                 (phone: the centre of the screen; PC: the mouse). Tap again to put it down.
    ///  * press and hold glassware  -> same, but it follows your finger and goes down when you let go
    ///  * while holding             -> roll the phone (PC: Q/E or mouse wheel) to tilt and pour
    ///  * drag on a tap/stopcock    -> turns it
    ///
    /// Pour lock: when the held vessel is roughly over another container it snaps above it (green ring)
    /// and everything poured goes into that container. The student controls only the tilt (and so the
    /// flow rate), which is the part of the skill that matters, not pixel-perfect aiming.
    /// </summary>
    public class InteractionController : MonoBehaviour
    {
        enum Mode { Idle, Pending, Sliding, Holding, StickyHolding, Turning }

        [Header("Tilt")]
        [Tooltip("Container tilt per degree of phone roll.")]
        public float tiltGain = 2.0f;
        public float maxTilt = 125f;
        [Tooltip("PC: tilt speed for Q/E (deg/s) and per mouse-wheel notch (deg).")]
        public float keyTiltSpeed = 110f;
        public float wheelTiltStep = 10f;

        [Header("Holding (bench units, scaled with the bench)")]
        [Tooltip("How high above the bench a lifted vessel floats.")]
        public float liftHeight = 0.16f;
        public float holdDelay = 0.25f;
        public float dragThresholdPx = 22f;

        [Header("Pour lock (bench units)")]
        [Tooltip("Lock onto a container when the held vessel is within this distance of it, horizontally.")]
        public float lockRadius = 0.15f;
        [Tooltip("Height of the held vessel's base above the target's mouth while locked.")]
        public float lockClearance = 0.03f;

        public static Grabbable Held { get; private set; }
        /// <summary>The container the held vessel is locked over, if any.</summary>
        public static Vessel LockTarget { get; private set; }

        Mode mode;
        Grabbable target;
        Vessel heldContainer;
        Stopcock stopcock;
        ITappable tappable;
        Vector2 startPos, lastPos;
        float startTime;
        Quaternion grabCamRot;
        float desktopRoll;
        Vector3 lastAim;

        [Header("Rings (objects in the scene)")]
        [Tooltip("Green ring shown around the vessel you are locked onto.")]
        public Transform lockRing;
        [Tooltip("White ring on the bench under a held object when it isn't locked.")]
        public Transform freeRing;

        void Awake()
        {
            if (lockRing != null) lockRing.gameObject.SetActive(false);
            if (freeRing != null) freeRing.gameObject.SetActive(false);
        }

        void OnDisable() { Cancel(); }

        public void Cancel()
        {
            if ((mode == Mode.Holding || mode == Mode.StickyHolding || mode == Mode.Sliding) && target != null) target.Release();
            ResetState();
        }

        void ResetState()
        {
            if (heldContainer != null) heldContainer.LockedTarget = null;
            mode = Mode.Idle;
            target = null;
            heldContainer = null;
            stopcock = null;
            tappable = null;
            Held = null;
            LockTarget = null;
            desktopRoll = 0;
            InputShim.SimulatedRoll = 0;
            if (lockRing != null) lockRing.gameObject.SetActive(false);
            if (freeRing != null) freeRing.gameObject.SetActive(false);
        }

        void Update()
        {
            var cam = ChemBenchApp.MainCamera;
            var app = ChemBenchApp.Instance;
            if (cam == null || app == null || app.CurrentPhase != ChemBenchApp.Phase.Running) return;
            if ((mode == Mode.Holding || mode == Mode.StickyHolding) && target == null) { ResetState(); return; }

            var p = InputShim.GetPointer();
            bool beganOnScene = p.began && !InputShim.IsOverUI(p.position);

            if (mode == Mode.StickyHolding)
            {
                if (beganOnScene) { PutDown(); return; }   // tap anywhere to put it down
                UpdateHold(cam, app, StickyAimScreenPoint(app, p));
                return;
            }

            if (beganOnScene) Begin(cam, p.position);

            switch (mode)
            {
                case Mode.Pending:
                    if (target == null) break; // a tappable-only object (e.g. burner): wait for release
                    if ((p.position - startPos).magnitude > dragThresholdPx * InputShim.Scale)
                    {
                        mode = Mode.Sliding;
                        target.BeginSlide();
                    }
                    else if (Time.time - startTime > holdDelay)
                    {
                        StartHold(cam, Mode.Holding);
                    }
                    break;

                case Mode.Sliding:
                    {
                        var ray = cam.ScreenPointToRay(p.position);
                        if (app.Bench.TopPlane.Raycast(ray, out float d))
                            target.SetSlideTarget(app.Bench.ClampToTop(ray.GetPoint(d), target.footprintRadius));
                    }
                    break;

                case Mode.Holding:
                    UpdateHold(cam, app, p.position);
                    break;

                case Mode.Turning:
                    {
                        float dx = (p.position.x - lastPos.x) / Screen.width * 220f;
                        float dy = (p.position.y - lastPos.y) / Screen.height * 220f;
                        stopcock.Turn(Mathf.Abs(dx) > Mathf.Abs(dy) ? dx : dy);
                    }
                    break;
            }
            lastPos = p.position;

            if (p.ended) End(cam);
        }

        /// <summary>PC: follow the mouse. Phone: follow the centre of the screen (move the phone to carry it).</summary>
        static Vector2 StickyAimScreenPoint(ChemBenchApp app, InputShim.Pointer p)
        {
            return app.DesktopMode ? p.position : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        }

        void Begin(Camera cam, Vector2 pos)
        {
            startPos = lastPos = pos;
            startTime = Time.time;
            var ray = cam.ScreenPointToRay(pos);
            if (!Physics.Raycast(ray, out var hit, 10f)) return;

            var sc = hit.collider.GetComponentInParent<Stopcock>();
            if (sc != null) { stopcock = sc; mode = Mode.Turning; return; }

            var g = hit.collider.GetComponentInParent<Grabbable>();
            if (g != null) { target = g; mode = Mode.Pending; return; }

            var t = hit.collider.GetComponentInParent<ITappable>();
            if (t != null) { tappable = t; mode = Mode.Pending; }
        }

        void StartHold(Camera cam, Mode holdMode)
        {
            mode = holdMode;
            grabCamRot = cam.transform.rotation;
            desktopRoll = 0;
            InputShim.SimulatedRoll = 0;
            LockTarget = null;
            heldContainer = target.GetComponent<Vessel>();
            lastAim = target.transform.position;
            target.BeginHold();
            Held = target;
        }

        void UpdateHold(Camera cam, ChemBenchApp app, Vector2 aimScreen)
        {
            var bench = app.Bench;
            float s = ChemBenchApp.S;
            float dt = Time.deltaTime;

            // 1. Where on the bench are we aiming?
            Vector3 aim = lastAim;
            var ray = cam.ScreenPointToRay(aimScreen);
            if (bench.TopPlane.Raycast(ray, out float d) && d < 20f)
                aim = bench.ClampToTop(ray.GetPoint(d), target.footprintRadius);
            lastAim = aim;

            // 2. Lock onto the nearest container near the aim point (with hysteresis so it doesn't flicker).
            UpdateLock(aim, s);
            if (heldContainer != null) heldContainer.LockedTarget = LockTarget;

            // 3. Tilt from phone roll (or Q/E / wheel on PC).
            float roll = TwistAboutZ(Quaternion.Inverse(grabCamRot) * cam.transform.rotation);
            desktopRoll += InputShim.TiltAxis() * keyTiltSpeed / tiltGain * dt;
            desktopRoll += InputShim.Scroll() * wheelTiltStep / tiltGain;
            desktopRoll = Mathf.Clamp(desktopRoll, -maxTilt / tiltGain, maxTilt / tiltGain);
            InputShim.SimulatedRoll = desktopRoll;
            float tilt = Mathf.Clamp((roll + desktopRoll) * tiltGain, -maxTilt, maxTilt);

            // Tilt sideways as seen from the camera.
            Vector3 flatF = cam.transform.forward; flatF.y = 0;
            if (flatF.sqrMagnitude < 1e-3f) { flatF = cam.transform.up; flatF.y = 0; }
            flatF.Normalize();
            Quaternion rot = Quaternion.AngleAxis(tilt, flatF) * Quaternion.LookRotation(flatF, Vector3.up);

            // 4. Position: floating above the aim point, or beside the locked target so the lip is over its mouth.
            Vector3 pos;
            if (LockTarget != null && heldContainer != null)
            {
                Vector3 side = Vector3.Cross(Vector3.up, flatF).normalized; // camera's right on the bench
                float dir = tilt >= 0 ? 1f : -1f;                            // which way the lip goes down
                float h = heldContainer.HeightM * s;
                // Start from directly above the target, shift so the rim (not the centre) is over the mouth.
                pos = LockTarget.MouthWorld + Vector3.up * lockClearance * s
                      + side * dir * heldContainer.MouthRadius * s * 0.8f;
                // Raise it a little as it tilts so the body doesn't sink into the target.
                pos += Vector3.up * Mathf.Sin(Mathf.Abs(tilt) * Mathf.Deg2Rad) * h * 0.3f;
            }
            else
            {
                pos = aim + bench.transform.up * liftHeight * s;
            }
            target.SetHoldPose(pos, rot);

            UpdateRings(aim, s);
        }

        void UpdateLock(Vector3 aim, float s)
        {
            // Nearest candidate within the lock radius.
            Vessel nearest = null;
            float best = lockRadius * s;
            foreach (var c in Vessel.All)
            {
                if (c == heldContainer || !c.canReceive || c.Contents == null) continue;
                var g = c.GetComponent<Grabbable>();
                if (g != null && g.IsHeld) continue;
                float dist = FlatDistance(aim, c.transform.position);
                if (dist < best) { best = dist; nearest = c; }
            }

            if (LockTarget != null)
            {
                bool valid = LockTarget.Contents != null && LockTarget.isActiveAndEnabled;
                float cur = valid ? FlatDistance(aim, LockTarget.transform.position) : float.MaxValue;
                // Stay locked (hysteresis) unless clearly moved away, or clearly closer to a neighbour.
                bool keep = valid && cur < lockRadius * s * 1.5f && (nearest == null || nearest == LockTarget || best > cur * 0.6f);
                if (keep) return;
            }
            LockTarget = nearest;
        }

        void UpdateRings(Vector3 aim, float s)
        {
            if (lockRing == null || freeRing == null) return;
            bool locked = LockTarget != null;
            lockRing.gameObject.SetActive(locked);
            freeRing.gameObject.SetActive(!locked);
            if (locked)
            {
                float pulse = 1f + 0.08f * Mathf.Sin(Time.time * 6f);
                lockRing.position = LockTarget.transform.position + Vector3.up * 0.002f;
                lockRing.rotation = LockTarget.transform.rotation;
                lockRing.localScale = Vector3.one * s * pulse * Mathf.Max(1f, LockTarget.BodyRadius / 0.04f);
            }
            else
            {
                freeRing.position = aim + Vector3.up * 0.002f;
                freeRing.rotation = ChemBenchApp.Instance.Bench.transform.rotation;
                freeRing.localScale = Vector3.one * s;
            }
        }

        void PutDown()
        {
            // Things like a magnesium ribbon drop into the container they are held over.
            var droppable = target != null ? target.GetComponent<IDroppable>() : null;
            if (droppable != null && LockTarget != null && droppable.OnDroppedInto(LockTarget)) { ResetState(); return; }

            if (target != null)
            {
                if (LockTarget != null && heldContainer != null)
                {
                    // Put it down next to the container it was pouring into, not inside it.
                    float s = ChemBenchApp.S;
                    Vector3 away = target.transform.position - LockTarget.transform.position;
                    away.y = 0;
                    if (away.sqrMagnitude < 1e-6f) away = Vector3.Cross(Vector3.up, ChemBenchApp.MainCamera.transform.forward);
                    away.Normalize();
                    float gap = (LockTarget.BodyRadius + heldContainer.BodyRadius + 0.015f) * s;
                    var bench = ChemBenchApp.Instance.Bench;
                    target.SettleTo(bench.ClampToTop(LockTarget.transform.position + away * gap, target.footprintRadius));
                }
                else target.Release();
            }
            ResetState();
        }

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        static float TwistAboutZ(Quaternion q)
        {
            float angle = 2f * Mathf.Atan2(q.z, q.w) * Mathf.Rad2Deg;
            return Mathf.DeltaAngle(0f, angle);
        }

        void End(Camera cam)
        {
            switch (mode)
            {
                case Mode.Pending:
                    if (target == null) { tappable?.OnTapped(); ResetState(); return; }
                    // Quick tap: pick it up and keep it without the finger down.
                    var tap = target.GetComponent<ITappable>();
                    if (tap != null) { tap.OnTapped(); ResetState(); }
                    else if (target != null) StartHold(cam, Mode.StickyHolding);
                    return;
                case Mode.Holding:
                    PutDown();
                    return;
                case Mode.Sliding:
                    target.Release();
                    break;
            }
            ResetState();
        }
    }

    /// <summary>Optional: objects that react to a quick tap instead of being picked up.</summary>
    public interface ITappable { void OnTapped(); }
}
