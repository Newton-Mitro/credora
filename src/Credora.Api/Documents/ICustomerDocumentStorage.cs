namespace Credora.Api.Documents;

public interface ICustomerDocumentStorage
{
    Task StoreAsync(
        Guid organizationId,
        Guid customerId,
        Guid documentId,
        Stream content,
        CancellationToken cancellationToken);

    Task<Stream> OpenReadAsync(
        Guid organizationId,
        Guid customerId,
        Guid documentId,
        CancellationToken cancellationToken);

    Task DeleteAsync(
        Guid organizationId,
        Guid customerId,
        Guid documentId,
        CancellationToken cancellationToken);
}
