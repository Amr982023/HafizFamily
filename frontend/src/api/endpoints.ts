import { request } from './client';

export interface Post {
  id: string; authorId: string; authorName: string; body: string; createdAt: string;
  imageIds: string[]; reactions: number; comments: number; mine: boolean;
}
export interface Dish {
  id: string; name: string; note: string | null; ownerId: string; ownerName: string;
  imageId: string; votes: number; votedByMe: boolean; createdAt: string;
}
export interface Memory {
  id: string; year: number; title: string; body: string; createdByName: string;
  imageIds: string[]; createdAt: string;
}
export interface Game {
  id: string; imageId: string; hint: string | null; guessCount: number;
  answer: string | null; revealed: boolean; mine: boolean;
}
export interface Story {
  id: string; weekKey: string; title: string; speakerName: string; audioId: string; durationSeconds: number;
}
export interface ChatMessage {
  id: string; authorId: string; authorName: string; body: string; createdAt: string;
  replyToId: string | null; replyPreview: string | null; reactions: string[];
  deleted: boolean; deletedByAdmin: boolean; canDelete: boolean; deleteDeadline: string | null;
}
export interface Person {
  id: string; fullName: string; memberId: string | null; parentPersonId: string | null;
  birthYear: number | null; deathYear: number | null; relation: string | null; city: string | null; note: string | null;
}
export interface PersonPage {
  person: Person; children: Person[]; siblings: Person[]; photoCount: number; memoryCount: number;
}
export interface CalEvent {
  id: string; title: string; startsAt: string; place: string | null; kind: string;
  createdByName: string; yes: number; no: number; maybe: number; headcount: number;
  myAnswer: string | null; cancelled: boolean;
}
export interface Birthday { memberId: string; name: string; birthDate: string; turning: number; }
export interface NumberRow { memberId: string; name: string; phone: string | null; branch: string | null; optedIn: boolean; }
export interface TrustRow {
  id: string; category: string; name: string; area: string | null; phone: string | null;
  note: string | null; usedByName: string; createdAt: string;
}
export interface MapPin { memberId: string; name: string; city: string; branch: string | null; }
export interface MarketRow {
  id: string; title: string; description: string | null; price: number | null; lendOnly: boolean;
  imageId: string | null; ownerName: string; ownerId: string; status: string; createdAt: string; mine: boolean;
}

export const posts = {
  list: (take = 20) => request<Post[]>(`/api/posts?take=${take}`),
  create: (body: string, imageIds: string[]) =>
    request<string>('/api/posts', { method: 'POST', body: JSON.stringify({ body, imageIds }) }),
  comment: (id: string, body: string) =>
    request<string>(`/api/posts/${id}/comments`, { method: 'POST', body: JSON.stringify({ body }) }),
  react: (id: string) => request<boolean>(`/api/posts/${id}/react`, { method: 'POST' }),
  remove: (id: string) => request<boolean>(`/api/posts/${id}`, { method: 'DELETE' }),
};

export const dishes = {
  list: () => request<Dish[]>('/api/dishes'),
  winner: () => request<Dish | null>('/api/dishes/winner'),
  add: (name: string, imageId: string, note?: string) =>
    request<string>('/api/dishes', { method: 'POST', body: JSON.stringify({ name, imageId, note }) }),
  vote: (id: string) => request<number>(`/api/dishes/${id}/vote`, { method: 'POST' }),
};

export const memories = {
  list: (year?: number) => request<Memory[]>(`/api/memories${year ? `?year=${year}` : ''}`),
  years: () => request<number[]>('/api/memories/years'),
  create: (payload: { year: number; title: string; body: string; imageIds: string[] }) =>
    request<string>('/api/memories', { method: 'POST', body: JSON.stringify(payload) }),
  games: () => request<Game[]>('/api/memories/games'),
  openGame: (imageId: string, hint?: string) =>
    request<string>('/api/memories/games', { method: 'POST', body: JSON.stringify({ imageId, hint }) }),
  guess: (id: string, text: string) =>
    request<boolean>(`/api/memories/games/${id}/guess`, { method: 'POST', body: JSON.stringify({ text }) }),
  reveal: (id: string, text: string) =>
    request<string>(`/api/memories/games/${id}/reveal`, { method: 'POST', body: JSON.stringify({ text }) }),
  stories: () => request<Story[]>('/api/memories/stories'),
};

