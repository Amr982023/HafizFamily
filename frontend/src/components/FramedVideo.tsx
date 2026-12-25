import { useRef, useState } from 'react';

/**
 * The family video in a framed photograph: the wooden frame that stood in the family house,
 * hung at the bottom of the left page, the full width of the page and never cropped.
 *
 * The file lives at `frontend/public/media/family.mp4` and is served at `/media/family.mp4`.
 * Until it is there the frame shows its empty glass, so the layout is finished and only the
 * file has to be dropped in.
 */
const VIDEO_SRC = '/media/family.mp4';

/** A home movie shorter than this loops; a longer one plays once and stops on its last frame. */
const LOOP_UNDER_SECONDS = 20;

export function FramedVideo() {
  const video = useRef<HTMLVideoElement | null>(null);
  const [missing, setMissing] = useState(false);
  const [muted, setMuted] = useState(true);
  const [loop, setLoop] = useState(false);
  /** The frame takes the shape of the film inside it, so nothing is cropped and no bars appear. */
  const [ratio, setRatio] = useState<number | null>(null);

  function onMetadata() {
    const element = video.current;
    if (!element) return;
    setLoop(Number.isFinite(element.duration) && element.duration > 0 && element.duration <= LOOP_UNDER_SECONDS);
    if (element.videoWidth > 0 && element.videoHeight > 0) setRatio(element.videoWidth / element.videoHeight);
  }

  /** Browsers only autoplay muted, so the sound is one click away and that click is the gesture. */
  function toggleSound() {
    const element = video.current;
    if (!element) return;
    const next = !muted;
    element.muted = next;
    setMuted(next);
    if (!next) void element.play().catch(() => undefined);
  }

  return (
    <figure className="framed">
      <div className="framed__wood">
        <div className="framed__mat">
          {missing ? (
            <div className="framed__empty"><span>الفيديو لسه في الطريق</span></div>
          ) : (
            <video
              ref={video}
              className="framed__media"
              style={ratio ? { aspectRatio: String(ratio) } : undefined}
              src={VIDEO_SRC}
              autoPlay
              muted
              playsInline
              loop={loop}
              preload="metadata"
              aria-label="فيديو العيلة"
              onLoadedMetadata={onMetadata}
              onError={() => setMissing(true)}
            />
          )}

          {!missing && (
            <button
              type="button"
              className={`framed__sound${muted ? '' : ' is-on'}`}
              onClick={toggleSound}
              aria-label={muted ? 'شغّل الصوت' : 'اقفل الصوت'}
              title={muted ? 'شغّل الصوت' : 'اقفل الصوت'}
            >
              <svg viewBox="0 0 24 24" width="15" height="15" aria-hidden="true">
                <path d="M4 9.5h3.2L12 6v12L7.2 14.5H4Z" fill="currentColor" />
                {muted
                  ? <path d="M15.6 9.6l3.8 3.8m0-3.8-3.8 3.8" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" fill="none" />
                  : <path d="M15.6 8.8a4.4 4.4 0 0 1 0 6.4M18 6.4a7.6 7.6 0 0 1 0 11.2" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" fill="none" />}
              </svg>
              <span>الصوت</span>
            </button>
          )}
        </div>
      </div>
    </figure>
  );
}
