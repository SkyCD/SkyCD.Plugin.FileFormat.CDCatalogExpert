[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.FileFormat.CDCatalogExpert?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.FileFormat.CDCatalogExpert?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.CDCatalogExpert/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.FileFormat.CDCatalogExpert/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.CDCatalogExpert/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.FileFormat.CDCatalogExpert/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.CDCatalogExpert/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# CD Catalog Expert

This plugin lets SkyCD open and save catalogs made by [CD Catalog Expert](https://www.zero2000.com/cd-catalog-expert/),
a program that keeps a list of what is on your discs, folders and drives. Those catalog files use
the `.zdc` extension. With the plugin installed, SkyCD shows the groups, discs and file lists the
catalog holds, and you can browse and search them like any other catalog. Saving back to `.zdc`
works too, so you can change the list in SkyCD and hand the same file to CD Catalog Expert again.

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "CD Catalog Expert" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

### Manual installation

1. Download the latest `SkyCD.Plugin.FileFormat.CDCatalogExpert.<version>.nupkg` from the
   [releases page](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.CDCatalogExpert/releases).
2. A `.nupkg` file is a ZIP archive: extract it and copy the files from `lib/net10.0/` (the plugin
   assembly, its `.deps.json`, and the two support libraries beside them) into a new folder under
   your SkyCD plugin folder (set under **Options → Plugins → Plugin folder**). The package carries
   no copy of the SkyCD SDK assembly, because SkyCD provides that one itself.
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

The same package is published to the SkyCD GitHub Packages feed, and the marketplace feed lists
every released version, so the marketplace route is the simplest one.

## Opening a catalog

Choose **File → Open…** (`Ctrl+O`), set the file type list to **CD Catalog Expert 9.x Catalog**
(`.zdc`) or **All supported files**, and pick a catalog file, for example `discs.zdc`. SkyCD loads
it as a catalog. The plugin adds no settings page and no window of its own.

## Saving a catalog

Choose **File → Save** (`Ctrl+S`) to write the file you opened. **File → Save As…** (`F12`) writes a
new file: pick **CD Catalog Expert 9.x Catalog** in the file type list. When the catalog holds
something the format cannot carry, SkyCD lists it and asks you to confirm before writing.

## What this plugin supports

Imported from a CD Catalog Expert catalog:

- **Groups**: each group becomes a folder, and groups can hold other groups.
- **Discs**: each recorded disc becomes a top level entry named after the disc, for example
  `Movies 2024`.
- **Folders and files** on those discs, in the order the catalog lists them, with the sizes it
  recorded.
- **Disc details**: description, keywords, volume label, filesystem, media type, volume serial,
  capacity, free space, created and modified dates, the original path recorded for the disc, its
  storage location, index code, barcode, rating, and the cover image stored with the disc. SkyCD
  shows these as extra rows on **Properties** (`Alt+Enter`), named after the stored value, for
  example `Zdc volume label` and `Zdc keywords`.
- **File and folder details**: size, created and modified dates, an additional timestamp, the
  [Windows](https://www.microsoft.com/en-us/windows) attribute flags, description and keywords.

Saved back to a catalog:

- The group and folder structure, the discs, and the folders and files under each disc.
- Every disc detail and file detail listed above, plus the cover image.

## Not supported

- **Encrypted catalogs**: a catalog saved with protection cannot be imported, and the plugin refuses
  to write one.
- **Other catalog layouts**: only the layout CD Catalog Expert 9.x produces is read. A `.zdc` file
  built differently is refused instead of imported.
- **Large catalogs**: a catalog file over 256 MiB is refused, and so is one piece of it stored over
  64 MiB, or over 128 MiB once decompressed.
- **Files outside a disc**: this format keeps every file inside a disc, so SkyCD refuses to save a
  file that sits at the top of the catalog.
- **Details you add in SkyCD**: statuses and properties of your own have no place in this format and
  are not written back.
- **Characters the catalog cannot hold**: a name or note with a character outside the
  Windows-1252 character set stops the save instead of being replaced with a substitute.
- **Damaged catalogs**: a truncated file, a failed checksum or a missing part stops the whole import
  with a message naming the problem. SkyCD does not show a half imported catalog.

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.CDCatalogExpert/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK, at the version pinned in `global.json`. The plugin and
  its tests build from the published `SkyCD.SDK` and `SkyCD.Testing` packages, so no SkyCD checkout
  is needed. Restore needs access to the SkyCD GitHub Packages feed configured in `NuGet.Config`.
- Build and test. The repository has no solution file, so build the projects directly:

      dotnet build src/SkyCD.Plugin.FileFormat.CDCatalogExpert/SkyCD.Plugin.FileFormat.CDCatalogExpert.csproj -c Release
      dotnet test tests/SkyCD.Plugin.FileFormat.CDCatalogExpert.Tests/SkyCD.Plugin.FileFormat.CDCatalogExpert.Tests.csproj -c Release

  The tests build their own sample catalogs and keep a set of checked-in `.zdc` files, so running
  them needs no CD Catalog Expert installation.

Licensed under [MIT](LICENSE). Bundled dependencies keep their own licenses.