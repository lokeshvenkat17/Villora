import type { components } from '@villora/api-client';
import { useQuery } from '@tanstack/react-query';
import { useLang } from '../i18n/useLang';
import { get, request, newIdempotencyKey, type ApiResult } from './http';

type S = components['schemas'];
export type StateSummary = S['StateSummary'];
export type DistrictSummary = S['DistrictSummary'];
export type SubdistrictSummary = S['SubdistrictSummary'];
export type VillageSummary = S['VillageSummary'];
export type VillageDetail = S['VillageDetail'];
export type SellerSummary = S['SellerSummary'];
export type Product = S['ProductView'];
export type Order = S['OrderView'];
export type SellerProfile = S['SellerProfile'];
export type AgentProfile = S['AgentProfile'];

type Page<T> = { items: T[]; page: { hasMore: boolean; nextCursor?: string | null } };
type Items<T> = { items: T[] };

/** Every query key starts with the language when the answer is language-dependent. */
export function useMandals() {
  const lang = useLang();
  return useQuery({
    queryKey: ['geo', lang, 'mandals'],
    queryFn: async () => {
      const states = await get<Page<StateSummary>>('/api/v1/geography/states?limit=50', {
        language: lang,
      });
      const mandals: (SubdistrictSummary & { district: DistrictSummary })[] = [];
      for (const state of states.items) {
        const districts = await get<Page<DistrictSummary>>(
          `/api/v1/geography/states/${state.id}/districts?limit=50`,
          { language: lang },
        );
        for (const district of districts.items) {
          const subs = await get<Page<SubdistrictSummary>>(
            `/api/v1/geography/districts/${district.id}/subdistricts?limit=50`,
            { language: lang },
          );
          mandals.push(...subs.items.map((m) => ({ ...m, district })));
        }
      }
      return mandals;
    },
    staleTime: 5 * 60_000,
  });
}

export function useVillagesOf(subdistrictId: string | null) {
  const lang = useLang();
  return useQuery({
    queryKey: ['geo', lang, 'villages', subdistrictId],
    enabled: subdistrictId !== null,
    queryFn: async () => {
      const all: VillageSummary[] = [];
      let cursor: string | null | undefined;
      // A mandal has tens of villages; follow cursors up to a bounded number of pages.
      for (let page = 0; page < 10; page++) {
        const result = await get<Page<VillageSummary>>(
          `/api/v1/geography/subdistricts/${subdistrictId}/villages?limit=50${cursor ? `&cursor=${encodeURIComponent(cursor)}` : ''}`,
          { language: lang },
        );
        all.push(...result.items);
        if (!result.page.hasMore) break;
        cursor = result.page.nextCursor;
      }
      return all;
    },
    staleTime: 5 * 60_000,
  });
}

export function useVillage(villageId: string | null) {
  const lang = useLang();
  return useQuery({
    queryKey: ['geo', lang, 'village', villageId],
    enabled: villageId !== null,
    queryFn: () => get<VillageDetail>(`/api/v1/villages/${villageId}`, { language: lang }),
    staleTime: 5 * 60_000,
  });
}

// ---- Daily Needs ----

export function useSellers(villageId: string | null) {
  return useQuery({
    queryKey: ['dn', 'sellers', villageId],
    enabled: villageId !== null,
    queryFn: async () =>
      (await get<Items<SellerSummary>>(`/api/v1/daily-needs/sellers?villageId=${villageId}`)).items,
  });
}

export function useProducts(sellerId: string) {
  return useQuery({
    queryKey: ['dn', 'products', sellerId],
    queryFn: async () =>
      (await get<Items<Product>>(`/api/v1/daily-needs/sellers/${sellerId}/products`)).items,
  });
}

export type PlaceOrderInput = {
  sellerId: string;
  villageId: string;
  items: { productId: string; quantity: number }[];
  deliveryAddress: string;
  contactPhone: string;
  note: string;
};

/** The key is created once per checkout attempt, so a retried submit cannot create a second order. */
export function placeOrder(
  input: PlaceOrderInput,
  idempotencyKey: string,
): Promise<ApiResult<Order>> {
  return request<Order>('POST', '/api/v1/orders', {
    body: input,
    auth: true,
    headers: { 'Idempotency-Key': idempotencyKey },
  });
}

export { newIdempotencyKey };

export function useMyOrders(enabled: boolean) {
  return useQuery({
    queryKey: ['session', 'orders'],
    enabled,
    queryFn: async () => (await get<Items<Order>>('/api/v1/orders', { auth: true })).items,
  });
}

export const cancelOrder = (id: string) =>
  request<Order>('POST', `/api/v1/orders/${id}/cancel`, { auth: true });

// ---- Seller ----

export const sellerKey = ['session', 'seller'] as const;

export async function fetchSellerProfile(): Promise<SellerProfile | 'not_a_seller'> {
  const result = await request<SellerProfile>('GET', '/api/v1/seller/me', { auth: true });
  if (result.ok) return result.data;
  if (result.status === 403) return 'not_a_seller';
  throw new Error(result.problem.code);
}

export const sellerProducts = async () =>
  (await get<Items<Product>>('/api/v1/seller/products', { auth: true })).items;
export const sellerOrders = async () =>
  (await get<Items<Order>>('/api/v1/seller/orders', { auth: true })).items;

export type ProductInput = {
  name: string;
  unit: string;
  category: string;
  pricePaise: number;
  available: boolean;
  version?: number;
};

export const saveProduct = (input: ProductInput, id?: string) =>
  id
    ? request<Product>('PUT', `/api/v1/seller/products/${id}`, { body: input, auth: true })
    : request<Product>('POST', '/api/v1/seller/products', { body: input, auth: true });

export const acceptOrder = (id: string) =>
  request<Order>('POST', `/api/v1/seller/orders/${id}/accept`, { auth: true });
export const rejectOrder = (id: string, reason: string) =>
  request<Order>('POST', `/api/v1/seller/orders/${id}/reject`, { body: { reason }, auth: true });

// ---- Delivery agent ----

export const agentKey = ['session', 'agent'] as const;

export async function fetchAgentProfile(): Promise<AgentProfile | 'not_an_agent'> {
  const result = await request<AgentProfile>('GET', '/api/v1/agent/me', { auth: true });
  if (result.ok) return result.data;
  if (result.status === 403) return 'not_an_agent';
  throw new Error(result.problem.code);
}

export const availableDeliveries = async () =>
  (await get<Items<Order>>('/api/v1/agent/orders/available', { auth: true })).items;
export const myDeliveries = async () =>
  (await get<Items<Order>>('/api/v1/agent/orders', { auth: true })).items;
export const claimDelivery = (id: string) =>
  request<Order>('POST', `/api/v1/agent/orders/${id}/claim`, { auth: true });
export const completeDelivery = (id: string, method: 'cash' | 'upi', collectedPaise: number) =>
  request<Order>('POST', `/api/v1/agent/orders/${id}/deliver`, {
    body: { method, collectedPaise },
    auth: true,
  });

/** ₹ with paise, Indian digit grouping. */
export function rupees(paise: number, lang: string): string {
  return new Intl.NumberFormat(lang === 'te' ? 'te-IN' : 'en-IN', {
    style: 'currency',
    currency: 'INR',
    minimumFractionDigits: paise % 100 === 0 ? 0 : 2,
  }).format(paise / 100);
}
