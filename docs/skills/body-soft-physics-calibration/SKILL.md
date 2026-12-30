---
name: body-soft-physics-calibration
description: Manual visual UV calibration workflow for RimWorld Body Soft Physics (sideria.bodyphysics). Use whenever calibrating chest soft-physics envelopes, Sized Apparel (SA0) multi-cup tiers, or appendage rigs (ears, tails, wings, ahoge) for RimWorld races, writing BodyPhysicsPatchDef or AppendagePhysicsPatchDef XML patches, rendering static UV calibration sheets, fixing clipping or envelope alignment issues, or exporting unified showcase GIFs.
---

# Body Soft Physics Calibration

Standard manual visual UV calibration workflow for RimWorld Body Soft Physics (`sideria.bodyphysics`), covering normal races, Sized Apparel (SA0) multi-cup tiers, and appendage rigs.

## When to Use

- Adding soft-physics support for a new RimWorld race, bodyType, or xenotype
- Calibrating Sized Apparel (SA0) multi-cup chest envelopes (S/M/L tiers across 3 views)
- Calibrating appendage rigs (ears, tails, wings, antennae, ahoge) via `AppendagePhysicsPatchDef`
- Fixing visual clipping, unenclosed edges, detached side tips, or amplitude issues
- Rendering static UV calibration sheets and exporting unified HD showcase GIFs

## Core Principles

- **No Auto-Extraction**: Never write or run scripts that auto-extract bounding boxes or contours from textures directly into XML or C#. Automated bounds fail on clothing folds, shadows, baked tails, and chest-wall anchors. Always inspect static UV calibration sheets visually and enter verified coordinates manually.
- **100% XML Parameters**: Store all race, bodyType, SA0 cup-tier, and appendage parameters in `Defs/BodyPhysicsPatchDefs/*.xml`. Never hardcode race or envelope numbers in C#.
- **Unified Body UV Pipeline**: Normal races and SA0 share the exact same Body UV space (`u=0..1` left-to-right, `v=0..1` bottom-to-top) and single HD GIF exporter (`_calib_tools/build_gifs.py`).
- **Multi-Session File Isolation**: Check `git status` before editing. Put new races in dedicated per-race XML files instead of editing files actively touched by another session.

## UV Space and Overlay Semantics

All coordinates live in normalized Body UV space (`u` left-to-right `0.0` to `1.0`, center `0.500`; `v` bottom-to-top `0.0` to `1.0`, opposite of image pixel `y`, so `v = 1.0 - y / height`).

For SA0 standalone breast layers with skeleton offsets `(offset_x, offset_y, offset_z)` and race `drawSize`, convert texture UV into Body UV with `world_body = 1.5 * drawSize`:

```text
body_u = raw_u + offset_x / (1.5 * drawSize)
body_v = raw_v + offset_z / (1.5 * drawSize)
```

### Chest Envelope Fields (`ChestEnvelopeXml`)

- **South view (front)**: `southVBot` (underbust lower bound), `southVCenter` (chest mass peak), `southVTop` (upper clavicle transition), `southUOuter` (left outer edge; right side mirrors automatically around `0.5` as `1 - southUOuter`), `southUCenter` (single-side horizontal center), `southUInner` (center cleavage bound, typically `0.496` to `0.500`), and pivot `(pivotSouthU, pivotSouthV)`.
- **East view (side)**: `sideWallU` (chest-wall anchor inside torso so the chest never detaches), `sideTipU` (frontmost silhouette tip with margin so the right/front edge is never clipped), `sideVBot` and `sideVTop` (vertical bounds), `sideUnderbustDrop` (underbust sag room), `sideBellyPush` (lower transition), and pivot `(pivotSideU, pivotSideV)`.

### Appendage Rig Fields (`AppendagePhysicsPatchDef`)

- **Per-view root and tip**: Define `southRootU/V` to `southTipU/V`, `northRootU/V` to `northTipU/V`, and `sideRootU/V` to `sideTipU/V` (disable unused views via `*Enabled`). Keep `Root` anchored strictly at the body attachment point and point `Tip` along the appendage axis.
- **Motion tuning**: Set `slot` (`Ear`, `Tail`, `Wing`, `Antenna`, `Ahoge`), `isDualSymmetric` (`true` for paired ears/wings on South/North), `maxRootDeg`, and `maxTipDeg`.

## Calibration Steps

