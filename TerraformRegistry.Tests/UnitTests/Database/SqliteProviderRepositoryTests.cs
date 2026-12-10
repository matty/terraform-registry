using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using TerraformRegistry.Migrations;
using TerraformRegistry.Models;
using TerraformRegistry.Services;

namespace TerraformRegistry.Tests.UnitTests.Database;

public class SqliteProviderRepositoryTests
{
    [Fact]
    public async Task CreateProviderAsyncPersistsProviderAndReturnsCreatedRecord()
    {
        using var fixture = await SqliteProviderRepositoryFixture.CreateAsync();
        var repository = fixture.Repository;

        var provider = await repository.CreateProviderAsync(new TerraformProvider
        {
            Namespace = "acme",
            Type = "example",
            DisplayName = "Example",
            Description = "Example provider",
            CreatedBy = "user-1",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });

        var loaded = await repository.GetProviderAsync("acme", "example");

        Assert.Equal(provider.Id, loaded?.Id);
        Assert.Equal("acme", loaded?.Namespace);
        Assert.Equal("example", loaded?.Type);
        Assert.Equal("Example provider", loaded?.Description);
    }

    [Fact]
    public async Task CountProvidersAsyncReturnsFilteredActiveProviderCount()
    {
        using var fixture = await SqliteProviderRepositoryFixture.CreateAsync();
        var repository = fixture.Repository;

        await repository.CreateProviderAsync(NewProvider("acme", "example"));
        await repository.CreateProviderAsync(NewProvider("acme", "ignored"));
        await repository.CreateProviderAsync(NewProvider("other", "example"));
        Assert.True(await repository.DeleteProviderAsync("acme", "ignored"));

        var total = await repository.CountProvidersAsync(new ProviderListQuery { Q = "acme" });

        Assert.Equal(1, total);
    }

    [Fact]
    public async Task ListAndCountProvidersAsyncFilterByExactNamespace()
    {
        using var fixture = await SqliteProviderRepositoryFixture.CreateAsync();
        var repository = fixture.Repository;
        await repository.CreateProviderAsync(NewProvider("acme", "alpha"));
        await repository.CreateProviderAsync(NewProvider("acme", "beta"));
        await repository.CreateProviderAsync(NewProvider("acme-labs", "gamma"));

        var query = new ProviderListQuery { Namespace = "acme", Limit = 10 };
        var providers = await repository.ListProvidersAsync(query);

        Assert.Equal(["alpha", "beta"], providers.Select(p => p.Type));
        Assert.Equal(2, await repository.CountProvidersAsync(query));
    }

    [Fact]
    public async Task ListProvidersAsyncReportsLatestSemVerAndActiveVersionCount()
    {
        using var fixture = await SqliteProviderRepositoryFixture.CreateAsync();
        var repository = fixture.Repository;
        var provider = await repository.CreateProviderAsync(NewProvider("acme", "example"));
        await repository.CreateProviderAsync(NewProvider("acme", "unreleased"));
        await repository.CreateProviderVersionAsync(provider.Id, "1.9.0", ["5.0"], "ABC123");
        await repository.CreateProviderVersionAsync(provider.Id, "1.10.0", ["5.0"], "ABC123");
        await repository.CreateProviderVersionAsync(provider.Id, "2.0.0", ["5.0"], "ABC123");
        Assert.True(await repository.DeleteProviderVersionAsync("acme", "example", "2.0.0"));

        var providers = await repository.ListProvidersAsync(new ProviderListQuery { Limit = 10 });

        var example = Assert.Single(providers, p => p.Type == "example");
        Assert.Equal("1.10.0", example.LatestVersion);
        Assert.Equal(2, example.VersionCount);
        Assert.NotNull(example.LastPublishedAt);

        var unreleased = Assert.Single(providers, p => p.Type == "unreleased");
        Assert.Null(unreleased.LatestVersion);
        Assert.Equal(0, unreleased.VersionCount);
        Assert.Null(unreleased.LastPublishedAt);
    }

