import { useEffect, useState } from 'react';
import { directory, type TrustRow } from '../../api/endpoints';
import { SECTIONS } from '../../sections';
import { SectionPage } from './SectionPage';
import { TrustLeft } from '../../components/leftpages';

const section = SECTIONS.find((s) => s.key === 'trust')!;
const CATEGORIES = [
  { key: '', label: 'الكل' },
  { key: 'Doctor', label: 'دكاترة' },
  { key: 'Tradesman', label: 'صنايعية' },
  { key: 'Restaurant', label: 'مطاعم' },
];

export function TrustPage() {
  const [rows, setRows] = useState<TrustRow[]>([]);
  const [category, setCategory] = useState('');
  const [form, setForm] = useState({ name: '', area: '', phone: '', note: '' });
  const [kind, setKind] = useState('Doctor');
  const [error, setError] = useState<string | null>(null);

  async function load(filter = category) {
    try {
      setRows(await directory.trust(filter || undefined));
    } catch {
      setError('الدليل مش راضي يفتح.');
    }
  }

  useEffect(() => {
    void load('');
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  async function add(event: React.FormEvent) {
    event.preventDefault();
    if (!form.name.trim()) return;
    try {
      await directory.addTrust({ category: kind, name: form.name, area: form.area || undefined, phone: form.phone || undefined, note: form.note || undefined });
      setForm({ name: '', area: '', phone: '', note: '' });
      await load();
    } catch {
      setError('التوصية متسجلتش.');
    }
  }

  return (
    <SectionPage section={section} left={<TrustLeft />}>
      <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap' }}>
        {CATEGORIES.map((item) => (
          <button key={item.key} className={`yearchip ${category === item.key ? 'on' : ''}`}
            onClick={() => { setCategory(item.key); void load(item.key); }}>{item.label}</button>
        ))}
      </div>

      <div style={{ marginTop: 12 }}>
        {rows.map((row) => (
          <div key={row.id} className="card" style={{ marginBottom: 8 }}>
            <div style={{ display: 'flex', alignItems: 'baseline', gap: 8 }}>
              <div className="t1">{row.name}</div>
              <span className="chip">{row.category === 'Doctor' ? 'دكتور' : row.category === 'Tradesman' ? 'صنايعي' : row.category === 'Restaurant' ? 'مطعم' : 'حاجة تانية'}</span>
            </div>
            <div className="t2">{row.area ?? ''}{row.phone ? ` · ${row.phone}` : ''}</div>
            {row.note && <p className="small" style={{ marginTop: 6 }}>{row.note}</p>}
            <div className="tiny" style={{ marginTop: 6 }}>جرّبه: {row.usedByName}</div>
          </div>
        ))}
        {rows.length === 0 && <div className="small">مفيش توصيات في القسم ده لسه.</div>}
      </div>

      <form className="card" style={{ marginTop: 12 }} onSubmit={add}>
        <div className="small" style={{ color: '#4a4034' }}>ضيف حاجة جرّبتها بنفسك</div>
        <div style={{ display: 'flex', gap: 8, marginTop: 8, flexWrap: 'wrap' }}>
          <select value={kind} onChange={(e) => setKind(e.target.value)} style={{ height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 8px', background: 'rgba(255,255,255,.6)' }}>
            <option value="Doctor">دكتور</option>
            <option value="Tradesman">صنايعي</option>
            <option value="Restaurant">مطعم</option>
            <option value="Other">حاجة تانية</option>
          </select>
          <input value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} placeholder="الاسم"
            style={{ flex: 1, minWidth: 140, height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 10px', background: 'rgba(255,255,255,.6)' }} />
          <input value={form.area} onChange={(e) => setForm({ ...form, area: e.target.value })} placeholder="المنطقة"
            style={{ width: 130, height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 10px', background: 'rgba(255,255,255,.6)' }} />
          <input value={form.phone} onChange={(e) => setForm({ ...form, phone: e.target.value })} placeholder="تليفون"
            dir="ltr" style={{ width: 140, height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 10px', background: 'rgba(255,255,255,.6)' }} />
          <button className="btn btn--gold" type="submit">أضف</button>
        </div>
        <input value={form.note} onChange={(e) => setForm({ ...form, note: e.target.value })} placeholder="جرّبته إمتى وليه تنصح بيه؟"
          style={{ width: '100%', height: 40, marginTop: 8, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 10px', background: 'rgba(255,255,255,.6)' }} />
      </form>
      {error && <div className="form-error">{error}</div>}
    </SectionPage>
  );
}
