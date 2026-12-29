import { api, getAccessToken, request } from './client';

export interface SectionFilter { year?: number | null; month?: number | null; day?: number | null; memberId?: string | null; }

export function filterQuery(f: SectionFilter): string {
  const parts: string[] = [];
  if (f.year) parts.push(`year=${f.year}`);
  if (f.month) parts.push(`month=${f.month}`);
  if (f.day) parts.push(`day=${f.day}`);
  if (f.memberId) parts.push(`memberId=${f.memberId}`);
  return parts.length ? `&${parts.join('&')}` : '';
}

export interface MemberChoice { id: string; name: string; birthDate?: string | null; }
export interface CommentRow { id: string; authorName: string; authorId: string; body: string; createdAt: string; }
export interface ReactorRow { memberId: string; name: string; }

export interface Post {
  id: string; authorId: string; authorName: string; body: string; createdAt: string;
  imageIds: string[]; reactions: number; comments: number; mine: boolean; likedByMe: boolean;
}
export interface Dish {
  id: string; name: string; note: string | null; ownerId: string; ownerName: string;
  imageId: string; votes: number; votedByMe: boolean; createdAt: string;
  likes: number; likedByMe: boolean; comments: number;
}
export interface Memory {
  id: string; year: number; month: number | null; day: number | null; title: string; body: string; createdByName: string;
  imageIds: string[]; videoIds: string[]; createdAt: string; likes: number; likedByMe: boolean; comments: number;
  mine: boolean; coverImageId: string | null;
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
  photoImageId: string | null; spouseName: string | null; gender: 'Male' | 'Female' | null;
}

/** One line of a dictated family, as the admin's JSON file carries it. */
export interface TreeImportPerson {
  key?: string | null;
  id?: string | null;
  fullName: string;
  parentKey?: string | null;
  parentId?: string | null;
  relation?: string | null;
  spouseName?: string | null;
  /** "male" or "female" in the file; the site stores Male/Female. */
  gender?: string | null;
  birthYear?: number | null;
  deathYear?: number | null;
  city?: string | null;
  note?: string | null;
  photoImageId?: string | null;
  memberId?: string | null;
}

export interface TreeImportRow { key: string | null; id: string; fullName: string; action: 'created' | 'updated' | 'unchanged'; }
export interface TreeImportResult { dryRun: boolean; created: number; updated: number; unchanged: number; people: TreeImportRow[]; }
export interface TreeImportProblem { path: string; code: string; message: string; }
export interface PersonPage {
  person: Person; children: Person[]; siblings: Person[]; photoCount: number; memoryCount: number;
}
export interface CalEvent {
  /** A birthday arrives as a read-only entry: it carries the age turned and no answers. */
  turning?: number | null;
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
  list: (take = 20, f: SectionFilter = {}) => request<Post[]>(`/api/posts?take=${take}${filterQuery(f)}`),
  create: (body: string, imageIds: string[]) =>
    request<string>('/api/posts', { method: 'POST', body: JSON.stringify({ body, imageIds }) }),
  comment: (id: string, body: string) =>
    request<string>(`/api/posts/${id}/comments`, { method: 'POST', body: JSON.stringify({ body }) }),
  react: (id: string) => request<boolean>(`/api/posts/${id}/react`, { method: 'POST' }),
  comments: (id: string) => request<CommentRow[]>(`/api/posts/${id}/comments`),
  reactors: (id: string) => request<ReactorRow[]>(`/api/posts/${id}/reactions`),
  remove: (id: string) => request<boolean>(`/api/posts/${id}`, { method: 'DELETE' }),
};

export interface WeekWinnerRow { weekKey: string; name: string; ownerName: string; imageId: string; votes: number; dishes: number; }
export interface YearCountRow { year: number; count: number; photos: number; }
export interface BookSummaryRow { year: number; members: number; memories: number; photos: number; dishes: number; events: number; }

