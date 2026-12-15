using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Villora.Api.Identity;
using Villora.Api.Logging;
using Villora.Modules.Commerce.Application;
using Villora.Modules.Commerce.Domain;
using Villora.Modules.Geography.Domain;
using Villora.Modules.Identity.Application;
using Villora.Modules.Identity.Domain;

namespace Villora.Api.Persistence;

/// <summary>
/// Operator commands for Daily Needs partners, until an admin screen exists. Sellers and agents are never
/// self-registered. Each person is enrolled for sign-in (if not already) and linked to their seller or agent record.
/// <code>
/// commerce add-seller --subject S --display-name N --shop-name SHOP --village LGD-CODE --commission-bp 500 --operator O --reason R
/// commerce add-agent  --subject S --display-name N --mandal LGD-CODE --operator O --reason R
/// commerce report     --since 2026-12-01 --until 2027-01-01
/// </code>
/// <c>--subject</c> is the sign-in identity (for the local fake provider, a persona's Subject).
/// </summary>
public static class CommerceCommand
{
    public const string Name = "commerce";

    public static async Task<int> RunAsync(string[] args)
    {
        if (args.Length == 0 || args[0] is not ("add-seller" or "add-agent" or "report"))
        {
            await Console.Error.WriteLineAsync("Usage: commerce add-seller|add-agent|report <options>. See CommerceCommand.cs.");
            return 2;
        }

        Dictionary<string, string> o;
        try
        {
            o = GeographyImportCommand.ParseOptions(args[1..]);
        }
        catch (ArgumentException e)
        {
            await Console.Error.WriteLineAsync(e.Message);
            return 2;
        }

        string[] required = args[0] switch
        {
            "add-seller" => ["subject", "display-name", "shop-name", "village", "commission-bp", "operator", "reason"],
            "add-agent" => ["subject", "display-name", "mandal", "operator", "reason"],
            _ => ["since", "until"],
        };
        var missing = required.Where(r => !o.ContainsKey(r)).ToList();
        if (missing.Count > 0)
        {
            await Console.Error.WriteLineAsync("Missing option(s): --" + string.Join(", --", missing));
            return 2;
        }

        var builder = Host.CreateApplicationBuilder([]);
        builder.Logging.AddVilloraLogging();
        builder.Services.AddVilloraPersistence(builder.Configuration);
        builder.Services.AddScoped<ISecurityEventRecorder, DbSecurityEventRecorder>();
        builder.Services.AddSingleton(TimeProvider.System);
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
        var now = TimeProvider.System.GetUtcNow();

        if (args[0] == "report")
        {
            if (!DateTimeOffset.TryParse(o["since"], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var since)
                || !DateTimeOffset.TryParse(o["until"], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var until))
            {
                await Console.Error.WriteLineAsync("--since and --until must be dates (yyyy-mm-dd).");
                return 2;
            }

            var lines = await CommerceService.CommissionReportAsync(db, since, until, CancellationToken.None);
            Console.WriteLine("Shop,DeliveredOrders,SalesRupees,CommissionRupees");
            foreach (var l in lines)
            {
                Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
                    $"\"{l.ShopName.Replace("\"", "\"\"", StringComparison.Ordinal)}\",{l.DeliveredOrders},{l.SalesPaise / 100m:0.00},{l.CommissionPaise / 100m:0.00}"));
            }

            Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
                $"TOTAL,{lines.Sum(l => l.DeliveredOrders)},{lines.Sum(l => l.SalesPaise) / 100m:0.00},{lines.Sum(l => l.CommissionPaise) / 100m:0.00}"));
            return 0;
        }

        var actor = o["operator"];
        var reason = o["reason"];
        var userId = await EnsureUserAsync(db, audit, o["subject"], o["display-name"], actor, reason, correlationId, now);

        if (args[0] == "add-seller")
        {
            if (!int.TryParse(o["commission-bp"], NumberStyles.None, CultureInfo.InvariantCulture, out var bp) || bp > 5000)
            {
                await Console.Error.WriteLineAsync("--commission-bp must be 0-5000 (basis points; 500 = 5%).");
                return 2;
            }

            var village = await db.Set<RevenueVillage>().SingleOrDefaultAsync(v => v.LgdCode == o["village"] && v.PresentInSource);
            if (village is null)
            {
                await Console.Error.WriteLineAsync("No current revenue village has that LGD code.");
                return 1;
            }

            if (await db.Set<Seller>().AnyAsync(s => s.UserId == userId))
            {
                await Console.Error.WriteLineAsync("That person is already a seller.");
                return 1;
            }

            var seller = new Seller
            {
                Id = Guid.CreateVersion7(),
                UserId = userId,
                ShopName = o["shop-name"],
                VillageId = village.Id,
                SubdistrictId = village.SubDistrictId,
                CommissionBasisPoints = bp,
                CreatedAt = now,
            };
            db.Add(seller);
            audit.Record(db, new SecurityEventInput("commerce.seller_added", "operator", actor, "seller", seller.Id.ToString(), reason, correlationId));
            await db.SaveChangesAsync();
            Console.WriteLine($"Seller {seller.Id} added for user {userId}.");
            return 0;
        }

        var mandal = await db.Set<SubDistrict>().SingleOrDefaultAsync(m => m.LgdCode == o["mandal"] && m.PresentInSource);
        if (mandal is null)
        {
            await Console.Error.WriteLineAsync("No current sub-district (mandal) has that LGD code.");
            return 1;
        }

        if (await db.Set<DeliveryAgent>().AnyAsync(a => a.UserId == userId))
        {
            await Console.Error.WriteLineAsync("That person is already a delivery agent.");
            return 1;
        }

        var agent = new DeliveryAgent
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            DisplayName = o["display-name"],
            SubdistrictId = mandal.Id,
            CreatedAt = now,
        };
        db.Add(agent);
        audit.Record(db, new SecurityEventInput("commerce.agent_added", "operator", actor, "delivery_agent", agent.Id.ToString(), reason, correlationId));
        await db.SaveChangesAsync();
        Console.WriteLine($"Delivery agent {agent.Id} added for user {userId}.");
        return 0;
    }

    /// <summary>Enrolls the identity if needed and creates its user, as the first sign-in would.</summary>
    private static async Task<Guid> EnsureUserAsync(
        VilloraDbContext db, ISecurityEventRecorder audit, string subject, string displayName, string actor, string reason,
        string correlationId, DateTimeOffset now)
    {
        const string issuer = LocalFakeSignIn.Issuer;
        var existing = await db.Set<ExternalIdentity>().SingleOrDefaultAsync(i => i.Issuer == issuer && i.Subject == subject);
        if (existing is not null)
        {
            return existing.UserId;
        }

        var enrollment = await db.Set<Enrollment>().SingleOrDefaultAsync(e => e.Issuer == issuer && e.Subject == subject && e.RevokedAt == null);
        if (enrollment is null)
        {
            enrollment = new Enrollment
            {
                Id = Guid.CreateVersion7(),
                Issuer = issuer,
                Subject = subject,
                DisplayName = displayName,
                EnrolledBy = actor,
                Reason = reason,
                CreatedAt = now,
            };
            db.Add(enrollment);
            audit.Record(db, new SecurityEventInput("enrollment.created", "operator", actor, "enrollment", enrollment.Id.ToString(), reason, correlationId));
        }

        var user = new User { Id = Guid.CreateVersion7(), DisplayName = enrollment.DisplayName, CreatedAt = now, StatusChangedAt = now };
        db.Add(user);
        db.Add(new ExternalIdentity { Id = Guid.CreateVersion7(), UserId = user.Id, Issuer = issuer, Subject = subject, CreatedAt = now });
        enrollment.UserId = user.Id;
        audit.Record(db, new SecurityEventInput("user.created", "operator", actor, "user", user.Id.ToString(), reason, correlationId));
        await db.SaveChangesAsync();
        return user.Id;
    }
}
