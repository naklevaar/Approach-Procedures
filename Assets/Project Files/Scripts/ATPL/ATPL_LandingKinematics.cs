using UnityEngine;

namespace ATPL.Core
{
    /// <summary>
    /// Shared real-world airliner autoland/landing kinematics matching the 5-stage diagram:
    /// 1) Glideslope Capture (> 1500m): ~0 deg level attitude
    /// 2) Nose-Up Trim (1500m .. 800m): smoothly trims to -2.5 deg nose-up
    /// 3) Flare Mode Engaged (800m .. 0m): monotonic cubic Hermite roundout to shallow descent while pitching to -6.5 deg nose-up
    /// 4) Main-Gear Touchdown (0m) & Nose-Down Command (0m .. -450m): rear wheels touch first, nose lowers smoothly to 0 deg
    /// 5) Roll-Out (< -450m): level 0 deg runway rollout
    ///
    /// Convention for unityEulerPitchX (Euler(-90,0,0) mesh offset):
    ///   Positive = Nose DOWN, Negative = Nose UP, Zero = Level
    /// </summary>
    public static class ATPL_LandingKinematics
    {
        public static readonly Vector3 Runway1TouchdownPos = new Vector3(-845f, 185f, 192f);

        public const float DefaultNoseUpTrimStartDistance = 1500f;
        public const float DefaultFlareStartDistance = 800f;
        public const float DefaultRearWheelRollDistance = 420f;
        public const float DefaultDerotationDistance = 680f;
        public const float DefaultNoseUpTrimDeg = 2.5f;
        public const float DefaultFlareNoseUpDeg = 6.5f;
        public const float DefaultMainGearPivotLiftMeters = 2.4f;
        public const float DefaultRolloutSettleYOffset = -16f;

        private static void EvaluatePostTouchdownRollout(
            float distanceToTouchdown,
            float rearWheelRollDist,
            float derotationDist,
            float flareNoseUpDeg,
            float mainGearPivotLift,
            out float pivotLiftOffset,
            out float unityEulerPitchX)
        {
            float pastTouchdown = -distanceToTouchdown;
            if (pastTouchdown <= rearWheelRollDist)
            {
                // Phase 4a: Main/rear wheels on runway, holding nose-up attitude while rolling forward
                pivotLiftOffset = mainGearPivotLift;
                unityEulerPitchX = -flareNoseUpDeg;
                return;
            }

            float derotElapsed = pastTouchdown - rearWheelRollDist;
            if (derotElapsed <= derotationDist)
            {
                // Phase 4b: Slowly lower nose to 0 deg while continuing rollout
                float rollT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(derotElapsed / Mathf.Max(1f, derotationDist)));
                pivotLiftOffset = Mathf.Lerp(mainGearPivotLift, 0f, rollT);
                unityEulerPitchX = Mathf.Lerp(-flareNoseUpDeg, 0f, rollT);
                return;
            }

            // Phase 5: All wheels on runway, level 0 deg rollout
            pivotLiftOffset = 0f;
            unityEulerPitchX = 0f;
        }

        /// <summary>
        /// Evaluates height above touchdown (replacing linear glidepath inside flareStartDist with a smooth
        /// monotonic cubic Hermite roundout) and Unity Euler X pitch (0 -> -2.5 -> -6.5 -> 0).
        /// </summary>
        public static void EvaluateApproachAndLanding(
            float distanceToTouchdown,
            float baseDescentAngleDeg,
            out float heightAboveTouchdown,
            out float unityEulerPitchX,
            float flareStartDist = DefaultFlareStartDistance,
            float derotationDist = DefaultDerotationDistance,
            float flareNoseUpDeg = DefaultFlareNoseUpDeg,
            float mainGearPivotLift = DefaultMainGearPivotLiftMeters)
        {
            float tanSlope = Mathf.Tan(Mathf.Max(0.1f, baseDescentAngleDeg) * Mathf.Deg2Rad);

            if (distanceToTouchdown >= flareStartDist)
            {
                heightAboveTouchdown = distanceToTouchdown * tanSlope;
                // Phase 1: Actual A320 stabilized 3-deg approach pitch (+2.5 deg nose-up)
                unityEulerPitchX = -DefaultNoseUpTrimDeg;
                return;
            }

            if (distanceToTouchdown >= 0f)
            {
                float u = Mathf.Clamp01(distanceToTouchdown / Mathf.Max(1f, flareStartDist)); // 1 at flare start -> 0 at touchdown
                float entryHeight = flareStartDist * tanSlope;

                // Cubic Hermite: f(1)=1, f'(1)=1 (matches glideslope entry), f(0)=0, f'(0)=0.12 (shallow ~2 ft/sec kiss)
                float hermiteHeight = (0.12f * u) + (1.76f * u * u) - (0.88f * u * u * u);
                float flareT = Mathf.SmoothStep(0f, 1f, 1f - u);

                heightAboveTouchdown = (entryHeight * hermiteHeight) + (mainGearPivotLift * flareT);
                unityEulerPitchX = Mathf.Lerp(-DefaultNoseUpTrimDeg, -flareNoseUpDeg, flareT);
                return;
            }

            EvaluatePostTouchdownRollout(
                distanceToTouchdown, DefaultRearWheelRollDistance, derotationDist,
                flareNoseUpDeg, mainGearPivotLift,
                out heightAboveTouchdown, out unityEulerPitchX);
        }

