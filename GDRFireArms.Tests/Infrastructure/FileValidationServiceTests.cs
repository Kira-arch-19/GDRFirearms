using GDRFireArms.Infrastructure.Storage;
using Xunit;

namespace GDRFireArms.Tests.Infrastructure;

public class FileValidationServiceTests
{
    private readonly FileValidationService _service = new();

    [Theory]
    [InlineData("file.pdf")]
    [InlineData("file.jpg")]
    [InlineData("file.jpeg")]
    [InlineData("file.png")]
    public void IsValid_ShouldAcceptSupportedExtensions(string name)
    {
        Assert.True(_service.IsValid(name, 1024));
    }

    [Theory]
    [InlineData("file.exe")]
    [InlineData("file.bat")]
    [InlineData("file.html")]
    public void IsValid_ShouldRejectUnsupportedExtensions(string name)
    {
        Assert.False(_service.IsValid(name, 1024));
    }

    [Fact]
    public void IsValid_ShouldRejectEmptyFile()
    {
        Assert.False(_service.IsValid("file.pdf", 0));
    }

    [Fact]
    public void IsValid_ShouldRejectOversizedFile()
    {
        Assert.False(
            _service.IsValid("file.pdf", 11 * 1024 * 1024));
    }

    [Fact]
    public async Task ValidateContent_ShouldRejectFakePdf()
    {
        using var stream = new MemoryStream(
            new byte[] { 1, 2, 3, 4, 5 });

        Assert.False(
            await _service.ValidateContentAsync(stream, "file.pdf"));
    }

    [Fact]
    public async Task ValidateContent_ShouldAcceptPdfSignature()
    {
        using var stream = new MemoryStream(
            new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D });

        Assert.True(
            await _service.ValidateContentAsync(stream, "file.pdf"));
    }
}
