using Microsoft.EntityFrameworkCore;
using Villora.Api.Identity;
using Villora.Api.Logging;
using Villora.Modules.Identity.Application;
using Villora.Modules.Identity.Domain;

namespace Villora.Api.Persistence;

/// <summary>
/// Operator commands for the sign-in allowlist, until an admin screen exists. Like <c>migrate</c>, they run instead
/// of the web host and write an audit event for every change.
/// <code>
/// dotnet run --project services/api/src/Villora.Api -- identity enroll --subject S --display-name N --operator O --reason R [--issuer I]
/// dotnet run --project services/api/src/Villora.Api -- identity disable --user USER-ID --operator O --reason R
/// </code>
/// <c>--issuer</c> defaults to the local fake provider. Disabling revokes every session immediately.
/// </summary>
public static class IdentityCommand
{
    public const string Name = "identity";

    public static async Task<int> RunAsync(string[] args)
    {
        if (args.Length == 0 || args[0] is not ("enroll" or "disable"))
        {
            await Console.Error.WriteLineAsync("Usage: identity enroll|disable <options>. See IdentityCommand.cs.");
            return 2;
        }

        Dictionary<string, string> options;
        try
        {
            options = GeographyImportCommand.ParseOptions(args[1..]);
        }
        catch (ArgumentException e)
        {
            await Console.Error.WriteLineAsync(e.Message);
            return 2;
        }

        string[] required = args[0] == "enroll"
            ? ["subject", "display-name", "operator", "reason"]
            : ["user", "operator", "reason"];
        var missing = required.Where(r => !options.ContainsKey(r)).ToList();
        if (missing.Count > 0)
        {
            await Console.Error.WriteLineAsync("Missing option(s): --" + string.Join(", --", missing));
            return 2;
        }

        var builder = Host.CreateApplicationBuilder([]);
        builder.Logging.AddVilloraLogging();
        builder.Services.AddVilloraPersistence(builder.Configuration);
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddScoped<ISecurityEventRecorder, DbSecurityEventRecorder>();
        if (!PersistenceSetup.HasConnectionString(builder.Configuration))
        {
            await Console.Error.WriteLineAsync("Connection string 'Villora' is not configured. Set ConnectionStrings__Villora.");
            return 2;
        }

        using var host = builder.Build();
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<VilloraDbContext>();
        var audit = scope.ServiceProvider.GetRequiredService<ISecurityEventRecorder>();
        var correlationId = "cli-" + Guid.CreateVersion7().ToString("N");
        var actor = options["operator"];
        var reason = options["reason"];
        var now = TimeProvider.System.GetUtcNow();

        if (args[0] == "enroll")
        {
            var issuer = options.GetValueOrDefault("issuer", LocalFakeSignIn.Issuer);
            var subject = options["subject"];
            if (await db.Set<Enrollment>().AnyAsync(e => e.Issuer == issuer && e.Subject == subject && e.RevokedAt == null))
            {
                await Console.Error.WriteLineAsync("That identity is already enrolled.");
                return 1;
            }

            var enrollment = new Enrollment
            {
                Id = Guid.CreateVersion7(),
                Issuer = issuer,
                Subject = subject,
                DisplayName = options["display-name"],
                EnrolledBy = actor,
                Reason = reason,
                CreatedAt = now,
            };
            db.Add(enrollment);
            audit.Record(db, new SecurityEventInput("enrollment.created", "operator", actor, "enrollment", enrollment.Id.ToString(), reason, correlationId));
            await db.SaveChangesAsync();
            Console.WriteLine($"Enrolled {enrollment.Id} ({issuer}). The account is created at first sign-in.");
            return 0;
        }

        if (!Guid.TryParse(options["user"], out var userId))
        {
            await Console.Error.WriteLineAsync("--user must be a user ID.");
            return 2;
        }

        var user = await db.Set<User>().SingleOrDefaultAsync(u => u.Id == userId);
        if (user is null)
        {
            await Console.Error.WriteLineAsync("No such user.");
            return 1;
        }

        user.Status = UserStatus.Disabled;
        user.StatusChangedAt = now;
        var revoked = 0;
        foreach (var session in await db.Set<Session>().Where(s => s.UserId == userId && s.RevokedAt == null).ToListAsync())
        {
            session.RevokedAt = now;
            session.RevokedReason = "user_disabled";
            session.Version++;
            revoked++;
        }

        audit.Record(db, new SecurityEventInput("user.disabled", "operator", actor, "user", user.Id.ToString(), reason, correlationId));
        await db.SaveChangesAsync();
        Console.WriteLine($"Disabled {user.Id}; revoked {revoked} session(s).");
        return 0;
    }
}
