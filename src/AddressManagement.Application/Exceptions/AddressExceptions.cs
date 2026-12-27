namespace AddressManagement.Application.Exceptions;

public sealed class AddressNotFoundException(Guid id)
    : Exception($"Address '{id}' was not found.");

/// <summary>The version sent by the client is not the current one.</summary>
public sealed class VersionMismatchException(Guid id)
    : Exception($"Address '{id}' was changed in the meantime. Load it again and retry.");

/// <summary>Two requests saved the same address at the same time.</summary>
public sealed class ConcurrentUpdateException(Exception innerException)
    : Exception("The address was changed by another request at the same time.", innerException);