export const dishes = {
  archive: (weeks = 6) => request<WeekWinnerRow[]>(`/api/dishes/archive?weeks=${weeks}`),
  list: (f: SectionFilter = {}) => request<Dish[]>(`/api/dishes?x=1${filterQuery(f)}`),
  comments: (id: string) => request<CommentRow[]>(`/api/dishes/${id}/comments`),
  addComment: (id: string, body: string) => request<string>(`/api/dishes/${id}/comments`, { method: 'POST', body: JSON.stringify({ body }) }),
  reactors: (id: string) => request<ReactorRow[]>(`/api/dishes/${id}/reactions`),
  like: (id: string) => request<boolean>(`/api/dishes/${id}/like`, { method: 'POST' }),
  winner: () => request<Dish | null>('/api/dishes/winner'),
  add: (name: string, imageId: string, note?: string) =>
    request<string>('/api/dishes', { method: 'POST', body: JSON.stringify({ name, imageId, note }) }),
  vote: (id: string) => request<number>(`/api/dishes/${id}/vote`, { method: 'POST' }),
};

/** The years a section really holds, newest first: the shared filter row offers only these. */
export const sections = {
  years: (section: string) =>
    request<{ years: number[] }>(`/api/sections/${section}/years`).then((body) => body.years ?? []),
};

export const memories = {
  list: (f: SectionFilter = {}) => request<Memory[]>(`/api/memories?x=1${filterQuery(f)}`),
  comments: (id: string) => request<CommentRow[]>(`/api/memories/${id}/comments`),
  addComment: (id: string, body: string) => request<string>(`/api/memories/${id}/comments`, { method: 'POST', body: JSON.stringify({ body }) }),
  reactors: (id: string) => request<ReactorRow[]>(`/api/memories/${id}/reactions`),
  like: (id: string) => request<boolean>(`/api/memories/${id}/like`, { method: 'POST' }),
  years: () => request<number[]>('/api/memories/years'),
  archive: () => request<YearCountRow[]>('/api/memories/archive'),
  create: (payload: { year: number; month?: number | null; day?: number | null; title: string; body: string; imageIds: string[]; videoIds?: string[] }) =>
    request<string>('/api/memories', { method: 'POST', body: JSON.stringify(payload) }),
  /** The writer of the memory, or the admin. The photo set sent replaces the old one. */
  update: (id: string, payload: { year: number; month?: number | null; day?: number | null; title: string; body: string; imageIds: string[]; videoIds?: string[]; coverImageId?: string | null }) =>
    request<boolean>(`/api/memories/${id}`, { method: 'PUT', body: JSON.stringify(payload) }),
  /** Anyone in the family can put more photos on a memory; the words stay with the writer. */
  addImages: (id: string, imageIds: string[]) =>
    request<boolean>(`/api/memories/${id}/images`, { method: 'POST', body: JSON.stringify({ imageIds }) }),
  /** And videos, under the same rule: the family adds them, the writer keeps the words. */
  addVideos: (id: string, videoIds: string[]) =>
    request<boolean>(`/api/memories/${id}/videos`, { method: 'POST', body: JSON.stringify({ videoIds }) }),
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
  update: (id: string, payload: { relation?: string | null; city?: string | null; note?: string | null; deathYear?: number | null; photoImageId?: string | null; spouseName?: string | null; gender?: 'Male' | 'Female' | null }) =>
    request<boolean>(`/api/tree/${id}`, { method: 'PUT', body: JSON.stringify(payload) }),
  suggest: (payload: { fullName: string; parentPersonId?: string | null; relation?: string }) =>
    request<string>('/api/tree/suggestions', { method: 'POST', body: JSON.stringify(payload) }),
};

/**
 * The bulk import answers with the work it did, or with the lines that stopped it.
 * A rejected file is a normal answer here, not a thrown error: the panel lists the problems.
 */
export async function importTree(people: TreeImportPerson[], dryRun: boolean): Promise<{
  result?: TreeImportResult;
  problems?: TreeImportProblem[];
  message?: string;
}> {
  const token = getAccessToken();
  const response = await fetch(`${api.base}/api/tree/import`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', ...(token ? { Authorization: `Bearer ${token}` } : {}) },
    body: JSON.stringify({ people, dryRun }),
  });
  const body = await response.json().catch(() => null);
  if (!response.ok) {
    return {
      problems: (body?.problems ?? []) as TreeImportProblem[],
      message: (body?.detail ?? body?.title ?? 'الملف مش مقبول.') as string,
    };
  }
  return { result: body as TreeImportResult };
}

