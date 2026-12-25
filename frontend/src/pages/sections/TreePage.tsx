import { useEffect, useState } from 'react';
import { tree, type Person, type PersonPage } from '../../api/endpoints';
import { useAuth } from '../../auth/AuthContext';
import { SECTIONS } from '../../sections';
import { SectionPage } from './SectionPage';

const section = SECTIONS.find((s) => s.key === 'tree')!;

export function TreePage() {
  const { member } = useAuth();
  const [people, setPeople] = useState<Person[]>([]);
  const [open, setOpen] = useState<PersonPage | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [form, setForm] = useState({ fullName: '', parentPersonId: '', relation: '' });

  async function load() {
    try {
      setPeople(await tree.all());
    } catch {
      setError('الشجرة مش راضية تفتح دلوقتي.');
    }
  }

  useEffect(() => {
    void load();
  }, []);

  async function select(person: Person) {
    setOpen(await tree.person(person.id));
  }

  async function add(event: React.FormEvent) {
    event.preventDefault();
    if (!form.fullName.trim()) return;
    setError(null);
    setNotice(null);
    const payload = {
      fullName: form.fullName.trim(),
      parentPersonId: form.parentPersonId || null,
      relation: form.relation || null,
    };
    try {
      if (member?.role === 'Admin') {
        await tree.add(payload);
        setNotice('اتضاف في الشجرة.');
      } else {
        await tree.suggest({ fullName: payload.fullName, parentPersonId: payload.parentPersonId, relation: payload.relation ?? undefined });
        setNotice('اتسجل كاقتراح، ومستني الأدمن يراجعه.');
      }
      setForm({ fullName: '', parentPersonId: '', relation: '' });
      await load();
    } catch {
      setError('مش هينفع نضيف الاسم ده.');
    }
  }

  const roots = people.filter((p) => !p.parentPersonId);
  const childrenOf = (id: string) => people.filter((p) => p.parentPersonId === id);

  const depthOf = (person: Person): number => {
    let depth = 1;
    let current: Person | undefined = person;
    while (current?.parentPersonId) {
      current = people.find((p) => p.id === current!.parentPersonId);
      depth += 1;
      if (depth > 12) break;
    }
    return depth;
  };
  const generations = people.length === 0 ? 0 : Math.max(...people.map(depthOf));

  function render(person: Person, depth: number): React.ReactNode {
    return (
      <div key={person.id} style={{ marginInlineStart: depth * 18, marginTop: 6 }}>
        <button
          onClick={() => select(person)}
          className="card"
          style={{ display: 'inline-flex', alignItems: 'center', gap: 8, padding: '6px 12px', cursor: 'pointer', textAlign: 'right' }}
        >
          <span style={{ fontFamily: 'var(--font-display)', fontWeight: 700, fontSize: 15 }}>{person.fullName}</span>
          {person.relation && <span className="tiny">{person.relation}</span>}
          {person.birthYear && <span className="tiny">{person.birthYear}</span>}
        </button>
        <div>{childrenOf(person.id).map((child) => render(child, depth + 1))}</div>
      </div>
    );
  }

  return (
    <SectionPage
      section={section}
      left={
        open ? (
          <div>
            <div className="hand" style={{ fontSize: 24 }}>صفحة الشخص</div>
            <div className="card" style={{ marginTop: 10 }}>
              <div style={{ fontFamily: 'var(--font-display)', fontWeight: 700, fontSize: 22 }}>{open.person.fullName}</div>
              <div className="small">
                {open.person.relation ?? 'من العيلة'}
                {open.person.city ? ` · ${open.person.city}` : ''}
                {open.person.birthYear ? ` · ${open.person.birthYear}` : ''}
                {open.person.deathYear ? ` – ${open.person.deathYear}` : ''}
              </div>
              {open.person.note && <p className="small" style={{ marginTop: 8 }}>{open.person.note}</p>}
              <hr style={{ border: 0, borderTop: '1px dotted rgba(110,100,85,.4)', margin: '10px 0' }} />
              <div className="small">أولاد: {open.children.length} · إخوات: {open.siblings.length}</div>
              {open.children.length > 0 && (
                <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap', marginTop: 8 }}>
                  {open.children.map((child) => <span key={child.id} className="chip">{child.fullName}</span>)}
                </div>
              )}
            </div>
          </div>
        ) : (
          <div>
            <div className="hand" style={{ fontSize: 23 }}>الشجرة بالأرقام</div>
            <div className="row"><div className="grow"><div className="t2">أشخاص في الشجرة</div></div><span className="chip">{people.length}</span></div>
            <div className="row"><div className="grow"><div className="t2">فروع</div></div><span className="chip">{roots.length}</span></div>
            <div className="row"><div className="grow"><div className="t2">أجيال</div></div><span className="chip">{generations}</span></div>
            <div className="small" style={{ marginTop: 10, lineHeight: 2 }}>
              اضغط على أي اسم تفتح صفحته هنا: فروعه، وإخواته، ومعلوماته.
            </div>
          </div>
        )
      }
    >
      <div>{roots.map((root) => render(root, 0))}</div>
      {people.length === 0 && <div className="small">الشجرة فاضية. ابدأ بالجد.</div>}

      <form className="card" style={{ marginTop: 16 }} onSubmit={add}>
        <div className="small" style={{ color: '#4a4034' }}>
          {member?.role === 'Admin' ? 'أضف اسم للشجرة' : 'اقترح اسم — الأدمن بيراجعه قبل ما يتضاف'}
        </div>
        <div style={{ display: 'flex', gap: 8, marginTop: 8, flexWrap: 'wrap' }}>
          <input value={form.fullName} onChange={(e) => setForm({ ...form, fullName: e.target.value })} placeholder="الاسم"
            style={{ flex: 1, minWidth: 150, height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 10px', background: 'rgba(255,255,255,.6)' }} />
          <select value={form.parentPersonId} onChange={(e) => setForm({ ...form, parentPersonId: e.target.value })}
            style={{ minWidth: 150, height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 8px', background: 'rgba(255,255,255,.6)' }}>
            <option value="">تحت مين؟</option>
            {people.map((p) => <option key={p.id} value={p.id}>{p.fullName}</option>)}
          </select>
          <input value={form.relation} onChange={(e) => setForm({ ...form, relation: e.target.value })} placeholder="صلة القرابة"
            style={{ width: 140, height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 10px', background: 'rgba(255,255,255,.6)' }} />
          <button className="btn btn--gold" type="submit">أضف</button>
        </div>
      </form>
      {error && <div className="form-error">{error}</div>}
      {notice && <div className="form-ok">{notice}</div>}
    </SectionPage>
  );
}
