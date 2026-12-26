import { useEffect, useRef, useState } from 'react';
import { directory, sections, type MemberChoice, type SectionFilter } from '../api/endpoints';

export const MONTHS = ['يناير', 'فبراير', 'مارس', 'أبريل', 'مايو', 'يونيو', 'يوليو', 'أغسطس', 'سبتمبر', 'أكتوبر', 'نوفمبر', 'ديسمبر'];

/** The days a month really has, so no picker ever offers 31 February. */
export function daysIn(year: number, month: number | null): number[] {
  const count = month ? new Date(year, month, 0).getDate() : 31;
  return Array.from({ length: count }, (_, i) => i + 1);
}

/**
 * The one filter row the whole notebook shares: feed, cooking, memories, calendar and numbers.
 * It only reports what was picked; every section sends it to the server, so nothing is filtered
 * in the browser.
 *
 * The years are the ones the section really holds, newest first, asked of the section itself:
 * a year with nothing in it is never offered, and a memory saved for an old year shows up in
 * the row as soon as it is saved (the page bumps `refreshKey` after a save).
 */
export function Filters({ value, onChange, showDay = true, date = true, section, refreshKey = 0 }: {
  value: SectionFilter;
  onChange: (next: SectionFilter) => void;
  showDay?: boolean;
  date?: boolean;
  section?: string;
  refreshKey?: number;
}) {
  const [members, setMembers] = useState<MemberChoice[]>([]);
  const [membersState, setMembersState] = useState<'loading' | 'ready' | 'failed'>('loading');
  const [years, setYears] = useState<number[]>([]);
  const thisYear = new Date().getFullYear();

  useEffect(() => {
    let live = true;
    directory.members()
      .then((list) => {
        if (!live) return;
        setMembers(list);
        setMembersState(list.length > 0 ? 'ready' : 'failed');
      })
      .catch(() => { if (live) { setMembers([]); setMembersState('failed'); } });
    return () => { live = false; };
  }, []);

  useEffect(() => {
    if (!date || !section) return;
    let live = true;
    sections.years(section)
      .then((list) => { if (live) setYears(list); })
      .catch(() => { if (live) setYears([]); });
    return () => { live = false; };
  }, [section, date, refreshKey]);

  // Only years that hold something are offered. A year that is already applied stays visible
  // even if its last memory just moved elsewhere.
  const offered = value.year && !years.includes(value.year) ? [value.year, ...years] : years;

  const set = (patch: Partial<SectionFilter>) => onChange({ ...value, ...patch });
  const any = value.year || value.month || value.day || value.memberId;

  return (
    <div className="filters">
      {date && (<div className="filters__row">
        <span className="filters__label">السنة</span>
        <button className={`yearchip ${!value.year ? 'on' : ''}`} onClick={() => set({ year: null, month: null, day: null })}>الكل</button>
        {offered.map((y) => (
          <button key={y} className={`yearchip ${value.year === y ? 'on' : ''}`}
            onClick={() => set({ year: y, month: value.year === y ? value.month : null })}>{y}</button>
        ))}
      </div>)}

      {date && (<div className="filters__row">
        <span className="filters__label">الشهر</span>
        <select className="filters__select" value={value.month ?? ''} onChange={(e) => set({ month: e.target.value ? Number(e.target.value) : null, day: null })}>
          <option value="">كل الشهور</option>
          {MONTHS.map((name, i) => <option key={name} value={i + 1}>{name}</option>)}
        </select>
        {showDay && (
          <>
            <span className="filters__label" style={{ marginInlineStart: 8 }}>اليوم</span>
            <select className="filters__select" value={value.day ?? ''} onChange={(e) => set({ day: e.target.value ? Number(e.target.value) : null })}>
              <option value="">كل الأيام</option>
              {daysIn(value.year ?? thisYear, value.month ?? null).map((d) => <option key={d} value={d}>{d}</option>)}
            </select>
          </>
        )}
      </div>)}

      <div className="filters__row">
        <span className="filters__label">العضو</span>
        <MemberPicker members={members} state={membersState} value={value.memberId ?? null} onPick={(id) => set({ memberId: id })} />
        {any ? <button className="btn btn--ghost filters__reset" onClick={() => onChange({})}>امسح الفلتر</button> : null}
      </div>
    </div>
  );
}

/**
 * The member filter as our own list, not a native <select>. A native dropdown paints its options in
 * the system's colours, and on a dark system the names came out white on a white list. This one is
 * drawn by the page, so a name is always ink on paper.
 */
function MemberPicker({ members, state, value, onPick }: {
  members: MemberChoice[];
  state: 'loading' | 'ready' | 'failed';
  value: string | null;
  onPick: (id: string | null) => void;
}) {
  const [open, setOpen] = useState(false);
  const box = useRef<HTMLDivElement>(null);
  const chosen = members.find((m) => m.id === value);

  useEffect(() => {
    if (!open) return;
    function onDown(event: MouseEvent) {
      if (!box.current?.contains(event.target as Node)) setOpen(false);
    }
    function onKey(event: KeyboardEvent) {
      if (event.key === 'Escape') setOpen(false);
    }
    document.addEventListener('mousedown', onDown);
    document.addEventListener('keydown', onKey);
    return () => {
      document.removeEventListener('mousedown', onDown);
      document.removeEventListener('keydown', onKey);
    };
  }, [open]);

  function pick(id: string | null) {
    onPick(id);
    setOpen(false);
  }

  return (
    <div className="picker" ref={box}>
      <button type="button" className={`picker__button ${value ? 'is-set' : ''}`}
        aria-haspopup="listbox" aria-expanded={open} onClick={() => setOpen((o) => !o)}>
        <span>{chosen?.name ?? 'كل الأعضاء'}</span>
        <span aria-hidden="true">▾</span>
      </button>

      {open && (
        <div className="picker__list" role="listbox" aria-label="العضو">
          <button type="button" role="option" aria-selected={!value}
            className={`picker__item ${!value ? 'is-on' : ''}`} onClick={() => pick(null)}>كل الأعضاء</button>
          {members.map((m) => (
            <button key={m.id} type="button" role="option" aria-selected={value === m.id}
              className={`picker__item ${value === m.id ? 'is-on' : ''}`} onClick={() => pick(m.id)}>{m.name}</button>
          ))}
          {members.length === 0 && state === 'loading' && <div className="picker__empty">بجيب الأعضاء…</div>}
          {members.length === 0 && state === 'failed' && <div className="picker__empty">قايمة الأعضاء مش راضية تفتح.</div>}
        </div>
      )}
    </div>
  );
}
