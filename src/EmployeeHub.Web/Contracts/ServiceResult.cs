namespace EmployeeHub.Web.Contracts;

public enum ServiceErrorKind
{
    Validation,
    NotFound,
    Conflict,
}

/// <summary>
/// Result pattern: expected business failures (not found, duplicate email, ...) are returned
/// as values instead of thrown, so callers map them to a 4xx response or a form error.
/// </summary>
public sealed class ServiceResult<T>
{
    private static readonly IReadOnlyDictionary<string, string> NoErrors = new Dictionary<string, string>();

    private ServiceResult(T? value, ServiceErrorKind? errorKind, IReadOnlyDictionary<string, string> errors)
    {
        Value = value;
        ErrorKind = errorKind;
        Errors = errors;
    }

    public T? Value { get; }

    public ServiceErrorKind? ErrorKind { get; }

    /// <summary>Field name to error message.</summary>
    public IReadOnlyDictionary<string, string> Errors { get; }

    public bool Succeeded => ErrorKind is null;

    public static ServiceResult<T> Success(T value) => new(value, null, NoErrors);

    public static ServiceResult<T> NotFound() => new(default, ServiceErrorKind.NotFound, NoErrors);

    public static ServiceResult<T> Invalid(string field, string message) =>
        new(default, ServiceErrorKind.Validation, new Dictionary<string, string> { [field] = message });

    public static ServiceResult<T> Conflict(string field, string message) =>
        new(default, ServiceErrorKind.Conflict, new Dictionary<string, string> { [field] = message });
}
