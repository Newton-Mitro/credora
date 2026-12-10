using Microsoft.Extensions.Options;

namespace Credora.Api.Documents;

public sealed class LocalCustomerDocumentStorage : ICustomerDocumentStorage
{
    private readonly string rootPath;

    public LocalCustomerDocumentStorage(IOptions<CustomerDocumentOptions> options)
    {
        rootPath = Path.GetFullPath(options.Value.Local.RootPath);
    }

    public async Task StoreAsync(
        Guid organizationId,
        Guid customerId,
        Guid documentId,
        Stream content,
        CancellationToken cancellationToken)
    {
        var organizationDirectory = Path.Combine(rootPath, organizationId.ToString("N"));
        var directory = GetDirectory(organizationId, customerId);
        Directory.CreateDirectory(rootPath);
        SetPrivateDirectoryPermissions(rootPath);
        Directory.CreateDirectory(organizationDirectory);
        SetPrivateDirectoryPermissions(organizationDirectory);
        Directory.CreateDirectory(directory);
        SetPrivateDirectoryPermissions(directory);

        var path = GetPath(organizationId, customerId, documentId);
        var temporaryPath = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            var fileOptions = new FileStreamOptions
            {
                Mode = FileMode.CreateNew,
                Access = FileAccess.Write,
                Share = FileShare.None,
                BufferSize = 64 * 1024,
                Options = FileOptions.Asynchronous | FileOptions.WriteThrough
            };
            if (!OperatingSystem.IsWindows())
            {
                fileOptions.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            }

            await using (var destination = new FileStream(temporaryPath, fileOptions))
            {
                if (content.CanSeek) content.Position = 0;
                await content.CopyToAsync(destination, cancellationToken);
                await destination.FlushAsync(cancellationToken);
            }

            SetPrivateFilePermissions(temporaryPath);
            File.Move(temporaryPath, path);
        }
        finally
        {
            if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
        }
    }

    public Task<Stream> OpenReadAsync(
        Guid organizationId,
        Guid customerId,
        Guid documentId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Stream stream = new FileStream(
            GetPath(organizationId, customerId, documentId),
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            64 * 1024,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(
        Guid organizationId,
        Guid customerId,
        Guid documentId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = GetPath(organizationId, customerId, documentId);
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    private string GetDirectory(Guid organizationId, Guid customerId) =>
        Path.Combine(rootPath, organizationId.ToString("N"), customerId.ToString("N"));

    private string GetPath(Guid organizationId, Guid customerId, Guid documentId) =>
        Path.Combine(GetDirectory(organizationId, customerId), $"{documentId:N}.bin");

    private static void SetPrivateDirectoryPermissions(string path)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(
                path,
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    private static void SetPrivateFilePermissions(string path)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
    }
}
