import type { Lang } from '../i18n/languages';
import type { LocalizedText } from '../i18n/localized';

/**
 * Presentation models served by a ContentSource. These are demo-layer shapes, NOT API contract types:
 * when real endpoints exist, the generated @villora/api-client types replace them (no handwritten fork).
 * Instants are RFC 3339 UTC strings.
 */

export type Village = {
  id: string;
  name: LocalizedText;
  subdistrict: LocalizedText;
  district: LocalizedText;
  state: LocalizedText;
  description: LocalizedText;
};

export const POST_CATEGORIES = [
  'update',
  'discussion',
  'farming',
  'culture',
  'question',
  'thanks',
] as const;
export type PostCategory = (typeof POST_CATEGORIES)[number];

export type Post = {
  id: string;
  villageId: string;
  /** Fictional display name. Never a real person. */
  authorName: string;
  category: PostCategory;
  /** Language the author wrote in. The text is shown as written and never translated. */
  language: Lang;
  body: string;
  postedAt: string;
  helpfulCount: number;
  commentCount: number;
};

export const ANNOUNCEMENT_CATEGORIES = [
  'water',
  'health',
  'education',
  'panchayat',
  'agriculture',
  'transport',
] as const;
export type AnnouncementCategory = (typeof ANNOUNCEMENT_CATEGORIES)[number];

/** Critical alerts are deliberately not modelled: they are excluded from the preview (D6). */
export type AnnouncementPriority = 'important' | 'general';

export type Announcement = {
  id: string;
  villageId: string;
  category: AnnouncementCategory;
  priority: AnnouncementPriority;
  issuer: LocalizedText;
  title: LocalizedText;
  body: LocalizedText;
  publishedAt: string;
  validUntil?: string;
  correction?: { correctedAt: string; reason: LocalizedText };
};

export type EventItem = {
  id: string;
  villageId: string;
  title: LocalizedText;
  description: LocalizedText;
  venue: LocalizedText;
  organizer: LocalizedText;
  startsAt: string;
  endsAt: string;
  timeZone: 'Asia/Kolkata';
  accessibilityNote?: LocalizedText;
  /** When the event was listed, used for feed ordering only. */
  listedAt: string;
  goingCount: number;
  interestedCount: number;
};

export const DIRECTORY_CATEGORIES = [
  'panchayat',
  'health',
  'school',
  'transport',
  'utility',
] as const;
export type DirectoryCategory = (typeof DIRECTORY_CATEGORIES)[number];

export type DirectoryEntry = {
  id: string;
  villageId: string;
  category: DirectoryCategory;
  name: LocalizedText;
  where: LocalizedText;
  hours: LocalizedText;
  services: LocalizedText;
  lastReviewedAt: string;
};

export type NotificationItem = {
  id: string;
  villageId: string;
  kind: 'announcement' | 'event';
  refId: string;
  at: string;
};

export type FeedKind = 'post' | 'announcement' | 'event';

export type FeedItem =
  | { kind: 'post'; id: string; post: Post }
  | { kind: 'announcement'; id: string; announcement: Announcement }
  | { kind: 'event'; id: string; event: EventItem };
