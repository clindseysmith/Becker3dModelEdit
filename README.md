# Becker3dModelEdit

Becker3dModelEdit is a Windows desktop application that modifies STL models using a 2D DXF profile.

It performs two coordinated operations:

1. Cuts a through-hole in a "top" STL model using the DXF shape.
2. Creates a hollow sleeve on a "bottom" STL model that mates with the hole.

The sleeve:
- Uses the DXF outer profile as its outer wall.
- Has a configurable wall thickness (currently 1mm).
- Extends upward from the actual top surface of the bottom model (not just global max Z).
- Is boolean-unioned to the bottom model.
- Includes clearance so the top part fits over it.

---

## Features

- Supports arbitrary closed DXF profiles (not just circles)
- DXF winding normalization (CCW enforced)
- True boolean subtraction (MeshLib-backed)
- Surface probing via downward raycast to anchor sleeve correctly
- XY bounds validation with warnings
- Single-file, self-contained publish (win-x64)
- No admin rights required
- Offline operation

---

## Requirements

- Windows 11
- .NET 6 (for development)
- x64 build configuration

---

## Publishing

To produce a portable single executable:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:IncludeAllContentForSelfExtract=true
