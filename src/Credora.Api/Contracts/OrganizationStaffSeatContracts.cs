using System.ComponentModel.DataAnnotations;

namespace Credora.Api.Contracts;

public sealed record UpdateOrganizationStaffSeatLimitRequest(
    [param: Range(1, 100000)] int StaffSeatLimit);

public sealed record OrganizationStaffSeatCapacityResponse(
    int StaffSeatLimit,
    int OccupiedSeats,
    int AvailableSeats);
