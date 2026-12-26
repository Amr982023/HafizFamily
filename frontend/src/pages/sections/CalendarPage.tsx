import { useEffect, useState } from 'react';
import { calendar, directory, members, type Birthday, type CalEvent, type MemberChoice, type SectionFilter } from '../../api/endpoints';
import { Filters, MONTHS, daysIn } from '../../components/Filters';
import { SECTIONS } from '../../sections';
import { SectionPage } from './SectionPage';

const section = SECTIONS.find((s) => s.key === 'calendar')!;
const WEEKDAYS = ['الأحد', 'الاثنين', 'الثلاثاء', 'الأربعاء', 'الخميس', 'الجمعة', 'السبت'];

/** Birth years to choose from: this year back to 1920, plus whatever a member already has. */
const birthdayYears = Array.from({ length: new Date().getFullYear() - 1919 }, (_, i) => new Date().getFullYear() - i);

export function CalendarPage() {
  const now = new Date();
  const [year, setYear] = useState(now.getFullYear());
  const [month, setMonth] = useState(now.getMonth() + 1);
  const [events, setEvents] = useState<CalEvent[]>([]);
  const [birthdays, setBirthdays] = useState<Birthday[]>([]);
  const [form, setForm] = useState({ title: '', startsAt: '', place: '' });
  const [error, setError] = useState<string | null>(null);
  const [filter, setFilter] = useState<SectionFilter>({});
  const [yearsVersion, setYearsVersion] = useState(0);
  const [memberChoices, setMemberChoices] = useState<MemberChoice[]>([]);
  const [birthdayOpen, setBirthdayOpen] = useState(false);
  const [birthday, setBirthday] = useState<{ memberId: string; year: number | null; month: number | null; day: number | null }>(
    { memberId: '', year: null, month: null, day: null });
  const [birthdayNotice, setBirthdayNotice] = useState<string | null>(null);
  // A day can hold more than one thing, and a cell has no room for them: tapping the day opens
  // the whole day in a small panel.
  const [openDay, setOpenDay] = useState<number | null>(null);

  async function load() {
    try {
      const [list, upcoming] = await Promise.all([calendar.month(year, month, filter), calendar.upcoming()]);
      setEvents(list);
      setBirthdays(upcoming.birthdays);
    } catch {
      setError('التقويم مش راضي يفتح.');
    }
  }

  useEffect(() => {
    void load();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [year, month, filter]);

  async function add(event: React.FormEvent) {
    event.preventDefault();
    if (!form.title.trim() || !form.startsAt) return;
    try {
      await calendar.create({ title: form.title, startsAt: new Date(form.startsAt).toISOString(), place: form.place || undefined, kind: 'Gathering' });
      setForm({ title: '', startsAt: '', place: '' });
      setYearsVersion((version) => version + 1);
      await load();
    } catch {
      setError('المناسبة متسجلتش.');
    }
  }

  /** The member list carries each birthday, so picking a name fills the date in. */
  async function openBirthday() {
    setBirthdayNotice(null);
    setError(null);
    if (!birthdayOpen && memberChoices.length === 0) {
      try {
        setMemberChoices(await directory.members());
      } catch {
        setError('قايمة الأعضاء مش راضية تفتح.');
      }
    }
    setBirthdayOpen((open) => !open);
  }

  function pickMember(memberId: string) {
    const chosen = memberChoices.find((m) => m.id === memberId);
    const [y, m, d] = (chosen?.birthDate ?? '').split('-');
    setBirthday({
      memberId,
      year: y ? Number(y) : null,
      month: m ? Number(m) : null,
      day: d ? Number(d) : null,
    });
  }

  async function saveBirthday(event: React.FormEvent) {
    event.preventDefault();
    if (!birthday.memberId || !birthday.year || !birthday.month || !birthday.day) {
      setError('اختار العضو والتاريخ كامل: يوم وشهر وسنة.');
      return;
    }
    const pad = (value: number) => String(value).padStart(2, '0');
    try {
      await members.setBirthday(birthday.memberId, `${birthday.year}-${pad(birthday.month)}-${pad(birthday.day)}`);
      setBirthdayOpen(false);
      setBirthdayNotice('عيد الميلاد اتسجل، وهيظهر في «أعياد ميلاد قريبة».');
      setError(null);
      setBirthday({ memberId: '', year: null, month: null, day: null });
      await load();
    } catch {
      setError('عيد الميلاد مش راضي يتحفظ. راجع التاريخ.');
    }
  }

  const first = new Date(year, month - 1, 1);
  const lead = first.getDay();
  const days = new Date(year, month, 0).getDate();
  const cells: Array<number | null> = [...Array(lead).fill(null), ...Array.from({ length: days }, (_, i) => i + 1)];
  const monthName = first.toLocaleDateString('ar-EG', { month: 'long', year: 'numeric' });

  return (
    <SectionPage
      section={section}
      filters={<Filters section="calendar" refreshKey={yearsVersion} value={filter}
        onChange={(next) => { setFilter(next); if (next.year) setYear(next.year); if (next.month) setMonth(next.month); }} />}
      left={
        <div>
          <div className="hand" style={{ fontSize: 24 }}>اللي جاي</div>
          <div style={{ marginTop: 10 }}>
            {events.length === 0 && <div className="small">مفيش مناسبات الشهر ده.</div>}
            {events.map((event) => (
              <div key={event.id} className="card" style={{ marginBottom: 8 }}>
                <div className="t1" style={{ fontSize: 15 }}>{event.title}</div>
                <div className="t2">{new Date(event.startsAt).toLocaleDateString('ar-EG')}{event.place ? ` · ${event.place}` : ''}</div>
                {event.kind === 'Birthday' ? (
                  <div className="tiny" style={{ marginTop: 4 }}>عيد ميلاد · بيكمل {event.turning ?? 0}</div>
                ) : (<>
                <div className="tiny" style={{ marginTop: 4 }}>{event.yes} جايين · {event.maybe} ممكن · {event.headcount} فرد</div>
                <div style={{ display: 'flex', gap: 6, marginTop: 6 }}>
                  {['Yes', 'Maybe', 'No'].map((answer) => (
                    <button key={answer} className={`chip ${event.myAnswer === answer ? 'chip--gold' : ''}`}
                      onClick={() => calendar.rsvp(event.id, answer).then(load)} style={{ cursor: 'pointer' }}>
                      {answer === 'Yes' ? 'جاي' : answer === 'Maybe' ? 'ممكن' : 'مش جاي'}
                    </button>
                  ))}
                </div>
                </>)}
              </div>
            ))}
            <div className="hand" style={{ fontSize: 20, marginTop: 12 }}>أعياد ميلاد قريبة</div>
            {birthdays.map((b) => (
              <div key={b.memberId} className="row">
                <div className="grow"><div className="t1" style={{ fontSize: 14 }}>{b.name}</div><div className="t2">{b.birthDate} · بيكمل {b.turning}</div></div>
              </div>
            ))}
          </div>
        </div>
      }
    >
      <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
        <button className="btn btn--ghost" style={{ padding: '4px 12px' }} onClick={() => { const d = new Date(year, month - 2, 1); setYear(d.getFullYear()); setMonth(d.getMonth() + 1); }}>‹</button>
        <div style={{ fontFamily: 'var(--font-display)', fontWeight: 700, fontSize: 20 }}>{monthName}</div>
        <button className="btn btn--ghost" style={{ padding: '4px 12px' }} onClick={() => { const d = new Date(year, month, 1); setYear(d.getFullYear()); setMonth(d.getMonth() + 1); }}>›</button>
      </div>

      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(7, 1fr)', gap: 3, marginTop: 10 }}>
        {WEEKDAYS.map((day) => <div key={day} className="tiny" style={{ textAlign: 'center' }}>{day}</div>)}
        {cells.map((day, index) => {
          const dayEvents = day ? events.filter((e) => new Date(e.startsAt).getDate() === day) : [];
          const isToday = day === now.getDate() && month === now.getMonth() + 1 && year === now.getFullYear();
          const shown = dayEvents.slice(0, 2);
          return (
            <div key={index}
              role={day && dayEvents.length > 0 ? 'button' : undefined}
              tabIndex={day && dayEvents.length > 0 ? 0 : undefined}
              onClick={() => { if (day && dayEvents.length > 0) setOpenDay(day); }}
              onKeyDown={(e) => { if (day && dayEvents.length > 0 && (e.key === 'Enter' || e.key === ' ')) setOpenDay(day); }}
              style={{ minHeight: 52, border: `1px solid rgba(120,100,70,${day ? 0.22 : 0.08})`, borderRadius: 5, padding: 3,
                background: isToday ? 'rgba(196,154,78,.13)' : 'rgba(255,253,246,.55)',
                cursor: day && dayEvents.length > 0 ? 'pointer' : 'default' }}>
              {day && <div style={{ fontFamily: 'var(--font-display)', fontWeight: 700, fontSize: 12 }}>{day}</div>}
              {shown.map((e) => <div key={e.id} className="tiny" style={{ color: e.kind === 'Birthday' ? '#7d6a2f' : '#7a4a44', fontSize: 9 }}>• {e.title}</div>)}
              {dayEvents.length > shown.length && (
                <div className="tiny" style={{ fontSize: 9, color: '#7a6a55' }}>+{dayEvents.length - shown.length} كمان</div>
              )}
            </div>
          );
        })}
      </div>

      <form className="card" style={{ marginTop: 12 }} onSubmit={add}>
        <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
          <input value={form.title} onChange={(e) => setForm({ ...form, title: e.target.value })} placeholder="اسم المناسبة"
            style={{ flex: 1, minWidth: 150, height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 10px', background: 'rgba(255,255,255,.6)' }} />
          <input type="datetime-local" value={form.startsAt} onChange={(e) => setForm({ ...form, startsAt: e.target.value })}
            style={{ height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 10px', background: 'rgba(255,255,255,.6)' }} />
          <input value={form.place} onChange={(e) => setForm({ ...form, place: e.target.value })} placeholder="المكان"
            style={{ width: 150, height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 10px', background: 'rgba(255,255,255,.6)' }} />
          <button className="btn btn--gold" type="submit">أضف مناسبة</button>
          <button className="btn btn--ghost" type="button" onClick={openBirthday}>
            {birthdayOpen ? 'اقفل عيد الميلاد' : 'ضيف عيد ميلاد'}
          </button>
        </div>
      </form>

      {birthdayOpen && (
        <form className="card" style={{ marginTop: 10 }} onSubmit={saveBirthday}>
          <div className="small" style={{ color: '#4a4034' }}>عيد ميلاد عضو — بيتحفظ على صفحته، مش كمناسبة</div>
          <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', marginTop: 8 }}>
            <select value={birthday.memberId} onChange={(e) => pickMember(e.target.value)} aria-label="العضو"
              style={{ flex: 1, minWidth: 170, height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 8px', background: 'rgba(255,255,255,.6)', fontFamily: 'inherit' }}>
              <option value="">مين صاحب عيد الميلاد؟</option>
              {memberChoices.map((m) => <option key={m.id} value={m.id}>{m.name}</option>)}
            </select>
            <select value={birthday.day ?? ''} aria-label="اليوم" disabled={!birthday.month}
              onChange={(e) => setBirthday({ ...birthday, day: e.target.value ? Number(e.target.value) : null })}
              style={{ height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 8px', background: 'rgba(255,255,255,.6)', fontFamily: 'inherit' }}>
              <option value="">اليوم</option>
              {daysIn(birthday.year ?? now.getFullYear(), birthday.month).map((d) => <option key={d} value={d}>{d}</option>)}
            </select>
            <select value={birthday.month ?? ''} aria-label="الشهر"
              onChange={(e) => setBirthday({ ...birthday, month: e.target.value ? Number(e.target.value) : null, day: null })}
              style={{ height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 8px', background: 'rgba(255,255,255,.6)', fontFamily: 'inherit' }}>
              <option value="">الشهر</option>
              {MONTHS.map((name, i) => <option key={name} value={i + 1}>{name}</option>)}
            </select>
            <select value={birthday.year ?? ''} aria-label="السنة"
              onChange={(e) => setBirthday({ ...birthday, year: e.target.value ? Number(e.target.value) : null })}
              style={{ height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 8px', background: 'rgba(255,255,255,.6)', fontFamily: 'inherit' }}>
              <option value="">السنة</option>
              {birthdayYears.map((y) => <option key={y} value={y}>{y}</option>)}
            </select>
            <button className="btn btn--gold" type="submit">احفظ عيد الميلاد</button>
          </div>
        </form>
      )}
      {openDay !== null && (
        <div className="day-panel" role="dialog" aria-label={`يوم ${openDay}`} onClick={() => setOpenDay(null)}>
          <div className="day-panel__sheet" onClick={(e) => e.stopPropagation()}>
            <div className="day-panel__head">
              <span className="day-panel__title">{openDay} {monthName}</span>
              <button className="btn btn--ghost" style={{ padding: '2px 10px' }} onClick={() => setOpenDay(null)}>اقفل</button>
            </div>
            {events.filter((e) => new Date(e.startsAt).getDate() === openDay).map((e) => (
              <div key={e.id} className="day-panel__row">
                <div className="t1" style={{ fontSize: 14 }}>{e.title}</div>
                <div className="t2">
                  {e.kind === 'Birthday'
                    ? `عيد ميلاد · بيكمل ${e.turning ?? 0}`
                    : `${new Date(e.startsAt).toLocaleTimeString('ar-EG', { hour: '2-digit', minute: '2-digit' })}${e.place ? ` · ${e.place}` : ''}`}
                </div>
                {e.kind !== 'Birthday' && (
                  <div style={{ display: 'flex', gap: 6, marginTop: 6 }}>
                    {['Yes', 'Maybe', 'No'].map((answer) => (
                      <button key={answer} className={`chip ${e.myAnswer === answer ? 'chip--gold' : ''}`}
                        onClick={() => calendar.rsvp(e.id, answer).then(load)} style={{ cursor: 'pointer' }}>
                        {answer === 'Yes' ? 'جاي' : answer === 'Maybe' ? 'ممكن' : 'مش جاي'}
                      </button>
                    ))}
                  </div>
                )}
              </div>
            ))}
          </div>
        </div>
      )}

      {birthdayNotice && <div className="form-ok">{birthdayNotice}</div>}
      {error && <div className="form-error">{error}</div>}
    </SectionPage>
  );
}
