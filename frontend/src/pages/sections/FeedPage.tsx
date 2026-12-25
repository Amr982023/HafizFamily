import { useEffect, useState } from 'react';
import { posts, type Post, type SectionFilter } from '../../api/endpoints';
import { Filters } from '../../components/Filters';
import { Engagement } from '../../components/Engagement';
import { ImagePicker } from '../../components/ImagePicker';
import { Photo } from '../../components/Photo';
import { SECTIONS } from '../../sections';
import { SectionPage } from './SectionPage';
import { FeedLeft } from '../../components/leftpages';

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
  const [filter, setFilter] = useState<SectionFilter>({});

  async function load() {
    try {
      setItems(await posts.list(20, filter));
    } catch {
      setError('مش قادرين نجيب المنشورات دلوقتي.');
    }
  }

  useEffect(() => {
    void load();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [filter]);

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
      setError('المنشور مطلعش. جرّب تاني.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <SectionPage
      section={section}
      left={<FeedLeft />}
    >
      <form className="composer" onSubmit={publish}>
        <textarea
          value={body}
          onChange={(e) => setBody(e.target.value)}
          placeholder="اكتب حاجة للعيلة…"
          rows={2}
          style={{ width: '100%', border: 0, background: 'transparent', resize: 'vertical', fontFamily: 'inherit', fontSize: 15 }}
        />
        <div className="composer__row">
          <ImagePicker value={images} onChange={setImages} />
          <div style={{ flex: 1 }} />
          <button className="btn btn--gold" type="submit" disabled={busy || !body.trim()}>
            {busy ? 'بننشر…' : 'انشر'}
          </button>
        </div>
      </form>

      <Filters section="feed" value={filter} onChange={setFilter} />

      {error && <div className="form-error">{error}</div>}

      <div style={{ marginTop: 14 }}>
        {items.length === 0 && <div className="small">لسه مفيش كلام هنا. أول منشور يبقى منك.</div>}
        {items.map((post) => (
          <article key={post.id} className="post">
            <div className="post__head">
              <div className="post__author">{post.authorName}</div>
              <div className="tiny">{when(post.createdAt)}</div>
              {post.mine && <span className="chip">منشورك</span>}
            </div>
            <p className="post__body">{post.body}</p>
            {post.imageIds.length > 0 && (
              <div style={{ display: 'flex', gap: 6, marginTop: 8, flexWrap: 'wrap' }}>
                {post.imageIds.map((id) => <Photo key={id} imageId={id} size={140} />)}
              </div>
            )}
            <Engagement target="post" id={post.id} likes={post.reactions} comments={post.comments}
              likedByMe={post.likedByMe} onChanged={load} />
          </article>
        ))}
      </div>
    </SectionPage>
  );
}
