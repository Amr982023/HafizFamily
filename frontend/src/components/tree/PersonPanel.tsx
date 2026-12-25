import { useRef, useState } from 'react';
import type { Person, PersonPage } from '../../api/endpoints';
import { uploadImage } from '../../api/endpoints';
import { useImageUrl } from '../../hooks/useImage';
import { initialsOf } from './layout';

interface PersonPanelProps {
  page: PersonPage;
  canEdit: boolean;
  onSelect: (person: Person) => void;
  onPhoto: (imageId: string | null) => void;
  onClose?: () => void;
}

/** The page a person opens: their face, their line, and the people hanging off them. */
export function PersonPanel({ page, canEdit, onSelect, onPhoto, onClose }: PersonPanelProps) {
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
            <PhotoField imageId={person.photoImageId} onChange={onPhoto} />
          </>
        )}
      </div>
    </div>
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
