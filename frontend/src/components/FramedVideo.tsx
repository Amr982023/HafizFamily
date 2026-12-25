import { useEffect, useRef, useState } from 'react';

/**
 * The family video in a framed photograph: the wooden frame that stood in the family house,
 * hung at the bottom of the left page, the full width of the page and never cropped.
 *
 * The file lives at `frontend/public/media/family.mp4` and is served at `/media/family.mp4`.
 * Until it is there the frame shows its empty glass, so the layout is finished and only the
 * file has to be dropped in.
 *
 * The frame carries its own sound and hide controls, so the browser's own player bar is switched
 * off on every engine (no `controls`, and the WebKit control shadows are hidden in the stylesheet).
 */
const VIDEO_SRC = '/media/family.mp4';

/** Hiding the frame lasts for the visit: changing section does not bring it back unasked. */
const HIDDEN_KEY = 'dafter.video.hidden';

function rememberedHidden(): boolean {
  try {
    return sessionStorage.getItem(HIDDEN_KEY) === '1';
  } catch {
    return false;
  }
}

/** A home movie shorter than this loops; a longer one plays once and stops on its last frame. */
const LOOP_UNDER_SECONDS = 20;

export function FramedVideo() {
  const video = useRef<HTMLVideoElement | null>(null);
  const [missing, setMissing] = useState(false);
  const [hidden, setHidden] = useState(rememberedHidden);
  const [muted, setMuted] = useState(true);
  const [loop, setLoop] = useState(false);
  /** The frame takes the shape of the film inside it, so nothing is cropped and no bars appear. */
  const [ratio, setRatio] = useState<number | null>(null);

  // Hiding is not a curtain: the film is paused, so nothing is decoded off screen. Coming back
  // plays it again from where it stopped.
  useEffect(() => {
    try {
      sessionStorage.setItem(HIDDEN_KEY, hidden ? '1' : '0');
    } catch {
      // A browser that refuses storage still gets the behaviour, just not the memory of it.
    }
    const element = video.current;
    if (!element) return;
    if (hidden) element.pause();
    else void element.play().catch(() => undefined);
  }, [hidden]);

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
    <figure className={`framed${hidden ? ' is-hidden' : ''}`}>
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
              autoPlay={!hidden}
              muted
              playsInline
              loop={loop}
              preload="metadata"
              controls={false}
              disablePictureInPicture
              disableRemotePlayback
              controlsList="nodownload noplaybackrate nofullscreen"
              aria-label="فيديو العيلة"
              onLoadedMetadata={onMetadata}
              onError={() => setMissing(true)}
            />
          )}

          {!missing && (
            <button
              type="button"
              className="framed__hide"
              onClick={() => setHidden(true)}
              aria-label="اخفي الفيديو"
              title="اخفي الفيديو"
            >
              <svg viewBox="0 0 24 24" width="15" height="15" aria-hidden="true">
                <path d="M3.5 12s3.2-5.2 8.5-5.2S20.5 12 20.5 12s-3.2 5.2-8.5 5.2S3.5 12 3.5 12Z"
                  stroke="currentColor" strokeWidth="1.5" fill="none" strokeLinejoin="round" />
                <circle cx="12" cy="12" r="2.4" stroke="currentColor" strokeWidth="1.5" fill="none" />
                <path d="M4.6 19.4 19.4 4.6" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" />
              </svg>
              <span>اخفي</span>
            </button>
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

      {/* The way back: one small mark at the side of the page, out of the way of everything else. */}
      {hidden && !missing && (
        <button
          type="button"
          className="framed__restore"
          onClick={() => setHidden(false)}
          aria-label="رجّع الفيديو"
          title="رجّع الفيديو"
        >
          <svg viewBox="0 0 24 24" width="14" height="14" aria-hidden="true">
            <rect x="3.5" y="5.5" width="17" height="13" rx="1.5" stroke="currentColor" strokeWidth="1.5" fill="none" />
            <path d="M8 5.5v13M16 5.5v13M3.5 9.5H8M3.5 14.5H8M16 9.5h4.5M16 14.5h4.5"
              stroke="currentColor" strokeWidth="1.3" />
          </svg>
        </button>
      )}
    </figure>
  );
}
