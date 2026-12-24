import { useState } from 'react';
import { downloadBook } from '../../api/endpoints';
import { SECTIONS } from '../../sections';
import { SectionPage } from './SectionPage';

const section = SECTIONS.find((s) => s.key === 'book')!;

export function BookPage() {
  const [year, setYear] = useState(new Date().getFullYear());
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function download() {
    setBusy(true);
    setError(null);
    try {
      await downloadBook(year);
    } catch {
      setError('الدفتر مش راضي يتولّد. جرّب تاني.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <SectionPage
      section={section}
      left={
        <div>
          <div className="hand" style={{ fontSize: 24 }}>جوه الدفتر</div>
          <div className="small" style={{ marginTop: 10, lineHeight: 2 }}>
            الدفتر بيتولّد من بيانات الموقع: أعضاء السنة، الذكريات، الأطباق اللي فازت، والمناسبات.
            مفيش حد بيرتّبه بإيده.
          </div>
        </div>
      }
    >
      <div className="card">
        <div style={{ display: 'flex', alignItems: 'center', gap: 10, flexWrap: 'wrap' }}>
          <span className="small">السنة</span>
          <input type="number" value={year} onChange={(e) => setYear(Number(e.target.value))}
            style={{ width: 110, height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 10px', background: 'rgba(255,255,255,.6)' }} />
          <button className="btn btn--gold" onClick={download} disabled={busy}>{busy ? 'بيتولّد…' : 'حمّل الدفتر PDF'}</button>
        </div>
        <div className="tiny" style={{ marginTop: 8 }}>بيتولّد في لحظتها، ومش بيتخزن على السيرفر.</div>
      </div>
      {error && <div className="form-error">{error}</div>}
    </SectionPage>
  );
}
