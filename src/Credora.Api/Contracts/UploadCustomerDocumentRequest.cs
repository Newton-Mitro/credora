using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Credora.Api.Contracts;

public sealed record UploadCustomerDocumentRequest(
    [param: Required] IFormFile File);
