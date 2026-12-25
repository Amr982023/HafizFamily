import { useCallback, useEffect, useState } from 'react';
import { notifications, type NotificationFeed } from '../api/notifications';

const EMPTY: NotificationFeed = { items: [], unread: 0 };

export function useNotifications() {
  const [feed, setFeed] = useState<NotificationFeed>(EMPTY);
  const [open, setOpen] = useState(false);

  const load = useCallback(async () => {
    try {
      setFeed(await notifications.feed());
    } catch {
      /* a quiet failure: the bell just keeps its last count */
    }
  }, []);

  useEffect(() => {
    void load();
    const timer = setInterval(() => void load(), 30_000);
    return () => clearInterval(timer);
  }, [load]);

  const toggle = useCallback(async () => {
    const next = !open;
    setOpen(next);
    if (next && feed.unread > 0) {
      // Opening the panel is what marks them seen; the marker is the member's own.
      setFeed((current) => ({ ...current, unread: 0, items: current.items.map((i) => ({ ...i, unread: false })) }));
      try {
        await notifications.markSeen();
      } catch {
        void load();
      }
    }
  }, [open, feed.unread, load]);

  const close = useCallback(() => setOpen(false), []);

  return { feed, open, toggle, close, reload: load };
}
