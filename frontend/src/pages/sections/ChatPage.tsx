import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { chat, type ChatMessage } from '../../api/endpoints';
import { useAuth } from '../../auth/AuthContext';
import { SECTIONS } from '../../sections';
import { SectionPage } from './SectionPage';
import { ChatLeft } from '../../components/leftpages';

const section = SECTIONS.find((s) => s.key === 'chat')!;

const AVATAR_COLOURS = ['#c0714f', '#ce9a3e', '#87975a', '#4e8480', '#7a6b9b', '#b0524a', '#6c8aa0', '#8a6e5c'];

function colourFor(id: string): string {
  let hash = 0;
  for (let i = 0; i < id.length; i++) hash = (hash * 31 + id.charCodeAt(i)) % 9973;
  return AVATAR_COLOURS[hash % AVATAR_COLOURS.length];
}

function clock(iso: string): string {
  return new Date(iso).toLocaleTimeString('ar-EG', { hour: 'numeric', minute: '2-digit' });
}

function dayLabel(iso: string): string {
  const date = new Date(iso);
  const today = new Date();
  const yesterday = new Date(Date.now() - 86_400_000);
  const same = (a: Date, b: Date) => a.toDateString() === b.toDateString();
  if (same(date, today)) return 'النهاردة';
  if (same(date, yesterday)) return 'امبارح';
  return date.toLocaleDateString('ar-EG', { day: 'numeric', month: 'long' });
}

export function ChatPage() {
  const { member } = useAuth();
  const [messages, setMessages] = useState<ChatMessage[]>([]);
  const [body, setBody] = useState('');
  const [replyTo, setReplyTo] = useState<ChatMessage | null>(null);
  const [error, setError] = useState<string | null>(null);
  const listRef = useRef<HTMLDivElement>(null);
  const inputRef = useRef<HTMLInputElement>(null);

  const load = useCallback(async () => {
    try {
      setMessages(await chat.list());
    } catch {
      setError('الشات مش راضي يفتح دلوقتي.');
    }
  }, []);

  useEffect(() => {
    void load();
    const timer = setInterval(() => void load(), 10_000);
    return () => clearInterval(timer);
  }, [load]);

  useEffect(() => {
    const list = listRef.current;
    if (list) list.scrollTop = list.scrollHeight;
  }, [messages.length]);

  const grouped = useMemo(() => {
    const groups: Array<{ day: string; items: ChatMessage[] }> = [];
    for (const message of messages) {
      const day = dayLabel(message.createdAt);
      const last = groups[groups.length - 1];
      if (last && last.day === day) last.items.push(message);
      else groups.push({ day, items: [message] });
    }
    return groups;
  }, [messages]);

  async function send(event: React.FormEvent) {
    event.preventDefault();
    const text = body.trim();
    if (!text) return;
    setBody('');
    setReplyTo(null);
    try {
      await chat.send(text, replyTo?.id);
      await load();
      inputRef.current?.focus();
    } catch {
      setBody(text);
      setError('الرسالة مبعتتش.');
    }
  }

  async function remove(message: ChatMessage) {
    try {
      await chat.remove(message.id);
      await load();
    } catch {
      setError('الخمس دقايق خلصت، مش هينفع تمسحها.');
    }
  }

  return (
    <SectionPage
      section={section}
      left={<ChatLeft />}
    >
      <div className="chat">
        <div className="chat__list" ref={listRef}>
          {messages.length === 0 && <div className="small">مفيش رسايل لسه. ابدأ الدردشة.</div>}
          {grouped.map((group) => (
            <div key={group.day}>
              <div className="chat__day"><span>{group.day}</span></div>
              {group.items.map((message) => {
                const mine = message.authorId === member?.id;
                return (
                  <div key={message.id} className={`chat__row ${mine ? 'chat__row--mine' : ''}`}>
                    <div className="chat__avatar" style={{ background: colourFor(message.authorId) }} aria-hidden="true">
                      {message.authorName.trim().charAt(0)}
                    </div>
                    <div className={`chat__bubble ${mine ? 'chat__bubble--mine' : ''}`}>
                      <div className="chat__meta">
                        <span className="chat__who">{message.authorName}</span>
                        <span className="chat__time">{clock(message.createdAt)}</span>
                      </div>
                      {message.replyPreview && (
                        <div className="chat__quote">
                          <span className="chat__quote-name">{message.replyPreview.slice(0, 60)}</span>
                        </div>
                      )}
                      <div className={`chat__text ${message.deleted ? 'chat__text--gone' : ''}`}>
                        {message.deleted
                          ? message.deletedByAdmin ? 'مسحها الأدمن' : 'اتشالت'
                          : message.body}
                      </div>
                      {!message.deleted && (
                        <div className="chat__actions">
                          {message.reactions.length > 0 && (
                            <span className="chat__reactions">
                              {Array.from(new Set(message.reactions)).map((emoji) => (
                                <span key={emoji} className="chat__reaction">
                                  {emoji} {message.reactions.filter((r) => r === emoji).length}
                                </span>
                              ))}
                            </span>
                          )}
                          <button className="chat__action" onClick={() => chat.react(message.id, '👍').then(load)}>تفاعل</button>
                          <button className="chat__action" onClick={() => { setReplyTo(message); inputRef.current?.focus(); }}>رد</button>
                          {message.canDelete && <button className="chat__action chat__action--danger" onClick={() => remove(message)}>امسح</button>}
                        </div>
                      )}
                    </div>
                  </div>
                );
              })}
            </div>
          ))}
        </div>

        {error && <div className="form-error" style={{ margin: '0 12px 8px' }}>{error}</div>}

        <form className="chat__composer" onSubmit={send}>
          {replyTo && (
            <div className="chat__replying">
              بترد على {replyTo.authorName}
              <button type="button" onClick={() => setReplyTo(null)}>إلغاء</button>
            </div>
          )}
          <div className="chat__inputrow">
            <input
              ref={inputRef}
              value={body}
              onChange={(e) => setBody(e.target.value)}
              placeholder="اكتب للعيلة…"
              className="chat__input"
            />
            <button className="btn btn--gold chat__send" type="submit" disabled={!body.trim()}>ابعت</button>
          </div>
        </form>
      </div>
    </SectionPage>
  );
}
