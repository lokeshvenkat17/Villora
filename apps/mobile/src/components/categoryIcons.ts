import type { AnnouncementCategory, DirectoryCategory, PostCategory } from '../data/types';
import type { IconName } from './Icon';

export const announcementIcons: Record<AnnouncementCategory, IconName> = {
  water: 'water',
  health: 'medkit',
  education: 'school',
  panchayat: 'business',
  agriculture: 'leaf',
  transport: 'bus',
};

export const directoryIcons: Record<DirectoryCategory, IconName> = {
  panchayat: 'business',
  health: 'medkit',
  school: 'school',
  transport: 'bus',
  utility: 'water',
};

export const postIcons: Record<PostCategory, IconName> = {
  update: 'megaphone',
  discussion: 'chatbubbles',
  farming: 'leaf',
  culture: 'color-palette',
  question: 'help-circle',
  thanks: 'heart',
};
