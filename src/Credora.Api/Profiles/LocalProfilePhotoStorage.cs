using Credora.Api.Documents;
using Microsoft.Extensions.Options;

namespace Credora.Api.Profiles;

public sealed class LocalProfilePhotoStorage : IProfilePhotoStorage
{
    private readonly string rootPath;

    public LocalProfilePhotoStorage(IOptions<CustomerDocumentOptions> options)
    {
        rootPath = Path.GetFullPath(Path.Combine(options.Value.Local.RootPath, "profile-photos"));
    }

    public async Task StoreAsync(Guid userId, Guid photoId, Stream content, CancellationToken cancellationToken)
    {
        var directory = GetDirectory(userId);
        Directory.CreateDirectory(rootPath);
        SetPrivateDirectoryPermissions(rootPath);
        Directory.CreateDirectory(directory);
        SetPrivateDirectoryPermissions(directory);

        var path = GetPath(userId, photoId);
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

    public Task<Stream> OpenReadAsync(Guid userId, Guid photoId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Stream stream = new FileStream(
            GetPath(userId, photoId),
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            64 * 1024,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(Guid userId, Guid photoId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = GetPath(userId, photoId);
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    private string GetDirectory(Guid userId) => Path.Combine(rootPath, userId.ToString("N"));
    private string GetPath(Guid userId, Guid photoId) => Path.Combine(GetDirectory(userId), $"{photoId:N}.bin");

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
