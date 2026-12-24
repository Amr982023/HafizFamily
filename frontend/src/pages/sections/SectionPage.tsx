import { Link } from 'react-router-dom';
import { useAuth } from '../../auth/AuthContext';
import { Notebook } from '../../layout/Notebook';
import type { Section } from '../../sections';

interface SectionPageProps {
  section: Section;
  children?: React.ReactNode;
  left?: React.ReactNode;
}

/** Every section opens with its title and the line that says what it is for. */
export function SectionPage({ section, children, left }: SectionPageProps) {
  const { member, logout } = useAuth();

  return (
    <Notebook
      active={section.key}
      left={left}
    >
      <header style={{ display: 'flex', alignItems: 'flex-start', gap: 12 }}>
        <div style={{ flex: 1 }}>
          <h1 className="sec-title">{section.label}</h1>
          <p className="sec-sub">{section.description}</p>
        </div>
        <div style={{ textAlign: 'left', flex: 'none' }}>
          <Link to="/profile" className="tiny" style={{ display: 'block' }}>{member?.fullName ?? ''}</Link>
          <button className="tiny" onClick={logout} style={{ background: 'none', border: 0, cursor: 'pointer', color: 'var(--stamp)' }}>
            خروج
          </button>
        </div>
      </header>

      <div style={{ marginTop: 18 }}>{children}</div>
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
