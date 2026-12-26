import { useEffect, useState } from 'react';
import { directory, profile, type NumberRow, type SectionFilter } from '../../api/endpoints';
import { Filters } from '../../components/Filters';
import { useAuth } from '../../auth/AuthContext';
import { SECTIONS } from '../../sections';
import { SectionPage } from './SectionPage';

const section = SECTIONS.find((s) => s.key === 'numbers')!;

export function NumbersPage() {
  const { member, refreshMember } = useAuth();
  const [rows, setRows] = useState<NumberRow[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [phone, setPhone] = useState('');
  const [filter, setFilter] = useState<SectionFilter>({});

  async function load() {
    try {
      setRows(await directory.numbers(filter.memberId));
    } catch {
      setError('الأرقام مش راضية تفتح.');
    }
  }

  useEffect(() => {
    void load();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [filter]);

  // The list always carries your own row now, so the state line reads from what was saved,
  // whether or not the number is showing to anyone else.
  const mine = rows.find((row) => row.memberId === member?.id);
  const myNumber = mine?.phone ?? member?.phone ?? null;
  const showing = mine?.optedIn ?? false;

  async function toggle(optIn: boolean) {
    await profile.update({ numbersOptIn: optIn, phone: phone || undefined });
    await refreshMember();
    await load();
  }

  return (
    <SectionPage
      section={section}
      filters={<Filters date={false} value={filter} onChange={setFilter} />}
      left={
        <div>
          <div className="hand" style={{ fontSize: 24 }}>رقمك بمزاجك</div>
          <div className="small" style={{ marginTop: 10, lineHeight: 2 }}>
            رقمك مش بيظهر لحد غير لما تختار إنت. لو قفلت الاختيار، الرقم بيتشال من الصفحة على طول.
          </div>
          <div className="card" style={{ marginTop: 12 }}>
            <div className="small">حالتك: {showing ? 'رقمك ظاهر' : 'رقمك مخفي'}{myNumber ? ` · ${myNumber}` : ''}</div>
            <input value={phone} onChange={(e) => setPhone(e.target.value)} placeholder={myNumber ?? 'اكتب رقمك'}
              dir="ltr" style={{ width: '100%', height: 38, marginTop: 8, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 10px', background: 'rgba(255,255,255,.6)' }} />
            <div style={{ display: 'flex', gap: 8, marginTop: 8 }}>
              <button className="btn btn--gold" onClick={() => toggle(true)}>أظهر رقمي</button>
              <button className="btn btn--ghost" onClick={() => toggle(false)}>اخفيه</button>
            </div>
          </div>
        </div>
      }
    >
      {error && <div className="form-error">{error}</div>}
      <div>
        {rows.map((row) => (
          <div key={row.memberId} className="row">
            <div className="grow">
              <div className="t1">{row.name}</div>
              <div className="t2">{row.branch ?? 'من العيلة'}</div>
            </div>
            {row.phone ? <span dir="ltr" style={{ fontFamily: 'var(--font-ui)' }}>{row.phone}</span> : <span className="tiny">مخفي</span>}
          </div>
        ))}
        {rows.length === 0 && <div className="small">محدش حط رقمه لسه.</div>}
      </div>
    </SectionPage>
  );
}
