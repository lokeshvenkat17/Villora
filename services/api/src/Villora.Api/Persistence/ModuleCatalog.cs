using System.Reflection;
using Villora.Modules.Administration;
using Villora.Modules.Announcements;
using Villora.Modules.Audit;
using Villora.Modules.Commerce;
using Villora.Modules.Community;
using Villora.Modules.Directory;
using Villora.Modules.Events;
using Villora.Modules.Geography;
using Villora.Modules.Identity;
using Villora.Modules.Media;
using Villora.Modules.Moderation;
using Villora.Modules.Notifications;
using Villora.Modules.Trust;

namespace Villora.Api.Persistence;

/// <summary>The approved modules (twelve from Phase 0 plus Commerce, ADR 0009). The composition root is the only place that lists them all.</summary>
public static class ModuleCatalog
{
    public static IReadOnlyList<(string Name, Assembly Assembly)> Modules { get; } =
    [
        (IdentityModule.Name, typeof(IdentityModule).Assembly),
        (GeographyModule.Name, typeof(GeographyModule).Assembly),
        (CommunityModule.Name, typeof(CommunityModule).Assembly),
        (AnnouncementsModule.Name, typeof(AnnouncementsModule).Assembly),
        (EventsModule.Name, typeof(EventsModule).Assembly),
        (DirectoryModule.Name, typeof(DirectoryModule).Assembly),
        (TrustModule.Name, typeof(TrustModule).Assembly),
        (ModerationModule.Name, typeof(ModerationModule).Assembly),
        (MediaModule.Name, typeof(MediaModule).Assembly),
        (NotificationsModule.Name, typeof(NotificationsModule).Assembly),
        (AdministrationModule.Name, typeof(AdministrationModule).Assembly),
        (AuditModule.Name, typeof(AuditModule).Assembly),
        (CommerceModule.Name, typeof(CommerceModule).Assembly),
    ];
}
