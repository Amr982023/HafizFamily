import { useEffect, useState } from 'react';
import { videoUrl } from '../api/endpoints';

/**
 * One video on a memory. The address is a short-lived pass minted for this open, so the file is
 * streamed by the browser's own player: no download first, and seeking works.
 */
export function MemoryVideo({ videoId }: { videoId: string }) {
  const [url, setUrl] = useState<string | null>(null);
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    let alive = true;
    setUrl(null);
    setFailed(false);
    videoUrl(videoId)
      .then((address) => { if (alive) setUrl(address); })
      .catch(() => { if (alive) setFailed(true); });
    return () => { alive = false; };
  }, [videoId]);

  if (failed) return <div className="memo-video memo-video--note">الفيديو مش راضي يفتح.</div>;
  if (!url) return <div className="memo-video memo-video--note">بيفتح…</div>;

  return (
    <video className="memo-video" src={url} controls playsInline preload="metadata" />
  );
}
