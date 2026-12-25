import { useState } from 'react';
import { importTree, type TreeImportPerson, type TreeImportProblem, type TreeImportResult } from '../../api/endpoints';

const SAMPLE = `{
  "people": [
    { "key": "grandfather", "fullName": "الحاج عبد الحفيظ", "relation": "الجد", "gender": "male", "spouseName": "ست زينب", "birthYear": 1928, "deathYear": 2017 },
    { "key": "mahmoud", "fullName": "محمود عبد الحفيظ", "parentKey": "grandfather", "relation": "الابن الكبير", "gender": "male", "spouseName": "نوال", "birthYear": 1952 },
    { "key": "karim", "fullName": "كريم محمود", "parentKey": "mahmoud", "relation": "حفيد", "gender": "male", "birthYear": 1994 }
  ]
}`;

/**
 * The admin's door for a dictated family. Preview is a dry run: it reports exactly what the
 * real run would do, and writes nothing. One bad line stops the whole file.
 */
export function TreeImportPanel({ onImported }: { onImported: () => void }) {
  const [text, setText] = useState(SAMPLE);
  const [busy, setBusy] = useState<'preview' | 'apply' | null>(null);
  const [result, setResult] = useState<TreeImportResult | null>(null);
  const [problems, setProblems] = useState<TreeImportProblem[]>([]);
  const [message, setMessage] = useState<string | null>(null);

  function parse(): TreeImportPerson[] | null {
    setProblems([]);
    setResult(null);
    setMessage(null);
    try {
      const data = JSON.parse(text) as unknown;
      const people = Array.isArray(data) ? data : (data as { people?: unknown })?.people;
      if (!Array.isArray(people)) {
        setMessage('الملف لازم يكون فيه قايمة people.');
        return null;
      }
      return people as TreeImportPerson[];
    } catch {
      setMessage('الـ JSON مش مقروء. راجع الأقواس والفواصل.');
      return null;
    }
  }

  async function run(dryRun: boolean) {
    const people = parse();
    if (!people) return;

    setBusy(dryRun ? 'preview' : 'apply');
    try {
      const answer = await importTree(people, dryRun);
      setResult(answer.result ?? null);
      setProblems(answer.problems ?? []);
      if (answer.message) setMessage(answer.message);
      if (answer.result && !dryRun) onImported();
    } catch {
      setMessage('مش عارف أوصل للسيرفر. جرّب تاني.');
    } finally {
      setBusy(null);
    }
  }

  return (
    <details className="card tree-import">
      <summary>استيراد أسماء العيلة (JSON)</summary>

      <p className="small" style={{ marginTop: 8 }}>
        كل سطر: اسم، ومين تحته بـ <code>parentKey</code>، والباقي لو معروف. المعاينة مش بتكتب حاجة.
        نفس الملف لو اتشغّل تاني بيصحّح اللي موجود مش بيكرّره.
      </p>

      <textarea
        className="tree-import__text"
        value={text}
        onChange={(event) => setText(event.target.value)}
        spellCheck={false}
        dir="ltr"
        rows={12}
        aria-label="ملف الأسماء"
      />

      <div style={{ display: 'flex', gap: 8, marginTop: 8, flexWrap: 'wrap' }}>
        <button type="button" className="btn btn--ghost" onClick={() => void run(true)} disabled={busy !== null}>
          {busy === 'preview' ? 'بتراجع…' : 'معاينة'}
        </button>
        <button type="button" className="btn btn--gold" onClick={() => void run(false)} disabled={busy !== null}>
          {busy === 'apply' ? 'بيستورد…' : 'استورد'}
        </button>
        <button type="button" className="btn btn--ghost" onClick={() => setText(SAMPLE)} disabled={busy !== null}>
          مثال
        </button>
      </div>

      {message && <div className="form-error">{message}</div>}

      {problems.length > 0 && (
        <div className="form-error">
          <div>مفيش حاجة اتكتبت. السطور دي محتاجة تصليح:</div>
          <ul style={{ margin: '6px 0 0', paddingInlineStart: 18 }}>
            {problems.map((problem) => (
              <li key={`${problem.path}-${problem.code}`} className="small" style={{ color: '#7a3227' }}>
                <span style={{ direction: 'ltr', display: 'inline-block' }}>{problem.path}</span> — {problem.message}
              </li>
            ))}
          </ul>
        </div>
      )}

      {result && (
        <div className="form-ok">
          <div>
            {result.dryRun ? 'معاينة: ' : 'خلصنا: '}
            اتضاف {result.created} · اتعدّل {result.updated} · زي ما هو {result.unchanged}
          </div>
          {result.people.length > 0 && (
            <div className="tree-import__rows">
              {result.people.map((row) => (
                <span key={`${row.id}-${row.action}`} className="chip">
                  {row.fullName}
                  <span className="tiny">
                    {row.action === 'created' ? 'جديد' : row.action === 'updated' ? 'اتعدّل' : 'زي ما هو'}
                  </span>
                </span>
              ))}
            </div>
          )}
        </div>
      )}
    </details>
  );
}
