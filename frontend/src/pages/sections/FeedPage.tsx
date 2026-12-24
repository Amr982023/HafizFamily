import { useEffect, useState } from 'react';
import { posts, type Post } from '../../api/endpoints';
import { ImagePicker } from '../../components/ImagePicker';
import { Photo } from '../../components/Photo';
import { SECTIONS } from '../../sections';
import { SectionPage } from './SectionPage';

const section = SECTIONS[0];

function when(iso: string): string {
  const date = new Date(iso);
  return date.toLocaleString('ar-EG', { day: 'numeric', month: 'long', hour: 'numeric', minute: '2-digit' });
}

export function FeedPage() {
  const [items, setItems] = useState<Post[]>([]);
  const [body, setBody] = useState('');
  const [images, setImages] = useState<string[]>([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [comment, setComment] = useState<Record<string, string>>({});

  async function load() {
    try {
      setItems(await posts.list());
    } catch {
      setError('مش قادرين نجيب البوستات دلوقتي.');
    }
  }

  useEffect(() => {
    void load();
  }, []);

  async function publish(event: React.FormEvent) {
    event.preventDefault();
    if (!body.trim()) return;
    setBusy(true);
    setError(null);
    try {
      await posts.create(body.trim(), images);
      setBody('');
      setImages([]);
      await load();
    } catch {
      setError('البوست مطلعش. جرّب تاني.');
    } finally {
      setBusy(false);
    }
  }

  async function like(post: Post) {
    await posts.react(post.id);
    await load();
  }

  async function addComment(post: Post) {
    const text = (comment[post.id] ?? '').trim();
    if (!text) return;
    await posts.comment(post.id, text);
    setComment((current) => ({ ...current, [post.id]: '' }));
    await load();
  }

  return (
    <SectionPage
      section={section}
      left={
        <div>
          <div className="hand" style={{ fontSize: 24 }}>على الهامش</div>
          <div className="card" style={{ marginTop: 12 }}>
            <div className="row">
              <div className="grow">
                <div className="t1">لمّة الشهر</div>
                <div className="t2">٢٦ ديسمبر · بيت عم محمود</div>
              </div>
              <span className="chip chip--gold">قريب</span>
            </div>
            <div className="row">
              <div className="grow">
                <div className="t1">عيد ميلاد ست سعاد</div>
                <div className="t2">٣ يناير · فرع نادية</div>
              </div>
              <span className="chip">تذكير</span>
            </div>
          </div>
          <div className="small" style={{ marginTop: 12, lineHeight: 2 }}>
            اللي جاي وآخر ذكرى اتضافت بيتحدّثوا من التقويم والذكريات. كارت تفعيل الأعضاء بيظهر
            للأدمن بس.
          </div>
        </div>
      }
    >
      <form className="card" onSubmit={publish}>
        <textarea
          value={body}
          onChange={(e) => setBody(e.target.value)}
          placeholder="اكتب حاجة للعيلة…"
          rows={2}
          style={{ width: '100%', border: 0, background: 'transparent', resize: 'vertical', fontFamily: 'inherit', fontSize: 15 }}
        />
        <div style={{ display: 'flex', alignItems: 'center', gap: 10, marginTop: 8, flexWrap: 'wrap' }}>
          <ImagePicker value={images} onChange={setImages} />
          <div style={{ flex: 1 }} />
          <button className="btn btn--gold" type="submit" disabled={busy || !body.trim()}>
            {busy ? 'بننشر…' : 'انشر'}
          </button>
        </div>
      </form>

      {error && <div className="form-error">{error}</div>}

      <div style={{ marginTop: 14 }}>
        {items.length === 0 && <div className="small">لسه مفيش كلام هنا. أول بوست يبقى منك.</div>}
        {items.map((post) => (
          <article key={post.id} className="card" style={{ marginBottom: 12 }}>
            <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
              <div style={{ fontFamily: 'var(--font-display)', fontWeight: 700, fontSize: 17 }}>{post.authorName}</div>
              <div className="tiny">{when(post.createdAt)}</div>
              {post.mine && <span className="chip">بوستك</span>}
            </div>
            <p style={{ marginTop: 8, fontSize: 15, lineHeight: 1.9 }}>{post.body}</p>
            {post.imageIds.length > 0 && (
              <div style={{ display: 'flex', gap: 6, marginTop: 8, flexWrap: 'wrap' }}>
                {post.imageIds.map((id) => <Photo key={id} imageId={id} size={140} />)}
              </div>
            )}
            <div style={{ display: 'flex', alignItems: 'center', gap: 14, marginTop: 10 }}>
              <button className="chip" onClick={() => like(post)} style={{ cursor: 'pointer', border: '1px solid rgba(196,154,78,.45)' }}>
                ♥ {post.reactions}
              </button>
              <span className="tiny">{post.comments} تعليقات</span>
            </div>
            <div style={{ display: 'flex', gap: 8, marginTop: 8 }}>
              <input
                value={comment[post.id] ?? ''}
                onChange={(e) => setComment((current) => ({ ...current, [post.id]: e.target.value }))}
                placeholder="اكتب تعليق…"
                style={{ flex: 1, height: 38, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', background: 'rgba(255,255,255,.5)', padding: '0 10px' }}
              />
              <button className="btn btn--ghost" onClick={() => addComment(post)}>علّق</button>
            </div>
          </article>
        ))}
      </div>
    </SectionPage>
  );
}
