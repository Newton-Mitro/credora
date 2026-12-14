namespace Credora.Application.Abstractions;

public interface ICurrentActorContext
{
    Guid? UserId { get; }
    Guid? AssignedBranchId => null;
}
