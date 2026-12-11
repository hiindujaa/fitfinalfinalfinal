using UnityEngine;

namespace ChemBench
{
    /// <summary>
    /// Glassware the student can slide along the bench (drag) or lift towards the camera (press and hold).
    /// While lifted, InteractionController drives the pose from the phone's motion (tilt-to-pour).
    /// </summary>
    public class Grabbable : MonoBehaviour
    {
        public enum State { Resting, Sliding, Held, Settling }

        [Tooltip("Radius used to keep the object on the bench (m).")]
        public float footprintRadius = 0.04f;

        public State CurrentState { get; private set; } = State.Resting;
        public bool IsHeld => CurrentState == State.Held;

        Vector3 targetPos;
        Quaternion targetRot;

        /// <summary>Cancel any glide and leave the object exactly where it is.</summary>
        public void StopMoving()
        {
            targetPos = transform.position;
            targetRot = transform.rotation;
            CurrentState = State.Resting;
        }

        public void BeginSlide()
        {
            CurrentState = State.Sliding;
            targetPos = transform.position;
            targetRot = Upright(transform.rotation);
        }

        public void SetSlideTarget(Vector3 worldPos) { targetPos = worldPos; }

        public void BeginHold()
        {
            CurrentState = State.Held;
            targetPos = transform.position;
            targetRot = transform.rotation;
        }

        public void SetHoldPose(Vector3 pos, Quaternion rot) { targetPos = pos; targetRot = rot; }

        /// <summary>Put it down on the bench directly below where it is now.</summary>
        public void Release()
        {
            var bench = ChemBenchApp.Instance != null ? ChemBenchApp.Instance.Bench : null;
            targetPos = bench != null ? bench.ClampToTop(transform.position, footprintRadius) : transform.position;
            targetRot = Upright(transform.rotation);
            CurrentState = State.Settling;
        }

        /// <summary>Glide to a bench position (used for snapping onto marked spots).</summary>
        public void SettleTo(Vector3 pos)
        {
            targetPos = pos;
            targetRot = Upright(transform.rotation);
            CurrentState = State.Settling;
        }

        public void PlaceImmediately(Vector3 pos)
        {
            transform.position = pos;
            transform.rotation = Upright(transform.rotation);
            CurrentState = State.Resting;
        }

        static Quaternion Upright(Quaternion r)
        {
            Vector3 f = r * Vector3.forward;
            f.y = 0;
            if (f.sqrMagnitude < 1e-4f) { f = r * Vector3.up; f.y = 0; }
            if (f.sqrMagnitude < 1e-4f) f = Vector3.forward;
            return Quaternion.LookRotation(f.normalized, Vector3.up);
        }

        void Update()
        {
            if (CurrentState == State.Resting) return;
            float dt = Time.deltaTime;
            float k = CurrentState == State.Held ? 20f : 14f;
            float a = 1f - Mathf.Exp(-k * dt);
            transform.position = Vector3.Lerp(transform.position, targetPos, a);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, a);

            if (CurrentState == State.Settling &&
                (transform.position - targetPos).sqrMagnitude < 1e-6f &&
                Quaternion.Angle(transform.rotation, targetRot) < 0.5f)
            {
                transform.SetPositionAndRotation(targetPos, targetRot);
                CurrentState = State.Resting;
            }
        }
    }
}
