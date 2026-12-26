import type { ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import { FramedVideo } from '../components/FramedVideo';
import { NotificationBell } from '../components/NotificationBell';
import type { SectionKey } from '../sections';
import { BottomBar, TabRail } from './TabRail';

interface NotebookProps {
  active: SectionKey;
  children: ReactNode;
  left?: ReactNode;
  /**
   * The framed video at the foot of the page. On by default wherever there is a left page; a page
   * that places its own frame passes `false` so exactly one appears.
   */
  video?: boolean;
  showRail?: boolean;
  /** One page across the whole notebook. The tree needs the room; a spine would cut it in half. */
  wide?: boolean;
}

/**
 * The open notebook: the first page of a spread is the right page, the binding runs
 * down the middle, and the section tabs sit on the left fore-edge. The bar above it is
 * the only chrome on the site: who you are, and one bell for everything worth knowing.
 */
export function Notebook({ active, children, left, video, showRail = true, wide = false }: NotebookProps) {
  const { member, logout } = useAuth();
  // The framed video sits at the foot of the left page. A wide page has no left page, so there it
  // goes to the foot of the one page.
  const showVideo = video ?? Boolean(left);
  // A page that draws its own frame says so with video={false}; never two frames on one page.

  return (
    <div className="desk">
      <div className="notebook-wrap">
        <header className="sitebar">
          <div className="sitebar__brand">دفتر عيلة عبد الحفيظ</div>
          <div className="sitebar__tools">
            <NotificationBell />
            <Link to="/profile" className="sitebar__me">{member?.fullName ?? ''}</Link>
            <button onClick={logout} className="sitebar__out">خروج</button>
          </div>
        </header>

        <div className={`notebook${wide ? ' notebook--wide' : ''}`}>
          {showRail && <TabRail active={active} />}
          {/* The spread is its own box so a phone can stack the two pages without moving the rail. */}
          <div className="pages">
            <section className={`page page--right${wide ? ' page--wide' : ''}`}>
              {children}
              {wide && showVideo ? <FramedVideo /> : null}
            </section>
            {!wide && (
              <>
                <div className="spine" aria-hidden="true">
                  {Array.from({ length: 14 }, (_, i) => <span key={i} className="spine__ring" />)}
                </div>
                <section className="page page--left">
                  {left ?? (
                    <div className="small" style={{ marginTop: 8 }}>
                      الصفحة التانية من الدفتر بتتنفّس: مفيش حاجة مستعجلة هنا.
                    </div>
                  )}
                  {showVideo ? <FramedVideo /> : null}
                </section>
              </>
            )}
          </div>
        </div>
      </div>
      {showRail && <BottomBar active={active} />}
    </div>
  );
}
