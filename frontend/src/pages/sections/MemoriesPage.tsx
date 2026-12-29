import { useEffect, useState } from 'react';
import { memories, type Game, type Memory, type SectionFilter } from '../../api/endpoints';
import { Filters, MONTHS, daysIn } from '../../components/Filters';
import { Engagement } from '../../components/Engagement';
import { ImagePicker } from '../../components/ImagePicker';
import { VideoPicker } from '../../components/VideoPicker';
import { MemoryVideo } from '../../components/MemoryVideo';
import { Gallery } from '../../components/Gallery';
import { Photo } from '../../components/Photo';
import { MemoriesLeft, photosLabel, videosLabel } from '../../components/leftpages';
import { useAuth } from '../../auth/AuthContext';
import { SECTIONS } from '../../sections';
import { SectionPage } from './SectionPage';

const section = SECTIONS.find((s) => s.key === 'memories')!;
const thisYear = new Date().getFullYear();

type DateDraft = { year: number; month: number | null; day: number | null };
const emptyDate = (): DateDraft => ({ year: thisYear, month: null, day: null });

export function MemoriesPage() {
  const { member } = useAuth();
  const isAdmin = member?.role === 'Admin';
  const [items, setItems] = useState<Memory[]>([]);
  const [filter, setFilter] = useState<SectionFilter>({});
  const [yearsVersion, setYearsVersion] = useState(0);
  const [open, setOpen] = useState<string | null>(null);
  const [games, setGames] = useState<Game[]>([]);
  const [form, setForm] = useState({ ...emptyDate(), title: '', body: '' });
  const [images, setImages] = useState<string[]>([]);
  const [videos, setVideos] = useState<string[]>([]);
  const [guess, setGuess] = useState<Record<string, string>>({});
  const [error, setError] = useState<string | null>(null);
  // Adding photos is open to the whole family, not only the memory's writer.
  const [addingPhotos, setAddingPhotos] = useState(false);
  const [newPhotos, setNewPhotos] = useState<string[]>([]);
  const [addingPhotosBusy, setAddingPhotosBusy] = useState(false);
  // Videos follow the same rule as photos: anyone in the family adds them, the words stay with the writer.
  const [addingVideos, setAddingVideos] = useState(false);
  const [newVideos, setNewVideos] = useState<string[]>([]);
  const [addingVideosBusy, setAddingVideosBusy] = useState(false);
  // A memory opens at the top of the notebook: the card you tapped may be far down the page, and
  // the opened memory starts at its first line, not wherever you happened to be scrolled.
  useEffect(() => {
    if (open) window.scrollTo({ top: 0, behavior: 'auto' });
  }, [open]);
  const [editing, setEditing] = useState(false);
  const [saving, setSaving] = useState(false);
  const [edit, setEdit] = useState({ ...emptyDate(), title: '', body: '' });
  const [editImages, setEditImages] = useState<string[]>([]);
  const [editVideos, setEditVideos] = useState<string[]>([]);
  const [editCover, setEditCover] = useState<string | null>(null);

  async function load(sectionFilter: SectionFilter = filter) {
    try {
      const [list, openGames] = await Promise.all([
        memories.list(sectionFilter), memories.games(),
      ]);
      setItems(list);
      setGames(openGames);
    } catch {
      setError('الذكريات مش راضية تفتح دلوقتي.');
    }
  }

  useEffect(() => {
    void load(filter);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [filter]);

  async function add(event: React.FormEvent) {
    event.preventDefault();
    if (!form.title.trim()) return;
    try {
      await memories.create({
        year: form.year, month: form.month, day: form.day,
        title: form.title, body: form.body, imageIds: images, videoIds: videos,
      });
      setForm({ ...emptyDate(), title: '', body: '' });
      setImages([]);
      setVideos([]);
      setYearsVersion((version) => version + 1);
      await load();
    } catch {
      setError('الذكرى متسجلتش. السنة والاسم مطلوبين، واليوم لازم يكون في الشهر ده.');
    }
  }

  const opened = items.find((m) => m.id === open) ?? null;

  function startEdit(memory: Memory) {
    setEdit({ year: memory.year, month: memory.month, day: memory.day, title: memory.title, body: memory.body });
    setEditImages(memory.imageIds);
    setEditVideos(memory.videoIds);
    setEditCover(coverOf(memory));
    setError(null);
    setEditing(true);
  }

  function removeEditImage(imageId: string) {
    const left = editImages.filter((id) => id !== imageId);
    setEditImages(left);
    // The cover is always one of the photos; when it goes, the first one left takes over.
    if (editCover === imageId) setEditCover(left[0] ?? null);
  }

  async function saveEdit(event: React.FormEvent) {
    event.preventDefault();
    if (!opened || !edit.title.trim()) return;
    setSaving(true);
    setError(null);
    try {
      await memories.update(opened.id, {
        year: edit.year,
        month: edit.month,
        day: edit.day,
        title: edit.title.trim(),
        body: edit.body,
        imageIds: editImages,
        videoIds: editVideos,
        coverImageId: editCover,
      });
      setEditing(false);
      setYearsVersion((version) => version + 1);
      await load();
    } catch {
      setError('التعديل مش راضي يتحفظ. جرّب تاني.');
    } finally {
      setSaving(false);
    }
  }

  async function saveNewPhotos() {
    if (!opened || newPhotos.length === 0) return;
    setAddingPhotosBusy(true);
    setError(null);
    try {
      await memories.addImages(opened.id, newPhotos);
      setNewPhotos([]);
      setAddingPhotos(false);
      await load();
    } catch {
      setError('الصور مش راضية تتضاف. جرّب تاني.');
    } finally {
      setAddingPhotosBusy(false);
    }
  }

  async function saveNewVideos() {
    if (!opened || newVideos.length === 0) return;
    setAddingVideosBusy(true);
    setError(null);
    try {
      await memories.addVideos(opened.id, newVideos);
      setNewVideos([]);
      setAddingVideos(false);
      await load();
    } catch {
      setError('الفيديو مش راضي يتضاف. جرّب تاني.');
    } finally {
      setAddingVideosBusy(false);
    }
  }

  return (
    <SectionPage section={section} left={<MemoriesLeft refreshKey={yearsVersion} />}>
      {opened ? (
        <div>
          <div className="memo-bar">
            <button className="btn btn--ghost" onClick={() => {
              setOpen(null); setEditing(false); setAddingPhotos(false); setNewPhotos([]);
              setAddingVideos(false); setNewVideos([]);
            }}>→ رجوع لرفّ الذكريات</button>
            {(opened.mine || isAdmin) && !editing && (
              <button className="btn btn--ghost" onClick={() => startEdit(opened)}>تعديل الذكرى</button>
            )}
            {!editing && (
              <button className="btn btn--ghost" onClick={() => setAddingPhotos((open) => !open)}>
                {addingPhotos ? 'إلغاء الصور' : 'أضف صور'}
              </button>
            )}
            {!editing && (
              <button className="btn btn--ghost" onClick={() => setAddingVideos((open) => !open)}>
                {addingVideos ? 'إلغاء الفيديو' : 'أضف فيديو'}
              </button>
            )}
          </div>

          {editing ? (
            <form className="card memo-page memo-edit" onSubmit={saveEdit}>
              <div className="memo-page__head">
                <input type="number" className="memo-edit__year" value={edit.year} aria-label="السنة"
                  onChange={(e) => setEdit({ ...edit, year: Number(e.target.value) })} />
                <select className="memo-edit__pick" value={edit.month ?? ''} aria-label="الشهر"
                  onChange={(e) => setEdit({ ...edit, month: e.target.value ? Number(e.target.value) : null, day: null })}>
                  <option value="">الشهر</option>
                  {MONTHS.map((name, i) => <option key={name} value={i + 1}>{name}</option>)}
                </select>
                <select className="memo-edit__pick" value={edit.day ?? ''} aria-label="اليوم" disabled={!edit.month}
                  onChange={(e) => setEdit({ ...edit, day: e.target.value ? Number(e.target.value) : null })}>
                  <option value="">اليوم</option>
                  {daysIn(edit.year, edit.month).map((d) => <option key={d} value={d}>{d}</option>)}
                </select>
                <input className="memo-edit__title" value={edit.title} placeholder="عنوان الذكرى" aria-label="العنوان"
                  onChange={(e) => setEdit({ ...edit, title: e.target.value })} />
              </div>
              <div className="tiny" style={{ marginTop: 6 }}>
                الشهر واليوم اختياريين: لو فاكر السنة بس، سيبهم فاضيين والذكرى هتفضل تحت السنة دي.
              </div>

              <textarea className="memo-edit__body" rows={3} value={edit.body} placeholder="اكتب اللي حصل…" aria-label="الحكاية"
                onChange={(e) => setEdit({ ...edit, body: e.target.value })} />

              <div className="memo-edit__label">
                الصور — «الغلاف» هي اللي بتظهر على رفّ الذكريات من برّه
              </div>
              <div className="memo-edit__photos">
                {editImages.map((id) => (
                  <div key={id} className={`cover-pick${editCover === id ? ' is-cover' : ''}`}>
                    <Photo imageId={id} size={96} />
                    {editCover === id && <span className="cover-pick__badge">الغلاف</span>}
                    <div className="cover-pick__row">
                      <button type="button" className="cover-pick__btn" onClick={() => setEditCover(id)} disabled={editCover === id}>
                        {editCover === id ? 'هي الغلاف' : 'خليها الغلاف'}
                      </button>
                      <button type="button" className="cover-pick__x" onClick={() => removeEditImage(id)} aria-label="شيل الصورة">×</button>
                    </div>
                  </div>
                ))}
                <ImagePicker value={[]} onChange={(ids) => setEditImages((current) => [...current, ...ids])}
                  label="صور" multiple max={Math.max(1, 20 - editImages.length)} />
              </div>
              {editImages.length === 0 && <div className="tiny" style={{ marginTop: 6 }}>من غير صور، الغلاف هيفضل فاضي.</div>}

              <div className="memo-edit__label">فيديوهات — بتتشغّل جوّه الذكرى، والغلاف بيفضل صورة</div>
              <VideoPicker value={editVideos} onChange={setEditVideos} max={Math.max(1, 5 - editVideos.length)} />

              <div className="memo-edit__actions">
                <button className="btn btn--gold" type="submit" disabled={saving || !edit.title.trim()}>
                  {saving ? 'بيحفظ…' : 'احفظ التعديل'}
                </button>
                <button className="btn btn--ghost" type="button" onClick={() => setEditing(false)} disabled={saving}>
                  إلغاء
                </button>
              </div>
            </form>
          ) : (
            <article className="card memo-page">
              <div className="memo-page__head">
                <span className="memo-page__year">{dateLabel(opened)}</span>
                <h2 className="memo-page__title">{opened.title}</h2>
              </div>
              <Gallery imageIds={opened.imageIds} />
              {opened.videoIds.length > 0 && (
                <div className="memo-videos">
                  {opened.videoIds.map((id) => <MemoryVideo key={id} videoId={id} />)}
                </div>
              )}
              {addingPhotos && (
                <div className="memo-add-photos">
                  <div className="tiny">
                    أي حد في العيلة يقدر يضيف صور للذكرى دي. الكلام بيفضل لصاحبها.
                  </div>
                  <ImagePicker value={newPhotos} onChange={setNewPhotos} multiple
                    max={Math.max(1, 20 - opened.imageIds.length)} label="صور" />
                  {newPhotos.length > 0 && (
                    <div className="memo-add-photos__row">
                      {newPhotos.map((id) => (
                        <div key={id} className="cover-pick">
                          <Photo imageId={id} size={96} />
                          <div className="cover-pick__row">
                            <button type="button" className="cover-pick__x" aria-label="شيل الصورة"
                              onClick={() => setNewPhotos((current) => current.filter((x) => x !== id))}>×</button>
                          </div>
                        </div>
                      ))}
                    </div>
                  )}
                  <div className="memo-add-photos__actions">
                    <button className="btn btn--gold" type="button" disabled={addingPhotosBusy || newPhotos.length === 0}
                      onClick={() => void saveNewPhotos()}>
                      {addingPhotosBusy ? 'بيضيف…' : `أضف الصور${newPhotos.length > 0 ? ` (${newPhotos.length})` : ''}`}
                    </button>
                  </div>
                </div>
              )}
              {addingVideos && (
                <div className="memo-add-photos">
                  <div className="tiny">
                    أي حد في العيلة يقدر يضيف فيديو للذكرى دي. الكلام بيفضل لصاحبها.
                  </div>
                  <VideoPicker value={newVideos} onChange={setNewVideos} max={Math.max(1, 5 - opened.videoIds.length)} />
                  <div className="memo-add-photos__actions">
                    <button className="btn btn--gold" type="button" disabled={addingVideosBusy || newVideos.length === 0}
                      onClick={() => void saveNewVideos()}>
                      {addingVideosBusy ? 'بيضيف…' : `أضف الفيديو${newVideos.length > 0 ? ` (${newVideos.length})` : ''}`}
                    </button>
                  </div>
                </div>
              )}
              {opened.body && <p className="memo-page__body">{opened.body}</p>}
              <div className="tiny" style={{ marginTop: 8 }}>أضافها {opened.createdByName}</div>
              <Engagement target="memory" id={opened.id} likes={opened.likes} comments={opened.comments}
                likedByMe={opened.likedByMe} onChanged={() => void load()} />
            </article>
          )}
        </div>
      ) : (
        <div>
          <Filters section="memories" refreshKey={yearsVersion} value={filter} onChange={setFilter} />

          {error && <div className="form-error">{error}</div>}

          <div className="shelf">
            {items.map((memory) => (
              <button key={memory.id} className="memo-book" onClick={() => setOpen(memory.id)} title={memory.title}>
                <span className="memo-book__stitch" aria-hidden="true" />
                <span className="memo-book__cover">
                  {coverOf(memory) && <Photo imageId={coverOf(memory)} width="100%" height={92} />}
                  <span className="memo-book__year">{memory.year}</span>
                  <span className="memo-book__title">{memory.title}</span>
                  <span className="memo-book__meta">
                    {memory.month ? `${shortDate(memory)} · ` : ''}
                    {photosLabel(memory.imageIds.length)}
                    {memory.videoIds.length > 0 ? ` · ${videosLabel(memory.videoIds.length)}` : ''}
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
                aria-label="السنة"
                style={{ width: 100, height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 10px', background: 'rgba(255,255,255,.6)' }} />
              <select value={form.month ?? ''} aria-label="الشهر"
                onChange={(e) => setForm({ ...form, month: e.target.value ? Number(e.target.value) : null, day: null })}
                style={{ height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 8px', background: 'rgba(255,255,255,.6)', fontFamily: 'inherit' }}>
                <option value="">الشهر (اختياري)</option>
                {MONTHS.map((name, i) => <option key={name} value={i + 1}>{name}</option>)}
              </select>
              <select value={form.day ?? ''} aria-label="اليوم" disabled={!form.month}
                onChange={(e) => setForm({ ...form, day: e.target.value ? Number(e.target.value) : null })}
                style={{ height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 8px', background: 'rgba(255,255,255,.6)', fontFamily: 'inherit' }}>
                <option value="">اليوم (اختياري)</option>
                {daysIn(form.year, form.month).map((d) => <option key={d} value={d}>{d}</option>)}
              </select>
              <input value={form.title} onChange={(e) => setForm({ ...form, title: e.target.value })} placeholder="عنوان الذكرى"
                style={{ flex: 1, minWidth: 180, height: 40, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: '0 10px', background: 'rgba(255,255,255,.6)' }} />
            </div>
            <textarea value={form.body} onChange={(e) => setForm({ ...form, body: e.target.value })} placeholder="اكتب اللي حصل…" rows={2}
              style={{ width: '100%', marginTop: 8, borderRadius: 8, border: '1px solid rgba(120,100,70,.3)', padding: 10, background: 'rgba(255,255,255,.6)', fontFamily: 'inherit' }} />
            <div style={{ display: 'flex', gap: 10, alignItems: 'center', marginTop: 10, flexWrap: 'wrap' }}>
              <ImagePicker value={images} onChange={setImages} label="صور (أكتر من واحدة)" multiple max={20} />
            <div style={{ marginTop: 8 }}>
              <VideoPicker value={videos} onChange={setVideos} max={5} />
            </div>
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

/** The chosen cover, or the first photo when none was chosen (or the chosen one is gone). */
function coverOf(memory: Memory): string | null {
  if (memory.coverImageId && memory.imageIds.includes(memory.coverImageId)) return memory.coverImageId;
  return memory.imageIds[0] ?? null;
}

/** A memory knows its year, and sometimes the month and the day with it. */
function dateLabel(memory: Memory): string {
  if (!memory.month) return String(memory.year);
  const month = MONTHS[memory.month - 1] ?? '';
  return memory.day ? `${memory.day} ${month} ${memory.year}` : `${month} ${memory.year}`;
}

/** The same date without the year, for the shelf where the year has its own line. */
function shortDate(memory: Memory): string {
  if (!memory.month) return '';
  const month = MONTHS[memory.month - 1] ?? '';
  return memory.day ? `${memory.day} ${month}` : month;
}
