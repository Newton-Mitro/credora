namespace Credora.Api.Profiles;

public interface IProfilePhotoStorage
{
    Task StoreAsync(Guid userId, Guid photoId, Stream content, CancellationToken cancellationToken);
    Task<Stream> OpenReadAsync(Guid userId, Guid photoId, CancellationToken cancellationToken);
    Task DeleteAsync(Guid userId, Guid photoId, CancellationToken cancellationToken);
}
