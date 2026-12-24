import { useEffect, useState } from 'react';
import { api, getAccessToken } from '../api/client';

const cache = new Map<string, string>();

/** Images are private, so they are fetched with the bearer token and shown as object URLs. */
export function useImageUrl(imageId: string | null | undefined, thumb = true): string | null {
  const key = imageId ? `${imageId}:${thumb}` : null;
  const [url, setUrl] = useState<string | null>(key ? cache.get(key) ?? null : null);

  useEffect(() => {
    if (!key || !imageId) {
      setUrl(null);
      return;
    }
    if (cache.has(key)) {
      setUrl(cache.get(key)!);
      return;
    }

    let alive = true;
    const token = getAccessToken();
    fetch(`${api.base}/api/images/${imageId}?thumb=${thumb}`, {
      headers: token ? { Authorization: `Bearer ${token}` } : undefined,
    })
      .then((response) => (response.ok ? response.blob() : null))
      .then((blob) => {
        if (!blob || !alive) return;
        const objectUrl = URL.createObjectURL(blob);
        cache.set(key, objectUrl);
        setUrl(objectUrl);
      })
      .catch(() => undefined);

    return () => {
      alive = false;
    };
  }, [key, imageId, thumb]);

  return url;
}