    [Fact]
    public async Task ListProvidersAsyncSortsByVersionCountAcrossPages()
    {
        using var fixture = await SqliteProviderRepositoryFixture.CreateAsync();
        var repository = fixture.Repository;
        await fixture.SeedProviderWithVersionsAsync("acme", "one", "1.0.0");
        await fixture.SeedProviderWithVersionsAsync("acme", "three", "1.0.0", "1.1.0", "1.2.0");
        await fixture.SeedProviderWithVersionsAsync("acme", "two", "1.0.0", "1.1.0");

        var firstPage = await repository.ListProvidersAsync(new ProviderListQuery { Sort = "versions", Order = "desc", Offset = 0, Limit = 2 });
        var secondPage = await repository.ListProvidersAsync(new ProviderListQuery { Sort = "versions", Order = "desc", Offset = 2, Limit = 2 });

        Assert.Equal(["three", "two"], firstPage.Select(p => p.Type));
        Assert.Equal(["one"], secondPage.Select(p => p.Type));
    }

    [Fact]
    public async Task ListProvidersAsyncSortsByMostRecentPublishFallingBackToCreation()
    {
        using var fixture = await SqliteProviderRepositoryFixture.CreateAsync();
        var repository = fixture.Repository;
        await fixture.SeedProviderWithVersionsAsync("acme", "old", "1.0.0");
        await fixture.SeedProviderWithVersionsAsync("acme", "recent", "1.0.0");
        await repository.CreateProviderAsync(new TerraformProvider
        {
            Namespace = "acme",
            Type = "unreleased",
            CreatedAt = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc)
        });
        await fixture.SetVersionPublishedAtAsync("acme", "old", "1.0.0", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        await fixture.SetVersionPublishedAtAsync("acme", "recent", "1.0.0", new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc));

        var providers = await repository.ListProvidersAsync(new ProviderListQuery { Sort = "published", Order = "desc", Limit = 10 });

