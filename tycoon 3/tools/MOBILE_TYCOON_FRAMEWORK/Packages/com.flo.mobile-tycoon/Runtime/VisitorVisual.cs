using UnityEngine;

namespace MobileTycoon
{
    public sealed class VisitorVisual : MonoBehaviour
    {
        public Transform torso, leftArm, rightArm, leftLeg, rightLeg;
        public Animator animator;
        Quaternion leftRest, rightRest, leftArmRest, rightArmRest;
        Vector3 torsoRest;
        static readonly int Speed = Animator.StringToHash("Speed");
        static readonly int State = Animator.StringToHash("State");

        void Awake()
        {
            if (leftArm) leftArmRest = leftArm.localRotation;
            if (rightArm) rightArmRest = rightArm.localRotation;
            if (leftLeg) leftRest = leftLeg.localRotation;
            if (rightLeg) rightRest = rightLeg.localRotation;
            if (torso) torsoRest = torso.localPosition;
        }

        public void Pose(Visit visitor, float interpolation, bool reduced, bool paused)
        {
            // Distance-phase gait and per-visitor idle phase from RiderMotion.
            float movement = visitor.distance - visitor.PreviousDistance;
            float stride = reduced || paused ? 0 : Mathf.Clamp01(movement / .06f);
            var position = Vector3.Lerp(visitor.Previous, visitor.position, interpolation);
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(visitor.facing.sqrMagnitude > .01f ?
                visitor.facing : Vector3.forward, Vector3.up));
            if (animator)
            {
                animator.speed = paused || reduced ? 0 : 1;
                animator.SetFloat(Speed, stride);
                animator.SetInteger(State, (int)visitor.phase);
                return;
            }

            float distance = Mathf.Lerp(visitor.PreviousDistance, visitor.distance, interpolation);
            float pace = Mathf.Repeat(distance / .81f + (visitor.id % 9) * .117f, 1);
            float phase = pace * Mathf.PI * 2;
            float swing = Mathf.Cos(phase) * stride;
            float service = visitor.phase == VisitPhase.Service && !reduced ? 18 : 0;
            if (leftLeg) leftLeg.localRotation = leftRest * Quaternion.Euler(swing * 27, 0, 0);
            if (rightLeg) rightLeg.localRotation = rightRest * Quaternion.Euler(-swing * 27, 0, 0);
            if (leftArm) leftArm.localRotation = leftArmRest * Quaternion.Euler(-swing * 20, 0, 0);
            if (rightArm) rightArm.localRotation = rightArmRest * Quaternion.Euler(swing * 20 - service, 0, 0);
            if (torso) torso.localPosition = torsoRest + Vector3.up * (Mathf.Abs(Mathf.Sin(phase)) * stride * .045f);
        }
    }
}
