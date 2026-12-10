import type { useRouter } from 'expo-router';

type AppRouter = ReturnType<typeof useRouter>;

/** Typed navigation helpers, so route shapes are written once. */
export const openAnnouncement = (router: AppRouter, id: string) =>
  router.push({ pathname: '/announcement/[id]', params: { id } });

export const openEvent = (router: AppRouter, id: string) =>
  router.push({ pathname: '/event/[id]', params: { id } });
