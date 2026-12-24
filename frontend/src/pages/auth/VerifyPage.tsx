import { useState } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { AuthShell } from '../../layout/AuthShell';
import { api, ApiError } from '../../api/client';

export function VerifyPage() {
  const location = useLocation();
  const state = (location.state ?? {}) as { email?: string; otpBindingId?: string };
  const [code, setCode] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [done, setDone] = useState(false);
  const [busy, setBusy] = useState(false);

  if (!state.email || !state.otpBindingId) {
    return (
      <AuthShell title="تأكيد الإيميل" description="الكود بيتبعت من صفحة التسجيل.">
        <Link className="btn btn--ghost" to="/register">ارجع للتسجيل</Link>
      </AuthShell>
    );
  }

  async function submit(event: React.FormEvent) {
    event.preventDefault();
    setBusy(true);
    setError(null);
    try {
      await api.verifyEmail({ email: state.email!, code, otpBindingId: state.otpBindingId! });
      setDone(true);
    } catch (caught) {
      const apiError = caught as ApiError;
      setError(apiError.code === 'otp.invalid' ? 'الكود غلط.' : apiError.message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <AuthShell
      title="تأكيد الإيميل"
      description="الكود بيخلص بعد ١٠ دقايق، وبيتستخدم مرة واحدة."
      footer={<div className="small"><Link to="/login" style={{ color: 'var(--stamp)' }}>رجوع للدخول</Link></div>}
    >
      {done ? (
        <div className="form-ok">الإيميل اتأكد. حسابك دلوقتي مستني تفعيل الأدمن، وبعدها تقدر تدخل.</div>
      ) : (
        <form onSubmit={submit}>
          <div className="field">
            <label htmlFor="code">الكود اللي وصلك على {state.email}</label>
            <input
              id="code"
              inputMode="numeric"
              maxLength={6}
              required
              dir="ltr"
              value={code}
              onChange={(e) => setCode(e.target.value.replace(/\D/g, ''))}
              style={{ letterSpacing: 8, fontSize: 22, textAlign: 'center' }}
            />
          </div>
          {error && <div className="form-error">{error}</div>}
          <div style={{ marginTop: 18 }}>
            <button className="btn btn--gold" type="submit" disabled={busy || code.length !== 6}>
              {busy ? 'بنتأكد…' : 'أكّد'}
            </button>
          </div>
        </form>
      )}
    </AuthShell>
  );
}
