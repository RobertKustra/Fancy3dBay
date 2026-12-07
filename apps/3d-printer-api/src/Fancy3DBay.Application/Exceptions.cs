namespace Fancy3DBay.Application;

public abstract class AppException(string message) : Exception(message);

public sealed class NotFoundException(string message) : AppException(message);

public sealed class ForbiddenException(string message) : AppException(message);

public sealed class InvalidRequestException(string message) : AppException(message);

public sealed class FileTooLargeException(long maxBytes)
    : AppException($"The model file exceeds the {maxBytes / (1024 * 1024)} MB limit.");
