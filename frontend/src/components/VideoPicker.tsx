import { useRef, useState } from 'react';
import { uploadVideo } from '../api/endpoints';

/**
 * A video is chosen and uploaded whole. There is no thumbnail to show until it is on the server,
 * so the row lists what is attached by name and lets one come off again before saving.
 */
export function VideoPicker({ value, onChange, label = 'فيديو', max = 5 }: {
  value: string[];
  onChange: (ids: string[]) => void;
  label?: string;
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
      for (const file of files.slice(0, Math.max(0, max - value.length))) {
        uploaded.push(await uploadVideo(file));
      }
      if (uploaded.length > 0) onChange([...value, ...uploaded]);
    } catch (failure) {
      if (uploaded.length > 0) onChange([...value, ...uploaded]);
      const reason = failure instanceof Error ? failure.message : '';
      setError(reason === 'video_too_large'
        ? 'الفيديو أكبر من المسموح. صوّر مقطع أقصر.'
        : 'فيه فيديو مش راضي يترفع. الباقي اتحفظ.');
    } finally {
      setBusy(false);
      if (input.current) input.current.value = '';
    }
  }

  return (
    <div style={{ display: 'flex', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
      {value.map((id, index) => (
        <span key={id} className="video-chip">
          <span aria-hidden="true">▶</span> فيديو {index + 1}
          <button type="button" className="video-chip__x" onClick={() => onChange(value.filter((x) => x !== id))}
            aria-label="شيل الفيديو">×</button>
        </span>
      ))}
      <button type="button" className="btn btn--ghost" onClick={() => input.current?.click()} disabled={busy || value.length >= max}>
        {busy ? 'بيرفع…' : `+ ${label}`}
      </button>
      <input ref={input} type="file" accept="video/mp4,video/webm,video/quicktime,video/x-m4v" hidden
        multiple onChange={pick} />
      {error && <span className="tiny" style={{ color: '#8e3b2e' }}>{error}</span>}
    </div>
  );
}
