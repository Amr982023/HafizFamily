import { useEffect, useMemo, useState } from 'react';
import { tree, type Person, type PersonPage } from '../../api/endpoints';
import { useAuth } from '../../auth/AuthContext';
import { PersonPanel } from '../../components/tree/PersonPanel';
import { TreeCanvas } from '../../components/tree/TreeCanvas';
import { TreeImportPanel } from '../../components/tree/TreeImportPanel';
import { FramedVideo } from '../../components/FramedVideo';
import { buildLayout } from '../../components/tree/layout';
import { SECTIONS } from '../../sections';
import { SectionPage } from './SectionPage';

const section = SECTIONS.find((s) => s.key === 'tree')!;

/** The person fields the panel saves on their own, without touching the rest. */
type PersonPatch = { photoImageId?: string | null; spouseName?: string | null; gender?: 'Male' | 'Female' | null };

export function TreePage() {
  const { member } = useAuth();
  const isAdmin = member?.role === 'Admin';

  const [people, setPeople] = useState<Person[]>([]);
  const [open, setOpen] = useState<PersonPage | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [importing, setImporting] = useState(false);
  const [form, setForm] = useState({ fullName: '', parentPersonId: '', relation: '', spouseName: '', gender: '' });

  const layout = useMemo(() => buildLayout(people), [people]);

  async function load() {
    try {
      setPeople(await tree.all());
      setError(null);
    } catch {
      setError('الشجرة مش راضية تفتح دلوقتي.');
    }
  }

  useEffect(() => {
    void load();
  }, []);

  async function select(person: Person) {
    try {
      setOpen(await tree.person(person.id));
    } catch {
      setError('صفحة الشخص مش راضية تفتح.');
    }
  }

  /**
   * A save sends only the field it changes, then reads the person back. If the value did not
   * stick, say so: a save that silently does nothing is worse than one that fails.
   */
  async function savePerson(
    patch: PersonPatch,
    took: (person: Person) => boolean,
    failure: string,
  ) {
    if (!open) return;
    const id = open.person.id;
    try {
      await tree.update(id, patch);
      await load();
      const fresh = await tree.person(id);
      setOpen(fresh);
      setError(took(fresh.person) ? null : 'التغيير مش راضي يتحفظ على السيرفر.');
    } catch {
      setError(failure);
    }
  }

  const setPhoto = (imageId: string | null) =>
    savePerson({ photoImageId: imageId }, (person) => (person.photoImageId ?? '') === (imageId ?? ''), 'الصورة مش راضية تتسجل.');

  const setGender = (gender: 'Male' | 'Female' | null) =>
    savePerson({ gender }, (person) => person.gender === gender, 'الجنس مش راضي يتسجل.');

  const setSpouse = (name: string | null) =>
    savePerson({ spouseName: name }, (person) => (person.spouseName ?? '') === (name ?? ''), 'اسم الزوج/الزوجة مش راضي يتسجل.');

  async function add(event: React.FormEvent) {
    event.preventDefault();
    if (!form.fullName.trim()) return;
    setError(null);
    setNotice(null);
    const gender: 'Male' | 'Female' | null =
      form.gender === 'Male' || form.gender === 'Female' ? form.gender : null;
    const payload = {
      fullName: form.fullName.trim(),
      parentPersonId: form.parentPersonId || null,
      relation: form.relation || null,
      spouseName: form.spouseName.trim() || null,
      gender,
    };
    try {
      if (isAdmin) {
        await tree.add(payload);
        setNotice('اتضاف في الشجرة.');
      } else {
        await tree.suggest({
          fullName: payload.fullName,
          parentPersonId: payload.parentPersonId,
          relation: payload.relation ?? undefined,
        });
        setNotice('اتسجل كاقتراح، ومستني الأدمن يراجعه.');
      }
      setForm({ fullName: '', parentPersonId: '', relation: '', spouseName: '', gender: '' });
      await load();
    } catch {
      setError('مش هينفع نضيف الاسم ده.');
    }
  }

  return (
    // The frame is placed by this page itself, below the importer button, so the layout
    // must not add a second one.
    <SectionPage section={section} wide video={false}>
      <div className="tree-head">
        <span className="chip chip--gold">{people.length} شخص</span>
        <span className="chip">{layout.roots} فرع</span>
        <span className="chip">{layout.generations} أجيال</span>
      </div>
      <div className="tree-tip">اسحب الشجرة · قرّب بإصبعين · دوس على أي وجه تفتح صفحته</div>

      {people.length === 0 ? (
        <div className="card small">الشجرة فاضية. ابدأ بالجد، أو استورد الأسماء كلها مرة واحدة.</div>
      ) : (
        <TreeCanvas layout={layout} selectedId={open?.person.id ?? null} onSelect={select} />
      )}

      <form className="card" style={{ marginTop: 16 }} onSubmit={add}>
        <div className="small" style={{ color: '#4a4034' }}>
          {isAdmin ? 'أضف اسم للشجرة' : 'اقترح اسم — الأدمن بيراجعه قبل ما يتضاف'}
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
          <input value={form.spouseName} onChange={(e) => setForm({ ...form, spouseName: e.target.value })} placeholder="اسم الزوج/الزوجة"
            style={{ width: 160, height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 10px', background: 'rgba(255,255,255,.6)' }} />
          <select value={form.gender} onChange={(e) => setForm({ ...form, gender: e.target.value })} aria-label="الجنس"
            style={{ width: 110, height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 8px', background: 'rgba(255,255,255,.6)' }}>
            <option value="">الجنس؟</option>
            <option value="Male">ذكر</option>
            <option value="Female">أنثى</option>
          </select>
          <button className="btn btn--gold" type="submit">أضف</button>
        </div>
      </form>

      {isAdmin && (
        <div style={{ marginTop: 16 }}>
          {importing ? (
            <>
              <TreeImportPanel onImported={load} />
              <button className="btn btn--ghost" type="button" onClick={() => setImporting(false)} style={{ marginTop: 8 }}>
                اقفل الاستيراد
              </button>
            </>
          ) : (
            <button className="btn btn--ghost" type="button" onClick={() => setImporting(true)}>
              استيراد أسماء العيلة
            </button>
          )}
        </div>
      )}

      <FramedVideo />

      {error && <div className="form-error">{error}</div>}
      {notice && <div className="form-ok">{notice}</div>}

      {open && (
        <aside className="tree-panel" aria-label="صفحة الشخص">
          <PersonPanel
            page={open}
            canEdit={isAdmin}
            onSelect={select}
            onPhoto={setPhoto}
            onSpouse={setSpouse}
            onGender={setGender}
            onClose={() => setOpen(null)}
          />
        </aside>
      )}
    </SectionPage>
  );
}
