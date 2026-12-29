import { useEffect, useState } from 'react';
import { admin, book, calendar, chat, directory, dishes, market, memories, type BookSummaryRow, type Birthday, type CalEvent, type MarketRow, type Story, type YearCountRow, type WeekWinnerRow } from '../api/endpoints';
import { useAuth } from '../auth/AuthContext';
import { Photo } from './Photo';

/** Arabic counts read wrong past two, so the archive says it in words. */
export function photosLabel(count: number): string {
  if (count === 0) return 'بدون صور';
  if (count === 1) return 'صورة واحدة';
  if (count === 2) return 'صورتين';
  return `${count} صور`;
}

/** Videos inflect like the photos do: one, two, then the plain number. */
export function videosLabel(count: number): string {
  if (count === 1) return 'فيديو واحد';
  if (count === 2) return 'فيديوهين';
  return `${count} فيديو`;
}

export function memoriesLabel(count: number): string {
  if (count === 1) return 'ذكرى واحدة';
  if (count === 2) return 'ذكرتين';
  return `${count} ذكريات`;
}

function useLoad<T>(loader: () => Promise<T>, fallback: T) {
  const [value, setValue] = useState<T>(fallback);
  useEffect(() => {
    let alive = true;
    loader()
      // A section endpoint that answers with nothing must not blank the page.
      .then((result) => { if (alive && result !== null && result !== undefined) setValue(result); })
      .catch(() => undefined);
    return () => { alive = false; };
  }, []);
  return value;
}

function Heading({ children, note }: { children: React.ReactNode; note?: string }) {
  return (
    <div style={{ marginBottom: 10 }}>
      <div className="hand" style={{ fontSize: 23 }}>{children}</div>
      {note && <div className="tiny" style={{ marginTop: 2 }}>{note}</div>}
    </div>
  );
}

/** البيت: who is in the family, who is waiting for the admin, and what is coming. */
export function FeedLeft() {
  const { member } = useAuth();
  const upcoming = useLoad(() => calendar.upcoming(), { events: [] as CalEvent[], birthdays: [] as Birthday[] });
  const pending = useLoad(async () => (member?.role === 'Admin' ? admin.pending() : []), []);

  return (
    <div>
      <Heading note="اللي جاي، ومين مستني الباب">على الهامش</Heading>
      {upcoming.events.slice(0, 2).map((event) => (
        <div key={event.id} className="card" style={{ marginBottom: 8 }}>
          <div className="t1" style={{ fontSize: 15 }}>{event.title}</div>
          <div className="t2">{new Date(event.startsAt).toLocaleDateString('ar-EG')}{event.place ? ` · ${event.place}` : ''}</div>
        </div>
      ))}
      {upcoming.birthdays.slice(0, 2).map((birthday) => (
        <div key={birthday.memberId} className="row">
          <div className="grow"><div className="t1" style={{ fontSize: 14 }}>{birthday.name}</div><div className="t2">بيكمل {birthday.turning}</div></div>
        </div>
      ))}

      {pending.length > 0 && (
        <>
          <Heading>مستنيين تفعيلك</Heading>
          {pending.map((person) => (
            <div key={person.id} className="row">
              <div className="grow"><div className="t1" style={{ fontSize: 14 }}>{person.fullName}</div><div className="t2">{person.email}</div></div>
              <button className="btn" style={{ padding: '4px 10px', fontSize: 11 }} onClick={() => admin.activate(person.id).then(() => location.reload())}>فعّل</button>
            </div>
          ))}
        </>
      )}
    </div>
  );
}

/** المطبخ: the week's winners, so the archive lives next to the vote. */
export function KitchenLeft() {
  const winners = useLoad(() => dishes.archive(6), [] as WeekWinnerRow[]);
  return (
    <div>
      <Heading note="كل أسبوع والفايز بتاعه">أرشيف الأسابيع</Heading>
      {winners.length === 0 && <div className="small">لسه مفيش أسابيع مقفولة.</div>}
      {winners.map((week) => (
        <div key={week.weekKey} className="row">
          <Photo imageId={week.imageId} size={42} />
          <div className="grow">
            <div className="t1" style={{ fontSize: 14 }}>{week.name}</div>
            <div className="t2">{week.ownerName} · {week.dishes} أطباق</div>
          </div>
          <span className="chip">{week.votes} صوت</span>
        </div>
      ))}
    </div>
  );
}

/** ذكريات: the year archive and the voice stories.
 *
 * The archive reloads on `refreshKey`, the same counter the year chips above it use, so a memory
 * saved for an old year shows up in both places at once and the two can never drift apart. A
 * failed call says so instead of claiming there is nothing there.
 */
export function MemoriesLeft({ refreshKey = 0 }: { refreshKey?: number }) {
  const [archive, setArchive] = useState<YearCountRow[]>([]);
  const [stories, setStories] = useState<Story[]>([]);
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    let alive = true;
    memories.archive()
      .then((rows) => { if (alive) { setArchive(rows ?? []); setFailed(false); } })
      .catch(() => { if (alive) setFailed(true); });
    return () => { alive = false; };
  }, [refreshKey]);

  useEffect(() => {
    let alive = true;
    memories.stories()
      .then((rows) => { if (alive) setStories(rows ?? []); })
      .catch(() => undefined);
    return () => { alive = false; };
  }, [refreshKey]);

  return (
    <div>
      <Heading note="كل سنة وكام ذكرى">أرشيف السنين</Heading>
      {failed
        ? <div className="small">أرشيف السنين مش راضي يفتح دلوقتي.</div>
        : archive.length === 0 && <div className="small">لسه مفيش سنين مسجلة.</div>}
      {archive.map((year) => (
        <div key={year.year} className="row">
          <div className="grow"><div className="t1" style={{ fontSize: 15 }}>{year.year}</div><div className="t2">{photosLabel(year.photos)}</div></div>
          <span className="chip">{memoriesLabel(year.count)}</span>
        </div>
      ))}
      <Heading note="تسجيل واحد كل أسبوع">حكاية الأسبوع</Heading>
      {stories.length === 0 && <div className="small">لسه مفيش تسجيل.</div>}
      {stories.slice(0, 4).map((story) => (
        <div key={story.id} className="row">
          <div className="grow"><div className="t1" style={{ fontSize: 14 }}>{story.title}</div><div className="t2">{story.speakerName} · {Math.round(story.durationSeconds / 60)} دقيقة</div></div>
        </div>
      ))}
    </div>
  );
}