export const calendar = {
  month: (year: number, month: number, f: SectionFilter = {}) =>
    request<CalEvent[]>(`/api/calendar?year=${year}&month=${month}${filterQuery(f)}`),
  upcoming: () => request<{ events: CalEvent[]; birthdays: Birthday[] }>('/api/calendar/upcoming'),
  create: (payload: { title: string; startsAt: string; place?: string; kind: string }) =>
    request<string>('/api/calendar', { method: 'POST', body: JSON.stringify(payload) }),
  rsvp: (id: string, answer: string, headcount = 1) =>
    request<boolean>(`/api/calendar/${id}/rsvp`, { method: 'POST', body: JSON.stringify({ answer, headcount }) }),
};

/** The one place a birthday is written from outside the profile page: the member's own date. */
export const members = {
  setBirthday: (id: string, birthDate: string) =>
    request<string>(`/api/members/${id}/birthday`, { method: 'PUT', body: JSON.stringify({ birthDate }) }),
};

export const directory = {
  numbers: (memberId?: string | null) =>
    request<NumberRow[]>(`/api/directory/numbers${memberId ? `?memberId=${memberId}` : ''}`),
  members: () => request<MemberChoice[]>('/api/members/choices'),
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

export interface PendingMember { id: string; fullName: string; email: string; createdAt: string; emailVerified: boolean; }
export interface ActiveMember { id: string; fullName: string; email: string; role: string; createdAt: string; activatedAt: string | null; }

export const admin = {
  pending: () => request<PendingMember[]>('/api/admin/members/pending'),
  members: () => request<ActiveMember[]>('/api/admin/members'),
  activate: (id: string) => request<unknown>(`/api/admin/members/${id}/activate`, { method: 'POST' }),
  /** Deletes a request that wrote nothing, stops one that did; the answer says which happened. */
  reject: (id: string) => request<{ removed: boolean; deactivated: boolean }>(`/api/admin/members/${id}/reject`, { method: 'POST' }),
  deactivate: (id: string) => request<boolean>(`/api/admin/members/${id}/deactivate`, { method: 'POST' }),
};

export const book = {
  summary: (year: number) => request<BookSummaryRow>(`/api/book/${year}/summary`),
};

export async function uploadImage(file: File): Promise<string> {
  const form = new FormData();
  form.append('file', file);
  const token = getAccessToken();
  const response = await fetch(`${api.base}/api/images`, {
    method: 'POST',
    headers: token ? { Authorization: `Bearer ${token}` } : undefined,
    body: form,
  });
  if (!response.ok) throw new Error('upload_failed');
  const body = (await response.json()) as { id: string };
  return body.id;
}

/**
 * A video is uploaded as it is; the server keeps the bytes on disk and gives back an id.
 * `maxBytes` here is the server's ceiling, so the picker can say why a file was refused.
 */
export async function uploadVideo(file: File): Promise<string> {
  const form = new FormData();
  form.append('file', file);
  const token = getAccessToken();
  const response = await fetch(`${api.base}/api/videos`, {
    method: 'POST',
    headers: token ? { Authorization: `Bearer ${token}` } : undefined,
    body: form,
  });
  if (!response.ok) {
    const body = (await response.json().catch(() => ({}))) as { error?: string };
    throw new Error(body.error ?? 'upload_failed');
  }
  const body = (await response.json()) as { id: string };
  return body.id;
}

/**
 * A player cannot send the login header, so the API hands out a short-lived address for one video.
 * It is minted per open, so a link that leaks stops working on its own.
 */
export async function videoUrl(id: string): Promise<string> {
  const body = await request<{ url: string; expiresAt: string }>(`/api/videos/${id}/ticket`);
  return /^https?:/.test(body.url) ? body.url : `${api.base}${body.url}`;
}

export async function downloadBook(year: number): Promise<void> {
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
