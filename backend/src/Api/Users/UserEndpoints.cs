using System.ComponentModel.DataAnnotations;
using Api.Auth;
using Api.Common;
using Api.Data;
using Api.Data.Entities;
using Api.Demo;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Api.Users;

public record UserResponse(Guid Id, string FullName, string Username, UserRole Role, bool IsActive);

public record CreateUserRequest(
    [Required, MaxLength(100)] string FullName,
    [Required, MaxLength(50), RegularExpression(User.UsernamePattern, ErrorMessage = "Kullanıcı adında yalnızca a-z, 0-9, nokta, tire ve alt çizgi olabilir.")] string Username,
    [Required, MinLength(8), MaxLength(128)] string Password,
    [Required] UserRole? Role);

/// <summary>Boş bırakılan alan değişmez.</summary>
public record UpdateUserRequest(
    [MinLength(1), MaxLength(100)] string? FullName,
    [MinLength(8), MaxLength(128)] string? Password,
    UserRole? Role,
    bool? IsActive);

public static class UserEndpoints
{
    public static void MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/users").WithTags("Kullanıcı").RequireAuthorization(AuthSetup.OwnerOnly)
            .AddEndpointFilter(DemoMode.BlockChanges);
        group.MapGet("/", ListAsync);
        group.MapPost("/", CreateAsync);
        group.MapPatch("/{id:guid}", UpdateAsync);
    }

    // Dükkan koşulu yazmaya gerek yok: AppDbContext'teki global query filter her sorguya ekler.
    private static Task<List<UserResponse>> ListAsync(AppDbContext db) =>
        db.Users
            .OrderBy(u => u.FullName)
            .Select(u => new UserResponse(u.Id, u.FullName, u.Username, u.Role, u.IsActive))
            .ToListAsync();

    private static async Task<IResult> CreateAsync(
        CreateUserRequest request, AppDbContext db, CurrentUser currentUser, PasswordHasher<User> hasher)
    {
        var user = new User
        {
            ShopId = currentUser.ShopId!.Value,
            FullName = request.FullName.Trim(),
            Username = request.Username,
            Role = request.Role!.Value,
        };
        user.PasswordHash = hasher.HashPassword(user, request.Password);
        db.Add(user);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation())
        {
            return Problems.Conflict("Bu kullanıcı adı alınmış.");
        }

        return Results.Created($"/api/users/{user.Id}", ToResponse(user));
    }

    private static async Task<IResult> UpdateAsync(
        Guid id, UpdateUserRequest request, AppDbContext db, CurrentUser currentUser, PasswordHasher<User> hasher)
    {
        // Başka dükkanın kullanıcısı da "bulunamadı" sayılır, var olduğu belli edilmez.
        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == id);
        if (user is null) return Results.NotFound();

        // Patron kendini kilitlerse dükkanı yönetecek kimse kalmayabilir.
        if (user.Id == currentUser.Id && (request.IsActive == false || (request.Role ?? user.Role) != user.Role))
            return Problems.BadRequest("Kendi rolünü değiştiremez veya hesabını kapatamazsın.");

        user.FullName = request.FullName?.Trim() ?? user.FullName;
        user.Role = request.Role ?? user.Role;
        user.IsActive = request.IsActive ?? user.IsActive;
        if (request.Password is not null) user.PasswordHash = hasher.HashPassword(user, request.Password);

        await db.SaveChangesAsync();
        return Results.Ok(ToResponse(user));
    }

    private static UserResponse ToResponse(User u) => new(u.Id, u.FullName, u.Username, u.Role, u.IsActive);
}
