using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Api.Common;

/// <summary>Kullanıcıya gösterilebilecek hata yanıtları.</summary>
public static class Problems
{
    /// <summary>İstekteki bilgi hatalı.</summary>
    public static IResult BadRequest(string message) => Results.Problem(message, statusCode: StatusCodes.Status400BadRequest);

    public static IResult NotFound(string message) => Results.Problem(message, statusCode: StatusCodes.Status404NotFound);

    /// <summary>İstek doğru ama kaydın şu anki durumuyla çelişiyor.</summary>
    public static IResult Conflict(string message) => Results.Problem(message, statusCode: StatusCodes.Status409Conflict);

    public static bool IsUniqueViolation(this DbUpdateException e) =>
        e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
