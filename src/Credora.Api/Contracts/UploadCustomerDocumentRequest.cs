using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Credora.Api.Contracts;

public sealed record UploadCustomerDocumentRequest(
    [param: Required, StringLength(150, MinimumLength = 2)] string Title,
    [param: Required] IFormFile File);
