using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Credora.Api.Documents;
using Microsoft.Extensions.Options;

namespace Credora.Tests;

public sealed class CustomerDocumentStorageTests
{
    [Theory]
    [InlineData("stream: OK\0", MalwareScanResult.Clean)]
    [InlineData("stream: Eicar FOUND\0", MalwareScanResult.Infected)]
    public async Task ClamAvScannerStreamsContentAndReturnsScanResult(
        string response,
        MalwareScanResult expectedResult)
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var server = Task.Run(async () =>
        {
            using var client = await listener.AcceptTcpClientAsync();
            await using var stream = client.GetStream();

            var command = new byte[10];
            await ReadExactlyAsync(stream, command);
            Assert.Equal("zINSTREAM\0", Encoding.ASCII.GetString(command));

            var receivedBytes = 0;
            while (true)
            {
                var lengthBytes = new byte[sizeof(int)];
                await ReadExactlyAsync(stream, lengthBytes);
                var chunkLength = BinaryPrimitives.ReadInt32BigEndian(lengthBytes);
                if (chunkLength == 0) break;

                var chunk = new byte[chunkLength];
                await ReadExactlyAsync(stream, chunk);
                receivedBytes += chunkLength;
            }

            Assert.Equal(5, receivedBytes);
            await stream.WriteAsync(Encoding.ASCII.GetBytes(response));
        });

        try
        {
            var scanner = new ClamAvMalwareScanner(Options.Create(new CustomerDocumentOptions
            {
                ClamAv = new ClamAvScannerOptions
                {
                    Host = IPAddress.Loopback.ToString(),
                    Port = port,
                    TimeoutSeconds = 5
                }
            }));
            using var content = new MemoryStream(Encoding.ASCII.GetBytes("hello"));

            var result = await scanner.ScanAsync(content, CancellationToken.None);
            await server;

            Assert.Equal(expectedResult, result);
        }
        finally
        {
            listener.Stop();
        }
    }

    [Fact]
    public async Task LocalStorageKeepsDocumentsPrivateAndSupportsReadAndDelete()
    {
        var rootPath = Path.Combine(Path.GetTempPath(), $"credora-documents-{Guid.NewGuid():N}");
        var storage = new LocalCustomerDocumentStorage(Options.Create(new CustomerDocumentOptions
        {
            Local = new LocalDocumentStorageOptions { RootPath = rootPath }
        }));
        var organizationId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var documentId = Guid.NewGuid();
        var documentPath = Path.Combine(
            rootPath,
            organizationId.ToString("N"),
            customerId.ToString("N"),
            $"{documentId:N}.bin");
        var expectedContent = Encoding.UTF8.GetBytes("private customer document");

        try
        {
            using var upload = new MemoryStream(expectedContent);
            await storage.StoreAsync(
                organizationId,
                customerId,
                documentId,
                upload,
                CancellationToken.None);

            await using (var stored = await storage.OpenReadAsync(
                organizationId,
                customerId,
                documentId,
                CancellationToken.None))
            using (var actual = new MemoryStream())
            {
                await stored.CopyToAsync(actual);
                Assert.Equal(expectedContent, actual.ToArray());
            }

            if (!OperatingSystem.IsWindows())
            {
                Assert.Equal(
                    UnixFileMode.UserRead | UnixFileMode.UserWrite,
                    File.GetUnixFileMode(documentPath));
            }

            await storage.DeleteAsync(
                organizationId,
                customerId,
                documentId,
                CancellationToken.None);
            Assert.False(File.Exists(documentPath));
        }
        finally
        {
            if (Directory.Exists(rootPath)) Directory.Delete(rootPath, recursive: true);
        }
    }

    private static async Task ReadExactlyAsync(Stream stream, Memory<byte> buffer)
    {
        while (buffer.Length > 0)
        {
            var bytesRead = await stream.ReadAsync(buffer);
            if (bytesRead == 0) throw new EndOfStreamException();
            buffer = buffer[bytesRead..];
        }
    }
}
