import { useCallback, useEffect, useRef, useState } from 'react';
import { Photo } from './Photo';

/**
 * A memory's photos: one main image, its thumbnails under it, arrows on desktop, a swipe
 * on a phone, and a full-screen view when a photo is tapped. The order is the order they
 * were added, because that is how they were saved.
 */
export function Gallery({ imageIds }: { imageIds: string[] }) {
  const [index, setIndex] = useState(0);
  const [zoomed, setZoomed] = useState(false);
  const touchStart = useRef<number | null>(null);

  const count = imageIds.length;
  const go = useCallback((next: number) => {
    if (count === 0) return;
    setIndex(((next % count) + count) % count);
  }, [count]);

  useEffect(() => {
    if (!zoomed) return;
    function onKey(event: KeyboardEvent) {
      if (event.key === 'Escape') setZoomed(false);
      if (event.key === 'ArrowLeft') go(index + 1);
      if (event.key === 'ArrowRight') go(index - 1);
    }
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [zoomed, index, go]);

  if (count === 0) return null;
  if (count === 1) {
    return (
      <div style={{ marginTop: 8 }}>
        <button onClick={() => setZoomed(true)} style={{ border: 0, padding: 0, background: 'none', cursor: 'zoom-in', display: 'block', width: '100%' }}>
          <Photo imageId={imageIds[0]} width="100%" height={220} radius={6} fit="contain" />
        </button>
      </div>
    );
  }

  return (
    <div style={{ marginTop: 8 }}>
      <div
        style={{ position: 'relative' }}
        onTouchStart={(e) => { touchStart.current = e.touches[0].clientX; }}
        onTouchEnd={(e) => {
          if (touchStart.current === null) return;
          const delta = e.changedTouches[0].clientX - touchStart.current;
          if (Math.abs(delta) > 40) go(delta > 0 ? index + 1 : index - 1);
          touchStart.current = null;
        }}
      >
        <button onClick={() => setZoomed(true)} style={{ border: 0, padding: 0, background: 'none', cursor: 'zoom-in', display: 'block', width: '100%' }}>
          <Photo imageId={imageIds[index]} width="100%" height={240} radius={6} fit="contain" />
        </button>
        <button aria-label="السابق" onClick={() => go(index + 1)} className="gallery__arrow gallery__arrow--next">‹</button>
        <button aria-label="التالي" onClick={() => go(index - 1)} className="gallery__arrow gallery__arrow--prev">›</button>
        <span className="gallery__count" dir="ltr">{index + 1} / {count}</span>
      </div>

      <div style={{ display: 'flex', gap: 6, marginTop: 6, overflowX: 'auto', paddingBottom: 2 }}>
        {imageIds.map((id, i) => (
          <button
            key={id}
            onClick={() => setIndex(i)}
            style={{
              border: i === index ? '2px solid var(--gold)' : '2px solid transparent',
              borderRadius: 8, padding: 0, background: 'none', cursor: 'pointer', lineHeight: 0,
            }}
          >
            <Photo imageId={id} size={54} radius={6} />
          </button>
        ))}
      </div>

      {zoomed && (
        <div className="gallery__zoom" onClick={() => setZoomed(false)}>
          <Photo imageId={imageIds[index]} width="min(92vw, 1100px)" height="80vh" radius={8} full fit="contain" />
          <button className="gallery__zoom-close" onClick={() => setZoomed(false)}>×</button>
          <button className="gallery__arrow gallery__arrow--next" onClick={(e) => { e.stopPropagation(); go(index + 1); }}>‹</button>
          <button className="gallery__arrow gallery__arrow--prev" onClick={(e) => { e.stopPropagation(); go(index - 1); }}>›</button>
        </div>
      )}
    </div>
  );
}