        Assert.Equal(["recent", "unreleased", "old"], providers.Select(p => p.Type));
    }

    [Fact]
    public async Task ListProvidersAsyncIgnoresUnknownSortAndKeepsCoordinateOrder()
    {
        using var fixture = await SqliteProviderRepositoryFixture.CreateAsync();
        var repository = fixture.Repository;
        await repository.CreateProviderAsync(NewProvider("zeta", "alpha"));
        await repository.CreateProviderAsync(NewProvider("acme", "zulu"));
        await repository.CreateProviderAsync(NewProvider("acme", "bravo"));

        var providers = await repository.ListProvidersAsync(new ProviderListQuery { Sort = "type; DROP TABLE providers", Limit = 10 });

        Assert.Equal(["acme/bravo", "acme/zulu", "zeta/alpha"], providers.Select(p => $"{p.Namespace}/{p.Type}"));
    }

    [Fact]
    public async Task ListProviderNamespacesAsyncReturnsDistinctActiveNamespacesInOrder()
    {
        using var fixture = await SqliteProviderRepositoryFixture.CreateAsync();
        var repository = fixture.Repository;
        await repository.CreateProviderAsync(NewProvider("zeta", "one"));
        await repository.CreateProviderAsync(NewProvider("acme", "one"));
        await repository.CreateProviderAsync(NewProvider("acme", "two"));
        await repository.CreateProviderAsync(NewProvider("gone", "one"));
        Assert.True(await repository.DeleteProviderAsync("gone", "one"));

        var namespaces = await repository.ListProviderNamespacesAsync();

        Assert.Equal(["acme", "zeta"], namespaces);
    }

    [Fact]
    public async Task GetProviderVersionsAsyncReturnsPlatformsForActiveVersionsOnly()
    {
        using var fixture = await SqliteProviderRepositoryFixture.CreateAsync();
        var provider = await fixture.SeedProviderWithVersionAndPlatformAsync();
        await fixture.SeedDeletedVersionAsync(provider.Id);

        var versions = await fixture.Repository.GetProviderVersionsAsync(provider.Namespace, provider.Type);

        var version = Assert.Single(versions);
        Assert.Equal("1.0.0", version.Version);
        Assert.Equal(["5.0"], version.Protocols);
        var platform = Assert.Single(version.Platforms);
        Assert.Equal("linux", platform.Os);
        Assert.Equal("amd64", platform.Arch);
    }

    [Fact]
    public async Task GetProviderVersionsAsyncHidesVersionsAndPlatformsUntilArtifactsAreInstallable()
    {
        using var fixture = await SqliteProviderRepositoryFixture.CreateAsync();
        var provider = await fixture.SeedProviderWithVersionAndPlatformAsync();
        await fixture.SeedIncompleteVersionAsync(provider.Id, "1.1.0");
        await fixture.SeedVersionWithUnuploadedPlatformAsync(provider.Id, "1.2.0");
        await fixture.SeedUnuploadedPlatformAsync(provider.Id, "1.0.0");

        var versions = await fixture.Repository.GetProviderVersionsAsync(provider.Namespace, provider.Type);

        var version = Assert.Single(versions);
        Assert.Equal("1.0.0", version.Version);
        var platform = Assert.Single(version.Platforms);
        Assert.Equal("linux", platform.Os);
        Assert.Equal("amd64", platform.Arch);
    }

    [Fact]
    public async Task GetProviderArtifactStoragePathsAsyncReturnsVersionAndPlatformArtifacts()
    {
        using var fixture = await SqliteProviderRepositoryFixture.CreateAsync();
        await fixture.SeedProviderWithVersionAndPlatformAsync();

        var paths = await fixture.Repository.GetProviderArtifactStoragePathsAsync("acme", "example", "1.0.0", null, null);

        Assert.Equal(
            [
                "providers/acme/example/1.0.0/SHA256SUMS",
                "providers/acme/example/1.0.0/SHA256SUMS.sig",
                "providers/acme/example/1.0.0/linux_amd64.zip"
            ],
            paths.Order(StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public async Task ProviderGpgKeyIsReferencedByActiveVersionsAsyncIgnoresDeletedVersions()
    {
        using var fixture = await SqliteProviderRepositoryFixture.CreateAsync();
        var provider = await fixture.SeedProviderWithVersionAndPlatformAsync();

        Assert.True(await fixture.Repository.ProviderGpgKeyIsReferencedByActiveVersionsAsync("acme", "ABC123"));

        Assert.True(await fixture.Repository.DeleteProviderVersionAsync(provider.Namespace, provider.Type, "1.0.0"));
        Assert.False(await fixture.Repository.ProviderGpgKeyIsReferencedByActiveVersionsAsync("acme", "ABC123"));
    }

    [Fact]
    public async Task GetProviderPlatformAsyncReturnsPackageMetadata()
    {
        using var fixture = await SqliteProviderRepositoryFixture.CreateAsync();
        await fixture.SeedProviderWithVersionAndPlatformAsync();

        var platform = await fixture.Repository.GetProviderPlatformAsync("acme", "example", "1.0.0", "linux", "amd64");

        Assert.NotNull(platform);
        Assert.Equal("terraform-provider-example_1.0.0_linux_amd64.zip", platform!.Filename);
        Assert.Equal(new string('a', 64), platform.Shasum);
    }

    [Fact]
    public async Task AddGpgKeyAsyncPersistsNamespaceKeyAndLookupIgnoresRevokedKeys()
    {
        using var fixture = await SqliteProviderRepositoryFixture.CreateAsync();
        var repository = fixture.Repository;

        await repository.AddGpgKeyAsync(new ProviderGpgKey
        {
            Namespace = "acme",
            KeyId = "ABC123",
            AsciiArmor = "public-key",
            Source = "manual",
            CreatedAt = DateTime.UtcNow
        });

        var loaded = await repository.GetGpgKeyAsync("acme", "ABC123");
        Assert.NotNull(loaded);
        Assert.Equal("public-key", loaded!.AsciiArmor);

        Assert.True(await repository.RevokeGpgKeyAsync("acme", "ABC123"));
        Assert.Null(await repository.GetGpgKeyAsync("acme", "ABC123"));
    }

    private static TerraformProvider NewProvider(string providerNamespace, string type) => new()
    {
        Namespace = providerNamespace,
        Type = type,
        DisplayName = type,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    private sealed class SqliteProviderRepositoryFixture : IDisposable
    {
        private readonly SqliteConnection _connection;
        public SqliteProviderRepository Repository { get; }

        private SqliteProviderRepositoryFixture(SqliteConnection connection, string connectionString)
        {
            _connection = connection;
            Repository = new SqliteProviderRepository(connectionString);
        }

        public static async Task<SqliteProviderRepositoryFixture> CreateAsync()
        {
            var dbName = $"ProviderRepoTest_{Guid.NewGuid():N}";
            var connectionString = $"Data Source={dbName};Mode=Memory;Cache=Shared";
            var connection = new SqliteConnection(connectionString);
            await connection.OpenAsync();

            var migrator = new DbUpMigrator(NullLogger<DbUpMigrator>.Instance);
            migrator.Migrate("sqlite", connectionString);

            return new SqliteProviderRepositoryFixture(connection, connectionString);
        }

        public async Task<TerraformProvider> SeedProviderWithVersionAndPlatformAsync()
        {
            var provider = await Repository.CreateProviderAsync(new TerraformProvider
            {
                Namespace = "acme",
                Type = "example",
                DisplayName = "Example",
                Description = "Example provider",
                CreatedBy = "user-1",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });

            var version = await Repository.CreateProviderVersionAsync(provider.Id, "1.0.0", ["5.0"], "ABC123");
            await Repository.SetVersionShasumsPathAsync(version.Id, "providers/acme/example/1.0.0/SHA256SUMS");
            await Repository.SetVersionShasumsSignaturePathAsync(version.Id, "providers/acme/example/1.0.0/SHA256SUMS.sig");

            var platform = await Repository.CreateProviderPlatformAsync(
                version.Id,
                "linux",
                "amd64",
                "terraform-provider-example_1.0.0_linux_amd64.zip",
                new string('a', 64));
            await Repository.SetPlatformPackagePathAsync(platform.Id, "providers/acme/example/1.0.0/linux_amd64.zip", 42);

            return provider;
        }

        public async Task SeedProviderWithVersionsAsync(string providerNamespace, string type, params string[] versions)
        {
            var provider = await Repository.CreateProviderAsync(NewProvider(providerNamespace, type));
            foreach (var version in versions)
                await Repository.CreateProviderVersionAsync(provider.Id, version, ["5.0"], "ABC123");
        }

        public async Task SetVersionPublishedAtAsync(string providerNamespace, string type, string version, DateTime publishedAt)
        {
            await using var command = _connection.CreateCommand();
            command.CommandText = @"
                UPDATE provider_versions SET published_at = $publishedAt
                WHERE version = $version
                  AND provider_id = (SELECT id FROM providers WHERE namespace = $namespace AND type = $type)";
            command.Parameters.AddWithValue("$publishedAt", publishedAt.ToString("o", System.Globalization.CultureInfo.InvariantCulture));
            command.Parameters.AddWithValue("$version", version);
            command.Parameters.AddWithValue("$namespace", providerNamespace);
            command.Parameters.AddWithValue("$type", type);
            Assert.Equal(1, await command.ExecuteNonQueryAsync());
        }

        public async Task SeedDeletedVersionAsync(Guid providerId)
        {
            await Repository.CreateProviderVersionAsync(providerId, "2.0.0", ["5.0"], "ABC123");
            Assert.True(await Repository.DeleteProviderVersionAsync("acme", "example", "2.0.0"));
        }

        public async Task SeedIncompleteVersionAsync(Guid providerId, string versionNumber)
        {
            await Repository.CreateProviderVersionAsync(providerId, versionNumber, ["5.0"], "ABC123");
        }

        public async Task SeedVersionWithUnuploadedPlatformAsync(Guid providerId, string versionNumber)
        {
            var version = await Repository.CreateProviderVersionAsync(providerId, versionNumber, ["5.0"], "ABC123");
            await Repository.SetVersionShasumsPathAsync(version.Id, $"providers/acme/example/{versionNumber}/SHA256SUMS");
            await Repository.SetVersionShasumsSignaturePathAsync(version.Id, $"providers/acme/example/{versionNumber}/SHA256SUMS.sig");
            await Repository.CreateProviderPlatformAsync(
                version.Id,
                "linux",
                "amd64",
                $"terraform-provider-example_{versionNumber}_linux_amd64.zip",
                new string('b', 64));
        }

        public async Task SeedUnuploadedPlatformAsync(Guid providerId, string versionNumber)
        {
            var version = await Repository.GetProviderVersionAsync("acme", "example", versionNumber);
            Assert.NotNull(version);
            await Repository.CreateProviderPlatformAsync(
                version!.Id,
                "darwin",
                "arm64",
                $"terraform-provider-example_{versionNumber}_darwin_arm64.zip",
                new string('c', 64));
        }

        public void Dispose()
        {
            _connection.Dispose();
        }
    }
}
