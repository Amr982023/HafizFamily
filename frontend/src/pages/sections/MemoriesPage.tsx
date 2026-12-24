import { useEffect, useState } from 'react';
import { memories, type Game, type Memory, type Story } from '../../api/endpoints';
import { ImagePicker } from '../../components/ImagePicker';
import { Photo } from '../../components/Photo';
import { SECTIONS } from '../../sections';
import { SectionPage } from './SectionPage';

const section = SECTIONS.find((s) => s.key === 'memories')!;

export function MemoriesPage() {
  const [items, setItems] = useState<Memory[]>([]);
  const [years, setYears] = useState<number[]>([]);
  const [year, setYear] = useState<number | null>(null);
  const [games, setGames] = useState<Game[]>([]);
  const [stories, setStories] = useState<Story[]>([]);
  const [form, setForm] = useState({ year: new Date().getFullYear(), title: '', body: '' });
  const [images, setImages] = useState<string[]>([]);
  const [guess, setGuess] = useState<Record<string, string>>({});
  const [error, setError] = useState<string | null>(null);

  async function load(filter: number | null = year) {
    try {
      const [list, allYears, openGames, voice] = await Promise.all([
        memories.list(filter ?? undefined), memories.years(), memories.games(), memories.stories(),
      ]);
      setItems(list);
      setYears(allYears);
      setGames(openGames);
      setStories(voice);
    } catch {
      setError('الذكريات مش راضية تفتح دلوقتي.');
    }
  }

  useEffect(() => {
    void load(null);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  async function add(event: React.FormEvent) {
    event.preventDefault();
    if (!form.title.trim()) return;
    try {
      await memories.create({ ...form, imageIds: images });
      setForm({ year: new Date().getFullYear(), title: '', body: '' });
      setImages([]);
      await load();
    } catch {
      setError('الذكرى متسجلتش. السنة والاسم مطلوبين.');
    }
  }

  return (
    <SectionPage
      section={section}
      left={
        <div>
          <div className="hand" style={{ fontSize: 24 }}>مين ده؟</div>
          <div style={{ marginTop: 10 }}>
            {games.length === 0 && <div className="small">مفيش صور قديمة في اللعبة لسه.</div>}
            {games.slice(0, 3).map((game) => (
              <div key={game.id} className="card" style={{ marginBottom: 8 }}>
                <div style={{ display: 'flex', gap: 10, alignItems: 'center' }}>
                  <Photo imageId={game.imageId} size={64} />
                  <div className="grow">
                    <div className="t2">{game.hint ?? 'صورة قديمة'} · {game.guessCount} تخمينات</div>
                    {game.revealed ? (
                      <div className="t1" style={{ fontSize: 14 }}>{game.answer}</div>
                    ) : (
                      <div style={{ display: 'flex', gap: 6, marginTop: 4 }}>
                        <input value={guess[game.id] ?? ''} onChange={(e) => setGuess((c) => ({ ...c, [game.id]: e.target.value }))}
                          placeholder="خمّن…" style={{ flex: 1, height: 32, borderRadius: 6, border: '1px solid rgba(120,100,70,.3)', padding: '0 8px', background: 'rgba(255,255,255,.6)' }} />
                        <button className="btn btn--ghost" style={{ padding: '4px 10px', fontSize: 12 }}
                          onClick={() => memories.guess(game.id, guess[game.id] ?? '').then(() => load())}>خمّن</button>
                      </div>
                    )}
                  </div>
                </div>
              </div>
            ))}
          </div>

          <div className="hand" style={{ fontSize: 22, marginTop: 14 }}>حكاية الأسبوع</div>
          {stories.length === 0 ? (
            <div className="small" style={{ marginTop: 8 }}>لسه مفيش تسجيل. أول حكاية تبقى من كبير العيلة.</div>
          ) : (
            stories.slice(0, 3).map((story) => (
              <div key={story.id} className="row">
                <div className="grow">
                  <div className="t1" style={{ fontSize: 14 }}>{story.title}</div>
                  <div className="t2">{story.speakerName} · {Math.round(story.durationSeconds / 60)} دقيقة</div>
                </div>
                <span className="chip">{story.weekKey}</span>
              </div>
            ))
          )}
        </div>
      }
    >
      <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap' }}>
        <button className={`yearchip ${year === null ? 'on' : ''}`} onClick={() => { setYear(null); void load(null); }}>الكل</button>
        {years.map((y) => (
          <button key={y} className={`yearchip ${year === y ? 'on' : ''}`} onClick={() => { setYear(y); void load(y); }}>{y}</button>
        ))}
      </div>

      <form className="card" style={{ marginTop: 12 }} onSubmit={add}>
        <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
          <input type="number" value={form.year} onChange={(e) => setForm({ ...form, year: Number(e.target.value) })}
            style={{ width: 100, height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 10px', background: 'rgba(255,255,255,.6)' }} />
          <input value={form.title} onChange={(e) => setForm({ ...form, title: e.target.value })} placeholder="عنوان الذكرى"
            style={{ flex: 1, minWidth: 180, height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 10px', background: 'rgba(255,255,255,.6)' }} />
        </div>
        <textarea value={form.body} onChange={(e) => setForm({ ...form, body: e.target.value })} placeholder="اكتب اللي حصل…" rows={2}
          style={{ width: '100%', marginTop: 8, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: 10, background: 'rgba(255,255,255,.6)', fontFamily: 'inherit' }} />
        <div style={{ display: 'flex', gap: 10, alignItems: 'center', marginTop: 10, flexWrap: 'wrap' }}>
          <ImagePicker value={images} onChange={setImages} label="صور" />
          <div style={{ flex: 1 }} />
          <button className="btn btn--gold" type="submit">أضف ذكرى</button>
        </div>
      </form>

      {error && <div className="form-error">{error}</div>}

      <div style={{ marginTop: 12 }}>
        {items.map((memory) => (
          <article key={memory.id} className="card" style={{ marginBottom: 10 }}>
            <div style={{ display: 'flex', alignItems: 'baseline', gap: 10 }}>
              <span style={{ fontFamily: 'var(--font-display)', fontWeight: 700, fontSize: 22, color: '#87975a' }}>{memory.year}</span>
              <span style={{ fontFamily: 'var(--font-display)', fontWeight: 700, fontSize: 17 }}>{memory.title}</span>
            </div>
            {memory.body && <p style={{ marginTop: 6, fontSize: 14, lineHeight: 1.9 }}>{memory.body}</p>}
            {memory.imageIds.length > 0 && (
              <div style={{ display: 'flex', gap: 6, marginTop: 8, flexWrap: 'wrap' }}>
                {memory.imageIds.map((id) => <Photo key={id} imageId={id} size={120} />)}
              </div>
            )}
            <div className="tiny" style={{ marginTop: 6 }}>أضافها {memory.createdByName}</div>
          </article>
        ))}
        {items.length === 0 && <div className="small">مفيش ذكريات مسجلة. ابدأ بسنة وصورة.</div>}
      </div>
    </SectionPage>
  );
}
