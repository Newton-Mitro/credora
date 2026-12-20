using System.Security.Cryptography;
using Credora.Api.Contracts;
using Credora.Api.Authorization;
using Credora.Api.Branches;
using Credora.Api.Documents;
using Credora.Application.Abstractions;
using Credora.Domain.Customers;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Linq.Expressions;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/customers")]
public sealed class CustomersController(
    CredoraDbContext db,
    IOrganizationContext organization,
    ICurrentActorContext actor,
    IDocumentMalwareScanner malwareScanner,
    ICustomerDocumentStorage documentStorage,
    ILogger<CustomersController> logger) : ControllerBase
{
    private const int MaximumUploadRequestBytes = 4 * 1024 * 1024;

    private static readonly Expression<Func<Customer, CustomerSummaryResponse>> SummaryProjection =
        customer => new CustomerSummaryResponse(
            customer.Id,
            customer.CustomerType,
            customer.OrganizationName,
            customer.FirstName,
            customer.LastName,
            customer.Email,
            customer.Phone,
            customer.Status,
            customer.CreatedAt,
            customer.BranchId);

    [HttpGet]
    [HttpGet("summary")]
    [Authorize(Policy = PermissionCodes.CustomerRead)]
    public async Task<ActionResult<IReadOnlyList<CustomerSummaryResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");

        return await db.Customers.AsNoTracking()
            .OrderBy(x => x.CustomerType == CustomerType.Organization ? x.OrganizationName : x.LastName)
            .Select(SummaryProjection)
            .ToListAsync(cancellationToken);
    }

    [HttpGet("paged")]
    [Authorize(Policy = PermissionCodes.CustomerRead)]
    public async Task<ActionResult<PagedResponse<CustomerSummaryResponse>>> GetPaged(
        [FromQuery] PaginationQuery pagination,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);

        var query = db.Customers.AsNoTracking();
        var search = pagination.Search?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(customer =>
                (customer.OrganizationName != null && customer.OrganizationName.ToLower().Contains(search)) ||
                (customer.FirstName != null && customer.FirstName.ToLower().Contains(search)) ||
                (customer.LastName != null && customer.LastName.ToLower().Contains(search)) ||
                (customer.Email != null && customer.Email.ToLower().Contains(search)) ||
                (customer.Phone != null && customer.Phone.ToLower().Contains(search)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var customers = await query
            .OrderBy(x => x.CustomerType == CustomerType.Organization ? x.OrganizationName : x.LastName)
            .ThenBy(x => x.FirstName)
            .ThenBy(x => x.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .Select(SummaryProjection)
            .ToListAsync(cancellationToken);

        return Ok(new PagedResponse<CustomerSummaryResponse>(
            customers,
            pagination.Page,
            pagination.PageSize,
            totalCount));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionCodes.CustomerRead)]
    public async Task<ActionResult<CustomerSummaryResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");

        var customer = await db.Customers.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(SummaryProjection)
            .FirstOrDefaultAsync(cancellationToken);
        return customer is null ? NotFound() : Ok(customer);
    }

    [HttpGet("{id:guid}/identity")]
    [Authorize(Policy = PermissionCodes.CustomerRead)]
    public async Task<ActionResult<CustomerIdentityResponse>> GetIdentity(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");

        var customer = await db.Customers.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new CustomerIdentityResponse(
                x.Id,
                x.CustomerType,
                x.OrganizationName,
                x.FirstName,
                x.LastName,
                x.DateOfBirth,
                x.NationalId,
                x.PassportNumber,
                x.Email,
                x.Phone,
                x.Address,
                x.BranchId))
            .FirstOrDefaultAsync(cancellationToken);
        return customer is null ? NotFound() : Ok(customer);
    }

    [HttpGet("{customerId:guid}/activity")]
    [Authorize(Policy = PermissionCodes.CustomerRead)]
    public async Task<ActionResult<IReadOnlyList<CustomerActivityResponse>>> GetActivity(
        Guid customerId,
        [FromQuery] int limit = 100,
        CancellationToken cancellationToken = default)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (limit is < 1 or > 100) return BadRequest("Activity limit must be between 1 and 100.");
        if (!await db.Customers.AnyAsync(x => x.Id == customerId, cancellationToken)) return NotFound();

        var activities = await db.CustomerActivities.AsNoTracking()
            .Where(x => x.CustomerId == customerId)
            .OrderByDescending(x => x.CreatedAt)
            .Take(limit)
            .Select(x => new CustomerActivityResponse(
                x.Id,
                x.CustomerId,
                x.ActivityType,
                x.CreatedAt,
                x.CreatedById,
                null))
            .ToListAsync(cancellationToken);

        var actorIds = activities
            .Where(x => x.ActorUserId.HasValue)
            .Select(x => x.ActorUserId!.Value)
            .Distinct()
            .ToArray();
        var actorNames = await db.Users.AsNoTracking()
            .Where(x => actorIds.Contains(x.Id))
            .Select(x => new { x.Id, x.DisplayName })
            .ToDictionaryAsync(x => x.Id, x => x.DisplayName, cancellationToken);

        return activities.Select(x => x with
        {
            ActorName = x.ActorUserId.HasValue &&
                        actorNames.TryGetValue(x.ActorUserId.Value, out var name)
                ? name
                : null
        }).ToList();
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.CustomerCreate)]
    public async Task<ActionResult<CustomerSummaryResponse>> Create(
        CreateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!OrganizationBranchAssignment.CanSelect(request.BranchId, actor.AssignedBranchId, User))
            return Forbid();
        var branchId = OrganizationBranchAssignment.ForCreate(request.BranchId, actor.AssignedBranchId);
        if (!await OrganizationBranchValidator.IsValidAsync(db, branchId, cancellationToken))
        {
            return BadRequest("The selected branch was not found in the active organization.");
        }

        var nationalId = NormalizeOptional(request.NationalId);
        var duplicateConflict = await FindDuplicateConflictAsync(
            request.CustomerType,
            request.OrganizationName,
            request.FirstName,
            request.LastName,
            request.DateOfBirth,
            nationalId,
            null,
            cancellationToken);
        if (duplicateConflict is not null)
        {
            return Conflict(duplicateConflict);
        }

        var customer = new Customer
        {
            OrganizationId = organization.OrganizationId.Value,
            BranchId = branchId,
            CustomerType = request.CustomerType,
            OrganizationName = request.OrganizationName?.Trim(),
            FirstName = request.FirstName?.Trim(),
            LastName = request.LastName?.Trim(),
            DateOfBirth = request.DateOfBirth,
            NationalId = nationalId,
            PassportNumber = NormalizeOptional(request.PassportNumber),
            Phone = request.Phone?.Trim(),
            Email = request.Email?.Trim(),
            Address = request.Address?.Trim()
        };

        db.Customers.Add(customer);
        AddCustomerActivity(customer.Id, CustomerActivityType.CustomerProfileCreated);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_customers_OrganizationId_NationalId"
            })
        {
            return Conflict("A customer with this national ID already exists in the active organization.");
        }

        return Ok(new CustomerSummaryResponse(
            customer.Id,
            customer.CustomerType,
            customer.OrganizationName,
            customer.FirstName,
            customer.LastName,
            customer.Email,
            customer.Phone,
            customer.Status,
            customer.CreatedAt,
            customer.BranchId));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionCodes.CustomerCreate)]
    public async Task<ActionResult<CustomerSummaryResponse>> Update(
        Guid id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        var customer = await db.Customers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (customer is null) return NotFound();
        if (!OrganizationBranchAssignment.CanSelect(
                request.BranchId,
                actor.AssignedBranchId,
                User,
                customer.BranchId))
            return Forbid();
        var branchId = OrganizationBranchAssignment.ForUpdate(
            request.BranchId,
            customer.BranchId,
            actor.AssignedBranchId);
        if (!await OrganizationBranchValidator.IsValidAsync(db, branchId, cancellationToken))
        {
            return BadRequest("The selected branch was not found in the active organization.");
        }

        var nationalId = NormalizeOptional(request.NationalId);
        var duplicateConflict = await FindDuplicateConflictAsync(
            request.CustomerType,
            request.OrganizationName,
            request.FirstName,
            request.LastName,
            request.DateOfBirth,
            nationalId,
            id,
            cancellationToken);
        if (duplicateConflict is not null)
        {
            return Conflict(duplicateConflict);
        }

        customer.CustomerType = request.CustomerType;
        customer.BranchId = branchId;
        customer.OrganizationName = request.CustomerType == CustomerType.Organization
            ? request.OrganizationName?.Trim()
            : null;
        customer.FirstName = request.CustomerType == CustomerType.Individual
            ? request.FirstName?.Trim()
            : null;
        customer.LastName = request.CustomerType == CustomerType.Individual
            ? request.LastName?.Trim()
            : null;
        customer.DateOfBirth = request.DateOfBirth;
        customer.NationalId = nationalId;
        customer.PassportNumber = NormalizeOptional(request.PassportNumber);
        customer.Phone = NormalizeOptional(request.Phone);
        customer.Email = NormalizeOptional(request.Email);
        customer.Address = NormalizeOptional(request.Address);

        AddCustomerActivity(customer.Id, CustomerActivityType.CustomerProfileUpdated);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_customers_OrganizationId_NationalId"
            })
        {
            return Conflict("A customer with this national ID already exists in the active organization.");
        }

        return Ok(new CustomerSummaryResponse(
            customer.Id,
            customer.CustomerType,
            customer.OrganizationName,
            customer.FirstName,
            customer.LastName,
            customer.Email,
            customer.Phone,
            customer.Status,
            customer.CreatedAt,
            customer.BranchId));
    }

    [HttpGet("{customerId:guid}/addresses")]
    [Authorize(Policy = PermissionCodes.CustomerRead)]
    public async Task<ActionResult<IReadOnlyList<CustomerAddress>>> GetAddresses(
        Guid customerId,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!await db.Customers.AnyAsync(x => x.Id == customerId, cancellationToken)) return NotFound();

        return await db.CustomerAddresses.AsNoTracking()
            .Where(x => x.CustomerId == customerId)
            .OrderBy(x => x.AddressType)
            .ToListAsync(cancellationToken);
    }

    [HttpPost("{customerId:guid}/addresses")]
    [Authorize(Policy = PermissionCodes.CustomerCreate)]
    public async Task<ActionResult<CustomerAddress>> AddAddress(
        Guid customerId,
        CreateCustomerAddressRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!Enum.IsDefined(request.AddressType)) return BadRequest("Address type is invalid.");

        if (!await db.Customers.AnyAsync(x => x.Id == customerId, cancellationToken)) return NotFound();
        if (await db.CustomerAddresses.AnyAsync(
                x => x.CustomerId == customerId && x.AddressType == request.AddressType,
                cancellationToken))
        {
            return Conflict("An address of this type already exists for the customer.");
        }

        var address = new CustomerAddress
        {
            OrganizationId = organization.OrganizationId.Value,
            CustomerId = customerId,
            AddressType = request.AddressType,
            Line1 = request.Line1.Trim(),
            Line2 = request.Line2?.Trim(),
            City = request.City.Trim(),
            District = request.District?.Trim(),
            Region = request.Region?.Trim(),
            PostalCode = request.PostalCode?.Trim(),
            CountryCode = request.CountryCode.Trim().ToUpperInvariant()
        };

        db.CustomerAddresses.Add(address);
        AddCustomerActivity(customerId, CustomerActivityType.CustomerAddressAdded);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetAddresses), new { customerId }, address);
    }

    [HttpPut("{customerId:guid}/addresses/{addressId:guid}")]
    [Authorize(Policy = PermissionCodes.CustomerCreate)]
    public async Task<ActionResult<CustomerAddress>> UpdateAddress(
        Guid customerId,
        Guid addressId,
        CreateCustomerAddressRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!Enum.IsDefined(request.AddressType)) return BadRequest("Address type is invalid.");

        var address = await db.CustomerAddresses.FirstOrDefaultAsync(
            x => x.Id == addressId && x.CustomerId == customerId,
            cancellationToken);
        if (address is null) return NotFound();

        if (await db.CustomerAddresses.AnyAsync(
                x => x.Id != addressId &&
                     x.CustomerId == customerId &&
                     x.AddressType == request.AddressType,
                cancellationToken))
        {
            return Conflict("An address of this type already exists for the customer.");
        }

        address.AddressType = request.AddressType;
        address.Line1 = request.Line1.Trim();
        address.Line2 = NormalizeOptional(request.Line2);
        address.City = request.City.Trim();
        address.District = NormalizeOptional(request.District);
        address.Region = NormalizeOptional(request.Region);
        address.PostalCode = NormalizeOptional(request.PostalCode);
        address.CountryCode = request.CountryCode.Trim().ToUpperInvariant();

        AddCustomerActivity(customerId, CustomerActivityType.CustomerAddressUpdated);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(address);
    }

    [HttpGet("{customerId:guid}/related-parties")]
    [Authorize(Policy = PermissionCodes.CustomerRead)]
    public async Task<ActionResult<IReadOnlyList<CustomerRelatedPartyResponse>>> GetRelatedParties(
        Guid customerId,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!await db.Customers.AnyAsync(x => x.Id == customerId, cancellationToken)) return NotFound();

        return await db.CustomerRelatedParties.AsNoTracking()
            .Where(x => x.CustomerId == customerId)
            .OrderBy(x => x.PartyType)
            .ThenBy(x => x.Name)
            .Select(x => new CustomerRelatedPartyResponse(
                x.Id,
                x.CustomerId,
                x.PartyType,
                x.Name,
                x.Relationship,
                x.Email,
                x.Phone,
                x.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    [HttpPost("{customerId:guid}/related-parties")]
    [Authorize(Policy = PermissionCodes.CustomerCreate)]
    public async Task<ActionResult<CustomerRelatedPartyResponse>> AddRelatedParty(
        Guid customerId,
        CreateCustomerRelatedPartyRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!request.PartyType.HasValue || !Enum.IsDefined(request.PartyType.Value))
        {
            return BadRequest("Related party type is invalid.");
        }
        if (!await db.Customers.AnyAsync(x => x.Id == customerId, cancellationToken)) return NotFound();

        var relatedParty = new CustomerRelatedParty
        {
            OrganizationId = organization.OrganizationId.Value,
            CustomerId = customerId,
            PartyType = request.PartyType.Value,
            Name = request.Name.Trim(),
            Relationship = request.Relationship.Trim(),
            Email = NormalizeOptional(request.Email),
            Phone = NormalizeOptional(request.Phone)
        };
        db.CustomerRelatedParties.Add(relatedParty);
        AddCustomerActivity(customerId, CustomerActivityType.CustomerRelatedPartyAdded);
        await db.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(
            nameof(GetRelatedParties),
            new { customerId },
            new CustomerRelatedPartyResponse(
                relatedParty.Id,
                relatedParty.CustomerId,
                relatedParty.PartyType,
                relatedParty.Name,
                relatedParty.Relationship,
                relatedParty.Email,
                relatedParty.Phone,
                relatedParty.CreatedAt));
    }

    [HttpPut("{customerId:guid}/related-parties/{partyId:guid}")]
    [Authorize(Policy = PermissionCodes.CustomerCreate)]
    public async Task<ActionResult<CustomerRelatedPartyResponse>> UpdateRelatedParty(
        Guid customerId,
        Guid partyId,
        CreateCustomerRelatedPartyRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!request.PartyType.HasValue || !Enum.IsDefined(request.PartyType.Value))
        {
            return BadRequest("Related party type is invalid.");
        }

        var relatedParty = await db.CustomerRelatedParties.FirstOrDefaultAsync(
            x => x.Id == partyId && x.CustomerId == customerId,
            cancellationToken);
        if (relatedParty is null) return NotFound();

        relatedParty.PartyType = request.PartyType.Value;
        relatedParty.Name = request.Name.Trim();
        relatedParty.Relationship = request.Relationship.Trim();
        relatedParty.Email = NormalizeOptional(request.Email);
        relatedParty.Phone = NormalizeOptional(request.Phone);

        AddCustomerActivity(customerId, CustomerActivityType.CustomerRelatedPartyUpdated);
        await db.SaveChangesAsync(cancellationToken);

        return Ok(new CustomerRelatedPartyResponse(
            relatedParty.Id,
            relatedParty.CustomerId,
            relatedParty.PartyType,
            relatedParty.Name,
            relatedParty.Relationship,
            relatedParty.Email,
            relatedParty.Phone,
            relatedParty.CreatedAt));
    }

    [HttpGet("{customerId:guid}/documents")]
    [Authorize(Policy = PermissionCodes.CustomerRead)]
    public async Task<ActionResult<IReadOnlyList<CustomerDocumentResponse>>> GetDocuments(
        Guid customerId,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!await db.Customers.AnyAsync(x => x.Id == customerId, cancellationToken)) return NotFound();

        return await db.CustomerDocuments.AsNoTracking()
            .Where(x => x.CustomerId == customerId)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new CustomerDocumentResponse(
                x.Id,
                x.CustomerId,
                x.Title,
                x.FileName,
                x.ContentType,
                x.SizeBytes,
                x.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    [HttpPost("{customerId:guid}/documents")]
    [Authorize(Policy = PermissionCodes.CustomerCreate)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaximumUploadRequestBytes)]
    public async Task<ActionResult<CustomerDocumentResponse>> UploadDocument(
        Guid customerId,
        [FromForm] UploadCustomerDocumentRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!await db.Customers.AnyAsync(x => x.Id == customerId, cancellationToken)) return NotFound();
        if (string.IsNullOrWhiteSpace(request.Title)) return BadRequest("A document title is required.");

        var maximumFileSize = CustomerDocumentOptions.MaximumFileSizeBytes;
        if (request.File.Length == 0) return BadRequest("The uploaded document is empty.");
        if (request.File.Length > maximumFileSize)
        {
            return StatusCode(StatusCodes.Status413PayloadTooLarge, "Documents may not exceed 3 MiB.");
        }

        var fileName = Path.GetFileName(request.File.FileName.Replace('\\', '/'));
        if (string.IsNullOrWhiteSpace(fileName) || fileName.Length > 255 ||
            fileName.Any(char.IsControl))
        {
            return BadRequest("The document filename is invalid.");
        }

        var contentType = ContentTypeForExtension(Path.GetExtension(fileName));
        if (contentType is null) return StatusCode(StatusCodes.Status415UnsupportedMediaType);

        await using var uploadedContent = request.File.OpenReadStream();
        using var content = new MemoryStream(checked((int)request.File.Length));
        await uploadedContent.CopyToAsync(content, cancellationToken);
        if (content.Length != request.File.Length)
        {
            return BadRequest("The uploaded document could not be read completely.");
        }
        if (content.Length > maximumFileSize)
        {
            return StatusCode(StatusCodes.Status413PayloadTooLarge, "Documents may not exceed 3 MiB.");
        }

        if (!HasExpectedSignature(
                Path.GetExtension(fileName),
                content.GetBuffer().AsSpan(0, checked((int)content.Length))))
        {
            return BadRequest("The document content does not match its file extension.");
        }

        content.Position = 0;
        MalwareScanResult scanResult;
        try
        {
            scanResult = await malwareScanner.ScanAsync(content, cancellationToken);
        }
        catch (MalwareScannerUnavailableException exception)
        {
            logger.LogError(exception, "Malware scanning is unavailable; customer document upload was rejected.");
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                "Document scanning is temporarily unavailable. No document was stored.");
        }

        if (scanResult == MalwareScanResult.Infected)
        {
            return UnprocessableEntity("The uploaded document failed the malware scan.");
        }
        if (scanResult != MalwareScanResult.Clean)
        {
            logger.LogError("Malware scanner returned an unknown result; customer document upload was rejected.");
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                "Document scanning is temporarily unavailable. No document was stored.");
        }

        var organizationId = organization.OrganizationId.Value;
        var document = new CustomerDocument
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            CustomerId = customerId,
            Title = request.Title.Trim(),
            FileName = fileName,
            ContentType = contentType,
            SizeBytes = content.Length,
            Sha256 = Convert.ToHexString(SHA256.HashData(
                content.GetBuffer().AsSpan(0, checked((int)content.Length)))).ToLowerInvariant()
        };

        content.Position = 0;
        try
        {
            await documentStorage.StoreAsync(
                organizationId,
                customerId,
                document.Id,
                content,
                cancellationToken);
        }
        catch (IOException exception)
        {
            logger.LogError(exception, "Could not store customer document {DocumentId}.", document.Id);
            return StatusCode(StatusCodes.Status500InternalServerError, "The document could not be stored.");
        }
        catch (UnauthorizedAccessException exception)
        {
            logger.LogError(exception, "Could not access private storage for customer document {DocumentId}.", document.Id);
            return StatusCode(StatusCodes.Status500InternalServerError, "The document could not be stored.");
        }

        db.CustomerDocuments.Add(document);
        AddCustomerActivity(customerId, CustomerActivityType.CustomerDocumentUploaded);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            logger.LogError(exception, "Could not save metadata for customer document {DocumentId}.", document.Id);
            try
            {
                await documentStorage.DeleteAsync(
                    organizationId,
                    customerId,
                    document.Id,
                    CancellationToken.None);
            }
            catch (IOException cleanupException)
            {
                logger.LogCritical(
                    cleanupException,
                    "Could not remove unreferenced customer document {DocumentId}.",
                    document.Id);
            }
            catch (UnauthorizedAccessException cleanupException)
            {
                logger.LogCritical(
                    cleanupException,
                    "Could not remove unreferenced customer document {DocumentId}.",
                    document.Id);
            }

            return StatusCode(StatusCodes.Status500InternalServerError, "The document could not be registered.");
        }

        var response = new CustomerDocumentResponse(
            document.Id,
            document.CustomerId,
            document.Title,
            document.FileName,
            document.ContentType,
            document.SizeBytes,
            document.CreatedAt);
        return CreatedAtAction(nameof(GetDocuments), new { customerId }, response);
    }

    [HttpGet("{customerId:guid}/documents/{documentId:guid}/file")]
    [Authorize(Policy = PermissionCodes.CustomerRead)]
    public async Task<IActionResult> DownloadDocument(
        Guid customerId,
        Guid documentId,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        var document = await db.CustomerDocuments.AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == documentId && x.CustomerId == customerId,
                cancellationToken);
        if (document is null) return NotFound();

        try
        {
            if (document.SizeBytes <= 0 ||
                document.SizeBytes > CustomerDocumentOptions.MaximumFileSizeBytes)
            {
                logger.LogCritical("Customer document {DocumentId} has an invalid stored size.", documentId);
                return StatusCode(StatusCodes.Status500InternalServerError, "The document content is unavailable.");
            }

            await using var storedContent = await documentStorage.OpenReadAsync(
                organization.OrganizationId.Value,
                customerId,
                documentId,
                cancellationToken);
            using var content = new MemoryStream(checked((int)document.SizeBytes));
            var buffer = new byte[64 * 1024];
            while (true)
            {
                var bytesRead = await storedContent.ReadAsync(buffer, cancellationToken);
                if (bytesRead == 0) break;
                if (content.Length + bytesRead > CustomerDocumentOptions.MaximumFileSizeBytes)
                {
                    logger.LogCritical("Stored content exceeds the size limit for customer document {DocumentId}.", documentId);
                    return StatusCode(StatusCodes.Status500InternalServerError, "The document content is unavailable.");
                }

                await content.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
            }

            if (content.Length != document.SizeBytes)
            {
                logger.LogCritical("Stored content size does not match customer document {DocumentId}.", documentId);
                return StatusCode(StatusCodes.Status500InternalServerError, "The document content is unavailable.");
            }

            var actualHash = Convert.ToHexString(SHA256.HashData(
                content.GetBuffer().AsSpan(0, checked((int)content.Length)))).ToLowerInvariant();
            if (!string.Equals(actualHash, document.Sha256, StringComparison.Ordinal))
            {
                logger.LogCritical("Stored content integrity check failed for customer document {DocumentId}.", documentId);
                return StatusCode(StatusCodes.Status500InternalServerError, "The document content is unavailable.");
            }

            content.Position = 0;
            MalwareScanResult scanResult;
            try
            {
                scanResult = await malwareScanner.ScanAsync(content, cancellationToken);
            }
            catch (MalwareScannerUnavailableException exception)
            {
                logger.LogError(exception, "Malware scanning is unavailable; customer document download was rejected.");
                return StatusCode(
                    StatusCodes.Status503ServiceUnavailable,
                    "Document scanning is temporarily unavailable. The document was not served.");
            }

            if (scanResult != MalwareScanResult.Clean)
            {
                logger.LogError("Stored customer document {DocumentId} failed the malware scan.", documentId);
                return UnprocessableEntity("The document failed the malware scan and was not served.");
            }

            AddCustomerActivity(customerId, CustomerActivityType.CustomerDocumentDownloaded);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception)
            {
                logger.LogError(exception, "Could not record access to customer document {DocumentId}.", documentId);
                return StatusCode(StatusCodes.Status500InternalServerError, "Document access could not be recorded.");
            }

            return File(content.ToArray(), document.ContentType);
        }
        catch (FileNotFoundException exception)
        {
            logger.LogError(exception, "Stored content is missing for customer document {DocumentId}.", documentId);
            return StatusCode(StatusCodes.Status500InternalServerError, "The document content is unavailable.");
        }
        catch (UnauthorizedAccessException exception)
        {
            logger.LogError(exception, "Could not access customer document {DocumentId}.", documentId);
            return StatusCode(StatusCodes.Status500InternalServerError, "The document content is unavailable.");
        }
        catch (IOException exception)
        {
            logger.LogError(exception, "Could not read customer document {DocumentId}.", documentId);
            return StatusCode(StatusCodes.Status500InternalServerError, "The document content is unavailable.");
        }
    }

    [HttpGet("{customerId:guid}/kyc-reviews")]
    [Authorize(Policy = PermissionCodes.CustomerRead)]
    public async Task<ActionResult<IReadOnlyList<CustomerKycReviewResponse>>> GetKycReviews(
        Guid customerId,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!await db.Customers.AnyAsync(x => x.Id == customerId, cancellationToken)) return NotFound();

        var reviews = await db.CustomerKycReviews.AsNoTracking()
            .Where(x => x.CustomerId == customerId)
            .OrderByDescending(x => x.ReviewedAt)
            .ToListAsync(cancellationToken);

        var reviewerIds = reviews.Select(x => x.ReviewerUserId).Distinct().ToArray();
        var reviewerNames = await db.Users.AsNoTracking()
            .Where(x => reviewerIds.Contains(x.Id))
            .Select(x => new { x.Id, x.DisplayName })
            .ToDictionaryAsync(x => x.Id, x => x.DisplayName, cancellationToken);

        return reviews.Select(x => new CustomerKycReviewResponse(
            x.Id,
            x.CustomerId,
            x.ReviewerUserId,
            reviewerNames.TryGetValue(x.ReviewerUserId, out var name) ? name : null,
            x.Decision,
            x.EvidenceSummary,
            x.Notes,
            x.ReviewedAt)).ToList();
    }

    [HttpPost("{customerId:guid}/kyc-reviews")]
    [Authorize(Policy = PermissionCodes.CustomerVerify)]
    public async Task<ActionResult<CustomerKycReviewResponse>> CreateKycReview(
        Guid customerId,
        CreateCustomerKycReviewRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();

        var customer = await db.Customers.FirstOrDefaultAsync(x => x.Id == customerId, cancellationToken);
        if (customer is null) return NotFound();
        if (!Enum.IsDefined(request.Decision)) return BadRequest("KYC decision is invalid.");
        if (customer.Status == CustomerStatus.Suspended)
        {
            return Conflict("A suspended customer cannot be reviewed for KYC.");
        }

        try
        {
            customer.ApplyKycReview(request.Decision, actor.UserId.Value);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }
        var review = new CustomerKycReview
        {
            OrganizationId = organization.OrganizationId.Value,
            CustomerId = customer.Id,
            ReviewerUserId = actor.UserId.Value,
            Decision = request.Decision,
            EvidenceSummary = request.EvidenceSummary.Trim(),
            Notes = NormalizeOptional(request.Notes),
            ReviewedAt = DateTimeOffset.UtcNow
        };

        db.CustomerKycReviews.Add(review);
        AddCustomerActivity(customerId, request.Decision switch
        {
            CustomerKycDecision.Approved => CustomerActivityType.KycReviewApproved,
            CustomerKycDecision.Rejected => CustomerActivityType.KycReviewRejected,
            _ => CustomerActivityType.KycReviewMoreInformationRequested
        });
        await db.SaveChangesAsync(cancellationToken);
        var reviewer = await db.Users.AsNoTracking().FirstOrDefaultAsync(
            x => x.Id == review.ReviewerUserId,
            cancellationToken);
        return CreatedAtAction(
            nameof(GetKycReviews),
            new { customerId },
            new CustomerKycReviewResponse(
                review.Id,
                review.CustomerId,
                review.ReviewerUserId,
                reviewer?.DisplayName,
                review.Decision,
                review.EvidenceSummary,
                review.Notes,
                review.ReviewedAt));
    }

    private static string? NormalizeOptional(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private async Task<string?> FindDuplicateConflictAsync(
        CustomerType customerType,
        string? organizationName,
        string? firstName,
        string? lastName,
        DateOnly? dateOfBirth,
        string? nationalId,
        Guid? excludedCustomerId,
        CancellationToken cancellationToken)
    {
        if (nationalId is not null &&
            await db.Customers.AnyAsync(
                x => x.NationalId == nationalId &&
                     (!excludedCustomerId.HasValue || x.Id != excludedCustomerId.Value),
                cancellationToken))
        {
            return "A customer with this national ID already exists in the active organization.";
        }

        var candidates = await db.Customers.AsNoTracking()
            .Where(x =>
                x.CustomerType == customerType &&
                (!excludedCustomerId.HasValue || x.Id != excludedCustomerId.Value))
            .ToListAsync(cancellationToken);

        if (customerType == CustomerType.Organization)
        {
            var normalizedOrganizationName = NormalizeComparableText(organizationName);
            if (normalizedOrganizationName.Length > 0 &&
                candidates.Any(x =>
                    NormalizeComparableText(x.OrganizationName) == normalizedOrganizationName))
            {
                return "A customer organization with this name already exists in the active organization.";
            }
            return null;
        }

        var normalizedFirstName = NormalizeComparableText(firstName);
        var normalizedLastName = NormalizeComparableText(lastName);
        if (normalizedFirstName.Length > 0 &&
            normalizedLastName.Length > 0 &&
            candidates.Any(x =>
                NormalizeComparableText(x.FirstName) == normalizedFirstName &&
                NormalizeComparableText(x.LastName) == normalizedLastName &&
                x.DateOfBirth == dateOfBirth))
        {
            return "A customer with this name and date of birth already exists in the active organization.";
        }

        return null;
    }

    private static string NormalizeComparableText(string? value) =>
        string.Join(
            ' ',
            (value ?? string.Empty)
                .Trim()
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .ToUpperInvariant();

    private void AddCustomerActivity(Guid customerId, CustomerActivityType activityType)
    {
        db.CustomerActivities.Add(new CustomerActivity
        {
            OrganizationId = organization.OrganizationId!.Value,
            CustomerId = customerId,
            ActivityType = activityType
        });
    }

    private static string? ContentTypeForExtension(string extension) =>
        extension.ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            _ => null
        };

    private static bool HasExpectedSignature(string extension, ReadOnlySpan<byte> content) =>
        extension.ToLowerInvariant() switch
        {
            ".pdf" => content.StartsWith("%PDF-"u8),
            ".jpg" or ".jpeg" => content.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }),
            ".png" => content.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            _ => false
        };
}
