using System.Security.Cryptography;
using System.Text.Json;
using MCCPBuilder.Core;

namespace MCCPBuilder.Tests;

public sealed class OfficialGameInstallStateTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(),
        "MCCPBuilder.Tests",
        Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task AssetSetIsCurrent_ReturnsFalseWhenIndexDirectoryIsMissing()
    {
        using var manifest = CreateManifest("{}"u8.ToArray());

        var result = await OfficialGameInstallService.AssetSetIsCurrentAsync(
            manifest.RootElement,
            _root);

        Assert.False(result);
    }

    [Fact]
    public async Task AssetSetIsCurrent_ReturnsFalseWhenIndexedObjectIsMissing()
    {
        var objectContent = "language"u8.ToArray();
        var objectHash = Convert.ToHexString(SHA1.HashData(objectContent))
            .ToLowerInvariant();
        var indexContent = CreateIndex(objectHash, objectContent.Length);
        using var manifest = CreateManifest(indexContent);
        WriteIndex(indexContent);

        var result = await OfficialGameInstallService.AssetSetIsCurrentAsync(
            manifest.RootElement,
            _root);

        Assert.False(result);
    }

    [Fact]
    public async Task AssetSetIsCurrent_ReturnsTrueWhenIndexAndObjectsAreComplete()
    {
        var objectContent = "language"u8.ToArray();
        var objectHash = Convert.ToHexString(SHA1.HashData(objectContent))
            .ToLowerInvariant();
        var indexContent = CreateIndex(objectHash, objectContent.Length);
        using var manifest = CreateManifest(indexContent);
        WriteIndex(indexContent);
        var objectPath = Path.Combine(
            _root,
            "assets",
            "objects",
            objectHash[..2],
            objectHash);
        Directory.CreateDirectory(Path.GetDirectoryName(objectPath)!);
        File.WriteAllBytes(objectPath, objectContent);

        var result = await OfficialGameInstallService.AssetSetIsCurrentAsync(
            manifest.RootElement,
            _root);

        Assert.True(result);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, true);
        }
    }

    private JsonDocument CreateManifest(byte[] indexContent)
    {
        var indexHash = Convert.ToHexString(SHA1.HashData(indexContent))
            .ToLowerInvariant();
        return JsonDocument.Parse(
            $$"""
            {
              "assetIndex": {
                "id": "5",
                "sha1": "{{indexHash}}",
                "size": {{indexContent.Length}},
                "url": "https://piston-meta.mojang.com/v1/packages/{{indexHash}}/5.json"
              }
            }
            """);
    }

    private void WriteIndex(byte[] content)
    {
        var path = Path.Combine(_root, "assets", "indexes", "5.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, content);
    }

    private static byte[] CreateIndex(string hash, int size) =>
        JsonSerializer.SerializeToUtf8Bytes(new
        {
            objects = new Dictionary<string, object>
            {
                ["minecraft/lang/zh_cn.json"] = new { hash, size }
            }
        });
}
