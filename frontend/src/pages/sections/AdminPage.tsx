import { useEffect, useState } from 'react';
import { admin, type ActiveMember, type PendingMember } from '../../api/endpoints';
import { SECTIONS } from '../../sections';
import { SectionPage } from './SectionPage';

const section = SECTIONS.find((s) => s.key === 'admin')!;

const when = (iso: string) =>
  new Date(iso).toLocaleDateString('ar-EG', { day: 'numeric', month: 'long', year: 'numeric' });

/**
 * الإدارة: the door and the room. Every new account waits here until it is let in, so this is the
 * one page that decides who is family on paper.
 */
export function AdminPage() {
  const [pending, setPending] = useState<PendingMember[]>([]);
  const [members, setMembers] = useState<ActiveMember[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [busy, setBusy] = useState<string | null>(null);

  async function load() {
    try {
      const [waiting, inside] = await Promise.all([admin.pending(), admin.members()]);
      setPending(waiting);
      setMembers(inside);
    } catch {
      setError('صفحة الإدارة مش راضية تفتح دلوقتي.');
    }
  }

  useEffect(() => {
    void load();
  }, []);

  async function run(id: string, action: () => Promise<unknown>, done: string) {
    setBusy(id);
    setError(null);
    setNotice(null);
    try {
      await action();
      setNotice(done);
      await load();
    } catch {
      setError('العملية مش راضية تتم. جرّب تاني.');
    } finally {
      setBusy(null);
    }
  }

  async function reject(member: PendingMember) {
    setBusy(member.id);
    setError(null);
    setNotice(null);
    try {
      const result = await admin.reject(member.id);
      setNotice(result.removed
        ? `طلب ${member.fullName} اتشال خلاص.`
        : `${member.fullName} عنده محتوى في الدفتر، فاتوقّف بدل ما يتشال. المحتوى فضل مكانه.`);
      await load();
    } catch {
      setError('الطلب مش راضي يتشال. جرّب تاني.');
    } finally {
      setBusy(null);
    }
  }

  return (
    <SectionPage section={section}>
      {error && <div className="form-error">{error}</div>}
      {notice && <div className="form-ok">{notice}</div>}

      <div className="card">
        <div className="hand" style={{ fontSize: 22 }}>مستنيين على الباب</div>
        <div className="tiny" style={{ marginTop: 4, lineHeight: 1.9 }}>
          كل حساب جديد بيقف هنا لحد ما تفعّله. الإيميل لازم يكون متأكد الأول، وبعدها «فعّل» بتفتح له الدفتر.
        </div>

        {pending.length === 0 && <div className="small" style={{ marginTop: 12 }}>مفيش طلبات مستنية دلوقتي.</div>}

        {pending.map((member) => (
          <div key={member.id} className="row" style={{ alignItems: 'flex-start', flexWrap: 'wrap', gap: 8, marginTop: 12 }}>
            <div className="grow" style={{ minWidth: 180 }}>
              <div className="t1" style={{ fontSize: 15 }}>{member.fullName}</div>
              <div className="t2" dir="ltr" style={{ textAlign: 'start' }}>{member.email}</div>
              <div className="tiny" style={{ marginTop: 3 }}>اتسجل في {when(member.createdAt)}</div>
            </div>
            <span className={`chip ${member.emailVerified ? 'chip--gold' : ''}`}>
              {member.emailVerified ? 'الإيميل متأكد' : 'الإيميل لسه مأكدش'}
            </span>
            <div style={{ display: 'flex', gap: 6 }}>
              <button
                className="btn btn--gold"
                style={{ padding: '5px 12px', fontSize: 12 }}
                disabled={busy === member.id || !member.emailVerified}
                title={member.emailVerified ? 'افتح له الدفتر' : 'لازم يأكد إيميله الأول'}
                onClick={() => void run(member.id, () => admin.activate(member.id), `${member.fullName} بقى جوه الدفتر.`)}
              >
                فعّل
              </button>
              <button
                className="btn btn--ghost"
                style={{ padding: '5px 12px', fontSize: 12 }}
                disabled={busy === member.id}
                onClick={() => void reject(member)}
              >
                شيل الطلب
              </button>
            </div>
          </div>
        ))}
      </div>

      <div className="card" style={{ marginTop: 14 }}>
        <div className="hand" style={{ fontSize: 22 }}>الأعضاء</div>
        <div className="tiny" style={{ marginTop: 4 }}>اللي جوه الدفتر دلوقتي. «وقّف» بيقفل الحساب من غير ما يمسح حاجة كتبها.</div>

        {members.length === 0 && <div className="small" style={{ marginTop: 12 }}>مفيش حد جوه لسه.</div>}

        {members.map((member) => (
          <div key={member.id} className="row" style={{ alignItems: 'center', flexWrap: 'wrap', gap: 8, marginTop: 10 }}>
            <div className="grow" style={{ minWidth: 180 }}>
              <div className="t1" style={{ fontSize: 15 }}>{member.fullName}</div>
              <div className="t2" dir="ltr" style={{ textAlign: 'start' }}>{member.email}</div>
              <div className="tiny" style={{ marginTop: 3 }}>
                {member.activatedAt ? `دخل في ${when(member.activatedAt)}` : `اتسجل في ${when(member.createdAt)}`}
              </div>
            </div>
            <span className={`chip ${member.role === 'Admin' ? 'chip--gold' : ''}`}>
              {member.role === 'Admin' ? 'أدمن' : 'عضو'}
            </span>
            {member.role === 'Admin' ? (
              <span className="tiny">مش بيتوقّف</span>
            ) : (
              <button
                className="btn btn--ghost"
                style={{ padding: '5px 12px', fontSize: 12 }}
                disabled={busy === member.id}
                onClick={() => void run(member.id, () => admin.deactivate(member.id), `${member.fullName} اتوقّف. مش هيقدر يدخل لحد ما تفتحه تاني.`)}
              >
                وقّف
              </button>
            )}
          </div>
        ))}
      </div>
    </SectionPage>
  );
}
