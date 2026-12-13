using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace RatkinMihoEarTailSway
{
    public struct AppendageAngleState
    {
        public float RootRad;
        public float MidRad;
        public float TipRad;
        public float MirroredRootRad;
        public float MirroredMidRad;
        public float MirroredTipRad;

        public bool IsNearlyRest =>
            Mathf.Abs(RootRad) < 7e-4f &&
            Mathf.Abs(MidRad) < 7e-4f &&
            Mathf.Abs(TipRad) < 7e-4f &&
            Mathf.Abs(MirroredRootRad) < 7e-4f &&
            Mathf.Abs(MirroredMidRad) < 7e-4f &&
            Mathf.Abs(MirroredTipRad) < 7e-4f;

        public bool MatchesWithin(in AppendageAngleState other, float eps = 2.5e-3f)
        {
            return Mathf.Abs(RootRad - other.RootRad) <= eps
                && Mathf.Abs(MidRad - other.MidRad) <= eps
                && Mathf.Abs(TipRad - other.TipRad) <= eps
                && Mathf.Abs(MirroredRootRad - other.MirroredRootRad) <= eps
                && Mathf.Abs(MirroredMidRad - other.MirroredMidRad) <= eps
                && Mathf.Abs(MirroredTipRad - other.MirroredTipRad) <= eps;
        }
    }

    /// <summary>
    /// Synthesizes a coherent 360-degree meteorological wind direction per Map (since vanilla WindManager only has scalar WindSpeed).
    /// Wind azimuth drifts gradually over in-game hours so all outdoor pawns lean consistently downwind.
    /// </summary>
    public static class MapWindDirectionField
    {
        internal static Vector2? DebugWindDirectionOverride;
        private static int cachedMapId = -1;
        private static int cachedTicksAbs = int.MinValue;
        private static Vector2 cachedWindDir = Vector2.right;

        public static Vector2 GetWindDirection(Map map, int ticksAbs)
        {
            if (DebugWindDirectionOverride.HasValue && DebugWindDirectionOverride.Value.sqrMagnitude > 1e-4f)
            {
                return DebugWindDirectionOverride.Value.normalized;
            }

            int mapId = map != null ? map.uniqueID : -1;
            if (mapId == cachedMapId && ticksAbs == cachedTicksAbs)
            {
                return cachedWindDir;
            }

            int seed = map != null ? (map.uniqueID * 747796405) : 122049541;
            float seedRad = ((uint)seed & 0xFFFF) / 65535f * MathF.PI * 2f;
            float hours = ticksAbs / 2500f;
            float angle = seedRad
                        + 1.35f * MathF.Sin(hours * 0.23f + seedRad * 0.5f)
                        + 0.75f * MathF.Cos(hours * 0.097f - 0.8f);
            Vector2 dir = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            cachedMapId = mapId;
            cachedTicksAbs = ticksAbs;
            cachedWindDir = dir;
            return dir;
        }
    }

    /// <summary>
    /// Multi-segment soft-chain physical solver:
    /// - Tails use a true 3-stage cascaded lag chain (omega1 > omega2 > omega3: Root leads -> Mid follows -> Tip lags ~0.25s behind)
    ///   producing genuine S-curve travelling waves, smooth aerodynamic slipstream lift while running (instead of rapid up-down shaking!),
    ///   real torso-bob inertial counter-lag, cornering centrifugal sweep, and plush forward settle when stopping.
    /// - Ears &amp; Wings keep crisp cartilage/feather response with full wind, locomotion, and spontaneous twitch amplitudes.
    /// </summary>
    public sealed class EarTailWindAndMotionSolver
    {
        private const float MaxSubStepDt = 1f / 120f;
        private const float MaxFrameDt = 0.045f;

        private static float cachedExpDt = -1f;
        private static float cachedExp18;
        private static float cachedExp16;
        private static float cachedExp4;

        private static void GetCachedExps(float realDt, out float exp18, out float exp16, out float exp4)
        {
            if (realDt != cachedExpDt)
            {
                cachedExpDt = realDt;
                cachedExp18 = 1f - MathF.Exp(-18f * realDt);
                cachedExp16 = 1f - MathF.Exp(-16f * realDt);
                cachedExp4 = 1f - MathF.Exp(-4.0f * realDt);
            }
            exp18 = cachedExp18;
            exp16 = cachedExp16;
            exp4 = cachedExp4;
        }

        private bool initialized;
        private Vector3 prevGroundPos;
        private Vector3 smoothedVel;
        private float prevBodyBobZ;
        private float smoothedBobVel;
        private float prevAnimOffsetX;
        private float smoothedAnimVelX;
        private float prevBodyAngleDeg;
        private float smoothedBodyAngVel;
        private Rot4 prevFacing = Rot4.Invalid;
        private int prevStanceHash;

        private float pawnSeedPhase;
        private float windPhase;
        private float stridePhase;
        private float tailWavePhase;
        private float flutterWave;
        private float flutterStrength;
        private float smoothedRoofShelter = 1f;
        private int nextRoofCheckTick;
        private bool cachedIsRoofed;

        private float nextFlickCountdown = 3.5f;
        private float flickTimer;
        private float flickDuration = 0.45f;
        private int flickTargetSlot; // 0 = LeftEar, 1 = RightEar, 2 = Tail
        private float flickSign = 1f;

        // 2-stage cartilage/feather chains for Ears & Wings
        private Vector2 earFieldPosL, earFieldVelL, earFieldTipPosL, earFieldTipVelL;
        private Vector2 earFieldPosR, earFieldVelR, earFieldTipPosR, earFieldTipVelR;
        private Vector2 wingFieldPosL, wingFieldVelL, wingFieldTipPosL, wingFieldTipVelL;
        private Vector2 wingFieldPosR, wingFieldVelR, wingFieldTipPosR, wingFieldTipVelR;

        // True 3-stage progressive-lag whip chains (Root -> Mid -> Tip, omega1 > omega2 > omega3) for Tails!
        private Vector2 tailPos1, tailVel1, tailPos2, tailVel2, tailPos3, tailVel3;
        private Vector2 tailSecPos1, tailSecVel1, tailSecPos2, tailSecVel2, tailSecPos3, tailSecVel3;

        public void StepOnMainThread(
            Pawn pawn,
            Vector3 groundWorldPos,
            float realBodyBobZ,
            float bodyWorldAngleDeg,
            Rot4 facing,
            float rawDeltaTime,
            EarTailSwaySettings settings,
            float animOffsetX = 0f)
        {
            if (!initialized)
            {
                initialized = true;
                prevGroundPos = groundWorldPos;
                prevBodyBobZ = realBodyBobZ;
                prevAnimOffsetX = animOffsetX;
                prevBodyAngleDeg = bodyWorldAngleDeg;
                smoothedVel = Vector3.zero;
                smoothedBobVel = 0f;
                smoothedAnimVelX = 0f;
                smoothedBodyAngVel = 0f;
                prevFacing = facing;
                uint hash = (uint)(pawn.thingIDNumber * 2654435761u);
                float seed01 = (hash & 0xFFFF) / 65535f;
                float seed02 = ((hash >> 16) & 0xFFFF) / 65535f;
                pawnSeedPhase = seed01 * 6.283185f;
                windPhase = seed02 * 12.56637f;
                stridePhase = seed01 * 6.283185f;
                tailWavePhase = seed02 * 6.283185f;
                nextFlickCountdown = 2.5f + seed02 * 5.5f;
                if (pawn.Map != null && pawn.Spawned && pawn.Position.InBounds(pawn.Map))
                {
                    cachedIsRoofed = pawn.Position.Roofed(pawn.Map);
                    smoothedRoofShelter = (settings.shelterUnderRoof && cachedIsRoofed) ? 0.04f : 1.0f;
                }
                return;
            }

            TickManager tickMgr = Find.TickManager;
            if (tickMgr != null && tickMgr.Paused)
            {
                prevGroundPos = groundWorldPos;
                prevBodyBobZ = realBodyBobZ;
                prevAnimOffsetX = animOffsetX;
                prevBodyAngleDeg = bodyWorldAngleDeg;
                prevFacing = facing;
                return;
            }

            float tickMult = tickMgr != null ? Mathf.Max(0.25f, tickMgr.TickRateMultiplier) : 1f;
            float realDt = Mathf.Clamp(rawDeltaTime, 0.0005f, MaxFrameDt);
            float simDt = realDt * Mathf.Clamp(Mathf.Sqrt(tickMult), 0.5f, 2.0f);
            float gameDt = realDt * Mathf.Clamp(tickMult, 0.25f, 4.5f);

            Vector3 deltaPos = groundWorldPos - prevGroundPos;
            prevGroundPos = groundWorldPos;
            if (deltaPos.sqrMagnitude > 3.5f)
            {
                smoothedVel = Vector3.zero;
                smoothedBobVel = 0f;
                smoothedAnimVelX = 0f;
                smoothedBodyAngVel = 0f;
                prevBodyBobZ = realBodyBobZ;
                prevAnimOffsetX = animOffsetX;
                prevBodyAngleDeg = bodyWorldAngleDeg;
                prevFacing = facing;
                return;
            }

            // 1. Ground velocity, cornering angular rate, start/stop acceleration, AND RimWorld's real torso vertical bob!
            Vector3 instVel = deltaPos / Mathf.Max(0.0005f, gameDt);
            bool patherMoving = pawn.pather != null && pawn.pather.MovingNow;
            if (!patherMoving && instVel.sqrMagnitude < 0.02f)
            {
                instVel = Vector3.zero;
            }

            GetCachedExps(realDt, out float exp18, out float exp16, out float exp4);

            Vector3 prevSmoothed = smoothedVel;
            smoothedVel = Vector3.Lerp(smoothedVel, instVel, exp18);
            if (!patherMoving && smoothedVel.sqrMagnitude < 0.0025f)
            {
                smoothedVel = Vector3.zero;
            }
            Vector3 worldAccel = (smoothedVel - prevSmoothed) / Mathf.Max(0.001f, simDt);

            // Real rendered torso step-bob & external animation motion (works both while walking AND during in-place animations such as LaborMotion!)
            float rawBobDelta = Mathf.Clamp(realBodyBobZ - prevBodyBobZ, -0.06f, 0.06f);
            prevBodyBobZ = realBodyBobZ;
            float instBobVel = (patherMoving || Mathf.Abs(rawBobDelta) > 0.0005f)
                ? (rawBobDelta / Mathf.Max(0.002f, simDt))
                : 0f;
            smoothedBobVel = Mathf.Lerp(smoothedBobVel, instBobVel, exp16);

            float rawAnimXDelta = Mathf.Clamp(animOffsetX - prevAnimOffsetX, -0.08f, 0.08f);
            prevAnimOffsetX = animOffsetX;
            float instAnimVelX = Mathf.Abs(rawAnimXDelta) > 0.0005f ? (rawAnimXDelta / Mathf.Max(0.002f, simDt)) : 0f;
            smoothedAnimVelX = Mathf.Lerp(smoothedAnimVelX, instAnimVelX, exp16);

            float rawAngDelta = Mathf.DeltaAngle(prevBodyAngleDeg, bodyWorldAngleDeg);
            prevBodyAngleDeg = bodyWorldAngleDeg;
            float instAngVel = Mathf.Clamp(rawAngDelta / Mathf.Max(0.002f, simDt), -360f, 360f);
            smoothedBodyAngVel = Mathf.Lerp(smoothedBodyAngVel, instAngVel, exp16);

            // Cornering centrifugal whip when changing walking direction smoothly (cross product in XZ plane)
            Vector2 centrifugalWorld = Vector2.zero;
            float prevSpd = prevSmoothed.magnitude;
            float speed = smoothedVel.magnitude;
            if (prevSpd > 0.4f && speed > 0.4f)
            {
                Vector2 d0 = new Vector2(prevSmoothed.x / prevSpd, prevSmoothed.z / prevSpd);
                Vector2 d1 = new Vector2(smoothedVel.x / speed, smoothedVel.z / speed);
                float turnRate = (d0.x * d1.y - d0.y * d1.x) / Mathf.Max(0.004f, simDt);
                turnRate = Mathf.Clamp(turnRate, -8f, 8f);
                // Outward centrifugal vector perpendicular to current travel direction
                centrifugalWorld = new Vector2(d1.y, -d1.x) * (turnRate * speed * 0.085f);
            }

            // 2. Live RimWorld Map WindSpeed + Coherent 2D Map Wind Direction
            Map map = pawn.Map;
            float rawWind = map?.windManager?.WindSpeed ?? 0f;
            int ticksNow = GenTicks.TicksGame;
            int ticksAbs = tickMgr?.TicksAbs ?? ticksNow;
            if (ticksNow >= nextRoofCheckTick)
            {
                nextRoofCheckTick = ticksNow + 20;
                cachedIsRoofed = map != null && pawn.Spawned && pawn.Position.InBounds(map) && pawn.Position.Roofed(map);
            }

            float targetShelter = (settings.shelterUnderRoof && cachedIsRoofed) ? 0.04f : 1.0f;
            smoothedRoofShelter = Mathf.Lerp(smoothedRoofShelter, targetShelter, exp4);

            float windAboveCalm = Mathf.Max(0f, rawWind - 0.05f);
            float effWind = settings.affectedByWind
                ? Mathf.Pow(Mathf.Clamp(windAboveCalm, 0f, 2.2f), 0.78f) * 1.05f * smoothedRoofShelter * settings.windInfluence
                : 0f;

            Vector2 windForceWorld = Vector2.zero;
            Vector2 windTurbulenceWorld = Vector2.zero;
            flutterStrength = 0f;
            flutterWave = 0f;
            if (effWind > 0.002f)
            {
                Vector2 windDir = MapWindDirectionField.GetWindDirection(map, ticksAbs);
                Vector2 crossDir = new Vector2(-windDir.y, windDir.x);

                float phaseRate = 1.15f + 1.35f * Mathf.Clamp(rawWind, 0f, 2.0f);
                windPhase = (windPhase + simDt * phaseRate) % 10000f;
                float downwindCoord = groundWorldPos.x * windDir.x + groundWorldPos.z * windDir.y;
                float ph = windPhase - downwindCoord * 0.28f;

                // Wide dynamic gust contrast (0.08 lull -> 1.32 surge) so SoftClamp never pins ears at constant saturation
                float gustWave = Mathf.Max(0.08f,
                    0.56f
                    + 0.54f * MathF.Sin(ph)
                    + 0.24f * MathF.Sin(ph * 1.618034f + 0.9f));

                float crossGust = 0.12f * MathF.Sin(ph * 1.38f + pawnSeedPhase)
                                + 0.05f * MathF.Cos(ph * 2.25f - pawnSeedPhase * 0.7f);
                windForceWorld = (windDir * gustWave + crossDir * crossGust) * (effWind * 1.08f);

                flutterStrength = Mathf.Clamp01((effWind - 0.08f) / 0.95f) * 0.58f;
                flutterWave = (0.64f * MathF.Sin(ph * 2.25f + pawnSeedPhase)
                             + 0.36f * MathF.Cos(ph * 3.45f - 0.5f)) * flutterStrength;

                windTurbulenceWorld = (crossDir * (0.52f * MathF.Sin(ph * 2.05f + pawnSeedPhase))
                                     + windDir * (0.28f * MathF.Cos(ph * 2.85f + pawnSeedPhase * 0.6f)))
                                    * (effWind * 0.82f);
            }

            // 3. Locomotion Forces:
            //    - Ears & Wings: responsive backward drag + crisp step bounce
            //    - Tails: smooth aerodynamic slipstream trail & upward lift (NO rapid up-and-down shaking!) + slow S-wave propagation!
            float moveScale = settings.affectedByInertia ? settings.movementInfluence : 0f;

            Vector2 moveDragWorld = new Vector2(-smoothedVel.x, -smoothedVel.z) * (0.44f * moveScale);
            if (moveDragWorld.magnitude > 2.50f)
            {
                moveDragWorld = moveDragWorld.normalized * 2.50f;
            }

            // Tail slipstream: trails smoothly opposite to velocity + aerodynamic lift (+Z) when running horizontally so drooping tails float up!
            float horizSpeed = Mathf.Abs(smoothedVel.x);
            float aeroLiftZ = Mathf.Clamp(horizSpeed * 0.16f, 0f, 0.72f) * moveScale;
            Vector2 tailSlipstreamWorld = new Vector2(-smoothedVel.x * 0.48f * moveScale, -smoothedVel.z * 0.40f * moveScale + aeroLiftZ)
                                        + centrifugalWorld * moveScale;
            if (tailSlipstreamWorld.magnitude > 2.65f)
            {
                tailSlipstreamWorld = tailSlipstreamWorld.normalized * 2.65f;
            }

            Vector2 inertialWorld = new Vector2(-worldAccel.x, -worldAccel.z) * (0.068f * moveScale);

            // External body-matrix animation inertia (in-place work/combat/dodge/dance/recoil poses from LaborMotion etc.)
            if (moveScale > 0.001f)
            {
                float animLagX = Mathf.Abs(smoothedAnimVelX) > 0.04f ? -smoothedAnimVelX * 0.72f : 0f;
                float animLagZ = (!patherMoving && Mathf.Abs(smoothedBobVel) > 0.04f) ? -smoothedBobVel * 0.85f : 0f;
                float angLagX = Mathf.Abs(smoothedBodyAngVel) > 12f
                    ? -Mathf.Sign(smoothedBodyAngVel) * (Mathf.Abs(smoothedBodyAngVel) - 12f) * 0.011f
                    : 0f;
                if (animLagX != 0f || animLagZ != 0f || angLagX != 0f)
                {
                    inertialWorld += new Vector2(animLagX + angLagX, animLagZ) * moveScale;
                }
            }

            if (inertialWorld.magnitude > 1.85f)
            {
                inertialWorld = inertialWorld.normalized * 1.85f;
            }

            Vector2 windForceVec = windForceWorld;
            Vector2 windTurbVec = windTurbulenceWorld;
            Vector2 moveDragVec = moveDragWorld;
            Vector2 tailSlipVec = tailSlipstreamWorld;
            Vector2 inertialVec = inertialWorld;
            if (Mathf.Abs(bodyWorldAngleDeg) > 0.5f)
            {
                float rad = bodyWorldAngleDeg * Mathf.Deg2Rad;
                float ca = MathF.Cos(rad);
                float sa = MathF.Sin(rad);
                windForceVec = new Vector2(ca * windForceWorld.x - sa * windForceWorld.y, sa * windForceWorld.x + ca * windForceWorld.y);
                windTurbVec = new Vector2(ca * windTurbulenceWorld.x - sa * windTurbulenceWorld.y, sa * windTurbulenceWorld.x + ca * windTurbulenceWorld.y);
                moveDragVec = new Vector2(ca * moveDragWorld.x - sa * moveDragWorld.y, sa * moveDragWorld.x + ca * moveDragWorld.y);
                tailSlipVec = new Vector2(ca * tailSlipstreamWorld.x - sa * tailSlipstreamWorld.y, sa * tailSlipstreamWorld.x + ca * tailSlipstreamWorld.y);
                inertialVec = new Vector2(ca * inertialWorld.x - sa * inertialWorld.y, sa * inertialWorld.x + ca * inertialWorld.y);
            }

            Vector2 earStrideL = Vector2.zero;
            Vector2 earStrideR = Vector2.zero;
            Vector2 wingStrideL = Vector2.zero;
            Vector2 wingStrideR = Vector2.zero;
            Vector2 tailWaveDrive = Vector2.zero;

            bool standing = pawn.GetPosture() == PawnPosture.Standing && !pawn.Flying;
            if (standing && speed > 0.08f)
            {
                stridePhase = (stridePhase + speed * gameDt * 2.35f) % (MathF.PI * 40f);
                float moveIntensity = Mathf.Clamp(speed / 3.8f, 0f, 1.55f) * moveScale;

                // Ears & Wings keep lively per-step bounce
                float verticalBob = MathF.Sin(stridePhase * 2f) * 0.78f * moveIntensity;
                float lateralSway = MathF.Cos(stridePhase) * 0.42f * moveIntensity;
                earStrideL = new Vector2(lateralSway, verticalBob);
                earStrideR = new Vector2(-lateralSway * 0.35f, verticalBob * 0.94f);

                float wingBob = MathF.Sin(stridePhase * 2f - 0.45f) * 0.72f * moveIntensity;
                wingStrideL = new Vector2(lateralSway * 0.55f, wingBob);
                wingStrideR = new Vector2(-lateralSway * 0.55f, wingBob);

                // Tail uses slow, graceful hip-sway wave (sub-linear speed scaling Sqrt(speed) so sprinting FLOATS smoothly instead of shaking fast!)
                // + RimWorld's real torso step-bob counter-lag (-smoothedBobVel)!
                float gracefulRate = (1.6f + 1.1f * MathF.Sqrt(Mathf.Min(speed, 6.5f))) * realDt * Mathf.Clamp(tickMult, 0.5f, 2.2f);
                tailWavePhase = (tailWavePhase + gracefulRate) % (MathF.PI * 40f);
                float waveAmp = Mathf.Clamp01(speed / 3.4f) * moveScale;
                float bobCounterLag = Mathf.Clamp(-smoothedBobVel * 1.45f, -0.55f, 0.55f) * moveScale;

                tailWaveDrive = new Vector2(
                    MathF.Sin(tailWavePhase) * 0.52f * waveAmp,
                    bobCounterLag + MathF.Cos(tailWavePhase * 1.5f) * 0.22f * waveAmp);

                if (speed > 2.2f)
                {
                    float runFlutter = Mathf.Clamp01((speed - 2.2f) / 4.2f) * 0.42f * moveScale;
                    if (runFlutter > flutterStrength)
                    {
                        flutterStrength = runFlutter;
                        flutterWave = MathF.Sin(tailWavePhase * 1.8f + pawnSeedPhase) * runFlutter;
                    }
                }
            }

            // 4. Facing Turn Whip & Combat Recoil Impulse
            Vector2 turnImpulse = Vector2.zero;
            if (prevFacing.IsValid && facing != prevFacing)
            {
                int diff = (facing.AsInt - prevFacing.AsInt + 4) % 4;
                float dirSign = diff == 1 ? -1f : (diff == 3 ? 1f : ((pawn.thingIDNumber & 1) == 0 ? 1f : -1f));
                float mag = diff == 2 ? 1.35f : 0.95f;
                turnImpulse = new Vector2(dirSign * mag * moveScale, 0.26f * mag * moveScale);
                prevFacing = facing;
            }

            int curStance = pawn.stances?.curStance?.GetHashCode() ?? 0;
            if (curStance != prevStanceHash)
            {
                prevStanceHash = curStance;
                if (pawn.stances?.curStance is Stance_Cooldown)
                {
                    Vector3 fwd = facing.FacingCell.ToVector3();
                    turnImpulse += new Vector2(-fwd.x * 0.65f, -fwd.z * 0.65f + 0.35f) * moveScale;
                }
            }

            // 5. Spontaneous Idle Ear Perk & S-Wave Tail Flick
            Vector2 flickEarL = Vector2.zero;
            Vector2 flickEarR = Vector2.zero;
            Vector2 flickTail = Vector2.zero;

            if (settings.enableIdleFlick && standing && speed < 0.15f)
            {
                if (flickTimer > 0f)
                {
                    flickTimer -= realDt;
                    float tNorm = 1f - Mathf.Clamp01(flickTimer / flickDuration);
                    float env = tNorm < 0.26f
                        ? MathF.Sin((tNorm / 0.26f) * (MathF.PI * 0.5f))
                        : MathF.Cos(((tNorm - 0.26f) / 0.74f) * (MathF.PI * 0.5f));
                    env *= env;
                    if (flickTargetSlot == 0)
                        flickEarL = new Vector2(flickSign * 0.52f * env, 0.34f * env);
                    else if (flickTargetSlot == 1)
                        flickEarR = new Vector2(-flickSign * 0.52f * env, 0.34f * env);
                    else
                        flickTail = new Vector2(flickSign * 0.68f * env, 0.26f * env);
                }
                else
                {
                    nextFlickCountdown -= realDt;
                    if (nextFlickCountdown <= 0f)
                    {
                        uint h = (uint)(ticksNow * 747796405u + pawn.thingIDNumber * 2891336453u + (int)(realDt * 100000f));
                        flickTargetSlot = (int)(h % 3u);
                        flickSign = ((h >> 4) & 1u) == 0 ? 1f : -1f;
                        flickDuration = flickTargetSlot == 2 ? 0.62f : 0.28f;
                        flickTimer = flickDuration;
                        nextFlickCountdown = 3.0f + ((h >> 8) & 0xFF) / 255f * 6.0f;
                        if (flickTargetSlot == 0)
                            earFieldTipVelL += new Vector2(flickSign * 2.2f, 1.4f);
                        else if (flickTargetSlot == 1)
                            earFieldTipVelR += new Vector2(-flickSign * 2.2f, 1.4f);
                        else
                            tailVel1 += new Vector2(flickSign * 2.6f, 1.1f); // Inject at Root so S-wave travels to Tip!
                    }
                }
            }
            else
            {
                flickTimer = 0f;
            }

            if (turnImpulse != Vector2.zero)
            {
                earFieldVelL += turnImpulse * 2.4f;
                earFieldTipVelL += turnImpulse * 3.6f;
                earFieldVelR += turnImpulse * 2.4f;
                earFieldTipVelR += turnImpulse * 3.6f;

                // Inject turn whip at Tail Root & Mid while Tip lags naturally behind -> gorgeous sweeping S-curve turn!
                tailVel1 += turnImpulse * 2.6f;
                tailVel2 += turnImpulse * 1.2f;
                tailSecVel1 += turnImpulse * 2.2f;
                tailSecVel2 += turnImpulse * 1.0f;

                wingFieldVelL += turnImpulse * 1.8f;
                wingFieldTipVelL += turnImpulse * 2.6f;
                wingFieldVelR += turnImpulse * 1.8f;
                wingFieldTipVelR += turnImpulse * 2.6f;
            }

            // Linear spring chains are solved at unit amplitude; global & per-race/per-part multipliers apply instantaneously in EvaluateAnglesForTopology!
            Vector2 targetEarL = windForceVec * 1.05f + windTurbVec * 0.08f + moveDragVec * 0.55f + inertialVec * 0.72f + earStrideL * 0.75f + flickEarL;
            Vector2 targetEarR = windForceVec * 1.05f - windTurbVec * 0.08f + moveDragVec * 0.55f + inertialVec * 0.72f + earStrideR * 0.75f + flickEarR;
            Vector2 targetWingL = windForceVec * 0.98f + windTurbVec * 0.22f + moveDragVec * 0.62f + inertialVec * 0.75f + wingStrideL * 0.72f;
            Vector2 targetWingR = windForceVec * 0.98f - windTurbVec * 0.22f + moveDragVec * 0.62f + inertialVec * 0.75f + wingStrideR * 0.72f;

            // Tail steady airflow (wind + running slipstream) acts along all 3 links, while vortex waves/inertia enter at Root and propagate down the chain!
            Vector2 tailFlowSteady = windForceVec * 1.08f + tailSlipVec * 0.85f;
            Vector2 tailRootWave = windTurbVec * 0.76f + inertialVec * 0.85f + tailWaveDrive + flickTail;
            Vector2 tailSecRootWave = windTurbVec * 0.84f + inertialVec * 0.90f + new Vector2(tailWaveDrive.x * 0.82f, tailWaveDrive.y * 0.75f) + flickTail * 0.8f;

            int steps = Mathf.Clamp(Mathf.CeilToInt(simDt / MaxSubStepDt), 1, 8);
            float subDt = simDt / steps;

            for (int s = 0; s < steps; s++)
            {
                StepTwoStageChain(
                    subDt, targetEarL,
                    omegaRoot: 13.5f, omegaTip: 18.8f, zeta: 0.30f, tipFollowRatio: 1.48f,
                    ref earFieldPosL, ref earFieldVelL, ref earFieldTipPosL, ref earFieldTipVelL);

                StepTwoStageChain(
                    subDt, targetEarR,
                    omegaRoot: 14.0f, omegaTip: 19.4f, zeta: 0.30f, tipFollowRatio: 1.48f,
                    ref earFieldPosR, ref earFieldVelR, ref earFieldTipPosR, ref earFieldTipVelR);

                // Primary 3-Stage Progressive-Lag Tail Chain (omega1=7.6 > omega2=5.2 > omega3=3.7 -> authentic S-curve wave propagation!)
                StepThreeStageWhipChain(
                    subDt, tailFlowSteady, tailRootWave,
                    omega1: 7.6f, omega2: 5.2f, omega3: 3.7f,
                    zeta1: 0.48f, zeta2: 0.40f, zeta3: 0.34f,
                    ref tailPos1, ref tailVel1, ref tailPos2, ref tailVel2, ref tailPos3, ref tailVel3);

                // Secondary Plumes Chain (slightly slower plush lag for Kurin's outer tails)
                StepThreeStageWhipChain(
                    subDt, tailFlowSteady * 1.04f, tailSecRootWave,
                    omega1: 6.4f, omega2: 4.4f, omega3: 3.1f,
                    zeta1: 0.50f, zeta2: 0.42f, zeta3: 0.36f,
                    ref tailSecPos1, ref tailSecVel1, ref tailSecPos2, ref tailSecVel2, ref tailSecPos3, ref tailSecVel3);

                StepTwoStageChain(
                    subDt, targetWingL,
                    omegaRoot: 6.8f, omegaTip: 9.6f, zeta: 0.32f, tipFollowRatio: 1.48f,
                    ref wingFieldPosL, ref wingFieldVelL, ref wingFieldTipPosL, ref wingFieldTipVelL);

                StepTwoStageChain(
                    subDt, targetWingR,
                    omegaRoot: 7.0f, omegaTip: 9.9f, zeta: 0.32f, tipFollowRatio: 1.48f,
                    ref wingFieldPosR, ref wingFieldVelR, ref wingFieldTipPosR, ref wingFieldTipVelR);
            }
        }

        public float EvaluateDragonianSideTailRad(float tailMult = 1f)
        {
            if (tailMult <= 0.001f)
            {
                return 0f;
            }
            float raw = (tailPos3.y * 0.75f + tailPos2.y * 0.25f + 0.45f * tailPos3.x * flutterWave) * (0.145f * tailMult);
            return SoftClamp(raw, 16.5f * Mathf.Deg2Rad * Mathf.Clamp(tailMult, 0.1f, 2.2f));
        }

        public float EvaluateDragonianBackTailRad(float tailMult = 1f)
        {
            if (tailMult <= 0.001f)
            {
                return 0f;
            }
            float raw = (tailPos3.x * 0.75f + tailPos2.x * 0.25f + 0.40f * tailPos3.y * flutterWave) * (0.115f * tailMult);
            return SoftClamp(raw, 12.5f * Mathf.Deg2Rad * Mathf.Clamp(tailMult, 0.1f, 2.2f));
        }

        public AppendageAngleState EvaluateAnglesForTopology(SoftAppendageTopology topology, in ResolvedPawnPhysicsMultipliers mults)
        {
            AppendageRigSpec spec = topology.Spec;
            if (!spec.IsValid || !mults.Enabled)
            {
                return default;
            }

            float partMult;
            if (AppendageRigCatalog.IsAhoge(spec.Kind))
            {
                partMult = mults.AhogeMult;
            }
            else if (spec.Slot == AppendageSlot.Tail)
            {
                partMult = mults.TailMult;
            }
            else if (spec.Slot == AppendageSlot.LeftWing || spec.Slot == AppendageSlot.RightWing || spec.Slot == AppendageSlot.DualSymmetricWing)
            {
                partMult = mults.WingMult;
            }
            else
            {
                partMult = mults.EarMult;
                // Gentle aquatic fin damping for MoeLotl head gills (countering short-lever boost so gills flutter subtly!)
                if (AppendageRigCatalog.IsMoeLotlGill(spec.Kind))
                {
                    partMult *= 0.48f;
                }
            }

            if (partMult <= 0.001f)
            {
                return default;
            }

            float boost = topology.LeverBoost;
            float clampMult = Mathf.Clamp(partMult, 0.05f, 2.2f);
            float maxRoot = spec.MaxRootRad * 2.05f * Mathf.Lerp(1f, boost, 0.55f) * clampMult;
            float maxMid = Mathf.Lerp(maxRoot, spec.MaxTipRad * 2.25f * Mathf.Lerp(1f, boost, 0.65f) * clampMult, 0.52f);
            float maxTip = spec.MaxTipRad * 2.25f * Mathf.Lerp(1f, boost, 0.65f) * clampMult;

            if (spec.Slot == AppendageSlot.DualSymmetricEar)
            {
                float s = 0.215f * boost * partMult;
                float rR = SoftClamp(ProjectEarFlowWithFlutter(earFieldPosR, topology.UnitAxisScreen, topology.UnitPerpScreen, flutterWave) * s, maxRoot);
                float tR = SoftClamp(ProjectEarFlowWithFlutter(earFieldTipPosR, topology.UnitAxisScreen, topology.UnitPerpScreen, flutterWave) * s, maxTip);
                float rL = SoftClamp(ProjectEarFlowWithFlutter(earFieldPosL, topology.MirroredUnitAxisScreen, topology.MirroredUnitPerpScreen, -flutterWave) * s, maxRoot);
                float tL = SoftClamp(ProjectEarFlowWithFlutter(earFieldTipPosL, topology.MirroredUnitAxisScreen, topology.MirroredUnitPerpScreen, -flutterWave) * s, maxTip);
                return new AppendageAngleState
                {
                    RootRad = rR,
                    MidRad = 0.5f * (rR + tR),
                    TipRad = tR,
                    MirroredRootRad = rL,
                    MirroredMidRad = 0.5f * (rL + tL),
                    MirroredTipRad = tL,
                };
            }

            if (spec.Slot == AppendageSlot.DualSymmetricWing)
            {
                float s = 0.150f * boost * partMult;
                float rR = SoftClamp(ProjectFlowWithFlutter(wingFieldPosR, topology.UnitAxisScreen, topology.UnitPerpScreen, flutterWave) * s, maxRoot);
                float tR = SoftClamp(ProjectFlowWithFlutter(wingFieldTipPosR, topology.UnitAxisScreen, topology.UnitPerpScreen, flutterWave) * s, maxTip);
                float rL = SoftClamp(ProjectFlowWithFlutter(wingFieldPosL, topology.MirroredUnitAxisScreen, topology.MirroredUnitPerpScreen, -flutterWave) * s, maxRoot);
                float tL = SoftClamp(ProjectFlowWithFlutter(wingFieldTipPosL, topology.MirroredUnitAxisScreen, topology.MirroredUnitPerpScreen, -flutterWave) * s, maxTip);
                return new AppendageAngleState
                {
                    RootRad = rR,
                    MidRad = 0.5f * (rR + tR),
                    TipRad = tR,
                    MirroredRootRad = rL,
                    MirroredMidRad = 0.5f * (rL + tL),
                    MirroredTipRad = tL,
                };
            }

            // Ears & Wings (2-stage cartilage/feather interpolated cleanly onto 3 joints)
            if (spec.Slot == AppendageSlot.LeftEar || spec.Slot == AppendageSlot.RightEar
                || spec.Slot == AppendageSlot.LeftWing || spec.Slot == AppendageSlot.RightWing)
            {
                bool isEar = spec.Slot == AppendageSlot.LeftEar || spec.Slot == AppendageSlot.RightEar;
                Vector2 rVec, tVec;
                float scale;
                float flSign;
                switch (spec.Slot)
                {
                    case AppendageSlot.LeftEar:
                        rVec = earFieldPosL; tVec = earFieldTipPosL; scale = 0.215f * boost * partMult; flSign = -1f; break;
                    case AppendageSlot.RightEar:
                        rVec = earFieldPosR; tVec = earFieldTipPosR; scale = 0.215f * boost * partMult; flSign = 1f; break;
                    case AppendageSlot.LeftWing:
                        rVec = wingFieldPosL; tVec = wingFieldTipPosL; scale = 0.150f * boost * partMult; flSign = -1f; break;
                    default:
                        rVec = wingFieldPosR; tVec = wingFieldTipPosR; scale = 0.150f * boost * partMult; flSign = 1f; break;
                }

                float rRad = SoftClamp((isEar
                    ? ProjectEarFlowWithFlutter(rVec, topology.UnitAxisScreen, topology.UnitPerpScreen, flutterWave * flSign)
                    : ProjectFlowWithFlutter(rVec, topology.UnitAxisScreen, topology.UnitPerpScreen, flutterWave * flSign)) * scale, maxRoot);
                float tRad = SoftClamp((isEar
                    ? ProjectEarFlowWithFlutter(tVec, topology.UnitAxisScreen, topology.UnitPerpScreen, flutterWave * flSign)
                    : ProjectFlowWithFlutter(tVec, topology.UnitAxisScreen, topology.UnitPerpScreen, flutterWave * flSign)) * scale, maxTip);
                return new AppendageAngleState
                {
                    RootRad = rRad,
                    MidRad = Mathf.Lerp(rRad, tRad, 0.48f),
                    TipRad = tRad
                };
            }

            // Tails: True 3-Stage S-Curve Whip Chain (p1 -> p2 -> p3 with independent phase lag at each joint!)
            Vector2 p1, p2, p3;
            float tailFlSign = 1f;
            if (spec.Kind == AppendageKind.KurinTail1)
            {
                p1 = tailPos1 * 0.55f + tailSecPos1 * 0.45f;
                p2 = tailPos2 * 0.50f + tailSecPos2 * 0.50f;
                p3 = tailPos3 * 0.45f + tailSecPos3 * 0.55f;
                tailFlSign = -0.90f;
            }
            else if (spec.Kind == AppendageKind.KurinTail2)
            {
                p1 = tailSecPos1 * 0.80f + tailPos1 * 0.20f;
                p2 = tailSecPos2 * 0.82f + tailPos2 * 0.18f;
                p3 = tailSecPos3 * 0.85f + tailPos3 * 0.15f;
                tailFlSign = 0.90f;
            }
            else
            {
                p1 = tailPos1;
                p2 = tailPos2;
                p3 = tailPos3;
            }

            float tailScale = 0.175f * boost * partMult;
            float fl = flutterWave * tailFlSign;
            float rootAng = SoftClamp(ProjectFlowWithFlutter(p1, topology.UnitAxisScreen, topology.UnitPerpScreen, fl * 0.35f) * tailScale, maxRoot);
            float midAng = SoftClamp(ProjectFlowWithFlutter(p2, topology.UnitAxisScreen, topology.UnitPerpScreen, fl * 0.68f) * tailScale, maxMid);
            float tipAng = SoftClamp(ProjectFlowWithFlutter(p3, topology.UnitAxisScreen, topology.UnitPerpScreen, fl) * tailScale, maxTip);

            return new AppendageAngleState
            {
                RootRad = rootAng,
                MidRad = midAng,
                TipRad = tipAng
            };
        }

        private static float ProjectEarFlowWithFlutter(Vector2 vec, Vector2 unitAxis, Vector2 unitPerp, float signedFlutter)
        {
            float perpProj = Vector2.Dot(vec, unitPerp);
            float axisProj = Vector2.Dot(vec, unitAxis);
            // When vertical/North-South wind pushes over the crown onto upright ears, splay both ears cleanly outward-down (North->South) or perk inward (South->North)
            float crownSplay = 0f;
            if (unitAxis.y > 0.25f)
            {
                float crownSign = unitAxis.x >= 0f ? 1f : -1f;
                crownSplay = vec.y * crownSign * 0.72f;
            }
            return perpProj + crownSplay + 0.42f * axisProj * signedFlutter;
        }

        private static float ProjectFlowWithFlutter(Vector2 vec, Vector2 unitAxis, Vector2 unitPerp, float signedFlutter)
        {
            float perpProj = Vector2.Dot(vec, unitPerp);
            float axisProj = Vector2.Dot(vec, unitAxis);
            return perpProj + 0.56f * axisProj * signedFlutter;
        }

        private static void StepTwoStageChain(
            float dt,
            Vector2 targetDisp,
            float omegaRoot,
            float omegaTip,
            float zeta,
            float tipFollowRatio,
            ref Vector2 rootPos,
            ref Vector2 rootVel,
            ref Vector2 tipPos,
            ref Vector2 tipVel)
        {
            float kRoot = omegaRoot * omegaRoot;
            float cRoot = 2f * zeta * omegaRoot;

            float kTip = omegaTip * omegaTip;
            float cTip = 2f * (zeta * 0.76f) * omegaTip;

            Vector2 tipBackPull = (tipPos - rootPos) * (kRoot * 0.16f);
            Vector2 accRoot = kRoot * (targetDisp - rootPos) - cRoot * rootVel + tipBackPull;
            rootVel += accRoot * dt;
            rootPos += rootVel * dt;

            Vector2 targetTip = rootPos * tipFollowRatio;
            Vector2 accTip = kTip * (targetTip - tipPos) - cTip * (tipVel - rootVel * 0.55f);
            tipVel += accTip * dt;
            tipPos += tipVel * dt;
        }

        /// <summary>
        /// 3-link cascaded soft tail chain where stiffness decreases toward the tip (omega1 > omega2 > omega3).
        /// Steady airflow (wind + running slipstream) floats all 3 segments into a smooth curve,
        /// while step waves, turns, and stops enter at Link 1 and propagate with genuine ~250ms phase delay to Link 3 (forming lush S-curves!).
        /// </summary>
        private static void StepThreeStageWhipChain(
            float dt,
            Vector2 steadyAirflow,
            Vector2 rootWaveInput,
            float omega1,
            float omega2,
            float omega3,
            float zeta1,
            float zeta2,
            float zeta3,
            ref Vector2 p1, ref Vector2 v1,
            ref Vector2 p2, ref Vector2 v2,
            ref Vector2 p3, ref Vector2 v3)
        {
            float k1 = omega1 * omega1;
            float c1 = 2f * zeta1 * omega1;

            float k2 = omega2 * omega2;
            float c2 = 2f * zeta2 * omega2;

            float k3 = omega3 * omega3;
            float c3 = 2f * zeta3 * omega3;

            // Link 1 (Pelvis Base): driven by steady airflow + pelvis wave/inertia + gentle back-tension from Link 2
            Vector2 target1 = steadyAirflow * 0.82f + rootWaveInput;
            Vector2 pullFrom2 = (p2 - p1) * (k1 * 0.14f);
            v1 += (k1 * (target1 - p1) - c1 * v1 + pullFrom2) * dt;
            p1 += v1 * dt;

            // Link 2 (Mid Tail): follows Link 1 with inertial delay (omega2 < omega1) + steady airflow lift + back-tension from Link 3
            Vector2 target2 = p1 * 1.26f + steadyAirflow * 0.22f;
            Vector2 pullFrom3 = (p3 - p2) * (k2 * 0.12f);
            // Notice world-space air drag (-c2 * v2, NOT -(v2 - v1)!) so Link 2 genuinely lags behind Link 1 in world air!
            v2 += (k2 * (target2 - p2) - c2 * v2 + pullFrom3) * dt;
            p2 += v2 * dt;

            // Link 3 (Fluffy Tail Tip): follows Link 2 with further inertial delay (omega3 < omega2) -> trails ~250ms behind Root in S-curves!
            Vector2 target3 = p2 * 1.28f + steadyAirflow * 0.25f;
            v3 += (k3 * (target3 - p3) - c3 * v3) * dt;
            p3 += v3 * dt;
        }

        private static float SoftClamp(float val, float limit)
        {
            if (limit <= 1e-5f)
            {
                return 0f;
            }
            float x = val / limit;
            if (x >= 3.0f) return limit;
            if (x <= -3.0f) return -limit;
            float x2 = x * x;
            float th = x * (27f + x2) / (27f + 9f * x2);
            return limit * th;
        }
    }
}
