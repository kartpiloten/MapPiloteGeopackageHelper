using MapPiloteGeopackageHelper;
using Microsoft.Data.Sqlite;

namespace TestMapPiloteGeoPackageHandler;

/// <summary>
/// Tests for the SQLite header fields that identify a file as a GeoPackage
/// (application_id and user_version), per the GeoPackage spec Requirement 2.
/// Output files are saved to TestResults/GeoPackages folder for inspection in QGIS.
/// </summary>
[TestClass]
public class TestGeoPackageIdentification
{
    /// <summary>
    /// 0x47504B47 ("GPKG" in ASCII), decimal representation used by the library.
    /// </summary>
    private const int ExpectedApplicationId = 1196444487;

    /// <summary>
    /// GeoPackage 1.3.0 encoded as major*10000 + minor*100 + patch.
    /// </summary>
    private const int ExpectedUserVersion = 10300;

    [TestMethod]
    public void CreateGeoPackage_ShouldSetApplicationIdAndUserVersion()
    {
        string gpkg = TestOutputHelper.GetTestOutputPath();

        CMPGeopackageCreateHelper.CreateGeoPackage(gpkg, srid: 3006);

        Assert.IsTrue(File.Exists(gpkg), "GeoPackage file should be created");

        using SqliteConnection connection = new($"Data Source={gpkg}");
        connection.Open();

        using (SqliteCommand appIdCommand = new("PRAGMA application_id", connection))
        {
            long applicationId = Convert.ToInt64(appIdCommand.ExecuteScalar());
            Assert.AreEqual(ExpectedApplicationId, applicationId,
                "application_id should be 0x47504B47 (\"GPKG\") to identify the file as a GeoPackage.");
        }

        using (SqliteCommand userVersionCommand = new("PRAGMA user_version", connection))
        {
            long userVersion = Convert.ToInt64(userVersionCommand.ExecuteScalar());
            Assert.AreEqual(ExpectedUserVersion, userVersion,
                "user_version should encode GeoPackage version 1.3.0 as 10300.");
        }

        TestOutputHelper.LogOutputLocation(gpkg);
    }

    [TestMethod]
    public void CreateGeoPackage_WithWalMode_ShouldStillSetApplicationIdAndUserVersion()
    {
        // Ensure the identification pragmas are set regardless of the walMode flag,
        // since PRAGMA application_id/user_version and PRAGMA journal_mode are independent.
        string gpkg = TestOutputHelper.GetTestOutputPath();

        CMPGeopackageCreateHelper.CreateGeoPackage(gpkg, srid: 3006, walMode: true);

        using SqliteConnection connection = new($"Data Source={gpkg}");
        connection.Open();

        using SqliteCommand appIdCommand = new("PRAGMA application_id", connection);
        long applicationId = Convert.ToInt64(appIdCommand.ExecuteScalar());
        Assert.AreEqual(ExpectedApplicationId, applicationId);

        using SqliteCommand userVersionCommand = new("PRAGMA user_version", connection);
        long userVersion = Convert.ToInt64(userVersionCommand.ExecuteScalar());
        Assert.AreEqual(ExpectedUserVersion, userVersion);

        TestOutputHelper.LogOutputLocation(gpkg);
    }
}
