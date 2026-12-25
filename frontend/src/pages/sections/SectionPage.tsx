import { Notebook } from '../../layout/Notebook';
import type { Section } from '../../sections';

interface SectionPageProps {
  section: Section;
  children?: React.ReactNode;
  left?: React.ReactNode;
  /**
   * The framed video at the foot of the page: on by default wherever there is a left page, and on a
   * single wide page when the page asks for it. Pass `false` when the page places its own frame, so
   * the layout does not add a second one.
   */
  video?: boolean;
  filters?: React.ReactNode;
  wide?: boolean;
}

/** Every section opens with its title and the line that says what it is for. */
export function SectionPage({ section, children, left, video, filters, wide }: SectionPageProps) {
  return (
    <Notebook
      active={section.key}
      left={left}
      video={video}
      wide={wide}
    >
      <header className="sec-head">
        <h1 className="sec-title">{section.label}</h1>
        <p className="sec-sub">{section.description}</p>
      </header>

      {filters}

      <div style={{ marginTop: 12 }}>{children}</div>
    </Notebook>
  );
}

export function ComingSoon({ lines }: { lines: string[] }) {
  return (
    <div className="card">
      <div className="small" style={{ color: '#4a4034' }}>
        القسم ده جاهز في التصميم وجاي في الدور الجاي من البناء:
      </div>
      <ul className="small" style={{ marginTop: 8, paddingInlineStart: 18, lineHeight: 2 }}>
        {lines.map((line) => (
          <li key={line}>{line}</li>
        ))}
      </ul>
    </div>
  );
}
