import type { ContentSource } from '../source';
import { orderFeed } from '../source';
import type {
  Announcement,
  DirectoryEntry,
  EventItem,
  NotificationItem,
  Post,
  Village,
} from '../types';
import { ANNOUNCEMENTS, DIRECTORY, EVENTS, POSTS, VILLAGES } from './fixtures';
import { expandDateTokens, istInstant } from './resolve';

const NOTIFY_EVENTS_WITHIN_DAYS = 7;
const NOTIFY_ANNOUNCEMENTS_WITHIN_DAYS = 3;

/**
 * The demo content source. `now` is injected so the demo (and its tests) are deterministic: every
 * date in the fixtures is relative to it.
 */
export function createDemoContentSource(now: Date): ContentSource {
  const villages: Village[] = VILLAGES.map((v) => ({ ...v }));

  const posts: Post[] = POSTS.map((p) => ({
    id: p.id,
    villageId: p.villageId,
    authorName: p.authorName,
    category: p.category,
    language: p.language,
    body: p.body,
    postedAt: istInstant(now, -p.daysAgo, p.time),
    helpfulCount: p.helpful,
    commentCount: p.comments,
  }));

  const announcements: Announcement[] = ANNOUNCEMENTS.map((a) => ({
    id: a.id,
    villageId: a.villageId,
    category: a.category,
    priority: a.priority,
    issuer: a.issuer,
    title: expandDateTokens(a.title, now),
    body: expandDateTokens(a.body, now),
    publishedAt: istInstant(now, a.publishedDay, a.publishedTime),
    validUntil:
      a.validUntilDay === undefined
        ? undefined
        : istInstant(now, a.validUntilDay, a.validUntilTime ?? '23:59'),
    correction: a.correction && {
      correctedAt: istInstant(now, a.correction.day, a.correction.time),
      reason: a.correction.reason,
    },
  }));

  const events: EventItem[] = EVENTS.map((e) => {
    const startsAt = istInstant(now, e.startDay, e.startTime);
    return {
      id: e.id,
      villageId: e.villageId,
      title: e.title,
      description: e.description,
      venue: e.venue,
      organizer: e.organizer,
      startsAt,
      endsAt: new Date(new Date(startsAt).getTime() + e.durationMinutes * 60_000).toISOString(),
      timeZone: 'Asia/Kolkata' as const,
      accessibilityNote: e.accessibilityNote,
      listedAt: istInstant(now, e.listedDay, '09:00'),
      goingCount: e.going,
      interestedCount: e.interested,
    };
  }).sort((a, b) => a.startsAt.localeCompare(b.startsAt));

  const directory: DirectoryEntry[] = DIRECTORY.map((d) => ({
    id: d.id,
    villageId: d.villageId,
    category: d.category,
    name: d.name,
    where: d.where,
    hours: d.hours,
    services: d.services,
    lastReviewedAt: istInstant(now, d.reviewedDay, '12:00'),
  }));

  const inVillage = <T extends { villageId: string }>(items: T[], villageId: string) =>
    items.filter((item) => item.villageId === villageId);

  return {
    kind: 'demo',
    now,
    villages: () => villages,
    village: (id) => villages.find((v) => v.id === id),
    posts: (villageId) => inVillage(posts, villageId),
    announcements: (villageId) =>
      inVillage(announcements, villageId).sort((a, b) =>
        b.publishedAt.localeCompare(a.publishedAt),
      ),
    announcement: (id) => announcements.find((a) => a.id === id),
    events: (villageId) => inVillage(events, villageId),
    event: (id) => events.find((e) => e.id === id),
    directory: (villageId) => inVillage(directory, villageId),
    notifications: (villageId): NotificationItem[] => {
      const recentCutoff = now.getTime() - NOTIFY_ANNOUNCEMENTS_WITHIN_DAYS * 86_400_000;
      const eventCutoff = now.getTime() + NOTIFY_EVENTS_WITHIN_DAYS * 86_400_000;
      const fromAnnouncements = inVillage(announcements, villageId)
        .filter(
          (a) => a.priority === 'important' || new Date(a.publishedAt).getTime() >= recentCutoff,
        )
        .map((a) => ({
          id: `n-${a.id}`,
          villageId,
          kind: 'announcement' as const,
          refId: a.id,
          at: a.correction?.correctedAt ?? a.publishedAt,
        }));
      const fromEvents = inVillage(events, villageId)
        .filter((e) => new Date(e.startsAt).getTime() <= eventCutoff)
        .map((e) => ({
          id: `n-${e.id}`,
          villageId,
          kind: 'event' as const,
          refId: e.id,
          at: istInstant(now, 0, '07:00'),
        }));
      return [...fromAnnouncements, ...fromEvents].sort((a, b) => b.at.localeCompare(a.at));
    },
    feed: (villageId) =>
      orderFeed(
        inVillage(posts, villageId),
        inVillage(announcements, villageId),
        inVillage(events, villageId),
        now,
      ),
  };
}
