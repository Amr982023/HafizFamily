import { useEffect, useRef, useState } from 'react';
import type { Person, PersonPage } from '../../api/endpoints';
import { uploadImage } from '../../api/endpoints';
import { useImageUrl } from '../../hooks/useImage';
import { initialsOf } from './layout';
import { spousePageLine } from './words';

interface PersonPanelProps {
  page: PersonPage;
  canEdit: boolean;
  onSelect: (person: Person) => void;
  onPhoto: (imageId: string | null) => void;
  onSpouse: (name: string | null) => Promise<void>;
  onGender: (gender: 'Male' | 'Female' | null) => Promise<void>;
  onClose?: () => void;
}

/** The page a person opens: their face, their line, and the people hanging off them. */
export function PersonPanel({ page, canEdit, onSelect, onPhoto, onSpouse, onGender, onClose }: PersonPanelProps) {
  const { person, children, siblings } = page;
  const face = useImageUrl(person.photoImageId, false);

  const years = [person.birthYear, person.deathYear].filter((year) => year !== null && year !== undefined);

  return (
    <div>
      <div className="person__head">
        <div className="hand" style={{ fontSize: 22, flex: 1 }}>صفحة الشخص</div>
        {onClose && (
          <button type="button" className="person__close" onClick={onClose} aria-label="اقفل">×</button>
        )}
      </div>

      <div className="card" style={{ marginTop: 10 }}>
        <div className="person__top">
          <div className="person__face">
            {face ? <img src={face} alt="" /> : <span className="tree__initials" style={{ fontSize: 30 }}>{initialsOf(person.fullName)}</span>}
          </div>
          <div style={{ minWidth: 0 }}>
            <div style={{ fontFamily: 'var(--font-display)', fontWeight: 700, fontSize: 21, lineHeight: 1.3 }}>{person.fullName}</div>
            <div className="small">
              {person.relation ?? 'من العيلة'}
              {person.city ? ` · ${person.city}` : ''}
            </div>
            {years.length > 0 && <div className="tiny" style={{ marginTop: 2 }}>{years.join(' – ')}</div>}
            {person.spouseName && (
              <div className="hand" style={{ fontSize: 14, marginTop: 4 }}>{spousePageLine(person)}</div>
            )}
          </div>
        </div>

        {person.note && <p className="small" style={{ marginTop: 10 }}>{person.note}</p>}

        <hr style={{ border: 0, borderTop: '1px dotted rgba(110,100,85,.4)', margin: '10px 0' }} />
        <div className="small">أولاد: {children.length} · إخوات: {siblings.length}</div>

        {children.length > 0 && (
          <div className="person__chips">
            {children.map((child) => (
              <button key={child.id} type="button" className="chip" onClick={() => onSelect(child)}>{child.fullName}</button>
            ))}
          </div>
        )}

        {siblings.length > 0 && (
          <>
            <div className="tiny" style={{ marginTop: 10 }}>إخواته</div>
            <div className="person__chips">
              {siblings.map((sibling) => (
                <button key={sibling.id} type="button" className="chip" onClick={() => onSelect(sibling)}>{sibling.fullName}</button>
              ))}
            </div>
          </>
        )}

        {canEdit && (
          <>
            <hr style={{ border: 0, borderTop: '1px dotted rgba(110,100,85,.4)', margin: '12px 0 8px' }} />
            <SpouseField value={person.spouseName} onSave={onSpouse} gender={person.gender} onGender={onGender} />
            <div style={{ marginTop: 10 }}>
              <PhotoField imageId={person.photoImageId} onChange={onPhoto} />
            </div>
          </>
        )}
      </div>
    </div>
  );
}

/** In-laws get no node of their own, so the name is typed here, on the person they married. */
function SpouseField({ value, onSave, gender, onGender }: {
  value: string | null;
  onSave: (name: string | null) => Promise<void>;
  gender: 'Male' | 'Female' | null;
  onGender: (gender: 'Male' | 'Female' | null) => Promise<void>;
}) {
  const [text, setText] = useState(value ?? '');
  const [busy, setBusy] = useState(false);
  const [genderBusy, setGenderBusy] = useState(false);

  async function pickGender(next: string) {
    setGenderBusy(true);
    try {
      await onGender(next === 'Male' || next === 'Female' ? next : null);
    } finally {
      setGenderBusy(false);
    }
  }

  useEffect(() => {
    setText(value ?? '');
  }, [value]);

  async function save(event: React.FormEvent) {
    event.preventDefault();
    setBusy(true);
    try {
      await onSave(text.trim() ? text.trim() : null);
    } finally {
      setBusy(false);
    }
  }

  return (
    <form onSubmit={save}>
      <div className="tiny">الجنس — بيتحكم في «زوجته» ولا «زوجها»</div>
      <select
        className="person__input"
        style={{ width: '100%', marginTop: 5, height: 34 }}
        value={gender ?? ''}
        onChange={(event) => void pickGender(event.target.value)}
        disabled={genderBusy}
        aria-label="الجنس"
      >
        <option value="">مش معروف</option>
        <option value="Male">ذكر</option>
        <option value="Female">أنثى</option>
      </select>

      <div className="tiny" style={{ marginTop: 10 }}>الزوج/الزوجة</div>
      <div style={{ display: 'flex', gap: 6, marginTop: 5 }}>
        <input
          className="person__input"
          value={text}
          onChange={(event) => setText(event.target.value)}
          placeholder="اسم الزوج/الزوجة"
          aria-label="اسم الزوج أو الزوجة"
        />
        <button type="submit" className="btn btn--ghost" disabled={busy}>{busy ? 'بيحفظ…' : 'احفظ'}</button>
      </div>
    </form>
  );
}

function PhotoField({ imageId, onChange }: { imageId: string | null; onChange: (id: string | null) => void }) {
  const input = useRef<HTMLInputElement>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function pick(event: React.ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0];
    if (!file) return;
    setBusy(true);
    setError(null);
    try {
      onChange(await uploadImage(file));
    } catch {
      setError('الصورة مش راضية تترفع.');
    } finally {
      setBusy(false);
      if (input.current) input.current.value = '';
    }
  }

  return (
    <div>
      <div className="tiny">صورة الشخص في الشجرة</div>
      <div style={{ display: 'flex', gap: 8, marginTop: 6, flexWrap: 'wrap' }}>
        <button type="button" className="btn btn--ghost" onClick={() => input.current?.click()} disabled={busy}>
          {busy ? 'بترفع…' : imageId ? 'غيّر الصورة' : '+ حط صورة'}
        </button>
        {imageId && (
          <button type="button" className="btn btn--ghost" onClick={() => onChange(null)} disabled={busy}>
            شيل الصورة
          </button>
        )}
      </div>
      <input ref={input} type="file" accept="image/*" hidden onChange={pick} />
      {error && <div className="tiny" style={{ color: '#8e3b2e', marginTop: 4 }}>{error}</div>}
    </div>
  );
}
