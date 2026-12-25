import { useState } from 'react';
import { dishes, memories, posts, type CommentRow, type ReactorRow } from '../api/endpoints';

type Target = 'post' | 'dish' | 'memory';

const api = {
  post: { comments: posts.comments, reactors: posts.reactors, like: posts.react, add: posts.comment },
  dish: { comments: dishes.comments, reactors: dishes.reactors, like: dishes.like, add: dishes.addComment },
  memory: { comments: memories.comments, reactors: memories.reactors, like: memories.like, add: memories.addComment },
};

/**
 * Likes and comments, the same on a post, a dish and a memory: the count is real, tapping the
 * count shows who, and the comments are read in the order they were written.
 */
export function Engagement({ target, id, likes, comments, likedByMe, onChanged }: {
  target: Target; id: string; likes: number; comments: number; likedByMe: boolean;
  onChanged?: () => void;
}) {
  const client = api[target];
  const [like, setLike] = useState({ count: likes, mine: likedByMe });
  const [openComments, setOpenComments] = useState(false);
  const [list, setList] = useState<CommentRow[] | null>(null);
  const [reactors, setReactors] = useState<ReactorRow[] | null>(null);
  const [text, setText] = useState('');
  const [count, setCount] = useState(comments);
  const [error, setError] = useState<string | null>(null);

  async function toggleLike() {
    try {
      const now = await client.like(id);
      setLike((c) => ({ count: c.count + (now ? 1 : -1), mine: now }));
      setReactors(null);
      onChanged?.();
    } catch {
      setError('اللايك مجاش.');
    }
  }

  async function showReactors() {
    if (reactors) { setReactors(null); return; }
    try { setReactors(await client.reactors(id)); } catch { setError('مش عارف أجيب الأسماء.'); }
  }

  async function toggleComments() {
    if (openComments) { setOpenComments(false); return; }
    setOpenComments(true);
    try { setList(await client.comments(id)); } catch { setError('التعليقات مش راضية تفتح.'); }
  }

  async function send(event: React.FormEvent) {
    event.preventDefault();
    if (!text.trim()) return;
    try {
      await client.add(id, text.trim());
      setText('');
      setList(await client.comments(id));
      setCount((c) => c + 1);
      onChanged?.();
    } catch {
      setError('التعليق متبعتش.');
    }
  }

  return (
    <div className="engage">
      <div className="engage__bar">
        <button className={`engage__btn ${like.mine ? 'on' : ''}`} onClick={toggleLike}>
          {like.mine ? '♥' : '♡'} {like.count}
        </button>
        {like.count > 0 && (
          <button className="engage__who" onClick={showReactors}>{reactors ? 'اخفي' : 'مين؟'}</button>
        )}
        <button className="engage__btn" onClick={toggleComments}>💬 {count}</button>
      </div>

      {reactors && (
        <div className="engage__reactors">
          {reactors.length ? reactors.map((r) => <span key={r.memberId} className="engage__name">{r.name}</span>)
            : <span className="tiny">لسه محدش عمل لايك.</span>}
        </div>
      )}

      {openComments && (
        <div className="engage__comments">
          {(list ?? []).map((c) => (
            <div key={c.id} className="engage__comment">
              <span className="engage__author">{c.authorName}</span>
              <span>{c.body}</span>
            </div>
          ))}
          {list && list.length === 0 && <div className="tiny">أول تعليق ليك.</div>}
          <form className="engage__form" onSubmit={send}>
            <input value={text} onChange={(e) => setText(e.target.value)} placeholder="اكتب تعليق…" />
            <button className="btn btn--ghost" type="submit">ابعت</button>
          </form>
        </div>
      )}

      {error && <div className="tiny" style={{ color: '#a33' }}>{error}</div>}
    </div>
  );
}
