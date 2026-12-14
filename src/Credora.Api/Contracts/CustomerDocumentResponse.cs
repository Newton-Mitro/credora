namespace Credora.Api.Contracts;

public sealed record CustomerDocumentResponse(
    Guid Id,
    Guid CustomerId,
    string Title,
    string FileName,
    string ContentType,
    long SizeBytes,
    DateTimeOffset CreatedAt);
