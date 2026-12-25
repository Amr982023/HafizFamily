import { useEffect, useState } from 'react';
import { market, type MarketRow } from '../../api/endpoints';
import { ImagePicker } from '../../components/ImagePicker';
import { Photo } from '../../components/Photo';
import { SECTIONS } from '../../sections';
import { SectionPage } from './SectionPage';
import { MarketLeft } from '../../components/leftpages';

const section = SECTIONS.find((s) => s.key === 'market')!;

export function MarketPage() {
  const [rows, setRows] = useState<MarketRow[]>([]);
  const [form, setForm] = useState({ title: '', description: '', price: '', lendOnly: false });
  const [images, setImages] = useState<string[]>([]);
  const [error, setError] = useState<string | null>(null);

  async function load() {
    try {
      setRows(await market.list());
    } catch {
      setError('السوق مش راضي يفتح.');
    }
  }

  useEffect(() => {
    void load();
  }, []);

  async function add(event: React.FormEvent) {
    event.preventDefault();
    if (!form.title.trim()) return;
    try {
      await market.create({
        title: form.title,
        description: form.description || undefined,
        price: form.price ? Number(form.price) : null,
        lendOnly: form.lendOnly,
        imageId: images[0] ?? null,
      });
      setForm({ title: '', description: '', price: '', lendOnly: false });
      setImages([]);
      await load();
    } catch {
      setError('الإعلان متسجلش.');
    }
  }

  return (
    <SectionPage section={section} left={<MarketLeft />}>
      {error && <div className="form-error">{error}</div>}
      <div>
        {rows.map((row) => (
          <div key={row.id} className="card" style={{ marginBottom: 8, display: 'flex', gap: 12 }}>
            {row.imageId && <Photo imageId={row.imageId} size={72} />}
            <div className="grow">
              <div style={{ display: 'flex', alignItems: 'baseline', gap: 8 }}>
                <div className="t1">{row.title}</div>
                {row.lendOnly ? <span className="chip">للإعارة</span> : row.price ? <span className="chip chip--gold">{row.price} ج.م</span> : null}
              </div>
              {row.description && <p className="small" style={{ marginTop: 4 }}>{row.description}</p>}
              <div className="tiny" style={{ marginTop: 4 }}>{row.ownerName} · {row.status === 'Open' ? 'متاح' : row.status === 'Reserved' ? 'محجوز' : 'اتقفل'}</div>
            </div>
            {row.mine && (
              <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
                <button className="btn btn--ghost" style={{ padding: '4px 10px', fontSize: 11 }} onClick={() => market.setStatus(row.id, 'Reserved').then(load)}>احجزه</button>
                <button className="btn btn--ghost" style={{ padding: '4px 10px', fontSize: 11 }} onClick={() => market.setStatus(row.id, 'Closed').then(load)}>اقفله</button>
              </div>
            )}
          </div>
        ))}
        {rows.length === 0 && <div className="small">السوق فاضي. اعرض حاجة للبيع أو للإعارة.</div>}
      </div>

      <form className="card" style={{ marginTop: 12 }} onSubmit={add}>
        <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
          <input value={form.title} onChange={(e) => setForm({ ...form, title: e.target.value })} placeholder="اسم الحاجة"
            style={{ flex: 1, minWidth: 150, height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 10px', background: 'rgba(255,255,255,.6)' }} />
          <input value={form.price} onChange={(e) => setForm({ ...form, price: e.target.value })} placeholder="السعر (سيبها فاضية لو للإعارة)" type="number"
            style={{ width: 200, height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 10px', background: 'rgba(255,255,255,.6)' }} />
          <label className="small" style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
            <input type="checkbox" checked={form.lendOnly} onChange={(e) => setForm({ ...form, lendOnly: e.target.checked })} /> للإعارة
          </label>
        </div>
        <input value={form.description} onChange={(e) => setForm({ ...form, description: e.target.value })} placeholder="تفاصيل"
          style={{ width: '100%', height: 40, marginTop: 8, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 10px', background: 'rgba(255,255,255,.6)' }} />
        <div style={{ display: 'flex', gap: 10, alignItems: 'center', marginTop: 10, flexWrap: 'wrap' }}>
          <ImagePicker value={images} onChange={setImages} label="صورة" />
          <div style={{ flex: 1 }} />
          <button className="btn btn--gold" type="submit">اعرض</button>
        </div>
      </form>
    </SectionPage>
  );
}
