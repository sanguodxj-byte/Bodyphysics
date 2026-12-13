using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LudeonTK;
using RimWorld;
using UnityEngine;
using Verse;

namespace RatkinMihoEarTailSway
{
    public static class DebugActions_NaturalBodyShowcase
    {
        private readonly struct ShowcaseRaceSpec
        {
            public readonly string RaceDefName;
            public readonly string[] CandidateKinds;
            public readonly string ForceBodyType;
            public readonly string[] PreferredApparel;

            public ShowcaseRaceSpec(string raceDefName, string[] candidateKinds, string forceBodyType, params string[] preferredApparel)
            {
                RaceDefName = raceDefName;
                CandidateKinds = candidateKinds;
                ForceBodyType = forceBodyType;
                PreferredApparel = preferredApparel;
            }
        }

        private static readonly ShowcaseRaceSpec[] KnownRaceSpecs =
        {
            new("Ratkin", new[] { "RatkinColonist", "RK_PawnKind_Wanderer" }, "Thin", "RK_ApronSkirt", "RK_Cardigan"),
            new("Milira_Race", new[] { "Milira_Colonist", "Milira_Citizen" }, "Female", "Milira_BasicDress", "Apparel_BasicShirt"),
            new("Alien_Miho", new[] { "Miho_Colonist", "Miho_Refugee", "Miho_Slave" }, "Female", "Miho_Apparel_OnSkinOrnatedMiko", "Miho_Apparel_DailyClothes"),
            new("Axolotl", new[] { "Axolotl_Colonist", "Axolotl_Refugee", "Axolotl_Slave" }, "Thin", "Axolotl_CasualWear"),
            new("Kiiro_Race", new[] { "Kiiro_Colonist", "Kiiro_Refugee" }, "Female", "Kiiro_CasualDress", "Kiiro_ MaidClothes"),
            new("Yuran_Race", new[] { "Yuran_Colonist", "Yuran_NPC_SlaveBase" }, "Thin", "YR_Apparel_BlackSnake", "YR_Apparel_Miko"),
            new("Rabbie", new[] { "RB_Colonist", "RB_Wanderer" }, "Thin", "RB_Casualribbonshirt"),
            new("Dragonian_Race", new[] { "Dragonian_Colonist" }, "Thin", "DR_Apparel_G", "DR_Apparel_A"),
            new("Alien_Moyo", new[] { "Moyo2_ColonistPawn" }, "Female", "Apparel_BasicShirt"),
            new("Wolfein_Race", new[] { "Wolfein_Colonist", "Wolfein_MegaCorpCivilian" }, "Female", "Wolfein_AIPTUniform_Skirt"),
            new("Maru", new[] { "Maru_Colonist" }, "Female", "MR_cookclothes"),
            new("Mincho_ThingDef", new[] { "Mincho_Colonist", "Mincho_BluePolarBear_Colonist" }, "Mincho_Body_Large_Mintchoco_Humanlike", "Mincho_BlouseHighWaistSkirt"),
            new("Alien_Cinder", new[] { "Cinder_Colonist" }, "Female", "Apparel_BasicShirt"),
            new("Alien_Epona", new[] { "Epona_Colonist", "EponaSlave" }, "Female", "Epona_Apparel_FarmingDress"),
            new("Mugirl", new[] { "Mugirl_Beginning_Slave", "Mugirl_Slave", "Mugirl_EscapeSpaceSlave" }, "Female", "Mugirl_Uniform", "Mugirl_OL", "Mugirl_Cheongsam"),
            new("Vigil_race", new[] { "Vigil_Colonists" }, "Female", "Apparel_BasicShirt"),
            new("Korossa", new[] { "Korossa_Colonist", "Korossa_storm_drifter", "Korossa_Slave" }, "Female", "Korossa_BasicSuit"),
            new("TailinRace", new[] { "Tailin_Colonist", "Tailin_Villager" }, "Female", "Tailin_Student_uniform"),
            new("Alien_Koelime", new[] { "Koelime" }, "Thin", "Koelime_WesternStyleDress"),
            new("NivarianRace_Pawn", new[] { "NivarianRace_Colonist", "Nivarian_Villager" }, "Female", "Apparel_BasicShirt"),
            new("MNRace", new[] { "Monolyn_WandererPlayer", "Monolyn_Wanderer" }, "Thin", "MN_Apparel_Shirt"),
            new("Alien_Ridora", new[] { "Ridora_Colonist", "Ridora_Researcher" }, "Female", "Apparel_BasicShirt"),
            new("Kurin_Race", new[] { "Kurin_Colonist", "Kurin_Citizen", "Kurin_Trader", "Kurin_Slave" }, "Female", "Kurin_OnSkin_Casual_Wear", "Kurin_OnSkin_Traditional_Fancy_Dress", "Kurin_OnSkin_Cute_Dress"),
            new("ReviaRaceAlien", new[] { "ReviaRaceColonist" }, "Female", "Apparel_BasicShirt"),
            new("Raven_Race", new[] { "Raven_Colonist", "Raven_Player", "Raven_Villager" }, "Female", "Raven_Apparel_CasualA", "Apparel_BasicShirt"),
            new("HAR_Silkiera", new[] { "HAR_Silkiera_Player", "HAR_Silkiera_NPC", "HAR_Silkiera" }, "Female", "HAR_SK_AT_a", "Apparel_BasicShirt"),
            new("HAR_Zoichor", new[] { "HAR_Zoichor_Player", "HAR_Zoichor_NPC", "HAR_Zoichor" }, "Female", "HAR_ZC_Tops_a", "Apparel_BasicShirt"),
            new("HAR_Outerm", new[] { "HAR_Outerm_Player", "HAR_Outerm_NPC", "HAR_Outerm" }, "Female", "HAR_OT_Apparel_T_a", "Apparel_BasicShirt"),
            new("Alien_Destrier", new[] { "Destrier_Colonist", "Destrier_Knight", "Epona_Destrier" }, "Hulk", "Apparel_BasicShirt"),
            new("LQY_SnowLeopard_Race", new[] { "LQY_SnowLeopard_Colonist", "LQY_SnowLeopard_Player" }, "LQY_SnowLeopard_BodyType", "Apparel_BasicShirt"),
        };

        public static void StageAllActiveRacesPlaza()
        {
            Map map = Find.CurrentMap;
            if (map == null)
            {
                return;
            }

            IntVec3 center = map.Center;
            PreparePlazaTerrainAndAmenities(map, center);

            // Teleport pre-existing map pawns softly to the east walkway so the plaza formation is clean
            List<Pawn> preExisting = new List<Pawn>(map.mapPawns.AllPawnsSpawned);
            for (int i = 0; i < preExisting.Count; i++)
            {
                Pawn ep = preExisting[i];
                if (ep != null && !ep.Destroyed && ep.Position.InHorDistOf(center, 18f))
                {
                    IntVec3 sideCell = new IntVec3(
                        Mathf.Clamp(center.x + 19 + (i % 4), 3, map.Size.x - 4),
                        0,
                        Mathf.Clamp(center.z - 4 + (i / 4) * 2, 3, map.Size.z - 4));
                    if (sideCell.Standable(map))
                    {
                        ep.Position = sideCell;
                        ep.Notify_Teleported();
                    }
                }
            }

            var spawnedRaces = new List<string>(24);
            var spawnedPawns = new List<Pawn>(24);

            for (int i = 0; i < KnownRaceSpecs.Length; i++)
            {
                ShowcaseRaceSpec spec = KnownRaceSpecs[i];
                ThingDef raceDef = DefDatabase<ThingDef>.GetNamedSilentFail(spec.RaceDefName);
                if (raceDef == null)
                {
                    continue;
                }

                PawnKindDef kindDef = null;
                for (int k = 0; k < spec.CandidateKinds.Length; k++)
                {
                    PawnKindDef cand = DefDatabase<PawnKindDef>.GetNamedSilentFail(spec.CandidateKinds[k]);
                    if (cand != null && cand.race == raceDef)
                    {
                        kindDef = cand;
                        break;
                    }
                }

                if (kindDef == null)
                {
                    continue;
                }

                Pawn pawn = TryGenerateCleanShowcaseColonist(map, kindDef, spec);
                if (pawn != null)
                {
                    spawnedPawns.Add(pawn);
                    spawnedRaces.Add(raceDef.defName);
                }
            }

            // Also include 1 Biotech gene-ear/tail human colonist if Biotech is active!
            if (ModsConfig.BiotechActive && PawnKindDefOf.Colonist != null)
            {
                Pawn bioPawn = TryGenerateBiotechEarTailColonist(map);
                if (bioPawn != null)
                {
                    spawnedPawns.Add(bioPawn);
                    spawnedRaces.Add("Human(BiotechEarTail)");
                }
            }

            // Arrange all spawned colonists in a neat, spacious multi-row formation at map center
            int count = spawnedPawns.Count;
            int perRow = Mathf.Clamp(Mathf.CeilToInt(count / 3f), 6, 8);
            int totalRows = Mathf.Max(1, Mathf.CeilToInt((float)count / perRow));

            for (int idx = 0; idx < count; idx++)
            {
                Pawn p = spawnedPawns[idx];
                int row = idx / perRow;
                int col = idx % perRow;
                int colsInThisRow = Mathf.Min(perRow, count - row * perRow);

                int gx = center.x + Mathf.RoundToInt((col - (colsInThisRow - 1) * 0.5f) * 3f);
                int gz = center.z + Mathf.RoundToInt(((totalRows - 1) * 0.5f - row) * 3.2f);
                IntVec3 cell = new IntVec3(
                    Mathf.Clamp(gx, 4, map.Size.x - 5),
                    0,
                    Mathf.Clamp(gz, 4, map.Size.z - 5));

                GenSpawn.Spawn(p, cell, map, Rot4.South);
                if (p.drafter == null)
                {
                    p.drafter = new Pawn_DraftController(p);
                }
                p.drafter.Drafted = true;
                p.Rotation = (col % 3 == 1) ? Rot4.East : Rot4.South;
                TopUpNeeds(p);
            }

            SetClearDaylightAndBreeze(map);
            Find.CameraDriver?.JumpToCurrentMapLoc(center);
            Log.Message($"[NaturalBodyPhysics] STAGE_PLAZA_OK count={count} races={string.Join(",", spawnedRaces)}");
        }

