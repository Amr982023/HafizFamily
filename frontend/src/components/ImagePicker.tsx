import { useRef, useState } from 'react';
import { uploadImage } from '../api/endpoints';
import { Photo } from './Photo';

export function ImagePicker({ value, onChange, label = 'صورة' }: {
  value: string[];
  onChange: (ids: string[]) => void;
  label?: string;
}) {
  const input = useRef<HTMLInputElement>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function pick(event: React.ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0];
    if (!file) return;
    setBusy(true);
    setError(null);
    try {
      const id = await uploadImage(file);
      onChange([...value, id]);
    } catch {
      setError('الصورة مش راضية تترفع. جرّب صورة تانية.');
    } finally {
      setBusy(false);
      if (input.current) input.current.value = '';
    }
  }

  return (
    <div style={{ display: 'flex', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
      {value.map((id) => (
        <div key={id} style={{ position: 'relative' }}>
          <Photo imageId={id} size={54} />
          <button
            type="button"
            onClick={() => onChange(value.filter((x) => x !== id))}
            style={{ position: 'absolute', top: -6, insetInlineStart: -6, border: 0, borderRadius: 999, width: 20, height: 20, cursor: 'pointer', background: '#8e3b2e', color: '#fff' }}
            aria-label="شيل الصورة"
          >
            ×
          </button>
        </div>
      ))}
      <button type="button" className="btn btn--ghost" onClick={() => input.current?.click()} disabled={busy}>
        {busy ? 'بترفع…' : `+ ${label}`}
      </button>
      <input ref={input} type="file" accept="image/*" hidden onChange={pick} />
      {error && <span className="tiny" style={{ color: '#8e3b2e' }}>{error}</span>}
    </div>
  );
}
