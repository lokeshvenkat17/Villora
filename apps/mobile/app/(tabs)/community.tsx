import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { View } from 'react-native';

import { AnnouncementCard } from '../../src/components/AnnouncementCard';
import { Chip } from '../../src/components/Chip';
import { EventCard } from '../../src/components/EventCard';
import { CardGrid, Row, Screen } from '../../src/components/Layout';
import { PostCard } from '../../src/components/PostCard';
import { EmptyState, PageHeader } from '../../src/components/Sections';
import { useContent } from '../../src/data/ContentProvider';
import type { FeedItem, FeedKind } from '../../src/data/types';
import { useSelectedVillage } from '../../src/state/useSelectedVillage';

type Filter = 'all' | FeedKind;

function renderItem(item: FeedItem) {
  switch (item.kind) {
    case 'post':
      return <PostCard key={item.id} post={item.post} />;
    case 'announcement':
      return <AnnouncementCard key={item.id} announcement={item.announcement} />;
    case 'event':
      return <EventCard key={item.id} event={item.event} />;
  }
}

/** The village feed: important notices first, then newest first. Filtering is a view choice only. */
export default function CommunityScreen() {
  const { t } = useTranslation();
  const content = useContent();
  const village = useSelectedVillage();
  const [filter, setFilter] = useState<Filter>('all');
  if (!village) return null;

  const filters: { id: Filter; label: string }[] = [
    { id: 'all', label: t('community.filterAll') },
    { id: 'post', label: t('community.filterPosts') },
    { id: 'announcement', label: t('community.filterAnnouncements') },
    { id: 'event', label: t('community.filterEvents') },
  ];
  const items = content.feed(village.id).filter((item) => filter === 'all' || item.kind === filter);

  return (
    <Screen>
      <PageHeader title={t('community.title')} />
      <View accessibilityRole="radiogroup" accessibilityLabel={t('community.filterLabel')}>
        <Row>
          {filters.map((f) => (
            <Chip
              key={f.id}
              label={f.label}
              selected={filter === f.id}
              onPress={() => setFilter(f.id)}
            />
          ))}
        </Row>
      </View>
      {items.length === 0 ? (
        <EmptyState message={t('community.empty')} />
      ) : (
        <CardGrid>{items.map(renderItem)}</CardGrid>
      )}
    </Screen>
  );
}
