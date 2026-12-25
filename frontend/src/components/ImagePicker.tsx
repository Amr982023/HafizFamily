import { useRef, useState } from 'react';
import { uploadImage } from '../api/endpoints';
import { Photo } from './Photo';

export function ImagePicker({ value, onChange, label = 'صورة', multiple = false, max = 20 }: {
  value: string[];
  onChange: (ids: string[]) => void;
  label?: string;
  multiple?: boolean;
  max?: number;
}) {
  const input = useRef<HTMLInputElement>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function pick(event: React.ChangeEvent<HTMLInputElement>) {
    const files = Array.from(event.target.files ?? []);
    if (files.length === 0) return;

    setBusy(true);
    setError(null);
    const uploaded: string[] = [];
    try {
      // One at a time, in the order they were chosen, so the gallery keeps that order.
      for (const file of files.slice(0, Math.max(0, max - value.length))) {
        uploaded.push(await uploadImage(file));
      }
      if (uploaded.length > 0) onChange([...value, ...uploaded]);
    } catch {
      if (uploaded.length > 0) onChange([...value, ...uploaded]);
      setError('فيه صورة مش راضية تترفع. الباقي اتحفظ.');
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
      <input ref={input} type="file" accept="image/*" hidden multiple={multiple} onChange={pick} />
      {error && <span className="tiny" style={{ color: '#8e3b2e' }}>{error}</span>}
    </div>
  );
}
