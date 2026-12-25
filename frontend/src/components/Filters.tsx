import { useEffect, useState } from 'react';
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
  const [years, setYears] = useState<number[]>([]);
  const thisYear = new Date().getFullYear();

  useEffect(() => {
    directory.members().then(setMembers).catch(() => setMembers([]));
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
        <select className="filters__select" value={value.memberId ?? ''} onChange={(e) => set({ memberId: e.target.value || null })}>
          <option value="">كل الأعضاء</option>
          {members.map((m) => <option key={m.id} value={m.id}>{m.name}</option>)}
        </select>
        {any ? <button className="btn btn--ghost filters__reset" onClick={() => onChange({})}>امسح الفلتر</button> : null}
      </div>
    </div>
  );
}