/** الدليل: what the family has already vouched for, by kind. */
export function TrustLeft() {
  const rows = useLoad(() => directory.trust(), []);
  const counts = rows.reduce<Record<string, number>>((acc, row) => { acc[row.category] = (acc[row.category] ?? 0) + 1; return acc; }, {});
  const labels: Record<string, string> = { Doctor: 'دكاترة', Tradesman: 'صنايعية', Restaurant: 'مطاعم', Other: 'حاجات تانية' };
  return (
    <div>
      <Heading note="اللي العيلة جرّبته فعلاً">الدليل بالأرقام</Heading>
      {Object.keys(labels).map((key) => (
        <div key={key} className="row">
          <div className="grow"><div className="t1" style={{ fontSize: 14 }}>{labels[key]}</div></div>
          <span className="chip">{counts[key] ?? 0}</span>
        </div>
      ))}
      <div className="small" style={{ marginTop: 10, lineHeight: 2 }}>
        كل توصية مكتوب جنبها مين جرّبها. مفيش إعلان هنا، وفيه تجربة.
      </div>
    </div>
  );
}

/** خريطة: how the family is spread, and where you sit. */
export function MapLeft() {
  const pins = useLoad(() => directory.map(), []);
  const cities = pins.reduce<Record<string, number>>((acc, pin) => { acc[pin.city] = (acc[pin.city] ?? 0) + 1; return acc; }, {});
  return (
    <div>
      <Heading note="العيلة موزعة على كام مدينة">الخريطة بالأرقام</Heading>
      {Object.keys(cities).length === 0 && <div className="small">محدش فعّل موقعه لسه.</div>}
      {Object.entries(cities).map(([city, count]) => (
        <div key={city} className="row">
          <div className="grow"><div className="t1" style={{ fontSize: 14 }}>{city}</div></div>
          <span className="chip">{count}</span>
        </div>
      ))}
      <div className="small" style={{ marginTop: 10, lineHeight: 2 }}>المدينة بس، مش العنوان. وكل واحد بيختار يظهر ولا لأ.</div>
    </div>
  );
}

/** السوق: your own listings and how the market stands. */
export function MarketLeft() {
  const rows = useLoad(() => market.list(), [] as MarketRow[]);
  const mine = rows.filter((row) => row.mine);
  const counts = {
    open: rows.filter((row) => row.status === 'Open').length,
    reserved: rows.filter((row) => row.status === 'Reserved').length,
  };
  return (
    <div>
      <Heading note="حاجاتك اللي معروضة">إعلاناتك</Heading>
      {mine.length === 0 && <div className="small">معندكش حاجة معروضة دلوقتي.</div>}
      {mine.map((row) => (
        <div key={row.id} className="row">
          <div className="grow"><div className="t1" style={{ fontSize: 14 }}>{row.title}</div><div className="t2">{row.status === 'Open' ? 'متاح' : row.status === 'Reserved' ? 'محجوز' : 'اتقفل'}</div></div>
        </div>
      ))}
      <div className="row"><div className="grow"><div className="t2">متاح في السوق</div></div><span className="chip">{counts.open}</span></div>
      <div className="row"><div className="grow"><div className="t2">محجوز</div></div><span className="chip">{counts.reserved}</span></div>
    </div>
  );
}

/** الدفتر: what the year will actually contain. */
export function BookLeft() {
  const year = new Date().getFullYear();
  const summary = useLoad(() => book.summary(year), null as BookSummaryRow | null);
  return (
    <div>
      <Heading note={`اللي هيدخل دفتر ${year}`}>جوه الدفتر</Heading>
      {!summary && <div className="small">بنحسب السنة…</div>}
      {summary && (
        <>
          <div className="row"><div className="grow"><div className="t2">أعضاء</div></div><span className="chip">{summary.members}</span></div>
          <div className="row"><div className="grow"><div className="t2">ذكريات</div></div><span className="chip">{summary.memories}</span></div>
          <div className="row"><div className="grow"><div className="t2">صور</div></div><span className="chip">{summary.photos}</span></div>
          <div className="row"><div className="grow"><div className="t2">أطباق</div></div><span className="chip">{summary.dishes}</span></div>
          <div className="row"><div className="grow"><div className="t2">مناسبات</div></div><span className="chip">{summary.events}</span></div>
        </>
      )}
      <div className="small" style={{ marginTop: 10, lineHeight: 2 }}>الأرقام دي بتتحدّث لوحدها من الأقسام، والدفتر بيتولّد منها في لحظته.</div>
    </div>
  );
}

/** الدردشة: who is actually talking. */
export function ChatLeft() {
  const messages = useLoad(() => chat.list(), []);
  const names = Array.from(new Set(messages.map((m) => m.authorName)));
  return (
    <div>
      <Heading note="اللي بيكتب هنا">في الدردشة دلوقتي</Heading>
      <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap' }}>
        {names.map((name) => <span key={name} className="chip">{name}</span>)}
      </div>
    </div>
  );
}