        private static void PreparePlazaTerrainAndAmenities(Map map, IntVec3 center)
        {
            TerrainDef marble = DefDatabase<TerrainDef>.GetNamedSilentFail("TileMarble") ?? TerrainDefOf.PavedTile;
            TerrainDef border = DefDatabase<TerrainDef>.GetNamedSilentFail("TileSandstone") ?? TerrainDefOf.Concrete;

            for (int dz = -12; dz <= 14; dz++)
            {
                for (int dx = -17; dx <= 17; dx++)
                {
                    IntVec3 c = new IntVec3(center.x + dx, 0, center.z + dz);
                    if (!c.InBounds(map))
                    {
                        continue;
                    }

                    map.roofGrid?.SetRoof(c, null);
                    map.fogGrid?.Unfog(c);

                    List<Thing> things = c.GetThingList(map);
                    for (int i = things.Count - 1; i >= 0; i--)
                    {
                        Thing t = things[i];
                        if (t is not Pawn && t.def != null && t.def.destroyable)
                        {
                            t.Destroy(DestroyMode.Vanish);
                        }
                    }

                    bool isBorder = Mathf.Abs(dx) >= 16 || dz == -12 || dz == 14;
                    TerrainDef targetTerr = isBorder ? border : marble;
                    if (targetTerr != null)
                    {
                        map.terrainGrid.SetTerrain(c, targetTerr);
                    }
                }
            }

            // Spawn packaged survival meals & dining table on the north terrace so undrafted colonists stay happy
            ThingDef mealDef = DefDatabase<ThingDef>.GetNamedSilentFail("MealSurvivalPack")
                               ?? DefDatabase<ThingDef>.GetNamedSilentFail("MealSimple");
            if (mealDef != null)
            {
                for (int m = -1; m <= 1; m++)
                {
                    Thing meals = ThingMaker.MakeThing(mealDef);
                    meals.stackCount = mealDef.stackLimit;
                    IntVec3 mc = new IntVec3(center.x + m * 3, 0, center.z + 11);
                    if (mc.InBounds(map))
                    {
                        GenSpawn.Spawn(meals, mc, map);
                    }
                }
            }

            // Build a 7x7 roofed marble pavilion on the west side of the plaza (dx=-15..-9, dz=-3..3) for live indoor wind-shelter testing!
            ThingDef colDef = DefDatabase<ThingDef>.GetNamedSilentFail("Column");
            ThingDef marbleBlocks = DefDatabase<ThingDef>.GetNamedSilentFail("BlocksMarble");
            if (colDef != null)
            {
                int[] cxOffsets = { -15, -9 };
                int[] czOffsets = { -3, 3 };
                for (int ix = 0; ix < cxOffsets.Length; ix++)
                {
                    for (int iz = 0; iz < czOffsets.Length; iz++)
                    {
                        IntVec3 cc = new IntVec3(center.x + cxOffsets[ix], 0, center.z + czOffsets[iz]);
                        if (cc.InBounds(map))
                        {
                            Thing col = ThingMaker.MakeThing(colDef, colDef.MadeFromStuff ? (marbleBlocks ?? GenStuff.DefaultStuffFor(colDef)) : null);
                            GenSpawn.Spawn(col, cc, map);
                        }
                    }
                }

                for (int dz = -3; dz <= 3; dz++)
                {
                    for (int dx = -15; dx <= -9; dx++)
                    {
                        IntVec3 rc = new IntVec3(center.x + dx, 0, center.z + dz);
                        if (rc.InBounds(map))
                        {
                            map.roofGrid?.SetRoof(rc, RoofDefOf.RoofConstructed);
                        }
                    }
                }
            }
        }

        private static Pawn TryGenerateCleanShowcaseColonist(Map map, PawnKindDef kindDef, ShowcaseRaceSpec spec)
        {
            try
            {
                var req = new PawnGenerationRequest(
                    kind: kindDef,
                    faction: Faction.OfPlayer,
                    context: PawnGenerationContext.PlayerStarter,
                    tile: map.Tile,
                    forceGenerateNewPawn: true,
                    fixedBiologicalAge: 21f,
                    fixedChronologicalAge: 21f,
                    fixedGender: Gender.Female,
                    allowDowned: false,
                    allowDead: false,
                    canGeneratePawnRelations: false,
                    colonistRelationChanceFactor: 0f);

                Pawn pawn = PawnGenerator.GeneratePawn(req);
                if (pawn == null)
                {
                    return null;
                }

                pawn.gender = Gender.Female;
                if (pawn.story != null && !string.IsNullOrEmpty(spec.ForceBodyType))
                {
                    BodyTypeDef targetBt = spec.ForceBodyType == "Female"
                        ? BodyTypeDefOf.Female
                        : (spec.ForceBodyType == "Thin"
                            ? BodyTypeDefOf.Thin
                            : DefDatabase<BodyTypeDef>.GetNamedSilentFail(spec.ForceBodyType));
                    if (targetBt != null)
                    {
                        pawn.story.bodyType = targetBt;
                    }

                    // Ensure MoeLotl uses a short hairstyle so external gills are unobstructed
                    if (spec.RaceDefName == "Axolotl")
                    {
                        HairDef shortHair = DefDatabase<HairDef>.GetNamedSilentFail("Axolotl_Hair_1")
                                            ?? DefDatabase<HairDef>.GetNamedSilentFail("Axolotl_BaseHair1");
                        if (shortHair != null)
                        {
                            pawn.story.hairDef = shortHair;
                        }
                    }
                }

                CleanHeadgearAndEnsureOutfit(pawn, spec.PreferredApparel);
                pawn.Drawer?.renderer?.SetAllGraphicsDirty();
                return pawn;
            }
            catch (Exception ex)
            {
                Log.Warning($"[NaturalBodyPhysics] Skip {spec.RaceDefName}: {ex.Message}");
                return null;
            }
        }

        private static Pawn TryGenerateBiotechEarTailColonist(Map map)
        {
            try
            {
                var req = new PawnGenerationRequest(
                    kind: PawnKindDefOf.Colonist,
                    faction: Faction.OfPlayer,
                    context: PawnGenerationContext.PlayerStarter,
                    tile: map.Tile,
                    forceGenerateNewPawn: true,
                    fixedBiologicalAge: 21f,
                    fixedChronologicalAge: 21f,
                    fixedGender: Gender.Female,
                    allowDowned: false,
                    allowDead: false,
                    canGeneratePawnRelations: false,
                    colonistRelationChanceFactor: 0f);

                Pawn pawn = PawnGenerator.GeneratePawn(req);
                if (pawn == null)
                {
                    return null;
                }

                if (pawn.story != null)
                {
                    pawn.story.bodyType = BodyTypeDefOf.Female;
                }

                if (pawn.genes != null)
                {
                    GeneDef catEars = DefDatabase<GeneDef>.GetNamedSilentFail("Ears_Cat");
                    GeneDef furryTail = DefDatabase<GeneDef>.GetNamedSilentFail("Tail_Furry");
                    if (catEars != null && !pawn.genes.HasActiveGene(catEars))
                    {
                        pawn.genes.AddGene(catEars, xenogene: true);
                    }
                    if (furryTail != null && !pawn.genes.HasActiveGene(furryTail))
                    {
                        pawn.genes.AddGene(furryTail, xenogene: true);
                    }
                }

                CleanHeadgearAndEnsureOutfit(pawn, new[] { "Apparel_BasicShirt" });
                pawn.Drawer?.renderer?.SetAllGraphicsDirty();
                return pawn;
            }
            catch
            {
                return null;
            }
        }

        private static void CleanHeadgearAndEnsureOutfit(Pawn pawn, string[] preferredApparel)
        {
            if (pawn.apparel == null)
            {
                return;
            }

            // Remove hats/helmets/utility packs so ears, horns, gills, antennae, ahoge, and tails are clearly visible!
            var worn = new List<Apparel>(pawn.apparel.WornApparel);
            bool hasTorso = false;
            for (int i = worn.Count - 1; i >= 0; i--)
            {
                Apparel ap = worn[i];
                ApparelProperties props = ap?.def?.apparel;
                if (props == null)
                {
                    continue;
                }

                if (props.LastLayer == ApparelLayerDefOf.Overhead
                    || props.LastLayer == ApparelLayerDefOf.EyeCover
                    || ap.RenderAsPack())
                {
                    pawn.apparel.Remove(ap);
                    ap.Destroy(DestroyMode.Vanish);
                    continue;
                }

                if (props.bodyPartGroups != null && props.bodyPartGroups.Contains(BodyPartGroupDefOf.Torso))
                {
                    hasTorso = true;
                }
            }

            if (!hasTorso && preferredApparel != null)
            {
                for (int i = 0; i < preferredApparel.Length; i++)
                {
                    ThingDef apDef = DefDatabase<ThingDef>.GetNamedSilentFail(preferredApparel[i]);
                    if (apDef != null && apDef.IsApparel)
                    {
                        ThingDef stuff = apDef.MadeFromStuff ? GenStuff.DefaultStuffFor(apDef) : null;
                        if (ThingMaker.MakeThing(apDef, stuff) is Apparel created)
                        {
                            pawn.apparel.Wear(created, dropReplacedApparel: false);
                            break;
                        }
                    }
                }
            }
        }

