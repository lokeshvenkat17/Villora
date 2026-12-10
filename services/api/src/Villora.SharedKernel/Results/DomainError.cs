namespace Villora.SharedKernel.Results;

/// <summary>A stable machine-readable error code with a safe, non-sensitive message.</summary>
public sealed record DomainError(string Code, string Message);
