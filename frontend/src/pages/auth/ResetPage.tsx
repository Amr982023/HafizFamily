import { useState } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { AuthShell } from '../../layout/AuthShell';
import { api, ApiError } from '../../api/client';

export function ResetPage() {
  const navigate = useNavigate();
  const location = useLocation();
  const state = (location.state ?? {}) as { email?: string; otpBindingId?: string };
  const [code, setCode] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function submit(event: React.FormEvent) {
    event.preventDefault();
    setBusy(true);
    setError(null);
    try {
      await api.reset({
        email: state.email ?? '',
        code,
        otpBindingId: state.otpBindingId ?? '',
        newPassword: password,
      });
      navigate('/login', { replace: true });
    } catch (caught) {
      const apiError = caught as ApiError;
      setError(apiError.code === 'otp.invalid' ? 'الكود غلط.' : apiError.message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <AuthShell
      title="باسورد جديد"
      description="الكود اللي وصلك على الإيميل، وباسورد جديد. كل الجلسات القديمة بتتقفل."
      footer={<div className="small"><Link to="/login" style={{ color: 'var(--stamp)' }}>رجوع للدخول</Link></div>}
    >
      <form onSubmit={submit}>
        <div className="field">
          <label htmlFor="code">الكود</label>
          <input id="code" inputMode="numeric" maxLength={6} required dir="ltr" value={code}
            onChange={(e) => setCode(e.target.value.replace(/\D/g, ''))}
            style={{ letterSpacing: 8, fontSize: 22, textAlign: 'center' }} />
        </div>
        <div className="field">
          <label htmlFor="newPassword">الباسورد الجديد</label>
          <input id="newPassword" type="password" required minLength={8} dir="ltr" value={password}
            onChange={(e) => setPassword(e.target.value)} />
        </div>
        {error && <div className="form-error">{error}</div>}
        <div style={{ marginTop: 18 }}>
          <button className="btn btn--gold" type="submit" disabled={busy || code.length !== 6}>
            {busy ? 'بنحفظ…' : 'غيّر الباسورد'}
          </button>
        </div>
      </form>
    </AuthShell>
  );
}
