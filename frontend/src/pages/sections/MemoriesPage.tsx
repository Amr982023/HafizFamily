import { useEffect, useState } from 'react';
import { memories, type Game, type Memory, type SectionFilter } from '../../api/endpoints';
import { Filters } from '../../components/Filters';
import { Engagement } from '../../components/Engagement';
import { ImagePicker } from '../../components/ImagePicker';
import { Gallery } from '../../components/Gallery';
import { Photo } from '../../components/Photo';
import { MemoriesLeft } from '../../components/leftpages';
import { SECTIONS } from '../../sections';
import { SectionPage } from './SectionPage';

const section = SECTIONS.find((s) => s.key === 'memories')!;

export function MemoriesPage() {
  const [items, setItems] = useState<Memory[]>([]);
  const [year, setYear] = useState<number | null>(null);
  const [filter, setFilter] = useState<SectionFilter>({});
  const [open, setOpen] = useState<string | null>(null);
  const [games, setGames] = useState<Game[]>([]);
  const [form, setForm] = useState({ year: new Date().getFullYear(), title: '', body: '' });
  const [images, setImages] = useState<string[]>([]);
  const [guess, setGuess] = useState<Record<string, string>>({});
  const [error, setError] = useState<string | null>(null);

  async function load(onlyYear: number | null = year, sectionFilter: SectionFilter = filter) {
    try {
      const [list, , openGames] = await Promise.all([
        memories.list(onlyYear ?? undefined, sectionFilter), memories.years(), memories.games(),
      ]);
      setItems(list);
      setGames(openGames);
    } catch {
      setError('الذكريات مش راضية تفتح دلوقتي.');
    }
  }

  useEffect(() => {
    void load(null, filter);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [filter]);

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

  const opened = items.find((m) => m.id === open) ?? null;

  return (
    <SectionPage section={section} left={<MemoriesLeft />}>
      {opened ? (
        <div>
          <button className="btn btn--ghost shelf__back" onClick={() => setOpen(null)}>→ رجوع لرفّ الذكريات</button>
          <article className="card memo-page">
            <div className="memo-page__head">
              <span className="memo-page__year">{opened.year}</span>
              <h2 className="memo-page__title">{opened.title}</h2>
            </div>
            <Gallery imageIds={opened.imageIds} />
            {opened.body && <p className="memo-page__body">{opened.body}</p>}
            <div className="tiny" style={{ marginTop: 8 }}>أضافها {opened.createdByName}</div>
            <Engagement target="memory" id={opened.id} likes={opened.likes} comments={opened.comments}
              likedByMe={opened.likedByMe} onChanged={() => void load(year, filter)} />
          </article>
        </div>
      ) : (
        <div>
          <Filters value={filter} onChange={(next) => { setFilter(next); setYear(next.year ?? null); }} />

          {error && <div className="form-error">{error}</div>}

          <div className="shelf">
            {items.map((memory) => (
              <button key={memory.id} className="memo-book" onClick={() => setOpen(memory.id)} title={memory.title}>
                <span className="memo-book__stitch" aria-hidden="true" />
                <span className="memo-book__cover">
                  {memory.imageIds.length > 0 && <Photo imageId={memory.imageIds[0]} width="100%" height={92} />}
                  <span className="memo-book__year">{memory.year}</span>
                  <span className="memo-book__title">{memory.title}</span>
                  <span className="memo-book__meta">
                    {memory.imageIds.length > 0 ? `${memory.imageIds.length} صور` : 'بدون صور'}
                    {memory.comments > 0 ? ` · ${memory.comments} تعليق` : ''}
                  </span>
                </span>
              </button>
            ))}
            {items.length === 0 && <div className="small">مفيش ذكريات في الفلتر ده. جرّب سنة تانية.</div>}
          </div>

          <form className="card" style={{ marginTop: 16 }} onSubmit={add}>
            <div className="hand" style={{ fontSize: 20, marginBottom: 6 }}>اقفل ذكرى جديدة</div>
            <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
              <input type="number" value={form.year} onChange={(e) => setForm({ ...form, year: Number(e.target.value) })}
                style={{ width: 100, height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 10px', background: 'rgba(255,255,255,.6)' }} />
              <input value={form.title} onChange={(e) => setForm({ ...form, title: e.target.value })} placeholder="عنوان الذكرى"
                style={{ flex: 1, minWidth: 180, height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 10px', background: 'rgba(255,255,255,.6)' }} />
            </div>
            <textarea value={form.body} onChange={(e) => setForm({ ...form, body: e.target.value })} placeholder="اكتب اللي حصل…" rows={2}
              style={{ width: '100%', marginTop: 8, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: 10, background: 'rgba(255,255,255,.6)', fontFamily: 'inherit' }} />
            <div style={{ display: 'flex', gap: 10, alignItems: 'center', marginTop: 10, flexWrap: 'wrap' }}>
              <ImagePicker value={images} onChange={setImages} label="صور (أكتر من واحدة)" multiple max={20} />
              <div style={{ flex: 1 }} />
              <button className="btn btn--gold" type="submit">أضف ذكرى</button>
            </div>
            {images.length > 0 && (
              <div className="tiny" style={{ marginTop: 6 }}>{images.length} صور، بالترتيب اللي اخترتهم بيه.</div>
            )}
          </form>

          {games.length > 0 && (
            <div className="card" style={{ marginTop: 12 }}>
              <div className="hand" style={{ fontSize: 20, marginBottom: 6 }}>مين ده؟</div>
              {games.slice(0, 3).map((game) => (
                <div key={game.id} className="row">
                  <Photo imageId={game.imageId} size={58} />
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
              ))}
            </div>
          )}
        </div>
      )}
    </SectionPage>
  );
}
