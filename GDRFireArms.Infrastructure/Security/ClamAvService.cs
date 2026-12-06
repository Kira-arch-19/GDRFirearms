using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;
using GDRFireArms.Application.Interfaces;

namespace GDRFireArms.Infrastructure.Security;

public sealed class ClamAvService : IAntivirusService
{
    private const int MaxFileSize = 10 * 1024 * 1024;

    public async Task<bool> IsCleanAsync(
        Stream stream,
        CancellationToken ct = default)
    {
        if (!stream.CanRead || !stream.CanSeek)
            return false;

        if (stream.Length <= 0 ||
            stream.Length > MaxFileSize)
            return false;

        var originalPosition = stream.Position;

        using var timeout =
            CancellationTokenSource.CreateLinkedTokenSource(ct);

        timeout.CancelAfter(TimeSpan.FromSeconds(60));

        var token = timeout.Token;

        try
        {
            stream.Position = 0;

            using var client = new TcpClient();

            await client.ConnectAsync(
                (Environment.GetEnvironmentVariable("GDR_CLAMAV_HOST") ?? "127.0.0.1"), 3310, token);

            using var network = client.GetStream();

            var command =
                Encoding.ASCII.GetBytes("zINSTREAM\0");

            await network.WriteAsync(command, token);

            var buffer = new byte[8192];
            var length = new byte[4];

            int read;
            long total = 0;

            while ((read = await stream.ReadAsync(
                buffer.AsMemory(), token)) > 0)
            {
                total += read;

                if (total > MaxFileSize)
                    return false;

                BinaryPrimitives.WriteInt32BigEndian(
                    length, read);

                await network.WriteAsync(length, token);

                await network.WriteAsync(
                    buffer.AsMemory(0, read), token);
            }

            await network.WriteAsync(
                new byte[4], token);

            var response = new StringBuilder();
            var responseByte = new byte[1];

            while (response.Length < 4096)
            {
                var count = await network.ReadAsync(
                    responseByte.AsMemory(), token);

                if (count == 0)
                    return false;

                if (responseByte[0] == 0)
                    return response.ToString() == "stream: OK";

                response.Append((char)responseByte[0]);
            }

            return false;
        }
        catch (OperationCanceledException)
            when (!ct.IsCancellationRequested)
        {
            return false;
        }
        catch (SocketException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
        finally
        {
            stream.Position = originalPosition;
        }
    }
}