        /// <summary>
        /// Evaluates only pitch attitude and main-gear pivot lift (for slides whose spline Y already curves to touchdown).
        /// </summary>
        public static void EvaluatePitchAndLift(
            float distanceToTouchdown,
            float baseDescentAngleDeg,
            out float pivotLiftOffset,
            out float unityEulerPitchX,
            float flareStartDist = DefaultFlareStartDistance,
            float derotationDist = DefaultDerotationDistance,
            float flareNoseUpDeg = DefaultFlareNoseUpDeg,
            float mainGearPivotLift = DefaultMainGearPivotLiftMeters)
        {
            if (distanceToTouchdown >= flareStartDist)
            {
                pivotLiftOffset = 0f;
                // Phase 1: Actual A320 stabilized 3-deg approach pitch (+2.5 deg nose-up)
                unityEulerPitchX = -DefaultNoseUpTrimDeg;
                return;
            }

            if (distanceToTouchdown >= 0f)
            {
                float flareT = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Clamp01(distanceToTouchdown / Mathf.Max(1f, flareStartDist)));
                pivotLiftOffset = mainGearPivotLift * flareT;
                unityEulerPitchX = Mathf.Lerp(-DefaultNoseUpTrimDeg, -flareNoseUpDeg, flareT);
                return;
            }

            EvaluatePostTouchdownRollout(
                distanceToTouchdown, DefaultRearWheelRollDistance, derotationDist,
                flareNoseUpDeg, mainGearPivotLift,
                out pivotLiftOffset, out unityEulerPitchX);
        }

        /// <summary>
        /// Evaluates the smooth ground-settle Y offset during derotation (matching Slide 02: -16 units).
        /// </summary>
        public static float EvaluateUnifiedRolloutSettle(
            float distanceToTouchdown,
            float rolloutSettleYOffset = DefaultRolloutSettleYOffset,
            float rearWheelRollDist = DefaultRearWheelRollDistance,
            float derotationDist = DefaultDerotationDistance)
        {
            float pastTouchdown = -distanceToTouchdown;
            if (pastTouchdown <= rearWheelRollDist) return 0f;
            float derotElapsed = pastTouchdown - rearWheelRollDist;
            float derotT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(derotElapsed / Mathf.Max(1f, derotationDist)));
            return rolloutSettleYOffset * derotT;
        }

        /// <summary>
        /// Returns the proper derotation settle Y offset for the aircraft's uniform scale
        /// (1000-scale Slide 01/02/05 settles -16 to Y=169; 2000-scale Slide 07/08/12/13/15 rests on tarmac at Y=185).
        /// </summary>
        public static float GetRolloutSettleForScale(float uniformScale)
        {
            return uniformScale >= 1500f ? 0f : DefaultRolloutSettleYOffset;
        }

        /// <summary>
        /// Single unified landing evaluation (Phase 1 A320 +2.5 deg approach, Phase 2-4 Slide 02 flare, touchdown, and rollout settle).
        /// </summary>
        public static void EvaluateUnifiedLanding(
            float distanceToTouchdown,
            float baseDescentAngleDeg,
            out float heightOffsetFromTouchdown,
            out float unityEulerPitchX,
            float rolloutSettleYOffset = DefaultRolloutSettleYOffset)
        {
            EvaluateApproachAndLanding(
                distanceToTouchdown, baseDescentAngleDeg, out heightOffsetFromTouchdown, out unityEulerPitchX);
            heightOffsetFromTouchdown += EvaluateUnifiedRolloutSettle(distanceToTouchdown, rolloutSettleYOffset);
        }

        /// <summary>
        /// No-op kept only if needed; dust particles removed per user request.
        /// </summary>
        public static void TriggerTouchdownDustIfCrossed(
            ref float prevDistanceToTouchdown,
            float currentDistanceToTouchdown,
            Vector3 touchdownWorldPos,
            Vector3 forwardDir,
            float aircraftScale,
            float derotationDist = DefaultDerotationDistance)
        {
            prevDistanceToTouchdown = currentDistanceToTouchdown;
        }
    }
}
