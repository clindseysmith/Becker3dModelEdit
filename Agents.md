# AGENTS.md

This document describes architectural intent and design constraints for Becker3dModelEdit.

---

## Architectural Overview

The system consists of:

- WPF UI (Becker3dModelEdit project)
- Geometry/boolean engine (HoleCutter.Core project)

The UI layer:
- Collects file inputs
- Provides user options
- Displays warnings and status logs
- Calls AssemblyPipeline.Process(...)

All geometry logic lives in HoleCutter.Core.

---

## Boolean Engine

Boolean operations are performed using MeshLib.

- Difference is used for hole cutting.
- Union is used for sleeve attachment.
- geometry3Sharp is used for spatial queries (raycasting).

MeshLib requires:
- win-x64 target
- Self-contained publish
- Native library self-extraction enabled

Do not replace MeshLib with geometry3Sharp MeshBoolean — the version bundled in NuGet does not support selectable boolean operations.

---

## Surface Anchoring

Sleeve Z placement is determined by:

- Casting a ray downward from above the mesh.
- Intersecting with the top surface at the profile center.
- Starting the sleeve at that exact Z.

This avoids lip height issues.

---

## DXF Handling

- Only a single closed outer loop is supported.
- LWPOLYLINE and POLYLINE are supported.
- Outer loop winding is normalized to CCW.
- Signed area is used to detect orientation.

Future enhancements may include:
- Multiple loops (holes)
- Bulge arc support in polylines
- Unit detection/scaling

---

## Design Constraints

- Must run offline.
- Must not require admin rights.
- Must support small files (<= 1MB typical).
- Performance is not critical (few operations per day per user).
- Deterministic, predictable geometry is preferred over aggressive optimization.

---

## Future Extension Ideas

- Adjustable sleeve height and wall thickness in UI
- Adjustable clearance parameter
- Visualization preview
- STL repair / manifold validation
- Automatic unit detection
- Export combined assembly preview

---

## Important Notes for Contributors

- Always preserve winding normalization.
- Do not assume global Z = top surface; always probe locally.
- Avoid coplanar boolean joins; use small overlap if needed.
- Keep publish configuration compatible with MeshLib native dependencies.

---

End of document.
