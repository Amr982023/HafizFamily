import { useEffect, useState } from 'react';
import { directory, type MemberChoice, type SectionFilter } from '../api/endpoints';

const MONTHS = ['يناير', 'فبراير', 'مارس', 'أبريل', 'مايو', 'يونيو', 'يوليو', 'أغسطس', 'سبتمبر', 'أكتوبر', 'نوفمبر', 'ديسمبر'];

/**
 * The one filter row the whole notebook shares: feed, cooking, memories, calendar and numbers.
 * It only reports what was picked; every section sends it to the server, so nothing is filtered
 * in the browser.
 */
export function Filters({ value, onChange, showDay = true, date = true }: {
  value: SectionFilter;
  onChange: (next: SectionFilter) => void;
  showDay?: boolean;
  date?: boolean;
}) {
  const [members, setMembers] = useState<MemberChoice[]>([]);
  const thisYear = new Date().getFullYear();
  const years = [thisYear, thisYear - 1, thisYear - 2, thisYear - 3, thisYear - 4];

  useEffect(() => {
    directory.members().then(setMembers).catch(() => setMembers([]));
  }, []);

  const set = (patch: Partial<SectionFilter>) => onChange({ ...value, ...patch });
  const any = value.year || value.month || value.day || value.memberId;

  return (
    <div className="filters">
      {date && (<div className="filters__row">
        <span className="filters__label">السنة</span>
        <button className={`yearchip ${!value.year ? 'on' : ''}`} onClick={() => set({ year: null, month: null, day: null })}>الكل</button>
        {years.map((y) => (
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
              {Array.from({ length: 31 }, (_, i) => i + 1).map((d) => <option key={d} value={d}>{d}</option>)}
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
