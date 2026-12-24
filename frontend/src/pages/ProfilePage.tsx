import { useState } from 'react';
import { Link } from 'react-router-dom';
import { profile } from '../api/endpoints';
import { useAuth } from '../auth/AuthContext';
import { Notebook } from '../layout/Notebook';
import { SECTIONS } from '../sections';

export function ProfilePage() {
  const { member, refreshMember } = useAuth();
  const [form, setForm] = useState({
    branch: '', relation: '', birthDate: '', city: '', phone: '',
    numbersOptIn: false, mapOptIn: false,
  });
  const [saved, setSaved] = useState(false);

  async function save(event: React.FormEvent) {
    event.preventDefault();
    await profile.update({
      branch: form.branch || null,
      relation: form.relation || null,
      birthDate: form.birthDate || null,
      city: form.city || null,
      phone: form.phone || null,
      numbersOptIn: form.numbersOptIn,
      mapOptIn: form.mapOptIn,
    });
    await refreshMember();
    setSaved(true);
  }

  return (
    <Notebook
      active={'feed'}
      left={
        <div>
          <div className="hand" style={{ fontSize: 24 }}>ليه بنسأل ده؟</div>
          <div className="small" style={{ marginTop: 10, lineHeight: 2 }}>
            تاريخ الميلاد بيغذّي التقويم والتذكيرات من غير ما حد يكتبه تاني. الفرع بيحدد مكانك في
            الشجرة. المدينة بتظهر على الخريطة لو فعّلت الاختيار.
          </div>
        </div>
      }
    >
      <div style={{ display: 'flex', alignItems: 'flex-start', gap: 10 }}>
        <div style={{ flex: 1 }}>
          <h1 className="sec-title">بروفايلي</h1>
          <p className="sec-sub">{member?.fullName} · {member?.email}</p>
        </div>
        <Link to="/" className="chip">رجوع للبيت</Link>
      </div>

      <form className="card" style={{ marginTop: 16 }} onSubmit={save}>
        <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
          <div className="field" style={{ flex: 1, minWidth: 150 }}>
            <label>الفرع</label>
            <input value={form.branch} onChange={(e) => setForm({ ...form, branch: e.target.value })} placeholder="فرع عم محمود…" />
          </div>
          <div className="field" style={{ flex: 1, minWidth: 150 }}>
            <label>صلة القرابة</label>
            <input value={form.relation} onChange={(e) => setForm({ ...form, relation: e.target.value })} placeholder="ابن، حفيد، …" />
          </div>
        </div>
        <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
          <div className="field" style={{ flex: 1, minWidth: 150 }}>
            <label>تاريخ الميلاد</label>
            <input type="date" value={form.birthDate} onChange={(e) => setForm({ ...form, birthDate: e.target.value })} dir="ltr" />
          </div>
          <div className="field" style={{ flex: 1, minWidth: 150 }}>
            <label>المدينة</label>
            <input value={form.city} onChange={(e) => setForm({ ...form, city: e.target.value })} placeholder="القاهرة…" />
          </div>
        </div>
        <div className="field">
          <label>الموبايل</label>
          <input value={form.phone} onChange={(e) => setForm({ ...form, phone: e.target.value })} dir="ltr" />
        </div>
        <div style={{ display: 'flex', gap: 18, marginTop: 12, flexWrap: 'wrap' }}>
          <label className="small" style={{ display: 'flex', gap: 6, alignItems: 'center' }}>
            <input type="checkbox" checked={form.numbersOptIn} onChange={(e) => setForm({ ...form, numbersOptIn: e.target.checked })} />
            رقمي يظهر في دليل الأرقام
          </label>
          <label className="small" style={{ display: 'flex', gap: 6, alignItems: 'center' }}>
            <input type="checkbox" checked={form.mapOptIn} onChange={(e) => setForm({ ...form, mapOptIn: e.target.checked })} />
            مدينتي تظهر على الخريطة
          </label>
        </div>
        <div style={{ marginTop: 16 }}>
          <button className="btn btn--gold" type="submit">احفظ</button>
          {saved && <span className="small" style={{ marginInlineStart: 10, color: '#2f5f5c' }}>اتحفظ.</span>}
        </div>
      </form>

      <div className="small" style={{ marginTop: 14 }}>
        الأقسام: {SECTIONS.map((s) => s.label).join(' · ')}
      </div>
    </Notebook>
  );
}
