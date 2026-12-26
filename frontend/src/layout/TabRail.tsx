import { NavLink } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import { SECTIONS, type SectionKey } from '../sections';

export function TabRail({ active }: { active: SectionKey }) {
  const { member } = useAuth();
  const visible = SECTIONS.filter((section) => !section.adminOnly || member?.role === 'Admin');
  return (
    <nav className="tabrail" aria-label="أقسام الدفتر">
      {visible.map((section) => (
        <NavLink
          key={section.key}
          to={section.path}
          end={section.path === '/'}
          className={`tab ${section.key === active ? 'tab--on' : ''}`}
          style={{ background: section.colour }}
          title={section.label}
        >
          <svg className="tab__icon" viewBox="0 0 24 24" aria-hidden="true">
            <path d={section.icon} />
          </svg>
          <span>{section.label}</span>
        </NavLink>
      ))}
    </nav>
  );
}

export function BottomBar({ active }: { active: SectionKey }) {
  const { member } = useAuth();
  const visible = SECTIONS.filter((section) => !section.adminOnly || member?.role === 'Admin');
  return (
    <nav className="bottombar" aria-label="أقسام الدفتر">
      {visible.map((section) => (
        <NavLink
          key={section.key}
          to={section.path}
          end={section.path === '/'}
          style={{ background: section.colour, opacity: section.key === active ? 1 : 0.72 }}
        >
          <svg className="tab__icon" viewBox="0 0 24 24" aria-hidden="true">
            <path d={section.icon} />
          </svg>
          <span>{section.label}</span>
        </NavLink>
      ))}
    </nav>
  );
}
