export interface MemberProfile {
  id: string;
  fullName: string;
  email: string;
  phone: string | null;
  role: 'Member' | 'Admin';
  status: 'Inactive' | 'Active';
  emailVerified: boolean;
  createdAt: string;
}

export interface AuthResponse {
  member: MemberProfile;
  accessToken: string;
  accessExpiresAt: string;
  refreshToken: string;
  refreshExpiresAt: string;
}

export interface RegisterResponse {
  memberId: string;
  otpBindingId: string;
  message: string;
}

/** Google made the account, but the admin has not opened the door yet. */
export interface GooglePending {
  memberId: string;
  created: boolean;
  message: string;
}

export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly code: string,
    message: string,
  ) {
    super(message);
  }
}

const BASE = (import.meta.env.VITE_API_BASE as string | undefined) ?? 'http://localhost:5080';

const REFRESH_KEY = 'dafter.refresh';

export const tokenStore = {
  refresh: (): string | null => localStorage.getItem(REFRESH_KEY),
  setRefresh: (token: string) => localStorage.setItem(REFRESH_KEY, token),
  clear: () => localStorage.removeItem(REFRESH_KEY),
};

let accessToken: string | null = null;
export const setAccessToken = (token: string | null) => {
  accessToken = token;
};
export const getAccessToken = () => accessToken;

async function parse(response: Response): Promise<unknown> {
  if (response.status === 204) return null;
  const text = await response.text();
  if (!text) return null;
  try {
    return JSON.parse(text);
  } catch {
    return text;
  }
}

function toError(status: number, body: unknown): ApiError {
  const problem = body as { title?: string; detail?: string; error?: string } | null;
  const code = problem?.title ?? problem?.error ?? `http_${status}`;
  const message = problem?.detail ?? problem?.title ?? 'حصلت مشكلة، جرّب تاني.';
  return new ApiError(status, code, message);
}

let refreshing: Promise<boolean> | null = null;

async function refreshSession(): Promise<boolean> {
  const token = tokenStore.refresh();
  if (!token) return false;

  refreshing ??= (async () => {
    try {
      const response = await fetch(`${BASE}/api/auth/refresh`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ refreshToken: token }),
      });
      if (!response.ok) {
        tokenStore.clear();
        setAccessToken(null);
        return false;
      }
      const auth = (await parse(response)) as AuthResponse;
      setAccessToken(auth.accessToken);
      tokenStore.setRefresh(auth.refreshToken);
      return true;
    } catch {
      return false;
    } finally {
      refreshing = null;
    }
  })();

  return refreshing;
}

export async function request<T>(
  path: string,
  init: RequestInit = {},
  retryOn401 = true,
): Promise<T> {
  const headers = new Headers(init.headers);
  if (init.body && !headers.has('Content-Type')) headers.set('Content-Type', 'application/json');
  if (accessToken && !headers.has('Authorization')) headers.set('Authorization', `Bearer ${accessToken}`);

  const response = await fetch(`${BASE}${path}`, { ...init, headers });

  if (response.status === 401 && retryOn401 && (await refreshSession())) {
    return request<T>(path, init, false);
  }

  const body = await parse(response);
  if (!response.ok) throw toError(response.status, body);
  return body as T;
}

export const api = {
  base: BASE,

  register: (payload: { fullName: string; email: string; password: string; phone?: string }) =>
    request<RegisterResponse>('/api/auth/register', { method: 'POST', body: JSON.stringify(payload) }),

  verifyEmail: (payload: { email: string; code: string; otpBindingId: string }) =>
    request<MemberProfile>('/api/auth/verify-email', { method: 'POST', body: JSON.stringify(payload) }),

  login: (payload: { email: string; password: string }) =>
    request<AuthResponse>('/api/auth/login', { method: 'POST', body: JSON.stringify(payload) }),

  /** The credential is Google's ID token; the API checks it and answers with our own session. */
  googleSignIn: (credential: string) =>
    request<AuthResponse | GooglePending>('/api/auth/google', {
      method: 'POST',
      headers: { Authorization: `Bearer ${credential}` },
    }),

  forgot: (payload: { email: string }) =>
    request<unknown>('/api/auth/forgot-password', { method: 'POST', body: JSON.stringify(payload) }),

  reset: (payload: { email: string; code: string; otpBindingId: string; newPassword: string }) =>
    request<null>('/api/auth/reset-password', { method: 'POST', body: JSON.stringify(payload) }),

  me: () => request<MemberProfile>('/api/auth/me'),

  pendingMembers: () =>
    request<Array<{ id: string; fullName: string; email: string; createdAt: string }>>(
      '/api/admin/members/pending',
    ),

  activate: (id: string) =>
    request<MemberProfile>(`/api/admin/members/${id}/activate`, { method: 'POST' }),
};

export function adoptSession(auth: AuthResponse) {
  setAccessToken(auth.accessToken);
  tokenStore.setRefresh(auth.refreshToken);
}

export function clearSession() {
  setAccessToken(null);
  tokenStore.clear();
}
