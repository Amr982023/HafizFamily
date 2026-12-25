import { useNavigate } from 'react-router-dom';
import { useNotifications } from '../hooks/useNotifications';
import { SECTIONS } from '../sections';

const SECTION_PATH: Record<string, string> = Object.fromEntries(SECTIONS.map((s) => [s.key, s.path]));

function ago(iso: string): string {
  const minutes = Math.round((Date.now() - new Date(iso).getTime()) / 60000);
  if (minutes < 1) return 'دلوقتي';
  if (minutes < 60) return `قبل ${minutes} دقيقة`;
  const hours = Math.round(minutes / 60);
  if (hours < 24) return `قبل ${hours} ساعة`;
  return `قبل ${Math.round(hours / 24)} يوم`;
}

export function NotificationBell() {
  const { feed, open, toggle, close } = useNotifications();
  const navigate = useNavigate();

  return (
    <div style={{ position: 'relative' }}>
      <button
        onClick={() => void toggle()}
        aria-label="الإشعارات"
        style={{
          position: 'relative', display: 'inline-flex', alignItems: 'center', gap: 6,
          background: 'rgba(255,253,246,.9)', border: '1px solid rgba(120,100,70,.28)',
          borderRadius: 999, padding: '6px 12px', cursor: 'pointer', color: 'var(--ink)',
        }}
      >
        <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round">
          <path d="M18 8a6 6 0 1 0-12 0c0 6-2 7-2 7h16s-2-1-2-7Z" />
          <path d="M10.5 20a2 2 0 0 0 3 0" />
        </svg>
        <span className="tiny">الإشعارات</span>
        {feed.unread > 0 && (
          <span style={{
            position: 'absolute', top: -6, insetInlineStart: -6, minWidth: 20, height: 20,
            borderRadius: 999, background: '#8e3b2e', color: '#fff', fontSize: 11,
            display: 'inline-flex', alignItems: 'center', justifyContent: 'center', padding: '0 5px',
            fontWeight: 700, boxShadow: '0 1px 3px rgba(0,0,0,.3)',
          }}>
            {feed.unread > 9 ? '٩+' : feed.unread}
          </span>
        )}
      </button>

      {open && (
        <>
          <div onClick={close} style={{ position: 'fixed', inset: 0, zIndex: 30 }} />
          <div
            className="card"
            style={{
              position: 'absolute', top: 'calc(100% + 8px)', insetInlineEnd: 0, width: 330,
              maxHeight: 420, overflowY: 'auto', zIndex: 31, padding: 8,
            }}
          >
            <div style={{ display: 'flex', alignItems: 'center', padding: '4px 8px 8px' }}>
              <b style={{ fontFamily: 'var(--font-display)', fontSize: 16 }}>الإشعارات</b>
              <span className="tiny" style={{ marginInlineStart: 'auto' }}>{feed.items.length} آخر حاجة</span>
            </div>
            {feed.items.length === 0 && <div className="small" style={{ padding: 8 }}>مفيش حاجة جديدة.</div>}
            {feed.items.map((item) => (
              <button
                key={item.id}
                onClick={() => { navigate(SECTION_PATH[item.section] ?? '/'); close(); }}
                style={{
                  display: 'block', width: '100%', textAlign: 'right', border: 0, cursor: 'pointer',
                  background: item.unread ? 'rgba(196,154,78,.14)' : 'transparent',
                  borderRadius: 8, padding: '8px 10px', marginBottom: 2,
                }}
              >
                <div style={{ fontSize: 13.5, lineHeight: 1.6 }}>{item.title}</div>
                {item.body && <div className="tiny" style={{ marginTop: 2 }}>{item.body}</div>}
                <div className="tiny" style={{ marginTop: 2, color: 'var(--ink-faint)' }}>{ago(item.createdAt)}</div>
              </button>
            ))}
          </div>
        </>
      )}
    </div>
  );
}
