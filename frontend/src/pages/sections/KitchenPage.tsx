import { useEffect, useState } from 'react';
import { dishes, type Dish, type SectionFilter } from '../../api/endpoints';
import { Filters } from '../../components/Filters';
import { Engagement } from '../../components/Engagement';
import { ImagePicker } from '../../components/ImagePicker';
import { Photo } from '../../components/Photo';
import { SECTIONS } from '../../sections';
import { SectionPage } from './SectionPage';
import { KitchenLeft } from '../../components/leftpages';

const section = SECTIONS.find((s) => s.key === 'kitchen')!;

export function KitchenPage() {
  const [items, setItems] = useState<Dish[]>([]);
  const [name, setName] = useState('');
  const [note, setNote] = useState('');
  const [images, setImages] = useState<string[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [filter, setFilter] = useState<SectionFilter>({});

  async function load() {
    try {
      setItems(await dishes.list(filter));
    } catch {
      setError('المطبخ مش راضي يفتح دلوقتي.');
    }
  }

  useEffect(() => {
    void load();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [filter]);

  async function add(event: React.FormEvent) {
    event.preventDefault();
    if (!name.trim() || images.length === 0) return;
    setBusy(true);
    try {
      await dishes.add(name.trim(), images[0], note.trim() || undefined);
      setName('');
      setNote('');
      setImages([]);
      await load();
    } catch {
      setError('الطبق متسجلش. لازم صورة واسم.');
    } finally {
      setBusy(false);
    }
  }

  const winner = items.length > 0 ? [...items].sort((a, b) => b.votes - a.votes)[0] : null;

  return (
    <SectionPage
      section={section}
      left={<KitchenLeft />}
    >
      {winner && (
        <div className="card" style={{ display: 'flex', gap: 14, alignItems: 'center' }}>
          <Photo imageId={winner.imageId} size={150} />
          <div>
            <span className="chip chip--gold">طبق الأسبوع</span>
            <div style={{ fontFamily: 'var(--font-display)', fontWeight: 700, fontSize: 24, marginTop: 6 }}>{winner.name}</div>
            <div className="small">{winner.ownerName} · {winner.votes} صوت</div>
            <button className="btn btn--ghost" style={{ marginTop: 8 }} onClick={() => dishes.vote(winner.id).then(load)}>
              {winner.votedByMe ? 'شيل صوتك' : 'صوّت للطبق'}
            </button>
          </div>
        </div>
      )}

      <form className="composer" style={{ marginTop: 14 }} onSubmit={add}>
        <div className="small" style={{ color: '#4a4034' }}>أضف طبق</div>
        <div style={{ display: 'flex', gap: 8, marginTop: 8, flexWrap: 'wrap' }}>
          <input value={name} onChange={(e) => setName(e.target.value)} placeholder="اسم الطبق" style={{ flex: 1, minWidth: 160, height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 10px', background: 'rgba(255,255,255,.6)' }} />
          <input value={note} onChange={(e) => setNote(e.target.value)} placeholder="ملاحظة (اختياري)" style={{ flex: 2, minWidth: 180, height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 10px', background: 'rgba(255,255,255,.6)' }} />
        </div>
        <div style={{ display: 'flex', gap: 10, alignItems: 'center', marginTop: 10, flexWrap: 'wrap' }}>
          <ImagePicker value={images} onChange={setImages} label="صورة الطبق" />
          <div style={{ flex: 1 }} />
          <button className="btn btn--gold" type="submit" disabled={busy || !name.trim() || images.length === 0}>
            {busy ? 'بيسجّل…' : 'أضف'}
          </button>
        </div>
      </form>

      <Filters section="kitchen" value={filter} onChange={setFilter} />

      {error && <div className="form-error">{error}</div>}

      <div style={{ marginTop: 12 }}>
        {items.map((dish) => (
          <div key={dish.id} className="dishrow-wrap" style={{ borderBottom: '1px solid rgba(120,100,70,.16)' }}>
            <div className="dishrow" style={{ borderBottom: 0 }}>
              <Photo imageId={dish.imageId} size={54} />
              <div className="grow">
                <div className="t1">{dish.name}</div>
                <div className="t2">{dish.ownerName}{dish.note ? ` · ${dish.note}` : ''}</div>
              </div>
              <span className="chip">{dish.votes} صوت</span>
              <button className="btn btn--ghost" onClick={() => dishes.vote(dish.id).then(load)} style={{ padding: '5px 11px', fontSize: 12 }}>
                {dish.votedByMe ? 'شيل' : 'صوّت'}
              </button>
            </div>
            <Engagement target="dish" id={dish.id} likes={dish.likes} comments={dish.comments}
              likedByMe={dish.likedByMe} onChanged={load} />
          </div>
        ))}
        {items.length === 0 && <div className="small">مفيش أطباق الأسبوع ده. ابدأ بطبقك.</div>}
      </div>
    </SectionPage>
  );
}
