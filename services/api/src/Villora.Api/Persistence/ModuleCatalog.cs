using System.Reflection;
using Villora.Modules.Administration;
using Villora.Modules.Announcements;
using Villora.Modules.Audit;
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

/// <summary>The approved Phase 1 modules. The composition root is the only place that lists them all.</summary>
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
    ];
}
