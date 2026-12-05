using GDRFireArms.Application.Interfaces;
using GDRFireArms.Infrastructure.Storage;
using Microsoft.Extensions.Options;
using Xunit;

namespace GDRFireArms.Tests.Infrastructure;

public class FileStorageServiceTests : IDisposable
{
    private readonly string _directory =
        Path.Combine(
            Path.GetTempPath(),
            Guid.NewGuid().ToString("N"));

    private FileStorageService CreateService(bool clean = true)
    {
        return new FileStorageService(
            Options.Create(new StorageOptions
            {
                RootPath = _directory
            }),
            new FileValidationService(),
            new FakeAntivirus(clean));
    }

    private static MemoryStream CreateSamplePdf()
    {
        return new MemoryStream(
            new byte[]
            {
                0x25, 0x50, 0x44, 0x46, 0x2D,
                0x31, 0x2E, 0x37
            });
    }

    [Fact]
    public async Task SaveAsync_ShouldCreateFile()
    {
        var service = CreateService();

        using var stream = CreateSamplePdf();

        var result = await service.SaveAsync(
            stream, "test.pdf");

        Assert.True(service.Exists(result.StoredFileName));
        Assert.Equal("application/pdf", result.ContentType);
        Assert.Equal("test.pdf", result.OriginalFileName);
    }

    [Fact]
    public async Task OpenRead_ShouldReturnSavedContent()
    {
        var service = CreateService();

        using var stream = CreateSamplePdf();

        var result = await service.SaveAsync(
            stream, "test.pdf");

        using var saved = service.OpenRead(
            result.StoredFileName);

        using var output = new MemoryStream();

        await saved.CopyToAsync(output);

        Assert.Equal(stream.ToArray(), output.ToArray());
    }

    [Fact]
    public async Task Delete_ShouldRemoveFile()
    {
        var service = CreateService();

        using var stream = CreateSamplePdf();

        var result = await service.SaveAsync(
            stream, "test.pdf");

        service.Delete(result.StoredFileName);

        Assert.False(service.Exists(result.StoredFileName));
    }

    [Fact]
    public async Task SaveAsync_ShouldRejectUnsafeFile()
    {
        var service = CreateService(clean: false);

        using var stream = CreateSamplePdf();

        await Assert.ThrowsAsync<InvalidDataException>(
            () => service.SaveAsync(stream, "test.pdf"));

        Assert.Empty(Directory.GetFiles(_directory));
    }

    [Fact]
    public async Task SaveAsync_ShouldRejectInvalidSignature()
    {
        var service = CreateService();

        using var stream = new MemoryStream(
            new byte[] { 1, 2, 3, 4, 5 });

        await Assert.ThrowsAsync<InvalidDataException>(
            () => service.SaveAsync(stream, "test.pdf"));
    }

    [Fact]
    public void OpenRead_ShouldRejectPathTraversal()
    {
        var service = CreateService();

        Assert.Throws<ArgumentException>(() =>
        {
            service.OpenRead("../test.pdf");
        });
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    private sealed class FakeAntivirus(bool clean)
        : IAntivirusService
    {
        public Task<bool> IsCleanAsync(
            Stream stream,
            CancellationToken ct = default)
        {
            return Task.FromResult(clean);
        }
    }
}
