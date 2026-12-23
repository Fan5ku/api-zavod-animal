namespace Zavod.Api.Services;

public enum ServiceStatus
{
    Ok,
    Created,
    NoContent,
    BadRequest,
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict
}

public record ServiceResult<T>(ServiceStatus Status, T? Data, string? Error)
{
    public static ServiceResult<T> Ok(T data) => new(ServiceStatus.Ok, data, null);
    public static ServiceResult<T> Created(T data) => new(ServiceStatus.Created, data, null);
    public static ServiceResult<T> NoContent() => new(ServiceStatus.NoContent, default, null);
    public static ServiceResult<T> BadRequest(string error) => new(ServiceStatus.BadRequest, default, error);
    public static ServiceResult<T> Unauthorized(string error = "Не авторизован") => new(ServiceStatus.Unauthorized, default, error);
    public static ServiceResult<T> Forbidden(string error = "Доступ запрещён") => new(ServiceStatus.Forbidden, default, error);
    public static ServiceResult<T> NotFound(string error = "Не найдено") => new(ServiceStatus.NotFound, default, error);
    public static ServiceResult<T> Conflict(string error) => new(ServiceStatus.Conflict, default, error);
}