import type { ReactNode } from 'react';
import type { SectionKey } from '../sections';
import { BottomBar, TabRail } from './TabRail';

interface NotebookProps {
  active: SectionKey;
  children: ReactNode;
  left?: ReactNode;
  showRail?: boolean;
}

/**
 * The open notebook: the first page of a spread is the right page, the binding runs
 * down the middle, and the section tabs sit on the left fore-edge.
 */
export function Notebook({ active, children, left, showRail = true }: NotebookProps) {
  return (
    <div className="desk">
      <div className="notebook">
        {showRail && <TabRail active={active} />}
        <section className="page page--right">{children}</section>
        <div className="spine" aria-hidden="true" />
        <section className="page page--left">
          {left ?? (
            <div className="small" style={{ marginTop: 8 }}>
              الصفحة التانية من الدفتر بتتنفّس: مفيش حاجة مستعجلة هنا.
            </div>
          )}
        </section>
      </div>
      {showRail && <BottomBar active={active} />}
    </div>
  );
}
