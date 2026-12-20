using Microsoft.AspNetCore.Mvc;

namespace Credora.Api.Contracts;

public static class ApiValidationResponses
{
    public static ObjectResult FieldError(string field, string message, int statusCode = StatusCodes.Status400BadRequest)
    {
        var details = new ValidationProblemDetails(new Dictionary<string, string[]>
        {
            [field] = [message]
        })
        {
            Status = statusCode
        };

        return new ObjectResult(details) { StatusCode = statusCode };
    }
}
