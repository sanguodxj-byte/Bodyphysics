using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace RatkinMihoEarTailSway
{
    public struct MihoBreastPose
    {
        public Vector2 LeftRootUV;
        public Vector2 LeftTipUV;
        public Vector2 RightRootUV;
        public Vector2 RightTipUV;
        public float LeftRollRad;
        public float RightRollRad;
        public float LeftSquash;
        public float RightSquash;

        public bool IsNearlyRest =>
            LeftRootUV.sqrMagnitude < 1e-8f &&
            LeftTipUV.sqrMagnitude < 1e-8f &&
            RightRootUV.sqrMagnitude < 1e-8f &&
            RightTipUV.sqrMagnitude < 1e-8f &&
            Mathf.Abs(LeftSquash) < 1e-4f &&
            Mathf.Abs(RightSquash) < 1e-4f;

        public bool MatchesWithin(in MihoBreastPose other, float uvEps = 3.5e-4f, float angEps = 2.2e-3f, float squashEps = 3.5e-3f)
        {
            float uvSq = uvEps * uvEps;
            return (LeftRootUV - other.LeftRootUV).sqrMagnitude <= uvSq
                && (LeftTipUV - other.LeftTipUV).sqrMagnitude <= uvSq
                && (RightRootUV - other.RightRootUV).sqrMagnitude <= uvSq
                && (RightTipUV - other.RightTipUV).sqrMagnitude <= uvSq
                && Mathf.Abs(LeftRollRad - other.LeftRollRad) <= angEps
                && Mathf.Abs(RightRollRad - other.RightRollRad) <= angEps
                && Mathf.Abs(LeftSquash - other.LeftSquash) <= squashEps
                && Mathf.Abs(RightSquash - other.RightSquash) <= squashEps;
        }
    }

    /// <summary>
    /// State-driven 2-stage viscoelastic soft-body chest solver scaled by each race's RaceChestProfile.
    /// - Standing still: settles completely to rest (zero looped idle bounce, reuses static BindTemplateMesh).
    /// - Walking / sprinting: distance-integrated footstep bounce tuned to natural soft-tissue resonance, scaling cleanly with speed.
    /// - Stopping / turning / combat recoil: inertial follow-through and damped ring-down.
    /// </summary>
    public sealed class MihoBreastSoftSolver
    {
        private const float MaxSubStepDt = 1f / 120f;
        private const float MaxFrameDt = 0.045f;
        private const float BaseMaxSafeUVDisp = 0.0115f;

        private bool initialized;
        private Vector3 prevGroundPos;
        private Vector3 smoothedVel;
        private Vector2 prevAnimOffsetXZ;
        private Vector2 smoothedAnimVelXZ;
        private float prevBodyAngleDeg;
        private float prevBodyScaleZ = 1f;
        private Rot4 prevFacing = Rot4.Invalid;
        private int prevStanceHash;
        private bool prevDamaged;

        private float stridePhase;
        private float jobPhase;
        private int nextApparelCheckTick;
        private int cachedApparelFingerprint = -1;
        private bool cachedRigidSetting = true;
        private float cachedApparelTransmissionSetting = -1f;
        private float cachedTransmission = 1f;

        public bool IsLockedByRigidArmor => cachedTransmission <= 0.001f;

        private Vector2 leftRootPos, leftRootVel, leftTipPos, leftTipVel;
        private Vector2 rightRootPos, rightRootVel, rightTipPos, rightTipVel;

        public MihoBreastPose CurrentPose;

        public void StepOnMainThread(
            Pawn pawn,
            in RaceChestProfile raceProfile,
            Vector3 groundWorldPos,
            Matrix4x4 bodyMatrix,
            Rot4 facing,
            float rawDeltaTime,
            EarTailSwaySettings settings,
            in ResolvedPawnPhysicsMultipliers mults,
            Vector2 animOffsetXZ = default,
            float bodyWorldAngleDeg = 0f,
            float bodyScaleZ = 1f)
        {
            if (!raceProfile.Enabled || !settings.enableMihoBreastPhysics || !mults.Enabled || mults.ChestMult <= 0.001f)
            {
                CurrentPose = default;
                return;
            }

            Vector3 rightAxis = new Vector3(bodyMatrix.m00, 0f, bodyMatrix.m20);
            Vector3 upAxis = new Vector3(bodyMatrix.m02, 0f, bodyMatrix.m22);
            if (rightAxis.sqrMagnitude > 1e-6f) rightAxis.Normalize(); else rightAxis = Vector3.right;
            if (upAxis.sqrMagnitude > 1e-6f) upAxis.Normalize(); else upAxis = Vector3.forward;

            int ticksNow = GenTicks.TicksGame;
            int wornFingerprint = ComputeWornApparelFingerprint(pawn);
            if (ticksNow >= nextApparelCheckTick
                || wornFingerprint != cachedApparelFingerprint
                || settings.disableChestInRigidArmor != cachedRigidSetting
                || Mathf.Abs(settings.mihoApparelTransmission - cachedApparelTransmissionSetting) > 0.001f)
            {
                nextApparelCheckTick = ticksNow + 60;
                cachedApparelFingerprint = wornFingerprint;
                cachedRigidSetting = settings.disableChestInRigidArmor;
                cachedApparelTransmissionSetting = settings.mihoApparelTransmission;
                cachedTransmission = SampleApparelTransmission(pawn, settings);
                if (cachedTransmission <= 0.001f)
                {
                    ResetDynamicState();
                }
            }

            if (cachedTransmission <= 0.001f)
            {
                CurrentPose = default;
                return;
            }

            if (!initialized)
            {
                initialized = true;
                prevGroundPos = groundWorldPos;
                smoothedVel = Vector3.zero;
                prevAnimOffsetXZ = animOffsetXZ;
                smoothedAnimVelXZ = Vector2.zero;
                prevBodyAngleDeg = bodyWorldAngleDeg;
                prevBodyScaleZ = bodyScaleZ > 0.01f ? bodyScaleZ : 1f;
                prevFacing = facing;
                stridePhase = (pawn.thingIDNumber * 1.6180339f % 1f) * MathF.PI * 2f;
                return;
            }

            TickManager tickMgr = Find.TickManager;
            bool paused = tickMgr != null && tickMgr.Paused;
            if (paused)
            {
                prevGroundPos = groundWorldPos;
                prevAnimOffsetXZ = animOffsetXZ;
                prevBodyAngleDeg = bodyWorldAngleDeg;
                prevBodyScaleZ = bodyScaleZ > 0.01f ? bodyScaleZ : 1f;
                prevFacing = facing;
                return;
            }

            float tickMult = tickMgr != null ? Mathf.Max(0.25f, tickMgr.TickRateMultiplier) : 1f;
            float realDt = Mathf.Clamp(rawDeltaTime, 0.0005f, MaxFrameDt);
            float simDt = realDt * Mathf.Clamp(Mathf.Sqrt(tickMult), 0.5f, 2.0f);
            float gameDt = realDt * Mathf.Clamp(tickMult, 0.25f, 4.5f);

            Vector3 delta = groundWorldPos - prevGroundPos;
            prevGroundPos = groundWorldPos;
            if (delta.sqrMagnitude > 3.5f)
            {
                smoothedVel = Vector3.zero;
                prevAnimOffsetXZ = animOffsetXZ;
                smoothedAnimVelXZ = Vector2.zero;
                prevBodyAngleDeg = bodyWorldAngleDeg;
                prevBodyScaleZ = bodyScaleZ > 0.01f ? bodyScaleZ : 1f;
                prevFacing = facing;
                return;
            }

            Vector3 instVel = delta / Mathf.Max(0.0005f, gameDt);
            bool patherMoving = pawn.pather != null && pawn.pather.MovingNow;
            if (!patherMoving && instVel.sqrMagnitude < 0.02f)
            {
                instVel = Vector3.zero;
            }

            Vector3 prevSmoothed = smoothedVel;
            smoothedVel = Vector3.Lerp(smoothedVel, instVel, 1f - Mathf.Exp(-22f * realDt));
            if (!patherMoving && smoothedVel.sqrMagnitude < 0.0025f)
            {
                smoothedVel = Vector3.zero;
            }
            Vector3 worldAccel = (smoothedVel - prevSmoothed) / Mathf.Max(0.001f, simDt);

            // Start / sudden-stop acceleration impulse mapped to body axes + vertical jolt on sudden deceleration!
            float inertiaRight = -Vector3.Dot(worldAccel, rightAxis);
            float inertiaUp = -Vector3.Dot(worldAccel, upAxis);
            float speedBefore = prevSmoothed.magnitude;
            float speed = smoothedVel.magnitude;
            float decelJolt = Mathf.Max(0f, speedBefore - speed) / Mathf.Max(0.002f, simDt);
            Vector2 baseInertia = new Vector2(inertiaRight * 0.13f, inertiaUp * 0.12f - decelJolt * 0.085f);

            // External body-matrix animation kinematics (e.g. baolei's Animation Enhancement work/combat/dodge/dance/recoil poses
            // that animate PawnDrawParms.matrix & Body ScaleFor in place without moving Pawn_PathFollower / TweenedPos).
            Vector2 animDelta = animOffsetXZ - prevAnimOffsetXZ;
            prevAnimOffsetXZ = animOffsetXZ;
            float safeBodyScaleZ = bodyScaleZ > 0.01f ? bodyScaleZ : 1f;
            float scaleZDelta = safeBodyScaleZ - prevBodyScaleZ;
            prevBodyScaleZ = safeBodyScaleZ;
            float angDelta = Mathf.DeltaAngle(prevBodyAngleDeg, bodyWorldAngleDeg);
            prevBodyAngleDeg = bodyWorldAngleDeg;

            if (animDelta.sqrMagnitude < 0.25f)
            {
                Vector2 instAnimVel = animDelta / Mathf.Max(0.002f, simDt);
                Vector2 prevAnimVel = smoothedAnimVelXZ;
                smoothedAnimVelXZ = Vector2.Lerp(smoothedAnimVelXZ, instAnimVel, 1f - Mathf.Exp(-20f * realDt));
                Vector2 animAccel = (smoothedAnimVelXZ - prevAnimVel) / Mathf.Max(0.002f, simDt);

                // Deadzone gentle standing idle breathing (~0.009 bob, ~1.1 deg lean, ~0.016 torso) while responding crisply to active motion
                float animAccelMag = animAccel.magnitude;
                if (animAccelMag > 0.35f)
                {
                    float eff = (animAccelMag - 0.35f) / animAccelMag;
                    Vector3 animAccel3 = new Vector3(animAccel.x * eff, 0f, animAccel.y * eff);
                    float aRight = -Vector3.Dot(animAccel3, rightAxis);
                    float aUp = -Vector3.Dot(animAccel3, upAxis);
                    baseInertia += new Vector2(aRight * 0.18f, aUp * 0.24f);
                }

                float angVelDeg = Mathf.Clamp(angDelta / Mathf.Max(0.002f, simDt), -360f, 360f);
                if (Mathf.Abs(angVelDeg) > 12f)
                {
                    float effAng = Mathf.Sign(angVelDeg) * (Mathf.Abs(angVelDeg) - 12f);
                    baseInertia += new Vector2(-effAng * 0.0095f, -Mathf.Abs(effAng) * 0.0042f);
                }

                float squashRate = Mathf.Clamp(scaleZDelta / Mathf.Max(0.002f, simDt), -4f, 4f);
                if (Mathf.Abs(squashRate) > 0.08f)
                {
                    float effSq = Mathf.Sign(squashRate) * (Mathf.Abs(squashRate) - 0.08f);
                    baseInertia.y -= effSq * 0.95f;
                }
            }
            else
            {
                smoothedAnimVelXZ = Vector2.zero;
            }

            if (baseInertia.magnitude > 3.2f)
            {
                baseInertia = baseInertia.normalized * 3.2f;
            }

            Vector2 turnL = Vector2.zero;
            Vector2 turnR = Vector2.zero;
            if (prevFacing.IsValid && facing != prevFacing)
            {
                int diff = (facing.AsInt - prevFacing.AsInt + 4) % 4;
                float sign = diff == 1 ? -1f : (diff == 3 ? 1f : ((pawn.thingIDNumber & 1) == 0 ? 1f : -1f));
                float mag = diff == 2 ? 0.165f : 0.118f;
                turnL += new Vector2(sign * mag, -0.06f * mag);
                turnR += new Vector2(sign * mag * 0.90f, 0.05f * mag);
                prevFacing = facing;
            }

            Vector2 gaitL = Vector2.zero;
            Vector2 gaitR = Vector2.zero;
            bool standing = pawn.GetPosture() == PawnPosture.Standing && !pawn.Flying;
            if (standing && speed > 0.08f)
            {
                stridePhase = (stridePhase + speed * gameDt * 2.35f) % (MathF.PI * 40f);
                float intensity = Mathf.Clamp(speed / 3.8f, 0f, 1.45f);

                float bounce = (MathF.Sin(stridePhase * 2f) + 0.26f * MathF.Sin(stridePhase * 4f - 0.45f)) * 2.15f * intensity;
                float sway = MathF.Cos(stridePhase) * 0.62f * intensity;
                float asym = MathF.Sin(stridePhase) * 0.42f * intensity;

                gaitL = new Vector2(sway, bounce + asym);
                gaitR = new Vector2(sway, bounce - asym);
            }

            int curStance = pawn.stances?.curStance?.GetHashCode() ?? 0;
            if (curStance != prevStanceHash)
            {
                prevStanceHash = curStance;
                if (pawn.stances?.curStance is Stance_Cooldown)
                {
                    turnL += new Vector2(0.045f, -0.115f);
                    turnR += new Vector2(-0.038f, -0.108f);
                }
            }

            bool damaged = pawn.Drawer?.renderer?.flasher != null && pawn.Drawer.renderer.flasher.FlashingNowOrRecently;
            if (damaged && !prevDamaged)
            {
                float hs = ((pawn.thingIDNumber + GenTicks.TicksGame) & 1) == 0 ? 1f : -1f;
                turnL += new Vector2(hs * 0.095f, 0.120f);
                turnR += new Vector2(-hs * 0.085f, 0.110f);
            }
            prevDamaged = damaged;

            Vector2 jobForce = Vector2.zero;
            string jobName = pawn.CurJobDef?.defName;
            if (!string.IsNullOrEmpty(jobName) && jobName.IndexOf("Lovin", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                jobPhase = (jobPhase + simDt * 2.6f * MathF.PI * 2f) % (MathF.PI * 20f);
                jobForce = new Vector2(MathF.Cos(jobPhase * 0.5f) * 0.42f, MathF.Sin(jobPhase) * 1.45f);
            }

            // Respect global AffectedByInertia setting: when disabled, locomotion/step/turn/recoil impulses are suppressed cleanly
            float inertiaFactor = settings.affectedByInertia ? 1f : 0f;
            baseInertia *= inertiaFactor;
            gaitL *= inertiaFactor;
            gaitR *= inertiaFactor;
            turnL *= inertiaFactor;
            turnR *= inertiaFactor;

            float amp = mults.ChestMult * raceProfile.AmplitudeScale * cachedTransmission;
            if (amp <= 0.001f)
            {
                CurrentPose = default;
                return;
            }

            if (turnL != Vector2.zero || turnR != Vector2.zero)
            {
                leftRootVel += turnL * amp;
                leftTipVel += turnL * (1.35f * amp);
                rightRootVel += turnR * amp;
                rightTipVel += turnR * (1.35f * amp);
            }

            const float omegaRootL = 17.8f;
            const float omegaRootR = 18.4f;
            const float omegaTip = 23.6f;
            float zeta = raceProfile.DampingZeta;
            const float nonlinearK = 1200000f;

            float kRL = omegaRootL * omegaRootL;
            float kRR = omegaRootR * omegaRootR;
            float cRL = 2f * zeta * omegaRootL;
            float cRR = 2f * zeta * omegaRootR;
            float kT = omegaTip * omegaTip;
            float cT = 2f * (zeta * 0.82f) * omegaTip;

            // Purely driven by locomotion, inertia, turn/recoil, or active job — settles cleanly to 0 when standing still!
            Vector2 driveL = (baseInertia + gaitL + jobForce) * amp;
            Vector2 driveR = (baseInertia + gaitR + new Vector2(-jobForce.x * 0.8f, jobForce.y)) * amp;

            int steps = Mathf.Clamp(Mathf.CeilToInt(simDt / MaxSubStepDt), 1, 8);
            float subDt = simDt / steps;

            for (int s = 0; s < steps; s++)
            {
                Vector2 nlL = -nonlinearK * leftRootPos.sqrMagnitude * leftRootPos;
                Vector2 nlR = -nonlinearK * rightRootPos.sqrMagnitude * rightRootPos;
                Vector2 pullL = (leftTipPos - leftRootPos) * (kT * 0.20f);
                Vector2 pullR = (rightTipPos - rightRootPos) * (kT * 0.20f);

                Vector2 cleavL = Vector2.zero;
                Vector2 cleavR = Vector2.zero;
                if (facing == Rot4.South)
                {
                    float squeeze = rightRootPos.x - leftRootPos.x;
                    if (squeeze > 0.0015f)
                    {
                        float repel = (squeeze - 0.0015f) * 440f;
                        cleavR.x -= repel;
                        cleavL.x += repel;
                        cleavR.y += repel * 0.26f;
                        cleavL.y += repel * 0.26f;
                    }
                }

                leftRootVel += (driveL - kRL * leftRootPos - cRL * leftRootVel + nlL + pullL + cleavL) * subDt;
                leftRootPos += leftRootVel * subDt;

                rightRootVel += (driveR - kRR * rightRootPos - cRR * rightRootVel + nlR + pullR + cleavR) * subDt;
                rightRootPos += rightRootVel * subDt;

                Vector2 nlTL = -nonlinearK * 0.45f * leftTipPos.sqrMagnitude * leftTipPos;
                Vector2 nlTR = -nonlinearK * 0.45f * rightTipPos.sqrMagnitude * rightTipPos;

                leftTipVel += (driveL * 1.18f - kT * (leftTipPos - leftRootPos * 1.42f) - cT * (leftTipVel - leftRootVel * 0.62f) + nlTL) * subDt;
                leftTipPos += leftTipVel * subDt;

                rightTipVel += (driveR * 1.18f - kT * (rightTipPos - rightRootPos * 1.42f) - cT * (rightTipVel - rightRootVel * 0.62f) + nlTR) * subDt;
                rightTipPos += rightTipVel * subDt;
            }

            float maxSafeDisp = BaseMaxSafeUVDisp * Mathf.Clamp(raceProfile.AmplitudeScale, 0.35f, 1.28f) * Mathf.Clamp(mults.ChestMult, 0.1f, 2.0f);
            Vector2 safeLR = SoftClamp(leftRootPos, maxSafeDisp * 0.68f);
            Vector2 safeLT = SoftClamp(leftTipPos, maxSafeDisp);
            Vector2 safeRR = SoftClamp(rightRootPos, maxSafeDisp * 0.68f);
            Vector2 safeRT = SoftClamp(rightTipPos, maxSafeDisp);

            CurrentPose = new MihoBreastPose
            {
                LeftRootUV = safeLR,
                LeftTipUV = safeLT,
                RightRootUV = safeRR,
                RightTipUV = safeRT,
                LeftRollRad = Mathf.Clamp(-safeLT.x * 2.2f, -0.065f, 0.065f),
                RightRollRad = Mathf.Clamp(-safeRT.x * 2.2f, -0.065f, 0.065f),
                LeftSquash = Mathf.Clamp(safeLT.y * 8.5f + leftTipVel.y * 0.18f, -0.15f, 0.17f),
                RightSquash = Mathf.Clamp(safeRT.y * 8.5f + rightTipVel.y * 0.18f, -0.15f, 0.17f)
            };
        }

        private void ResetDynamicState()
        {
            leftRootPos = Vector2.zero;
            leftRootVel = Vector2.zero;
            leftTipPos = Vector2.zero;
            leftTipVel = Vector2.zero;
            rightRootPos = Vector2.zero;
            rightRootVel = Vector2.zero;
            rightTipPos = Vector2.zero;
            rightTipVel = Vector2.zero;
            CurrentPose = default;
        }

        private static int ComputeWornApparelFingerprint(Pawn pawn)
        {
            var worn = pawn.apparel?.WornApparel;
            if (worn == null || worn.Count == 0)
            {
                return 0;
            }

            int hash = worn.Count * 397;
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel ap = worn[i];
                if (ap != null)
                {
                    hash = (hash * 31) ^ ap.thingIDNumber;
                }
            }
            return hash;
        }

        private static Vector2 SoftClamp(Vector2 v, float limit)
        {
            float mSq = v.sqrMagnitude;
            if (mSq < 1e-12f || limit <= 1e-5f) return Vector2.zero;
            float m = MathF.Sqrt(mSq);
            float x = m / limit;
            float th = x >= 3.0f ? 1f : (x * (27f + x * x) / (27f + 9f * x * x));
            return v * ((limit * th) / m);
        }

        private enum ApparelRigidityClass : byte
        {
            Soft = 0,
            SemiRigid = 1,
            Rigid = 2,
        }

        private static readonly System.Collections.Generic.Dictionary<(ThingDef def, ThingDef stuff), ApparelRigidityClass> RigidityCache = new();

        private static bool IsHardStuffCategory(StuffCategoryDef cat)
        {
            return cat == StuffCategoryDefOf.Metallic
                || cat == StuffCategoryDefOf.Woody
                || cat == StuffCategoryDefOf.Stony;
        }

        private static bool IsSoftStuffCategory(StuffCategoryDef cat)
        {
            return cat == StuffCategoryDefOf.Fabric
                || cat == StuffCategoryDefOf.Leathery;
        }

        /// <summary>
        /// Mod-agnostic physical rigidity classifier derived purely from RimWorld engine properties
        /// (Stuff categories, recipe costList material ratio, Mass, MoveSpeed offset, ArmorRating_Sharp, and ApparelLayerDef) —
        /// zero hardcoded defNames or mod-specific tags. Keeps high-armor silk/fur dresses soft while locking steel/wood/power armors rigid.
        /// </summary>
        private static ApparelRigidityClass ClassifyApparelRigidity(Apparel ap)
        {
            ThingDef def = ap?.def;
            ApparelProperties props = def?.apparel;
            if (def == null || props == null)
            {
                return ApparelRigidityClass.Soft;
            }

            var key = (def, ap.Stuff);
            if (RigidityCache.TryGetValue(key, out ApparelRigidityClass cached))
            {
                return cached;
            }

            ApparelRigidityClass result = EvaluateApparelRigidityUncached(ap, def, props);
            RigidityCache[key] = result;
            return result;
        }

        private static ApparelRigidityClass EvaluateApparelRigidityUncached(Apparel ap, ThingDef def, ApparelProperties props)
        {
            // 1. Direct Stuff material check: torso apparel forged from Metallic / Woody / Stony (plate armor, cuirass, metal heavy dress)
            var stuffCats = ap.Stuff?.stuffProps?.categories;
            if (stuffCats != null)
            {
                for (int i = 0; i < stuffCats.Count; i++)
                {
                    if (IsHardStuffCategory(stuffCats[i]))
                    {
                        return ApparelRigidityClass.Rigid;
                    }
                }
            }

            // OnSkin / Underwear layers (drawOrder <= 0 across vanilla and custom alien race layers) remain soft unless made of Metallic/Woody/Stony stuff
            bool isOuterLayer = false;
            if (props.layers != null)
            {
                for (int i = 0; i < props.layers.Count; i++)
                {
                    ApparelLayerDef layer = props.layers[i];
                    if (layer == null
                        || layer == ApparelLayerDefOf.Belt
                        || layer == ApparelLayerDefOf.Overhead
                        || layer == ApparelLayerDefOf.EyeCover)
                    {
                        continue;
                    }

                    if (layer == ApparelLayerDefOf.Middle
                        || layer == ApparelLayerDefOf.Shell
                        || layer.drawOrder > 0)
                    {
                        isOuterLayer = true;
                        break;
                    }
                }
            }
            if (!isOuterLayer)
            {
                return ApparelRigidityClass.Soft;
            }

            // 2. Non-stuffable recipe material composition (e.g. Steel/Plasteel/Uranium vs Cloth/Silk/Fur/FeatherThread)
            float hardCost = 0f;
            float softCost = 0f;
            var costList = def.costList;
            if (costList != null)
            {
                for (int i = 0; i < costList.Count; i++)
                {
                    ThingDefCountClass tc = costList[i];
                    var matCats = tc?.thingDef?.stuffProps?.categories;
                    if (matCats == null)
                    {
                        continue;
                    }

                    bool isHard = false;
                    bool isSoft = false;
                    for (int c = 0; c < matCats.Count; c++)
                    {
                        if (IsHardStuffCategory(matCats[c])) isHard = true;
                        else if (IsSoftStuffCategory(matCats[c])) isSoft = true;
                    }

                    if (isHard && !isSoft) hardCost += tc.count;
                    else if (isSoft && !isHard) softCost += tc.count;
                }
            }

            float matTotal = hardCost + softCost;
            float hardRatio = matTotal > 0.01f ? (hardCost / matTotal) : 0f;

            // 3. Universal physical bulk & protection stats (base Normal-quality stats for (def, Stuff), immune to random quality/HP rolls)
            float mass = def.GetStatValueAbstract(StatDefOf.Mass, ap.Stuff);
            if (mass <= 0f)
            {
                mass = def.BaseMass;
            }
            float sharp = def.GetStatValueAbstract(StatDefOf.ArmorRating_Sharp, ap.Stuff);
            float moveOffset = def.equippedStatOffsets?.GetStatOffsetFromList(StatDefOf.MoveSpeed) ?? 0f;

            // Rigid armor: metal/composite majority + heavy mass (Flak Vest, Power/Recon/Cataphract Armor, Vacsuit, Knight Plate)
            if (hardRatio >= 0.50f && mass >= 3.2f && (sharp >= 0.65f || hardCost >= 55f))
            {
                return ApparelRigidityClass.Rigid;
            }

            // Heavy composite/polymer armor without stuffable metallic costList (e.g. heavy sci-fi shell >= 5.5kg & sharp >= 0.75)
            if (mass >= 5.5f && sharp >= 0.75f)
            {
                return ApparelRigidityClass.Rigid;
            }

            // Heavy encumbering torso armor shell with significant movement speed penalty
            if (moveOffset <= -0.25f && mass >= 4.0f)
            {
                return ApparelRigidityClass.Rigid;
            }

            // Semi-rigid padded/plated combat jackets & tactical gear (e.g. Flak Jacket, reinforced trenchcoat)
            if ((hardRatio >= 0.40f && mass >= 2.8f && sharp >= 0.40f)
                || (mass >= 4.0f && sharp >= 0.55f))
            {
                return ApparelRigidityClass.SemiRigid;
            }

            return ApparelRigidityClass.Soft;
        }

        private static float SampleApparelTransmission(Pawn pawn, EarTailSwaySettings settings)
        {
            if (pawn.apparel == null || pawn.apparel.WornApparelCount == 0)
            {
                return 1f;
            }

            bool hasTorso = false;
            ApparelRigidityClass maxRigidity = ApparelRigidityClass.Soft;
            var worn = pawn.apparel.WornApparel;
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel ap = worn[i];
                ApparelProperties props = ap?.def?.apparel;
                if (props == null || ap.RenderAsPack()) continue;
                if (props.LastLayer == ApparelLayerDefOf.Overhead || props.LastLayer == ApparelLayerDefOf.EyeCover) continue;

                bool coversTorso = false;
                if (props.bodyPartGroups != null)
                {
                    for (int g = 0; g < props.bodyPartGroups.Count; g++)
                    {
                        if (props.bodyPartGroups[g] == BodyPartGroupDefOf.Torso)
                        {
                            coversTorso = true;
                            break;
                        }
                    }
                }
                if (!coversTorso) continue;

                hasTorso = true;
                ApparelRigidityClass r = ClassifyApparelRigidity(ap);
                if (r > maxRigidity)
                {
                    maxRigidity = r;
                    if (maxRigidity == ApparelRigidityClass.Rigid)
                    {
                        break;
                    }
                }
            }

            if (!hasTorso) return 1f;
            if (maxRigidity == ApparelRigidityClass.Rigid)
            {
                return settings.disableChestInRigidArmor ? 0f : Mathf.Min(settings.mihoApparelTransmission, 0.25f);
            }
            if (maxRigidity == ApparelRigidityClass.SemiRigid)
            {
                return Mathf.Min(settings.mihoApparelTransmission, 0.28f);
            }
            return settings.mihoApparelTransmission;
        }
    }
}
