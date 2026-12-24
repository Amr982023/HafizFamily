import { useCallback, useEffect, useState } from 'react';
import { chat, type ChatMessage } from '../../api/endpoints';
import { useAuth } from '../../auth/AuthContext';
import { SECTIONS } from '../../sections';
import { SectionPage } from './SectionPage';

const section = SECTIONS.find((s) => s.key === 'chat')!;

function time(iso: string): string {
  return new Date(iso).toLocaleTimeString('ar-EG', { hour: 'numeric', minute: '2-digit' });
}

export function ChatPage() {
  const { member } = useAuth();
  const [messages, setMessages] = useState<ChatMessage[]>([]);
  const [body, setBody] = useState('');
  const [replyTo, setReplyTo] = useState<ChatMessage | null>(null);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    try {
      setMessages(await chat.list());
    } catch {
      setError('الشات مش راضي يفتح دلوقتي.');
    }
  }, []);

  useEffect(() => {
    void load();
    const timer = setInterval(() => void load(), 8000);
    return () => clearInterval(timer);
  }, [load]);

  async function send(event: React.FormEvent) {
    event.preventDefault();
    if (!body.trim()) return;
    try {
      await chat.send(body.trim(), replyTo?.id);
      setBody('');
      setReplyTo(null);
      await load();
    } catch {
      setError('الرسالة مبعتتش.');
    }
  }

  async function remove(message: ChatMessage) {
    try {
      await chat.remove(message.id);
      await load();
    } catch (caught) {
      setError((caught as Error).message === 'message.window_closed' ? 'الخمس دقايق خلصت.' : 'مش هينفع تمسحها.');
    }
  }

  return (
    <SectionPage
      section={section}
      left={
        <div>
          <div className="hand" style={{ fontSize: 24 }}>قواعد الكلام</div>
          <div className="small" style={{ marginTop: 10, lineHeight: 2 }}>
            رسالتك تتمسح في أول ٥ دقايق، وبعدها تفضل. الأدمن بس اللي يقدر يمسح رسالة حد تاني،
            وكل مسح بيتسجل.
          </div>
        </div>
      }
    >
      <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
        {messages.length === 0 && <div className="small">مفيش رسايل لسه. ابدأ الكلام.</div>}
        {messages.map((message) => (
          <div key={message.id} style={{ display: 'flex', justifyContent: message.authorId === member?.id ? 'flex-start' : 'flex-end' }}>
            <div
              className="card"
              style={{
                maxWidth: '78%',
                background: message.authorId === member?.id ? 'rgba(206,154,62,.16)' : 'rgba(255,253,246,.95)',
              }}
            >
              <div style={{ display: 'flex', gap: 8, alignItems: 'baseline' }}>
                <span style={{ fontFamily: 'var(--font-display)', fontWeight: 700, fontSize: 14 }}>{message.authorName}</span>
                <span className="tiny">{time(message.createdAt)}</span>
              </div>
              {message.replyPreview && <div className="tiny" style={{ borderInlineEnd: '2px solid var(--margin-line)', paddingInlineEnd: 6, marginTop: 4 }}>{message.replyPreview}</div>}
              <div style={{ marginTop: 4, fontSize: 14.5, lineHeight: 1.8, opacity: message.deleted ? 0.45 : 1, textDecoration: message.deleted ? 'line-through' : 'none' }}>
                {message.deleted ? (message.deletedByAdmin ? 'مسحها الأدمن' : 'اتشالت') : message.body}
              </div>
              <div style={{ display: 'flex', gap: 8, marginTop: 6, alignItems: 'center' }}>
                {!message.deleted && (
                  <button className="chip" onClick={() => chat.react(message.id, '👍').then(load)} style={{ cursor: 'pointer' }}>
                    👍 {message.reactions.length > 0 ? message.reactions.length : ''}
                  </button>
                )}
                {!message.deleted && (
                  <button className="tiny" onClick={() => setReplyTo(message)} style={{ background: 'none', border: 0, cursor: 'pointer', color: 'var(--ink-soft)' }}>
                    رد
                  </button>
                )}
                {message.canDelete && (
                  <button className="tiny" onClick={() => remove(message)} style={{ background: 'none', border: 0, cursor: 'pointer', color: 'var(--stamp)' }}>
                    امسح
                  </button>
                )}
              </div>
            </div>
          </div>
        ))}
      </div>

      {error && <div className="form-error">{error}</div>}

      <form onSubmit={send} className="card" style={{ marginTop: 14 }}>
        {replyTo && (
          <div className="tiny" style={{ marginBottom: 6 }}>
            بترد على {replyTo.authorName} · <button type="button" onClick={() => setReplyTo(null)} style={{ background: 'none', border: 0, color: 'var(--stamp)', cursor: 'pointer' }}>إلغاء</button>
          </div>
        )}
        <div style={{ display: 'flex', gap: 8 }}>
          <input
            value={body}
            onChange={(e) => setBody(e.target.value)}
            placeholder="اكتب للعيلة…"
            style={{ flex: 1, height: 42, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', background: 'rgba(255,255,255,.6)', padding: '0 12px' }}
          />
          <button className="btn btn--gold" type="submit">ابعت</button>
        </div>
      </form>
    </SectionPage>
  );
}