export const chat = {
  list: () => request<ChatMessage[]>('/api/chat?take=60'),
  send: (body: string, replyToId?: string | null) =>
    request<string>('/api/chat', { method: 'POST', body: JSON.stringify({ body, replyToId: replyToId ?? null }) }),
  react: (id: string, emoji: string) =>
    request<boolean>(`/api/chat/${id}/react`, { method: 'POST', body: JSON.stringify({ emoji }) }),
  remove: (id: string) => request<boolean>(`/api/chat/${id}`, { method: 'DELETE' }),
};

export const tree = {
  all: () => request<Person[]>('/api/tree'),
  person: (id: string) => request<PersonPage>(`/api/tree/${id}`),
  add: (payload: Partial<Person> & { fullName: string }) =>
    request<string>('/api/tree', { method: 'POST', body: JSON.stringify(payload) }),
  suggest: (payload: { fullName: string; parentPersonId?: string | null; relation?: string }) =>
    request<string>('/api/tree/suggestions', { method: 'POST', body: JSON.stringify(payload) }),
};

export const calendar = {
  month: (year: number, month: number) => request<CalEvent[]>(`/api/calendar?year=${year}&month=${month}`),
  upcoming: () => request<{ events: CalEvent[]; birthdays: Birthday[] }>('/api/calendar/upcoming'),
  create: (payload: { title: string; startsAt: string; place?: string; kind: string }) =>
    request<string>('/api/calendar', { method: 'POST', body: JSON.stringify(payload) }),
  rsvp: (id: string, answer: string, headcount = 1) =>
    request<boolean>(`/api/calendar/${id}/rsvp`, { method: 'POST', body: JSON.stringify({ answer, headcount }) }),
};

export const directory = {
  numbers: () => request<NumberRow[]>('/api/directory/numbers'),
  trust: (category?: string) => request<TrustRow[]>(`/api/directory/trust${category ? `?category=${category}` : ''}`),
  addTrust: (payload: { category: string; name: string; area?: string; phone?: string; note?: string }) =>
    request<string>('/api/directory/trust', { method: 'POST', body: JSON.stringify(payload) }),
  map: () => request<MapPin[]>('/api/directory/map'),
};

export const market = {
  list: () => request<MarketRow[]>('/api/market'),
  create: (payload: { title: string; description?: string; price?: number | null; lendOnly: boolean; imageId?: string | null }) =>
    request<string>('/api/market', { method: 'POST', body: JSON.stringify(payload) }),
  setStatus: (id: string, status: string) =>
    request<boolean>(`/api/market/${id}/status?status=${status}`, { method: 'POST' }),
};

export const profile = {
  update: (payload: {
    branch?: string | null; relation?: string | null; birthDate?: string | null;
    city?: string | null; phone?: string | null; numbersOptIn?: boolean | null; mapOptIn?: boolean | null;
  }) => request<unknown>('/api/profile', { method: 'PUT', body: JSON.stringify(payload) }),
};

export async function uploadImage(file: File): Promise<string> {
  const form = new FormData();
  form.append('file', file);
  const response = await fetch(`${(await import('./client')).api.base}/api/images`, {
    method: 'POST',
    headers: (await import('./client')).getAccessToken()
      ? { Authorization: `Bearer ${(await import('./client')).getAccessToken()}` }
      : undefined,
    body: form,
  });
  if (!response.ok) throw new Error('upload_failed');
  const body = (await response.json()) as { id: string };
  return body.id;
}

export async function downloadBook(year: number): Promise<void> {
  const { api, getAccessToken } = await import('./client');
  const response = await fetch(`${api.base}/api/book/${year}.pdf`, {
    headers: getAccessToken() ? { Authorization: `Bearer ${getAccessToken()}` } : undefined,
  });
  if (!response.ok) throw new Error('book_failed');
  const blob = await response.blob();
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = `dafter-${year}.pdf`;
  link.click();
  URL.revokeObjectURL(url);
}
