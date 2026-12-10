import type {
  Announcement,
  DirectoryEntry,
  EventItem,
  FeedItem,
  NotificationItem,
  Post,
  Village,
} from './types';

/**
 * Where village content comes from. The only implementation today is the demo source, which serves
 * fictional data and is the reason the UI shows "Demo" labels. A real implementation will be added with
 * the first server-backed slice; it must not be mixed in per screen.
 */
export interface ContentSource {
  /** `demo` means every item is fictional and nothing is read from or written to a server. */
  readonly kind: 'demo';
  /** The clock every relative sample date is based on. */
  readonly now: Date;
  villages(): Village[];
  village(id: string): Village | undefined;
  posts(villageId: string): Post[];
  announcements(villageId: string): Announcement[];
  announcement(id: string): Announcement | undefined;
  events(villageId: string): EventItem[];
  event(id: string): EventItem | undefined;
  directory(villageId: string): DirectoryEntry[];
  notifications(villageId: string): NotificationItem[];
  feed(villageId: string): FeedItem[];
}

/** Active means not past its validity date. A notice without an end date stays active. */
export function isActive(announcement: Announcement, now: Date): boolean {
  return !announcement.validUntil || new Date(announcement.validUntil).getTime() > now.getTime();
}

/**
 * Explainable ordering, not engagement ranking: active important notices first (newest first),
 * then everything else newest first.
 */
export function orderFeed(
  posts: Post[],
  announcements: Announcement[],
  events: EventItem[],
  now: Date,
): FeedItem[] {
  const pinned = announcements
    .filter((a) => a.priority === 'important' && isActive(a, now))
    .sort((a, b) => b.publishedAt.localeCompare(a.publishedAt));
  const pinnedIds = new Set(pinned.map((a) => a.id));

  const rest: { at: string; item: FeedItem }[] = [
    ...posts.map((post) => ({
      at: post.postedAt,
      item: { kind: 'post', id: post.id, post } as FeedItem,
    })),
    ...announcements
      .filter((a) => !pinnedIds.has(a.id) && isActive(a, now))
      .map((announcement) => ({
        at: announcement.publishedAt,
        item: { kind: 'announcement', id: announcement.id, announcement } as FeedItem,
      })),
    ...events
      .filter((e) => new Date(e.endsAt).getTime() > now.getTime())
      .map((event) => ({
        at: event.listedAt,
        item: { kind: 'event', id: event.id, event } as FeedItem,
      })),
  ].sort((a, b) => b.at.localeCompare(a.at));

  return [
    ...pinned.map(
      (announcement) => ({ kind: 'announcement', id: announcement.id, announcement }) as FeedItem,
    ),
    ...rest.map((r) => r.item),
  ];
}