        private static void TopUpNeeds(Pawn pawn)
        {
            if (pawn?.needs?.AllNeeds == null)
            {
                return;
            }

            var all = pawn.needs.AllNeeds;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] != null)
                {
                    all[i].CurLevelPercentage = 1f;
                }
            }
        }

        private static void SetClearDaylightAndBreeze(Map map)
        {
            if (map.weatherManager != null)
            {
                map.weatherManager.curWeather = WeatherDefOf.Clear;
                map.weatherManager.lastWeather = WeatherDefOf.Clear;
                map.weatherManager.curWeatherAge = 5000;
            }

            if (map.windManager != null)
            {
                FieldInfo windField = typeof(WindManager).GetField("cachedWindSpeed", BindingFlags.Instance | BindingFlags.NonPublic);
                windField?.SetValue(map.windManager, 1.15f);
            }
        }

        [DebugAction("NaturalBodyPhysics", "Enable Strong Wind Condition", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugEnableStrongWind()
        {
            Map map = Find.CurrentMap;
            if (map == null)
            {
                return;
            }

            GameConditionDef windyDef = DefDatabase<GameConditionDef>.GetNamedSilentFail("WindyGameCondition");
            if (windyDef != null && map.gameConditionManager != null)
            {
                if (!map.gameConditionManager.ConditionIsActive(windyDef))
                {
                    GameCondition cond = GameConditionMaker.MakeCondition(windyDef, 60000);
                    map.gameConditionManager.RegisterCondition(cond);
                }
            }
            else if (map.weatherManager != null)
            {
                WeatherDef dryStorm = DefDatabase<WeatherDef>.GetNamedSilentFail("DryThunderstorm");
                if (dryStorm != null)
                {
                    map.weatherManager.TransitionTo(dryStorm);
                }
            }

            map.windManager?.WindManagerTick();
            LogWindState();
        }

        [DebugAction("NaturalBodyPhysics", "Restore Clear Calm Weather", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugRestoreCalmWeather()
        {
            Map map = Find.CurrentMap;
            if (map == null)
            {
                return;
            }

            GameConditionDef windyDef = DefDatabase<GameConditionDef>.GetNamedSilentFail("WindyGameCondition");
            if (windyDef != null && map.gameConditionManager != null)
            {
                GameCondition active = map.gameConditionManager.GetActiveCondition(windyDef);
                if (active != null)
                {
                    active.End();
                }
            }

            if (map.weatherManager != null && WeatherDefOf.Clear != null)
            {
                map.weatherManager.curWeather = WeatherDefOf.Clear;
                map.weatherManager.lastWeather = WeatherDefOf.Clear;
            }

            map.windManager?.WindManagerTick();
            LogWindState();
        }

        [DebugAction("NaturalBodyPhysics", "Set East-West Wind Direction", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugSetEastWestWindDirection()
        {
            MapWindDirectionField.DebugWindDirectionOverride = new Vector2(1f, 0f);
            LogWindState();
        }

        [DebugAction("NaturalBodyPhysics", "Set North-South Wind Direction", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugSetNorthSouthWindDirection()
        {
            MapWindDirectionField.DebugWindDirectionOverride = new Vector2(0f, -1f);
            LogWindState();
        }

        [DebugAction("NaturalBodyPhysics", "Clear Wind Direction Override", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugClearWindDirectionOverride()
        {
            MapWindDirectionField.DebugWindDirectionOverride = null;
            LogWindState();
        }

        [DebugAction("NaturalBodyPhysics", "Log Wind State", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void LogWindState()
        {
            Map map = Find.CurrentMap;
            if (map == null)
            {
                return;
            }

            float ws = map.windManager?.WindSpeed ?? 0f;
            int ticksAbs = Find.TickManager?.TicksAbs ?? 0;
            Vector2 dir = MapWindDirectionField.GetWindDirection(map, ticksAbs);
            string weather = map.weatherManager?.curWeather?.defName ?? "null";
            Log.Message($"[NaturalBodyPhysics] WIND_STATE weather={weather} windSpeed={ws:F3} windDir=({dir.x:F2},{dir.y:F2})");
        }

        [DebugAction("NaturalBodyPhysics", "Start Perf Probe", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugStartPerfProbe()
        {
            PerfBenchProbe.Start();
            Log.Message("[NaturalBodyPhysics] PERF_PROBE_STARTED");
        }

        [DebugAction("NaturalBodyPhysics", "Stop And Log Perf Probe", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugStopPerfProbe()
        {
            PerfBenchProbe.StopAndLog();
        }

        [DebugAction("NaturalBodyPhysics", "Stage All Active Races Plaza", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugStageAllActiveRacesPlaza()
        {
            StageAllActiveRacesPlaza();
        }

        private static int patrolFlipCounter;

        [DebugAction("NaturalBodyPhysics", "Order Plaza Colonists Patrol", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugOrderPlazaColonistsPatrol()
        {
            Map map = Find.CurrentMap;
            if (map == null)
            {
                return;
            }

            List<Pawn> pawns = map.mapPawns.FreeColonistsSpawned;
            if (pawns == null || pawns.Count == 0)
            {
                return;
            }

            patrolFlipCounter++;
            bool flip = (patrolFlipCounter & 1) == 0;
            IntVec3 c = map.Center;
            int count = Mathf.Min(16, pawns.Count);
            for (int i = 0; i < count; i++)
            {
                Pawn p = pawns[i];
                if (p == null || p.Dead || p.Downed || p.jobs == null)
                {
                    continue;
                }
                if (p.drafter != null && !p.Drafted)
                {
                    p.drafter.Drafted = true;
                }

                int col = i % 8;
                int row = i / 8;
                int tx = Mathf.Clamp(c.x - 10 + col * 3, 4, map.Size.x - 5);
                int tz = Mathf.Clamp(flip ? (c.z + 6 - row * 4) : (c.z - 6 + row * 4), 4, map.Size.z - 5);
                IntVec3 dest = new IntVec3(tx, 0, tz);
                if (!dest.Standable(map))
                {
                    dest = RCellFinder.RandomWanderDestFor(p, c, 8f, null, Danger.Some);
                }
                if (dest.IsValid)
                {
                    Verse.AI.Job job = Verse.JobMaker.MakeJob(JobDefOf.Goto, dest);
                    p.jobs.StartJob(job, Verse.AI.JobCondition.InterruptForced);
                }
            }
        }
        public static int SpawnStressCrowd(Map map, int extraCount)
        {
            if (map == null || extraCount <= 0)
            {
                return 0;
            }

            var activeSpecs = new List<(ShowcaseRaceSpec spec, ThingDef race, PawnKindDef kind)>();
            for (int i = 0; i < KnownRaceSpecs.Length; i++)
            {
                ShowcaseRaceSpec spec = KnownRaceSpecs[i];
                ThingDef raceDef = DefDatabase<ThingDef>.GetNamedSilentFail(spec.RaceDefName);
                if (raceDef == null) continue;
                PawnKindDef kindDef = null;
                for (int k = 0; k < spec.CandidateKinds.Length; k++)
                {
                    PawnKindDef cand = DefDatabase<PawnKindDef>.GetNamedSilentFail(spec.CandidateKinds[k]);
                    if (cand != null && cand.race == raceDef)
                    {
                        kindDef = cand;
                        break;
                    }
                }
                if (kindDef != null)
                {
                    activeSpecs.Add((spec, raceDef, kindDef));
                }
            }

            if (activeSpecs.Count == 0)
            {
                return 0;
            }

            IntVec3 center = map.Center;
            int cols = 16;
            int spawned = 0;
            for (int i = 0; i < extraCount; i++)
            {
                var entry = activeSpecs[i % activeSpecs.Count];
                int row = i / cols;
                int col = i % cols;
                int x = Mathf.Clamp(center.x - (cols / 2) + col, 4, map.Size.x - 5);
                int z = Mathf.Clamp(center.z - 6 + row * 2, 4, map.Size.z - 5);
                IntVec3 cell = new IntVec3(x, 0, z);
                if (!cell.Standable(map))
                {
                    cell = CellFinder.StandableCellNear(center, map, 14f);
                }

                try
                {
                    var req = new PawnGenerationRequest(
                        kind: entry.kind,
                        faction: Faction.OfPlayer,
                        context: PawnGenerationContext.NonPlayer,
                        forceGenerateNewPawn: true,
                        allowDead: false,
                        allowDowned: false,
                        canGeneratePawnRelations: false,
                        fixedGender: Gender.Female,
                        fixedBiologicalAge: 22f,
                        fixedChronologicalAge: 22f);
                    Pawn p = PawnGenerator.GeneratePawn(req);
                    if (p != null)
                    {
                        if (!string.IsNullOrEmpty(entry.spec.ForceBodyType) && p.story != null)
                        {
                            BodyTypeDef bt = DefDatabase<BodyTypeDef>.GetNamedSilentFail(entry.spec.ForceBodyType);
                            if (bt != null) p.story.bodyType = bt;
                        }
                        GenSpawn.Spawn(p, cell, map, Rot4.South);
                        p.Drawer?.renderer?.SetAllGraphicsDirty();
                        spawned++;
                    }
                }
                catch
                {
                }
            }

            return spawned;
        }
    }

    internal static class PerfBenchProbe
    {
        public static bool Collecting;
        public static long DrawPrefixTicks;
        public static long MaxSingleCallTicks;
        public static long DrawPrefixAllocBytes;
        public static int PawnDrawCalls;
        public static int ActivePawnPasses;
        public static int AppendageDeformCalls;
        public static int ChestDeformCalls;
        public static int GpuUploadCalls;
        public static int StaticMeshReuses;
        public static int ClassifyCalls;
        public static int ClassifyCacheHits;
        public static int FastLayoutHits;
        public static int FastLayoutMisses;
        public static int DynMeshCreates;
        public static int TopoCreates;

        private static float startRealtime;
        private static int startFrame;
        private static int startTick;
        private static int startGc0;
        private static long startThreadAlloc;
        private static int lastSeenFrame = -1;
        private static int framesWithDraw;

        public static void Start()
        {
            DrawPrefixTicks = 0;
            MaxSingleCallTicks = 0;
            DrawPrefixAllocBytes = 0;
            PawnDrawCalls = 0;
            ActivePawnPasses = 0;
            AppendageDeformCalls = 0;
            ChestDeformCalls = 0;
            GpuUploadCalls = 0;
            StaticMeshReuses = 0;
            ClassifyCalls = 0;
            ClassifyCacheHits = 0;
            FastLayoutHits = 0;
            FastLayoutMisses = 0;
            DynMeshCreates = 0;
            TopoCreates = 0;
            lastSeenFrame = -1;
            framesWithDraw = 0;

            startGc0 = GC.CollectionCount(0);
            startThreadAlloc = GC.GetAllocatedBytesForCurrentThread();
            startFrame = Time.frameCount;
            startTick = GenTicks.TicksGame;
            startRealtime = Time.realtimeSinceStartup;
            Collecting = true;
        }

        public static void RecordCall(long elapsedTicks, long allocBytes)
        {
            DrawPrefixTicks += elapsedTicks;
            if (elapsedTicks > MaxSingleCallTicks)
            {
                MaxSingleCallTicks = elapsedTicks;
            }
            if (allocBytes > 0)
            {
                DrawPrefixAllocBytes += allocBytes;
            }
            PawnDrawCalls++;
            int f = Time.frameCount;
            if (f != lastSeenFrame)
            {
                lastSeenFrame = f;
                framesWithDraw++;
            }
        }

        public static string StopAndLog()
        {
            Collecting = false;
            float wallSec = Math.Max(0.001f, Time.realtimeSinceStartup - startRealtime);
            int totalFrames = Math.Max(1, Time.frameCount - startFrame);
            int drawFrames = Math.Max(1, framesWithDraw);
            int ticks = GenTicks.TicksGame - startTick;
            int gc0 = GC.CollectionCount(0) - startGc0;
            long totalThreadAlloc = GC.GetAllocatedBytesForCurrentThread() - startThreadAlloc;

            double totalModMs = DrawPrefixTicks * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            double maxCallUs = MaxSingleCallTicks * 1_000_000.0 / System.Diagnostics.Stopwatch.Frequency;
            double modMsPerFrame = totalModMs / drawFrames;
            double modUsPerCall = PawnDrawCalls > 0 ? (totalModMs * 1000.0 / PawnDrawCalls) : 0.0;
            double allocBytesPerFrame = (double)DrawPrefixAllocBytes / drawFrames;
            double allocBytesPerCall = PawnDrawCalls > 0 ? (double)DrawPrefixAllocBytes / PawnDrawCalls : 0.0;
            double fps = totalFrames / wallSec;
            double tps = ticks / wallSec;

            string report =
                $"PERF_REPORT wall={wallSec:F2}s frames={totalFrames} drawFrames={drawFrames} fps={fps:F1} tps={tps:F1} gc0={gc0} " +
                $"modMsTotal={totalModMs:F2} modMsPerFrame={modMsPerFrame:F4} modUsPerCall={modUsPerCall:F2} maxCallUs={maxCallUs:F1} " +
                $"modAllocKB={DrawPrefixAllocBytes / 1024.0:F2} modAllocBPerFrame={allocBytesPerFrame:F1} modAllocBPerCall={allocBytesPerCall:F1} threadAllocKB={totalThreadAlloc / 1024.0:F1} " +
                $"calls={PawnDrawCalls} activePasses={ActivePawnPasses} appDeforms={AppendageDeformCalls} chestDeforms={ChestDeformCalls} " +
                $"gpuUploads={GpuUploadCalls} staticReuses={StaticMeshReuses} classifyCalls={ClassifyCalls} classifyHits={ClassifyCacheHits} " +
                $"fastHits={FastLayoutHits} fastMiss={FastLayoutMisses} dynCreates={DynMeshCreates} topoCreates={TopoCreates}";
            Log.Message("[NaturalBodyPhysics] " + report);
            return report;
        }
    }

    /// <summary>
    /// Opt-in live in-game verification harness triggered ONLY when RimWorld is launched with -bodyphysics-verify.
    /// Zero overhead or side effects during normal gameplay.
    /// </summary>
    [StaticConstructorOnStartup]
    public sealed class GameComponent_LiveXmlVerify : GameComponent
    {
        private static readonly bool EnabledByCli = HasCliFlag("-bodyphysics-verify");
        private static readonly bool StayOpenByCli = HasCliFlag("-bodyphysics-stayopen");
        private static readonly bool OpenCalibratorByCli = HasCliFlag("-bodyphysics-open-calibrator");
        private static readonly bool TestSaByCli = HasCliFlag("-bodyphysics-test-sa");
        private static readonly bool TestCrossFitByCli = HasCliFlag("-bodyphysics-test-crossfit");
        private bool calibratorOpened;
        private int saTestStage;
        private int cfTestStage;
        private int cfPostModalFrames;
        private readonly List<(Pawn pawn, string label, bool expectCrossFit)> cfTestPawns = new();
        private Pawn saTestHuman;
        private Pawn saTestKiiro;
        private Pawn saTestMilira;
        private const string ReportPath = @"D:\rimmod\Bodyphysics\_calib_tools\_live_verify_report.txt";
        private const string ShotDir = @"D:\rimmod\Bodyphysics\_calib_tools\_live_screenshots";
        private const string ShotTriggerPath = @"D:\rimmod\Bodyphysics\_calib_tools\_shot_trigger.txt";
        private static readonly System.Text.StringBuilder ReportBuf = new();
        private int phase;
        private bool finished;
        private int tickCounter;

        private static void RequestShot(string fileName)
        {
            try
            {
                System.IO.Directory.CreateDirectory(ShotDir);
                string fullPath = System.IO.Path.Combine(ShotDir, fileName);
                try { ScreenCapture.CaptureScreenshot(fullPath); } catch { }
                System.IO.File.WriteAllText(ShotTriggerPath, fullPath);
                ReportLine($"SHOT_REQUESTED {fileName}");
            }
            catch (Exception ex)
            {
                ReportLine($"SHOT_ERROR {fileName}: {ex.Message}");
            }
        }

        private static void KeepCrowdWalking(Map map)
        {
            IReadOnlyList<Pawn> all = map.mapPawns.AllPawnsSpawned;
            IntVec3 c = map.Center;
            for (int i = 0; i < all.Count; i++)
            {
                Pawn p = all[i];
                if (p == null || p.Destroyed || !p.RaceProps.Humanlike || p.jobs == null) continue;
                if (p.pather == null || !p.pather.Moving)
                {
                    int dx = ((i * 7 + GenTicks.TicksGame) % 15) - 7;
                    int dz = ((i * 11 + GenTicks.TicksGame) % 11) - 5;
                    IntVec3 dst = new IntVec3(
                        Mathf.Clamp(c.x + dx, 4, map.Size.x - 5),
                        0,
                        Mathf.Clamp(c.z + dz, 4, map.Size.z - 5));
                    if (dst.Standable(map))
                    {
                        p.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.Goto, dst));
                    }
                }
            }
        }

        static GameComponent_LiveXmlVerify()
        {
            if (EnabledByCli || TestCrossFitByCli)
            {
                ReportBuf.Clear();
                ReportLine($"STARTUP_OK activeMods={ModsConfig.ActiveModsInLoadOrder.Count()} defsLoaded={DefDatabase<BodySoftPhysics.BodyPhysicsPatchDef>.DefCount} crossFitBridge={CrossFitBridge.IsAvailable}");
                if (EnabledByCli)
                {
                    FlushReport();
                }
            }
        }

        private static void ReportLine(string msg)
        {
            Log.Message("[BodySoftPhysics] " + msg);
            ReportBuf.AppendLine(msg);
        }

        private static void FlushReport()
        {
            try
            {
                System.IO.File.WriteAllText(ReportPath, ReportBuf.ToString());
            }
            catch
            {
            }
        }

        private static bool HasCliFlag(string flag)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public GameComponent_LiveXmlVerify(Game game)
        {
        }

        public override void GameComponentUpdate()
        {
            if ((!EnabledByCli && !TestCrossFitByCli) || finished)
            {
                return;
            }

            if (TestCrossFitByCli && cfTestStage >= 4)
            {
                const string outDir = @"D:\rimmod\UniversalApparelCrossFit\QA\Previews\LiveTest";
                string repPath = System.IO.Path.Combine(outDir, "live_crossfit_physics_report.txt");
                cfPostModalFrames++;
                if (cfTestStage == 4 && cfPostModalFrames >= 12)
                {
                    cfTestStage = 5;
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(outDir, "04_live_mod_settings_ui.png"));
                    ReportLine("CAPTURED 04_live_mod_settings_ui.png");
                    System.IO.File.WriteAllText(repPath, ReportBuf.ToString());
                }
                else if (cfTestStage == 5 && cfPostModalFrames >= 24)
                {
                    finished = true;
                    int errCount = 0;
                    foreach (LogMessage msg in Log.Messages.ToList())
                    {
                        if (msg.type == LogMessageType.Error)
                        {
                            errCount++;
                            ReportLine("LOG_ERROR: " + msg.text);
                        }
                    }
                    ReportLine($"CROSSFIT_LIVE_COMPLETE runtimeErrors={errCount}");
                    System.IO.File.WriteAllText(repPath, ReportBuf.ToString());
                    Environment.Exit(0);
                }
                return;
            }

            if (Find.CurrentMap != null)
            {
                if (Find.WindowStack != null)
                {
                    Find.WindowStack.TryRemove(typeof(EditWindow_Log), doCloseSound: false);
                }

                if (Find.TickManager != null && Find.TickManager.Paused)
                {
                    Find.TickManager.CurTimeSpeed = TimeSpeed.Normal;
                }
            }
        }

        public override void GameComponentTick()
        {
            if (OpenCalibratorByCli && !calibratorOpened)
            {
                Map m = Find.CurrentMap;
                if (m != null)
                {
                    tickCounter++;
                    if (tickCounter >= 15)
                    {
                        calibratorOpened = true;
                        Pawn target = m.mapPawns.FreeColonistsSpawned.FirstOrDefault(p => p.gender == Gender.Female && p.def != ThingDefOf.Human)
                            ?? m.mapPawns.FreeColonistsSpawned.FirstOrDefault(p => p.gender == Gender.Female)
                            ?? m.mapPawns.FreeColonistsSpawned.FirstOrDefault();
                        if (target != null && Find.Selector != null)
                        {
                            Find.Selector.ClearSelection();
                            Find.Selector.Select(target, playSound: false, forceDesignatorDeselect: false);
                        }
                        if (EarTailSwayMod.Settings != null)
                        {
                            Find.WindowStack.Add(new Dialog_BodyPhysicsCalibrator(EarTailSwayMod.Settings));
                        }
                    }
                }
            }

            if (TestSaByCli && !finished)
            {
                RunSaGenitalTestTick();
                return;
            }

            if (TestCrossFitByCli && !finished)
            {
                RunCrossFitLiveTestTick();
                return;
            }

            if (!EnabledByCli || finished)
            {
                return;
            }

            Map map = Find.CurrentMap;
            if (map == null)
            {
                return;
            }

            tickCounter++;
            if (phase == 0 && tickCounter >= 10)
            {
                phase = 1;
                RunLiveAuditAndStage(map);
                if (Find.CameraDriver != null)
                {
                    Find.CameraDriver.SetRootPosAndSize(map.Center.ToVector3Shifted(), 15f);
                }
                FlushReport();
                if (StayOpenByCli)
                {
                    finished = true;
                    return;
                }
            }
            else if (phase == 1 && tickCounter >= 30)
            {
                phase = 2;
                RequestShot("01_plaza_overview.png");
                if (Find.CameraDriver != null)
                {
                    Find.CameraDriver.SetRootPosAndSize((map.Center + new IntVec3(-5, 0, 2)).ToVector3Shifted(), 9.5f);
                }
            }
            else if (phase == 2 && tickCounter >= 55)
            {
                phase = 3;
                RequestShot("02_plaza_closeup_left.png");
                if (Find.CameraDriver != null)
                {
                    Find.CameraDriver.SetRootPosAndSize((map.Center + new IntVec3(5, 0, -2)).ToVector3Shifted(), 9.5f);
                }
            }
            else if (phase == 3 && tickCounter >= 80)
            {
                phase = 4;
                RequestShot("03_plaza_closeup_right.png");
            }
            else if (phase == 4 && tickCounter >= 95)
            {
                phase = 5;
                int extra = DebugActions_NaturalBodyShowcase.SpawnStressCrowd(map, 120);
                int humanlikes = 0;
                IReadOnlyList<Pawn> all = map.mapPawns.AllPawnsSpawned;
                for (int i = 0; i < all.Count; i++)
                {
                    if (all[i] != null && all[i].RaceProps.Humanlike) humanlikes++;
                }
                ReportLine($"STRESS_SPAWNED extra={extra} totalHumanlikes={humanlikes} totalSpawned={map.mapPawns.AllPawnsSpawnedCount}");
                KeepCrowdWalking(map);
                if (Find.CameraDriver != null)
                {
                    Find.CameraDriver.SetRootPosAndSize(map.Center.ToVector3Shifted(), 18f);
                }
                FlushReport();
            }
            else if (phase == 5 && tickCounter >= 120)
            {
                phase = 6;
                RequestShot("04_perf_crowd_150.png");
            }
            else if (phase == 6 && tickCounter >= 180)
            {
                phase = 7;
                PerfBenchProbe.Start();
            }
            else if (phase >= 5 && tickCounter < 760 && (tickCounter % 30 == 0))
            {
                KeepCrowdWalking(map);
            }
            else if (phase == 7 && tickCounter >= 360)
            {
                phase = 8;
                string perfOn1 = PerfBenchProbe.StopAndLog();
                ReportLine("STRESS_ON1_" + perfOn1);
                if (EarTailSwayMod.Settings != null)
                {
                    EarTailSwayMod.Settings.enabled = false;
                }
                FlushReport();
            }
            else if (phase == 8 && tickCounter >= 380)
            {
                phase = 9;
                PerfBenchProbe.Start();
            }
            else if (phase == 9 && tickCounter >= 560)
            {
                phase = 10;
                string perfOff = PerfBenchProbe.StopAndLog();
                ReportLine("STRESS_OFF_" + perfOff);
                if (EarTailSwayMod.Settings != null)
                {
                    EarTailSwayMod.Settings.enabled = true;
                }
                FlushReport();
            }
            else if (phase == 10 && tickCounter >= 580)
            {
                phase = 11;
                PerfBenchProbe.Start();
            }
            else if (phase == 11 && tickCounter >= 760)
            {
                finished = true;
                string perfOn2 = PerfBenchProbe.StopAndLog();
                ReportLine("STRESS_ON2_" + perfOn2);
                ReportLine("LIVE_VERIFY_COMPLETE");
                FlushReport();
                Root.Shutdown();
            }
        }

        private static void RunLiveAuditAndStage(Map map)
        {
            int normalPass = 0, normalDisabled = 0, saPass = 0, meshOk = 0, errors = 0;

            try
            {
                DebugActions_NaturalBodyShowcase.StageAllActiveRacesPlaza();

                List<ThingDef> allDefs = DefDatabase<ThingDef>.AllDefsListForReading;
                var allBodyTypes = new[] { BodyTypeDefOf.Female, BodyTypeDefOf.Thin, BodyTypeDefOf.Hulk, BodyTypeDefOf.Fat };

                for (int i = 0; i < allDefs.Count; i++)
                {
                    ThingDef td = allDefs[i];
                    if (td?.race == null || !td.race.Humanlike || td.IsCorpse)
                    {
                        continue;
                    }

                    bool hasNorm = RaceChestCatalog.TryResolveDefaultProfileForDef(td, out RaceChestProfile np);
                    if (hasNorm)
                    {
                        normalPass++;
                        ChestEnvelopeSpec env = MihoBreastTopology.GetEnvelopeSpec(np.Band);
                        MihoBreastTopology topo = MihoBreastTopology.GetOrCreate(np.Band, Rot4.South, new Vector2(1.5f, 1.5f), false, Vector2.zero, Vector2.one);
                        if (topo?.BindTemplateMesh != null && topo.ActiveVertices.Length > 0) meshOk++;
                        ReportLine($"VERIFY_NORMAL race={td.defName} band={(byte)np.Band} amp={np.AmplitudeScale:F2} zeta={np.DampingZeta:F2} bakedTail={np.HasBakedSideTail} sv=[{env.SouthVBot:F3},{env.SouthVTop:F3}] activeVerts={topo?.ActiveVertices.Length ?? 0}");
                    }
                    else
                    {
                        normalDisabled++;
                        ReportLine($"VERIFY_NORMAL_DISABLED race={td.defName}");
                    }
                }

                List<Pawn> spawned = new List<Pawn>(map.mapPawns.AllPawnsSpawned);
                var testedSaKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < spawned.Count; i++)
                {
                    Pawn p = spawned[i];
                    if (p?.def == null || p.story == null || !p.RaceProps.Humanlike) continue;
                    string key = p.def.defName + "|" + (p.story.bodyType?.defName ?? "");
                    if (!testedSaKeys.Add(key)) continue;

                    if (RaceChestCatalog.TryResolveProfile(p, out RaceChestProfile pp))
                    {
                        ChestEnvelopeSpec penv = MihoBreastTopology.GetEnvelopeSpec(pp.Band);
                        ReportLine($"VERIFY_PAWN_NORMAL race={p.def.defName} bt={p.story.bodyType?.defName} band={(byte)pp.Band} amp={pp.AmplitudeScale:F2} bakedTail={pp.HasBakedSideTail} sv=[{penv.SouthVBot:F3},{penv.SouthVTop:F3}]");
                    }
                    else
                    {
                        ReportLine($"VERIFY_PAWN_NORMAL_DISABLED race={p.def.defName} bt={p.story.bodyType?.defName}");
                    }

                    if (RaceChestCatalog.TryResolveSaProfile(p, saCupSeverity: 4, hasBakedSideTail: false, out RaceChestProfile sp))
                    {
                        saPass++;
                        ChestEnvelopeSpec env = MihoBreastTopology.GetEnvelopeSpec(sp.Band);
                        MihoBreastTopology topoS = MihoBreastTopology.GetOrCreate(sp.Band, Rot4.South, new Vector2(1.5f, 1.5f), false, Vector2.zero, Vector2.one);
                        MihoBreastTopology topoE = MihoBreastTopology.GetOrCreate(sp.Band, Rot4.East, new Vector2(1.5f, 1.5f), false, Vector2.zero, Vector2.one);
                        if (topoS?.BindTemplateMesh != null && topoE?.BindTemplateMesh != null) meshOk++;
                        ReportLine($"VERIFY_SA0 race={p.def.defName} bt={p.story.bodyType?.defName} band={(byte)sp.Band} amp={sp.AmplitudeScale:F2} bakedTail={sp.HasBakedSideTail} sv=[{env.SouthVBot:F3},{env.SouthVTop:F3}] ev=[{env.SideVBot:F3},{env.SideVTop:F3}]");
                    }

                    // Order pawn to walk a few cells so real chest + appendage physics run during render ticks
                    IntVec3 dst = p.Position + new IntVec3(0, 0, -4);
                    if (dst.InBounds(map) && dst.Standable(map) && p.jobs != null)
                    {
                        p.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.Goto, dst));
                    }
                }

                if (Find.CameraDriver != null)
                {
                    Find.CameraDriver.SetRootPosAndSize(map.Center.ToVector3Shifted(), 18f);
                }

                Pawn sampleHuman = spawned.Find(x => x?.def == ThingDefOf.Human && x.story != null);
                if (sampleHuman != null)
                {
                    BodyTypeDef origBt = sampleHuman.story.bodyType;
                    for (int b = 0; b < allBodyTypes.Length; b++)
                    {
                        sampleHuman.story.bodyType = allBodyTypes[b];
                        if (RaceChestCatalog.TryResolveSaProfile(sampleHuman, saCupSeverity: 4, hasBakedSideTail: false, out RaceChestProfile hsp))
                        {
                            saPass++;
                            ChestEnvelopeSpec env = MihoBreastTopology.GetEnvelopeSpec(hsp.Band);
                            ReportLine($"VERIFY_SA0_HUMAN bt={allBodyTypes[b].defName} band={(byte)hsp.Band} sv=[{env.SouthVBot:F3},{env.SouthVTop:F3}] ev=[{env.SideVBot:F3},{env.SideVTop:F3}]");
                        }
                    }
                    sampleHuman.story.bodyType = origBt;
                }

                // Audit every loaded XML BodyPhysicsPatchDef (both Normal and SA0)
                List<BodySoftPhysics.BodyPhysicsPatchDef> patchDefs = DefDatabase<BodySoftPhysics.BodyPhysicsPatchDef>.AllDefsListForReading;
                int xmlDefNormal = 0, xmlDefSa0 = 0, xmlDefEnvOk = 0;
                for (int i = 0; i < patchDefs.Count; i++)
                {
                    BodySoftPhysics.BodyPhysicsPatchDef pd = patchDefs[i];
                    if (pd == null) continue;
                    if (pd.isSizedApparel) xmlDefSa0++;
                    else xmlDefNormal++;

                    if (pd.enabled && (pd.chestEnvelope != null || !string.IsNullOrEmpty(pd.presetBand)))
                    {
                        if (pd.chestEnvelope != null)
                        {
                            ChestEnvelopeSpec envSpec = pd.chestEnvelope.ToSpec(pd.hasBakedSideTail);
                            if (envSpec.SouthVTop > envSpec.SouthVBot && envSpec.SideVTop > envSpec.SideVBot)
                            {
                                xmlDefEnvOk++;
                            }
                        }
                        else
                        {
                            xmlDefEnvOk++;
                        }
                    }
                }
                ReportLine($"XML_DEFS_AUDIT total={patchDefs.Count} normalDefs={xmlDefNormal} sa0Defs={xmlDefSa0} envOk={xmlDefEnvOk}");

                PerfBenchProbe.Start();
            }
            catch (Exception ex)
            {
                errors++;
                ReportLine($"LIVE_VERIFY_ERROR: {ex}");
            }

            ReportLine($"LIVE_VERIFY_SUMMARY spawned={map.mapPawns.AllPawnsSpawnedCount} normalEnabled={normalPass} normalDisabled={normalDisabled} sa0Verified={saPass} meshesOk={meshOk} errors={errors}");
        }

        private void RunSaGenitalTestTick()
        {
            Map map = Find.CurrentMap;
            if (map == null) return;
            tickCounter++;
            string outDir = @"D:\rimmod\Bodyphysics\_calib_tools\_sa_test";
            string repPath = System.IO.Path.Combine(outDir, "report.txt");
            try
            {
                if (saTestStage == 0 && tickCounter >= 20)
                {
                    saTestStage = 1;
                    System.IO.Directory.CreateDirectory(outDir);
                    ReportBuf.Clear();
                    ReportLine($"SA_TEST_START saAvailable={SizedApparelBridge.IsAvailable}");

                    IntVec3 c = map.Center;
                    saTestHuman = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                        PawnKindDefOf.Colonist, Faction.OfPlayer, PawnGenerationContext.NonPlayer,
                        fixedGender: Gender.Female, fixedBiologicalAge: 24f, forceGenerateNewPawn: true));
                    saTestHuman.story.bodyType = BodyTypeDefOf.Female;
                    saTestHuman.apparel?.DestroyAll();
                    GenSpawn.Spawn(saTestHuman, c + new IntVec3(-2, 0, 0), map);
                    saTestHuman.Drawer.renderer.SetAllGraphicsDirty();

                    PawnKindDef kiiroKind = DefDatabase<PawnKindDef>.AllDefsListForReading
                        .FirstOrDefault(k => k.race != null && string.Equals(k.race.defName, "Kiiro_Race", StringComparison.OrdinalIgnoreCase));
                    if (kiiroKind != null)
                    {
                        saTestKiiro = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                            kiiroKind, Faction.OfPlayer, PawnGenerationContext.NonPlayer,
                            fixedGender: Gender.Female, fixedBiologicalAge: 24f, forceGenerateNewPawn: true));
                        saTestKiiro.apparel?.DestroyAll();
                        GenSpawn.Spawn(saTestKiiro, c + new IntVec3(2, 0, 0), map);
                        saTestKiiro.Drawer.renderer.SetAllGraphicsDirty();
                    }
                    PawnKindDef miliraKind = DefDatabase<PawnKindDef>.AllDefsListForReading
                        .FirstOrDefault(k => k.race != null && string.Equals(k.race.defName, "Milira_Race", StringComparison.OrdinalIgnoreCase));
                    if (miliraKind != null)
                    {
                        saTestMilira = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                            miliraKind, Faction.OfPlayer, PawnGenerationContext.NonPlayer,
                            fixedGender: Gender.Female, fixedBiologicalAge: 24f, forceGenerateNewPawn: true));
                        saTestMilira.story.bodyType = BodyTypeDefOf.Female;
                        saTestMilira.apparel?.DestroyAll();
                        GenSpawn.Spawn(saTestMilira, c + new IntVec3(0, 0, 2), map);
                        saTestMilira.Drawer.renderer.SetAllGraphicsDirty();
                    }
                    ReportLine($"SPAWNED human={saTestHuman != null} kiiro={saTestKiiro != null} milira={saTestMilira != null} (miliraKind={miliraKind?.defName})");
                    System.IO.File.WriteAllText(repPath, ReportBuf.ToString());
                }
                else if (saTestStage == 1 && tickCounter >= 60)
                {
                    saTestStage = 2;
                    finished = true;
                    EarTailSwaySettings settings = EarTailSwayMod.Settings;
                    bool origChest = settings.enableMihoBreastPhysics;
                    var drawReqField = HarmonyLib.AccessTools.Field(typeof(PawnRenderTree), "drawRequests");

                    Pawn[] targets = new[] { saTestMilira, saTestHuman };
                    Rot4[] rots = new[] { Rot4.South, Rot4.East, Rot4.West, Rot4.North };
                    const int W = 256, H = 256;
                    RenderTexture rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
                    Texture2D texOff = new Texture2D(W, H, TextureFormat.RGBA32, false);
                    Texture2D texOn = new Texture2D(W, H, TextureFormat.RGBA32, false);
                    Texture2D texPair = new Texture2D(W * 2, H, TextureFormat.RGBA32, false);

                    foreach (Pawn p in targets)
                    {
                        if (p == null) continue;
                        string tag = p.def.defName;
                        if (string.Equals(tag, "Milira_Race", StringComparison.OrdinalIgnoreCase))
                        {
                            var saComp = p.AllComps?.FirstOrDefault(c => c.GetType().FullName == "SizedApparel.ApparelRecorderComp");
                            if (saComp == null)
                            {
                                ReportLine($"DIAG[{tag}] ApparelRecorderComp=NULL");
                            }
                            else
                            {
                                var ct = saComp.GetType();
                                object skipDraw = HarmonyLib.AccessTools.Field(ct, "skipDraw")?.GetValue(saComp);
                                object isDrawAge = HarmonyLib.AccessTools.Field(ct, "isDrawAge")?.GetValue(saComp);
                                object bodyDef = HarmonyLib.AccessTools.Field(ct, "bodyDef")?.GetValue(saComp);
                                var addons = HarmonyLib.AccessTools.Property(ct, "BodyAddons")?.GetValue(saComp) as System.Collections.IEnumerable;
                                int addonCnt = 0;
                                string addonInfo = "";
                                if (addons != null)
                                {
                                    foreach (var a in addons)
                                    {
                                        addonCnt++;
                                        var at = a.GetType();
                                        string pn = HarmonyLib.AccessTools.Field(at, "bodyPartName")?.GetValue(a)?.ToString();
                                        object sev = HarmonyLib.AccessTools.Field(at, "currentSeverityInt")?.GetValue(a);
                                        object cd = HarmonyLib.AccessTools.Field(at, "cachedCanDraw")?.GetValue(a);
                                        object bone = HarmonyLib.AccessTools.Field(at, "bone")?.GetValue(a);
                                        addonInfo += $"{pn}(sev={sev},cd={cd},bone={bone != null}) ";
                                    }
                                }
                                string hediffs = string.Join(",", p.health.hediffSet.hediffs.Select(h => h.def.defName));
                                ReportLine($"DIAG[{tag}] comp=OK bodyType={p.story?.bodyType?.defName} age={p.ageTracker?.AgeBiologicalYearsFloat:F1} skipDraw={skipDraw} isDrawAge={isDrawAge} bodyDef={bodyDef} addons={addonCnt} [{addonInfo}] hediffs=[{hediffs}]");
                            }
                        }
                        foreach (Rot4 rot in rots)
                        {
                            // Render OFF
                            settings.enableMihoBreastPhysics = false;
                            HarmonyPatch_EarTailRenderTree.ClearNoOpCache();
                            RenderPawnToTex(p, rot, rt, texOff);
                            var reqsOff = drawReqField?.GetValue(p.Drawer.renderer.renderTree) as List<PawnGraphicDrawRequest>;
                            int saNodesOff = 0;
                            if (reqsOff != null)
                            {
                                foreach (var r in reqsOff)
                                    if (SizedApparelBridge.IsSaBodyPartNode(r.node)) saNodesOff++;
                            }

                            // Render ON
                            settings.enableMihoBreastPhysics = true;
                            HarmonyPatch_EarTailRenderTree.ClearNoOpCache();
                            RenderPawnToTex(p, rot, rt, texOn);
                            var reqsOn = drawReqField?.GetValue(p.Drawer.renderer.renderTree) as List<PawnGraphicDrawRequest>;

                            int saNodesOn = 0;
                            int saOnUnifiedMesh = 0;
                            bool dumpAll = string.Equals(tag, "Milira_Race", StringComparison.OrdinalIgnoreCase) && (rot == Rot4.South || rot == Rot4.East || rot == Rot4.North);
                            if (reqsOn != null && (rot == Rot4.South || dumpAll))
                            {
                                foreach (var r in reqsOn)
                                {
                                    bool isSaPart = SizedApparelBridge.IsSaBodyPartNode(r.node);
                                    bool isSaBreast = SizedApparelBridge.TryClassifyBreastNode(r.node, out int sev, out bool isAp, out bool isNip);
                                    if (isSaPart) saNodesOn++;
                                    string mName = r.mesh?.name ?? "null";
                                    if (isSaPart && mName.StartsWith("Chest")) saOnUnifiedMesh++;
                                    if (dumpAll || r.node is PawnRenderNode_Body || isSaPart)
                                    {
                                        ReportLine($"  NODE[{tag} {rot}] label={r.node?.Props?.debugLabel} type={r.node?.GetType().Name} isSaPart={isSaPart} isSaBreast={isSaBreast} mesh={mName} m00={r.preDrawnComputedMatrix.m00:F3} m13={r.preDrawnComputedMatrix.m13:F6} m22={r.preDrawnComputedMatrix.m22:F3} tex={r.material?.mainTexture?.name}");
                                    }
                                }
                            }
                            else if (reqsOn != null)
                            {
                                foreach (var r in reqsOn)
                                {
                                    if (SizedApparelBridge.IsSaBodyPartNode(r.node))
                                    {
                                        saNodesOn++;
                                        if ((r.mesh?.name ?? "").StartsWith("Chest")) saOnUnifiedMesh++;
                                    }
                                }
                            }
                            Color32[] pxOff = texOff.GetPixels32();
                            Color32[] pxOn = texOn.GetPixels32();
                            int lowerDiffPx = 0;
                            int maxLowerDiff = 0;
                            int chestDiffPx = 0;
                            for (int y = 0; y < H; y++)
                            {
                                for (int x = 0; x < W; x++)
                                {
                                    Color32 a = pxOff[y * W + x];
                                    Color32 b = pxOn[y * W + x];
                                    int d = Math.Max(Math.Max(Math.Abs(a.r - b.r), Math.Abs(a.g - b.g)), Math.Abs(a.b - b.b));
                                    if (x >= W * 30 / 100 && x <= W * 70 / 100)
                                    {
                                        // Lower body / genital band (bottom 15%..42% of portrait)
                                        if (y >= H * 15 / 100 && y <= H * 42 / 100 && d > 8)
                                        {
                                            lowerDiffPx++;
                                            if (d > maxLowerDiff) maxLowerDiff = d;
                                        }
                                        // Chest band (43%..64%)
                                        if (y >= H * 43 / 100 && y <= H * 64 / 100 && d > 8)
                                        {
                                            chestDiffPx++;
                                        }
                                    }
                                    texPair.SetPixel(x, y, a);
                                    texPair.SetPixel(W + x, y, b);
                                }
                            }
                            texPair.Apply(false, false);
                            System.IO.File.WriteAllBytes(System.IO.Path.Combine(outDir, $"{tag}_{rot}_OFF_vs_ON.png"), texPair.EncodeToPNG());
                            ReportLine($"CHECK[{tag} {rot}] saNodesOff={saNodesOff} saNodesOn={saNodesOn} saOnUnifiedMesh={saOnUnifiedMesh} lowerDiffPx={lowerDiffPx} maxLowerDiff={maxLowerDiff} chestDiffPx={chestDiffPx}");
                        }
                    }

                    UnityEngine.Object.Destroy(rt);
                    UnityEngine.Object.Destroy(texOff);
                    UnityEngine.Object.Destroy(texOn);
                    UnityEngine.Object.Destroy(texPair);
                    settings.enableMihoBreastPhysics = origChest;
                    ReportLine("SA_TEST_DONE");
                    System.IO.File.WriteAllText(repPath, ReportBuf.ToString());
                    Root.Shutdown();
                }
            }
            catch (Exception ex)
            {
                finished = true;
                ReportLine($"SA_TEST_ERROR: {ex}");
                System.IO.File.WriteAllText(repPath, ReportBuf.ToString());
                Root.Shutdown();
            }
        }

        private void RunCrossFitLiveTestTick()
        {
            Map map = Find.CurrentMap;
            if (map == null) return;
            tickCounter++;
            const string outDir = @"D:\rimmod\UniversalApparelCrossFit\QA\Previews\LiveTest";
            string repPath = System.IO.Path.Combine(outDir, "live_crossfit_physics_report.txt");

            try
            {
                if (cfTestStage == 0 && tickCounter >= 20)
                {
                    cfTestStage = 1;
                    System.IO.Directory.CreateDirectory(outDir);
                    ReportBuf.Clear();
                    ReportLine($"CROSSFIT_LIVE_START bridgeAvailable={CrossFitBridge.IsAvailable} activeMods={string.Join(",", ModsConfig.ActiveModsInLoadOrder.Select(m => m.PackageId))}");

                    IntVec3 center = map.Center;
                    DebugActions_NaturalBodyShowcase.StageAllActiveRacesPlaza();

                    // Clear plaza center strip for our 5 dedicated cross-fit test subjects
                    foreach (Pawn existing in new List<Pawn>(map.mapPawns.AllPawnsSpawned))
                    {
                        if (existing != null && !existing.Destroyed && existing.Position.InHorDistOf(center, 8f))
                        {
                            IntVec3 side = new IntVec3(Mathf.Clamp(center.x + 12, 4, map.Size.x - 5), 0, existing.Position.z);
                            if (side.Standable(map))
                            {
                                existing.Position = side;
                                existing.Notify_Teleported();
                            }
                        }
                    }

                    cfTestPawns.Clear();

                    Pawn SpawnAndEquip(string raceDefName, BodyTypeDef forceBt, IntVec3 pos, string tagLabel, bool expectCf, params string[] apparelCandidates)
                    {
                        ThingDef raceDef = DefDatabase<ThingDef>.GetNamedSilentFail(raceDefName);
                        if (raceDef == null)
                        {
                            ReportLine($"SKIP_RACE_NOT_LOADED {raceDefName}");
                            return null;
                        }
                        PawnKindDef kind = raceDef == ThingDefOf.Human
                            ? PawnKindDefOf.Colonist
                            : DefDatabase<PawnKindDef>.AllDefsListForReading.FirstOrDefault(k => k.race == raceDef && k.RaceProps.Humanlike);
                        if (kind == null)
                        {
                            ReportLine($"SKIP_KIND_NOT_FOUND {raceDefName}");
                            return null;
                        }

                        Pawn p = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                            kind, Faction.OfPlayer, PawnGenerationContext.NonPlayer,
                            fixedGender: Gender.Female, fixedBiologicalAge: 23f, forceGenerateNewPawn: true));
                        if (forceBt != null && p.story != null)
                        {
                            p.story.bodyType = forceBt;
                        }
                        p.apparel?.DestroyAll();
                        p.equipment?.DestroyAllEquipment();

                        ThingDef chosenApparel = null;
                        foreach (string cand in apparelCandidates)
                        {
                            ThingDef td = DefDatabase<ThingDef>.GetNamedSilentFail(cand);
                            if (td != null && td.IsApparel)
                            {
                                chosenApparel = td;
                                break;
                            }
                        }

                        string wornName = "NONE";
                        if (chosenApparel != null && p.apparel != null)
                        {
                            ThingDef stuff = chosenApparel.MadeFromStuff ? (ThingDefOf.Cloth ?? GenStuff.DefaultStuffFor(chosenApparel)) : null;
                            Apparel ap = (Apparel)ThingMaker.MakeThing(chosenApparel, stuff);
                            if (chosenApparel.MadeFromStuff)
                            {
                                ap.SetColor(new Color(0.86f, 0.28f, 0.36f), reportFailure: false);
                            }
                            bool canWear = ApparelUtility.HasPartsToWear(p, chosenApparel);
                            p.apparel.Wear(ap, dropReplacedApparel: true, locked: false);
                            wornName = p.apparel.WornApparel.Contains(ap) ? chosenApparel.defName : $"FAILED_WEAR({chosenApparel.defName},parts={canWear})";
                        }

                        GenSpawn.Spawn(p, pos, map, Rot4.South);
                        if (p.drafter == null) p.drafter = new Pawn_DraftController(p);
                        p.drafter.Drafted = true;
                        p.Drawer?.renderer?.SetAllGraphicsDirty();
                        PortraitsCache.SetDirty(p);

                        ReportLine($"SUBJECT[{tagLabel}] race={raceDefName} bt={p.story?.bodyType?.defName} worn={wornName} expectCrossFit={expectCf}");
                        cfTestPawns.Add((p, tagLabel, expectCf));
                        return p;
                    }

                    // 1. Mugirl wearing Vanilla Human Shirt (Human -> Mugirl CrossFit + MugirlFull ChestPhysics)
                    SpawnAndEquip("Mugirl", BodyTypeDefOf.Female, center + new IntVec3(-6, 0, 0),
                        "Mugirl_Wear_HumanShirt", expectCf: true, "Apparel_CollarShirt", "Apparel_BasicShirt");

                    // 2. Mugirl wearing Vanilla Human Parka/Duster (Human -> Mugirl Outer Shell CrossFit + MugirlFull ChestPhysics)
                    SpawnAndEquip("Mugirl", BodyTypeDefOf.Female, center + new IntVec3(-3, 0, 0),
                        "Mugirl_Wear_HumanJacket", expectCf: true, "Apparel_Jacket", "Apparel_Parka", "Apparel_Duster");

                    // 3. Nivarian wearing Mugirl HAR Outfit (HAR Mugirl -> HAR Nivarian CrossFit + NivarianHigh ChestPhysics)
                    SpawnAndEquip("NivarianRace_Pawn", BodyTypeDefOf.Female, center + new IntVec3(0, 0, 0),
                        "Nivarian_Wear_MugirlUniform", expectCf: true, "Mugirl_Uniform", "Mugirl_OL", "Mugirl_Cheongsam", "Apparel_BasicShirt");

                    // 4. Mugirl wearing Nivarian HAR Outfit (HAR Nivarian -> HAR Mugirl CrossFit + MugirlFull ChestPhysics)
                    SpawnAndEquip("Mugirl", BodyTypeDefOf.Female, center + new IntVec3(2, 0, 0),
                        "Mugirl_Wear_NivarianOutfit", expectCf: true, "Apparel_NivarianMaidOutfit", "Apparel_NivarianDailyCoat", "Apparel_NivarianFloralDress", "Apparel_Parka");

                    // 5. Human Female wearing Mugirl Uniform (HAR -> Human Intentional Passthrough Control: 0 CrossFit deformation)
                    SpawnAndEquip("Human", BodyTypeDefOf.Female, center + new IntVec3(5, 0, 0),
                        "Human_Passthrough_MugirlUniform", expectCf: false, "Mugirl_Uniform", "Mugirl_OL");

                    // 6. Mugirl wearing Native Mugirl Outfit (Self-Wear Control: 0 CrossFit deformation + Native MugirlFull ChestPhysics)
                    SpawnAndEquip("Mugirl", BodyTypeDefOf.Female, center + new IntVec3(8, 0, 0),
                        "Mugirl_Native_SelfWear", expectCf: false, "Mugirl_Uniform", "Mugirl_OL", "Mugirl_Cheongsam");

                    if (Find.CameraDriver != null)
                    {
                        Find.CameraDriver.SetRootPosAndSize(center.ToVector3Shifted(), 7.5f);
                    }
                    System.IO.File.WriteAllText(repPath, ReportBuf.ToString());
                }
                else if (cfTestStage == 1 && tickCounter >= 45)
                {
                    cfTestStage = 2;
                    // Order all test subjects to walk South 4 cells so real locomotion drives live map chest & tail sway
                    for (int i = 0; i < cfTestPawns.Count; i++)
                    {
                        Pawn p = cfTestPawns[i].pawn;
                        if (p == null || p.Destroyed) continue;
                        p.drafter.Drafted = false;
                        IntVec3 dst = p.Position + new IntVec3((i % 2 == 0) ? 1 : -1, 0, -4);
                        if (dst.InBounds(map) && dst.Standable(map))
                        {
                            p.jobs?.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.Goto, dst));
                        }
                    }
                    if (Find.CameraDriver != null)
                    {
                        Find.CameraDriver.SetRootPosAndSize((map.Center + new IntVec3(0, 0, -2)).ToVector3Shifted(), 6.8f);
                    }
                }
                else if (cfTestStage == 2 && tickCounter >= 68)
                {
                    cfTestStage = 3;
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(outDir, "01_live_map_crossfit_walking.png"));
                    ReportLine("CAPTURED 01_live_map_crossfit_walking.png");
                }
                else if (cfTestStage == 3 && tickCounter >= 92)
                {
                    cfTestStage = 4;
                    var drawReqField = HarmonyLib.AccessTools.Field(typeof(PawnRenderTree), "drawRequests");
                    EarTailSwaySettings settings = EarTailSwayMod.Settings;
                    bool origChest = settings.enableMihoBreastPhysics;
                    float origTrans = settings.mihoApparelTransmission;
                    settings.mihoApparelTransmission = 1.0f;

                    const int Cell = 256;
                    Rot4[] rots = new[] { Rot4.South, Rot4.East, Rot4.West, Rot4.North };
                    RenderTexture rt = new RenderTexture(Cell, Cell, 24, RenderTextureFormat.ARGB32);
                    Texture2D cellTex = new Texture2D(Cell, Cell, TextureFormat.RGBA32, false);
                    Texture2D restTex = new Texture2D(Cell, Cell, TextureFormat.RGBA32, false);
                    Texture2D peakTex = new Texture2D(Cell, Cell, TextureFormat.RGBA32, false);
                    Texture2D restoredTex = new Texture2D(Cell, Cell, TextureFormat.RGBA32, false);

                    int rowCount = Math.Max(1, cfTestPawns.Count);
                    Texture2D sheet4Dir = new Texture2D(Cell * 4, Cell * rowCount, TextureFormat.RGBA32, false);
                    Texture2D motionSheet = new Texture2D(Cell * 3, Cell * rowCount, TextureFormat.RGBA32, false);

                    for (int idx = 0; idx < cfTestPawns.Count; idx++)
                    {
                        var (p, label, expectCf) = cfTestPawns[idx];
                        if (p == null || p.Destroyed) continue;

                        int yBase = (rowCount - 1 - idx) * Cell;

                        // 1. 4-direction sheet with both CrossFit + Bodyphysics active
                        settings.enableMihoBreastPhysics = true;
                        for (int r = 0; r < 4; r++)
                        {
                            Rot4 rot = rots[r];
                            PawnEarTailRuntime rRt = EarTailRuntimeRegistry.GetOrCreate(p, Time.frameCount);
                            rRt.ForceChestPoseForCurrentFrame(default);
                            RenderCrossFitPawnToTex(p, rot, rt, cellTex, animate: false);
                            sheet4Dir.SetPixels32(r * Cell, yBase, Cell, Cell, cellTex.GetPixels32());

                            var reqs = drawReqField?.GetValue(p.Drawer.renderer.renderTree) as List<PawnGraphicDrawRequest>;
                            PawnEarTailRuntime.FacingLayoutCache fl = rRt.FacingLayouts[(rot.AsInt & 3) | 4];
                            if (reqs != null)
                            {
                                for (int qi = 0; qi < reqs.Count; qi++)
                                {
                                    var req = reqs[qi];
                                    if (req.node is PawnRenderNode_Apparel || req.node is PawnRenderNode_Body)
                                    {
                                        string mn = req.mesh?.name ?? "null";
                                        int cfId = PawnEarTailRuntime.ResolveRequestCrossFitId(req.mesh);
                                        string ringBind = "none";
                                        int activeVerts = 0;
                                        if (fl != null && fl.Valid && qi < fl.SlotCount && fl.Slots[qi].ChestRing != null)
                                        {
                                            ringBind = fl.Slots[qi].ChestRing.Topology.BindTemplateMesh?.name ?? "null";
                                            activeVerts = fl.Slots[qi].ChestRing.Topology.ActiveVertices.Length;
                                            if (cfId == 0) cfId = fl.Slots[qi].CrossFitMeshId;
                                        }
                                        ReportLine($"  MESH_REST[{label} {rot.ToStringHuman()}] node={req.node.GetType().Name} postDrawMesh={mn} ringBind={ringBind} activeVerts={activeVerts} cfId={cfId}");
                                    }
                                }
                            }
                        }

                        // 2. Active bounce test on East (profile chest silhouette makes jiggle & sync crystal clear!)
                        Rot4 motionRot = Rot4.East;
                        PawnEarTailRuntime simRt = EarTailRuntimeRegistry.GetOrCreate(p, Time.frameCount);
                        simRt.ForceChestPoseForCurrentFrame(default);
                        RenderCrossFitPawnToTex(p, motionRot, rt, restTex, animate: false);

                        int bestChestDiff = -1;
                        string peakApparelMeshName = "none";
                        Vector2 peakTipUv = Vector2.zero;
                        Color32[] restPx = restTex.GetPixels32();
                        Color32[] bestPeakPx = restTex.GetPixels32();

                        if (RaceChestCatalog.TryResolveProfile(p, out RaceChestProfile cp))
                        {
                            ResolvedPawnPhysicsMultipliers mults = settings.ResolveMultipliersForPawn(p);
                            Matrix4x4 bm = Matrix4x4.TRS(p.DrawPos, Quaternion.identity, Vector3.one);
                            // Integrate viscoelastic spring to peak upward/forward bounce before rendering
                            for (int step = 0; step < 12; step++)
                            {
                                float ph = step * 0.35f;
                                Vector3 gPos = p.DrawPos + new Vector3(step * 0.045f, 0f, Mathf.Sin(ph) * 0.16f);
                                Vector2 animOff = new Vector2(Mathf.Sin(ph) * 0.05f, Mathf.Sin(ph * 1.8f) * 0.09f);
                                simRt.ChestSolver.StepOnMainThread(p, in cp, gPos, bm, motionRot, 0.016f, settings, in mults, animOff, Mathf.Sin(ph) * 9f, 1f - Mathf.Sin(ph) * 0.06f);
                            }

                            MihoBreastPose peakPose = simRt.ChestSolver.CurrentPose;
                            simRt.ForceChestPoseForCurrentFrame(in peakPose);
                            RenderCrossFitPawnToTex(p, motionRot, rt, peakTex, animate: false);
                            bestPeakPx = peakTex.GetPixels32();
                            bestChestDiff = CountPixelDiff(restPx, bestPeakPx, Cell, Cell, 8);
                            peakTipUv = simRt.ChestSolver.CurrentPose.RightTipUV;

                            PawnEarTailRuntime.FacingLayoutCache flEast = simRt.FacingLayouts[(motionRot.AsInt & 3) | 4];
                            if (flEast != null && flEast.Valid)
                            {
                                for (int qi = 0; qi < flEast.SlotCount; qi++)
                                {
                                    if (flEast.Slots[qi].Node is PawnRenderNode_Apparel && flEast.Slots[qi].ChestRing != null)
                                    {
                                        var cr = flEast.Slots[qi].ChestRing;
                                        peakApparelMeshName = cr.Slots[cr.ActiveSlot]?.name ?? "null";
                                    }
                                }
                            }
                        }

                        // 3. Test disabling Bodyphysics -> verify lossless restore back to HACF_Quad_*!
                        settings.enableMihoBreastPhysics = false;
                        HarmonyPatch_EarTailRenderTree.ClearNoOpCache();
                        RenderCrossFitPawnToTex(p, motionRot, rt, restoredTex, animate: false);
                        string restoredApparelMeshName = "none";
                        var reqsOff = drawReqField?.GetValue(p.Drawer.renderer.renderTree) as List<PawnGraphicDrawRequest>;
                        if (reqsOff != null)
                        {
                            foreach (var rq in reqsOff)
                            {
                                if (rq.node is PawnRenderNode_Apparel)
                                {
                                    restoredApparelMeshName = rq.mesh?.name ?? "null";
                                }
                            }
                        }
                        int restoreDriftPx = CountPixelDiff(restPx, restoredTex.GetPixels32(), Cell, Cell, 12);
                        settings.enableMihoBreastPhysics = true;
                        HarmonyPatch_EarTailRenderTree.ClearNoOpCache();

                        ReportLine($"MOTION_AND_RESTORE[{label}] peakDiffPx={bestChestDiff} peakTipUV=({peakTipUv.x:F5},{peakTipUv.y:F5}) peakMesh={peakApparelMeshName} restoredMesh={restoredApparelMeshName} restoreDriftPx={restoreDriftPx}");

                        // Compose motion row: [Col 0: Rest | Col 1: Peak Bounce | Col 2: Amplified Diff Overlay]
                        Color32[] diffVis = new Color32[Cell * Cell];
                        for (int k = 0; k < restPx.Length; k++)
                        {
                            Color32 a = restPx[k];
                            Color32 b = bestPeakPx[k];
                            int dr = Math.Abs(a.r - b.r);
                            int dg = Math.Abs(a.g - b.g);
                            int db = Math.Abs(a.b - b.b);
                            int dm = Math.Max(dr, Math.Max(dg, db));
                            if (dm > 8)
                            {
                                byte boost = (byte)Math.Min(255, 90 + dm * 4);
                                diffVis[k] = new Color32(boost, (byte)(boost * 3 / 4), 30, 255);
                            }
                            else
                            {
                                diffVis[k] = new Color32((byte)(a.r / 3), (byte)(a.g / 3), (byte)(a.b / 3), 255);
                            }
                        }
                        motionSheet.SetPixels32(0, yBase, Cell, Cell, restPx);
                        motionSheet.SetPixels32(Cell, yBase, Cell, Cell, bestPeakPx);
                        motionSheet.SetPixels32(Cell * 2, yBase, Cell, Cell, diffVis);
                    }

                    sheet4Dir.Apply(false, false);
                    motionSheet.Apply(false, false);
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(outDir, "02_crossfit_4dir_sheet.png"), sheet4Dir.EncodeToPNG());
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(outDir, "03_crossfit_physics_motion_diff.png"), motionSheet.EncodeToPNG());

                    UnityEngine.Object.Destroy(rt);
                    UnityEngine.Object.Destroy(cellTex);
                    UnityEngine.Object.Destroy(restTex);
                    UnityEngine.Object.Destroy(peakTex);
                    UnityEngine.Object.Destroy(restoredTex);
                    UnityEngine.Object.Destroy(sheet4Dir);
                    UnityEngine.Object.Destroy(motionSheet);

                    settings.enableMihoBreastPhysics = origChest;
                    settings.mihoApparelTransmission = origTrans;

                    int errCount = 0;
                    LogMessage[] logSnapshot = Log.Messages.ToArray();
                    for (int li = 0; li < logSnapshot.Length; li++)
                    {
                        LogMessage msg = logSnapshot[li];
                        if (msg != null && msg.type == LogMessageType.Error)
                        {
                            errCount++;
                            ReportLine("LOG_ERROR: " + msg.text);
                        }
                    }
                    ReportLine($"RUNTIME_ERROR_AUDIT count={errCount}");

                    // Open UniversalApparelCrossFit Mod Settings window briefly for live UI screenshot!
                    if (Find.WindowStack != null)
                    {
                        Find.WindowStack.TryRemove(typeof(EditWindow_Log), doCloseSound: false);
                    }
                    Mod crossFitMod = LoadedModManager.ModHandles?.FirstOrDefault(m => (m.GetType().FullName == "ApparelFitBabel.CrossFitMod" || m.GetType().FullName == "UniversalApparelCrossFit.CrossFitMod"));
                    if (crossFitMod != null && Find.WindowStack != null)
                    {
                        var dialogModSettings = new Dialog_ModSettings(crossFitMod);
                        Find.WindowStack.Add(dialogModSettings);
                    }
                    cfPostModalFrames = 0;
                    System.IO.File.WriteAllText(repPath, ReportBuf.ToString());
                }
            }
            catch (Exception ex)
            {
                finished = true;
                ReportLine($"CROSSFIT_LIVE_ERROR: {ex}");
                System.IO.File.WriteAllText(repPath, ReportBuf.ToString());
                Root.Shutdown();
            }
        }

        private static void RenderCrossFitPawnToTex(Pawn p, Rot4 rot, RenderTexture rt, Texture2D dst, bool animate)
        {
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            GL.Clear(true, true, new Color(0.14f, 0.16f, 0.19f, 1f));
            RenderTexture.active = prev;

            Dialog_BodyPhysicsCalibrator.ActiveLivePreviewPawn = p;
            Dialog_BodyPhysicsCalibrator.ActiveLivePreviewAnimate = animate;
            try
            {
                Find.PawnCacheRenderer.RenderPawn(p, rt, Vector3.zero, 1.15f, 0f, rot, renderHead: true, renderHeadgear: true, renderClothes: true, portrait: true);
            }
            finally
            {
                Dialog_BodyPhysicsCalibrator.ActiveLivePreviewPawn = null;
                Dialog_BodyPhysicsCalibrator.ActiveLivePreviewAnimate = false;
            }

            prev = RenderTexture.active;
            RenderTexture.active = rt;
            dst.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            dst.Apply(false, false);
            RenderTexture.active = prev;
        }

        private static int CountPixelDiff(Color32[] a, Color32[] b, int w, int h, int threshold)
        {
            int count = 0;
            int n = Math.Min(a.Length, b.Length);
            for (int i = 0; i < n; i++)
            {
                int dr = Math.Abs(a[i].r - b[i].r);
                int dg = Math.Abs(a[i].g - b[i].g);
                int db = Math.Abs(a[i].b - b[i].b);
                if (dr > threshold || dg > threshold || db > threshold)
                {
                    count++;
                }
            }
            return count;
        }

        private static void RenderPawnToTex(Pawn p, Rot4 rot, RenderTexture rt, Texture2D dst)
        {
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            GL.Clear(true, true, new Color(0.12f, 0.14f, 0.16f, 1f));
            RenderTexture.active = prev;

            Dialog_BodyPhysicsCalibrator.ActiveLivePreviewPawn = p;
            Dialog_BodyPhysicsCalibrator.ActiveLivePreviewAnimate = EarTailSwayMod.Settings.enableMihoBreastPhysics;
            try
            {
                Find.PawnCacheRenderer.RenderPawn(p, rt, Vector3.zero, 1.35f, 0f, rot, renderHead: true, renderHeadgear: false, renderClothes: false, portrait: true);
            }
            finally
            {
                Dialog_BodyPhysicsCalibrator.ActiveLivePreviewPawn = null;
                Dialog_BodyPhysicsCalibrator.ActiveLivePreviewAnimate = false;
            }

            prev = RenderTexture.active;
            RenderTexture.active = rt;
            dst.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            dst.Apply(false, false);
            RenderTexture.active = prev;
        }
    }
}
