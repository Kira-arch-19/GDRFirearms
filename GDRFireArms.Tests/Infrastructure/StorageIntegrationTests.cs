using GDRFireArms.Infrastructure.Security;
using GDRFireArms.Infrastructure.Storage;
using Microsoft.Extensions.Options;
using Xunit;

namespace GDRFireArms.Tests.Infrastructure;

public class StorageIntegrationTests
{
    [Fact]
    [Trait("Category", "Integration")]
    public async Task Storage_ShouldSaveReadAndDeleteFile()
    {
        var directory = Path.Combine(
            Path.GetTempPath(),
            Guid.NewGuid().ToString("N"));

        try
        {
            var storage = new FileStorageService(
                Options.Create(new StorageOptions
                {
                    RootPath = directory
                }),
                new FileValidationService(),
                new ClamAvService());

            var content = System.Text.Encoding.ASCII
                .GetBytes("%PDF-1.7\nTest file\n%%EOF");

            using var stream = new MemoryStream(content);

            var result = await storage.SaveAsync(
                stream, "test.pdf");

            Assert.True(
                storage.Exists(result.StoredFileName));

            using (var saved = storage.OpenRead(
                result.StoredFileName))
            {
                using var output = new MemoryStream();

                await saved.CopyToAsync(output);

                Assert.Equal(content, output.ToArray());
            }

            storage.Delete(result.StoredFileName);

            Assert.False(
                storage.Exists(result.StoredFileName));
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }
    }
}