1. **Inspect repo state and race metadata**

   Run `git status` to avoid colliding with concurrent sessions. Confirm target `raceDefNames`, `allowedBodyTypes` (exclude `Child`, `Baby`, `Ghoul` where applicable), texture paths, HAR `drawSize`, and SA0 skeleton offsets.

2. **Render static UV calibration sheets**

   Generate static calibration sheets overlaid with a `0.02` UV grid, current envelope contours, and pivot markers.

   - Normal races: render naked and representative apparel across South, East, and North views.
   - SA0 races: render at least 3 distinct cup tiers (such as C2, C4, C6) across South, East, and North views (minimum 3 cup sets x 3 views).

3. **Visually read and adjust coordinates**

   Inspect the rendered sheet directly (zoom in on problem areas when edges are tight).

   - Verify `southUOuter` and its mirrored right edge (`1 - southUOuter`) fully enclose both outer curves without catching arms.
   - Verify `sideWallU` sits cleanly inside the chest wall and `sideTipU` clears the frontmost contour tip.
   - Verify `southVBot` and `sideVBot` sit just below the underbust crease without pulling the waist.
   - Place `(pivotSouthU, pivotSouthV)` and `(pivotSideU, pivotSideV)` near the upper-inner chest anchor for natural pendulum motion.

4. **Write XML patch definitions**

   Save new normal races into a dedicated file under `Defs/BodyPhysicsPatchDefs/<RaceName>.xml` and SA0 multi-cup entries into `Defs/BodyPhysicsPatchDefs/SizedApparelRaces.xml`. Use `priority` `-20` for built-in patches so third-party community patches (default `0`) override cleanly. For SA0, split into 3 tiers: S (`0..2`), M (`3..4`), and L (`5..99`).

   ```xml
   <BodySoftPhysics.BodyPhysicsPatchDef>
     <defName>BodyPhysics_Normal_Example_Female</defName>
     <priority>-20</priority>
     <raceDefNames><li>Example_Race</li></raceDefNames>
     <allowedBodyTypes><li>Female</li></allowedBodyTypes>
     <excludeBodyTypeContains><li>Child</li><li>Baby</li><li>Ghoul</li></excludeBodyTypeContains>
     <amplitudeScale>0.90</amplitudeScale>
     <dampingZeta>0.28</dampingZeta>
     <presetBand>ExampleFull</presetBand>
     <chestEnvelope>
       <southVBot>0.416</southVBot>
       <southVCenter>0.480</southVCenter>
       <southVTop>0.548</southVTop>
       <southUOuter>0.368</southUOuter>
       <southUCenter>0.433</southUCenter>
       <southUInner>0.498</southUInner>
       <sideWallU>0.496</sideWallU>
       <sideTipU>0.685</sideTipU>
       <sideVBot>0.414</sideVBot>
       <sideUnderbustDrop>0.012</sideUnderbustDrop>
       <sideVTop>0.552</sideVTop>
       <sideBellyPush>0.042</sideBellyPush>
       <pivotSouthU>0.454</pivotSouthU>
       <pivotSouthV>0.518</pivotSouthV>
       <pivotSideU>0.518</pivotSideU>
       <pivotSideV>0.520</pivotSideV>
     </chestEnvelope>
   </BodySoftPhysics.BodyPhysicsPatchDef>
   ```

5. **Re-render and verify static sheets**

   Re-render the static sheet from the saved XML and visually confirm every cup tier and view has zero edge clipping, symmetric coverage, and clean pivots before moving to animation.

6. **Sync to local Mods folder and export HD GIFs**

   Copy updated XML files to the local RimWorld `Mods\Bodyphysics` directory. Export showcase GIFs exclusively through `_calib_tools/build_gifs.py` at full HD resolution, then visually inspect the output GIF for tearing, clipping, or missing labels. Treat Workshop cover compression (16:9, <= 1 MB) strictly as post-processing.

## Gotchas

- **Inverted V axis**: Image coordinates increase downward, while Body UV `v` increases upward. Always convert `v = 1 - y / H`.
- **Asymmetric or wide sprites on South view**: Because the right edge is mirrored from `southUOuter` (`1 - southUOuter`), a tight `southUOuter` clips the right contour on wide cup tiers (e.g. C6). Expand `southUOuter` leftward so both sides clear cleanly.
- **Uncommitted concurrent work**: Never run `git add -A` in a multi-session workspace; stage only the files you intentionally created or modified.
- **Workshop publishing gate**: Never run `WorkshopUpdater.exe` or push to Steam Workshop without explicit user confirmation.
