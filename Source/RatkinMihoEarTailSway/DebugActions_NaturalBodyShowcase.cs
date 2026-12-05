using System;
using System.Collections.Generic;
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

        public static void StopAndLog()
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

            Log.Message(
                $"[NaturalBodyPhysics] PERF_REPORT wall={wallSec:F2}s frames={totalFrames} drawFrames={drawFrames} fps={fps:F1} tps={tps:F1} gc0={gc0} " +
                $"modMsTotal={totalModMs:F2} modMsPerFrame={modMsPerFrame:F4} modUsPerCall={modUsPerCall:F2} maxCallUs={maxCallUs:F1} " +
                $"modAllocKB={DrawPrefixAllocBytes / 1024.0:F2} modAllocBPerFrame={allocBytesPerFrame:F1} modAllocBPerCall={allocBytesPerCall:F1} threadAllocKB={totalThreadAlloc / 1024.0:F1} " +
                $"calls={PawnDrawCalls} activePasses={ActivePawnPasses} appDeforms={AppendageDeformCalls} chestDeforms={ChestDeformCalls} " +
                $"gpuUploads={GpuUploadCalls} staticReuses={StaticMeshReuses} classifyCalls={ClassifyCalls} classifyHits={ClassifyCacheHits}");
        }
    }
}
