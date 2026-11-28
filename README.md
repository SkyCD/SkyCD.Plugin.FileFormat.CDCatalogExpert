# CD Catalog Expert plugin for SkyCD

Open and save CD Catalog Expert 9.x catalogs (.zdc).

[Visit the CD Catalog Expert project](https://www.zero2000.com/cd-catalog-expert/features.html).

## Install and use

Open the plugin marketplace in SkyCD 3 Options, search for **CD Catalog Expert**, and install the plugin. Select the catalog or report you want to import in SkyCD. Use the original application to export a report if your catalog version needs one.

## Run the tests

With the .NET 10 SDK and read access to the SkyCD GitHub Packages NuGet source, run:

    dotnet test tests/SkyCD.Plugin.FileFormat.CDCatalogExpert.Tests/SkyCD.Plugin.FileFormat.CDCatalogExpert.Tests.csproj -c Release

## License

[MIT](LICENSE). The [original SkyCD notice](NOTICE-SkyCD-BSD-2-Clause.txt) applies to code extracted from SkyCD. Bundled dependencies retain their own licenses.
