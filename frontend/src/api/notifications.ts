import { request } from './client';

export interface NotificationItem {
  id: string;
  kind: string;
  section: string;
  title: string;
  body: string | null;
  targetId: string | null;
  createdAt: string;
  unread: boolean;
}

export interface NotificationFeed {
  items: NotificationItem[];
  unread: number;
}

export const notifications = {
  feed: () => request<NotificationFeed>('/api/notifications?take=20'),
  markSeen: () => request<number>('/api/notifications/seen', { method: 'POST' }),
};
