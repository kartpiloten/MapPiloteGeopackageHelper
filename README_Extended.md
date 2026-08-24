# MapPiloteGeopackageHelper — Extended Notes

This document holds deeper technical background that is useful for understanding implementation
details of the library, but is too in-the-weeds for the main [README.md](README.md).

## GeoPackage version identification (SQLite header fields)

The GeoPackage spec (based on SQLite) uses two low-level SQLite header fields to self-identify the
file format:

- **`application_id`** (4-byte header field) — a fixed magic number, `0x47504B47` = ASCII `"GPKG"`.
  This says "this is a GeoPackage file" (version-agnostic, ≥1.2). This library sets this correctly
  on every file it creates.
- **`user_version`** (4-byte header field, general-purpose in SQLite, repurposed by GeoPackage) —
  encodes *which* GeoPackage version wrote the file, as an integer `MMmmpp`:
  - `10200` → GeoPackage 1.2.x
  - `10300` → GeoPackage 1.3.x
  - `10400` → GeoPackage 1.4.x

Both are plain SQLite pragmas that get written into the 100-byte SQLite database header
(bytes 60–63 for `application_id`, bytes 96–99 for `user_version`) — no schema/table involved, so
setting them is a one-line fix (`PRAGMA application_id = ...` / `PRAGMA user_version = ...`).

Tools like QGIS/GDAL/ArcGIS mostly only check `application_id` to decide "treat this as
GeoPackage," so leaving `user_version` at `0` mostly goes unnoticed in practice. But it's an
explicit **Requirement** in the OGC GeoPackage spec, so strict validators (OGC CITE test suite,
`ogr_validate`, etc.) will report a compliance failure if it's not set.

Since this library's tables use only core/base GeoPackage features (no extensions), targeting
**1.3.0 → `10300`** is a reasonable, conservative value, and is what `CMPGeopackageUtils` sets via
`GEOPACKAGE_USER_VERSION` when creating new GeoPackage files.

> **Note:** This only affects newly created files. Existing `.gpkg` files produced by earlier
> versions of this library will still have `user_version = 0` unless recreated.



## GeoPackage extension/metadata tables
Only the three mandatory tables are created: gpkg_spatial_ref_sys, gpkg_contents, gpkg_geometry_columns. 
No gpkg_extensions, gpkg_metadata, or gpkg_ogr_contents tables 
— that's fine since the library only targets vector "features" (not tiles/extensions), consistent with its stated scope.

## WAL / journaling
PRAGMA journal_mode = WAL is opt-in via the walMode parameter and correctly verified in tests (TestWalFunctionality.cs, TestWalModeSupport.cs). 
No issues found there — this is consistent with GeoPackage informative guidance (WAL journal mode is explicitly allowed by the spec, 
unlike some older readers which historically had trouble with WAL files, but that's a client compatibility concern, not something this library controls).