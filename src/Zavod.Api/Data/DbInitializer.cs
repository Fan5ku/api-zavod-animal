using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Zavod.Api.Data.Entities;

namespace Zavod.Api.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(AppDbContext db)
    {
        var hasher = new PasswordHasher<User>();

        var legacy = await db.Users
            .Where(u => u.PasswordHash.StartsWith("hash"))
            .ToListAsync();

        foreach (var user in legacy)
        {
            var plain = user.PasswordHash; // hash1..hash10
            user.PasswordHash = hasher.HashPassword(user, plain);
        }

        if (legacy.Count > 0)
            await db.SaveChangesAsync();
    }
}