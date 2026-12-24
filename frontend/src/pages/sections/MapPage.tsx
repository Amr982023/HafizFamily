import { useEffect, useState } from 'react';
import { directory, profile, type MapPin } from '../../api/endpoints';
import { useAuth } from '../../auth/AuthContext';
import { SECTIONS } from '../../sections';
import { SectionPage } from './SectionPage';

const section = SECTIONS.find((s) => s.key === 'map')!;

export function MapPage() {
  const { member, refreshMember } = useAuth();
  const [pins, setPins] = useState<MapPin[]>([]);
  const [city, setCity] = useState('');
  const [error, setError] = useState<string | null>(null);

  async function load() {
    try {
      setPins(await directory.map());
    } catch {
      setError('الخريطة مش راضية تفتح.');
    }
  }

  useEffect(() => {
    void load();
  }, []);

  const byCity = pins.reduce<Record<string, MapPin[]>>((acc, pin) => {
    (acc[pin.city] ??= []).push(pin);
    return acc;
  }, {});

  async function save(optIn: boolean) {
    if (!city.trim()) return;
    await profile.update({ city: city.trim(), mapOptIn: optIn });
    await refreshMember();
    await load();
  }

  return (
    <SectionPage
      section={section}
      left={
        <div>
          <div className="hand" style={{ fontSize: 24 }}>مدينتك بس</div>
          <div className="small" style={{ marginTop: 10, lineHeight: 2 }}>
            الخريطة بتعرض المدينة أو المنطقة، مش العنوان. لو مش عايز تظهر، متفعّلش الخيار.
          </div>
          <div className="card" style={{ marginTop: 12 }}>
            <input value={city} onChange={(e) => setCity(e.target.value)} placeholder="المدينة أو المنطقة"
              style={{ width: '100%', height: 38, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 10px', background: 'rgba(255,255,255,.6)' }} />
            <div style={{ display: 'flex', gap: 8, marginTop: 8 }}>
              <button className="btn btn--gold" onClick={() => save(true)}>ظهرني على الخريطة</button>
              <button className="btn btn--ghost" onClick={() => save(false)}>شيلني</button>
            </div>
          </div>
        </div>
      }
    >
      {error && <div className="form-error">{error}</div>}
      {Object.keys(byCity).length === 0 && <div className="small">محدش فعّل موقعه لسه.</div>}
      {Object.entries(byCity).map(([cityName, people]) => (
        <div key={cityName} className="card" style={{ marginBottom: 10 }}>
          <div style={{ fontFamily: 'var(--font-display)', fontWeight: 700, fontSize: 18 }}>{cityName}</div>
          <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap', marginTop: 6 }}>
            {people.map((pin) => (
              <span key={pin.memberId} className="chip">{pin.name}{pin.branch ? ` · ${pin.branch}` : ''}</span>
            ))}
          </div>
        </div>
      ))}
      {member && !member.id.startsWith('demo') && (
        <div className="tiny" style={{ marginTop: 10 }}>الخريطة بتتحدّث أول ما حد يغيّر مدينته.</div>
      )}
    </SectionPage>
  );
}
