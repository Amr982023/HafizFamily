import { useCallback, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { AuthShell } from '../../layout/AuthShell';
import { api, ApiError } from '../../api/client';
import { useAuth } from '../../auth/AuthContext';
import { GoogleButton } from '../../components/GoogleButton';

export function RegisterPage() {
  const navigate = useNavigate();
  const { loginWithGoogle } = useAuth();
  const [notice, setNotice] = useState<string | null>(null);
  const [form, setForm] = useState({ fullName: '', email: '', password: '', phone: '' });
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const set = (key: keyof typeof form) => (event: React.ChangeEvent<HTMLInputElement>) =>
    setForm((current) => ({ ...current, [key]: event.target.value }));

  const google = useCallback(
    async (credential: string) => {
      setBusy(true);
      setError(null);
      setNotice(null);
      try {
        const pending = await loginWithGoogle(credential);
        if (pending) setNotice(pending);
        else navigate('/', { replace: true });
      } catch (caught) {
        const apiError = caught as ApiError;
        setError(apiError.code === 'auth.inactive' ? 'حسابك مستني تفعيل الأدمن. هيفتح أول ما يفعّله.' : apiError.message);
      } finally {
        setBusy(false);
      }
    },
    [loginWithGoogle, navigate],
  );

  async function submit(event: React.FormEvent) {
    event.preventDefault();
    setBusy(true);
    setError(null);
    try {
      const result = await api.register({
        fullName: form.fullName,
        email: form.email,
        password: form.password,
        phone: form.phone || undefined,
      });
      navigate('/verify', { state: { email: form.email, otpBindingId: result.otpBindingId } });
    } catch (caught) {
      const apiError = caught as ApiError;
      setError(
        apiError.code === 'auth.email_taken'
          ? 'الإيميل ده عليه حساب بالفعل. سجّل دخول أو استعيد الباسورد.'
          : apiError.code === 'auth.weak_password'
            ? 'الباسورد لازم ٨ حروف على الأقل.'
            : apiError.message,
      );
    } finally {
      setBusy(false);
    }
  }

  return (
    <AuthShell
      title="حساب جديد"
      description="سجّل بياناتك، هيوصلك كود على الإيميل، وبعدها الأدمن بيفعّل حسابك."
      footer={<div className="small">عندك حساب؟ <Link to="/login" style={{ color: 'var(--stamp)' }}>دخول</Link></div>}
    >
      <form onSubmit={submit}>
        <div className="field">
          <label htmlFor="fullName">الاسم</label>
          <input id="fullName" required value={form.fullName} onChange={set('fullName')} />
        </div>
        <div className="field">
          <label htmlFor="email">البريد الإلكتروني</label>
          <input id="email" type="email" required dir="ltr" value={form.email} onChange={set('email')} />
        </div>
        <div className="field">
          <label htmlFor="password">الباسورد (٨ حروف على الأقل)</label>
          <input id="password" type="password" required minLength={8} dir="ltr" value={form.password} onChange={set('password')} />
        </div>
        <div className="field">
          <label htmlFor="phone">الموبايل (اختياري)</label>
          <input id="phone" dir="ltr" value={form.phone} onChange={set('phone')} />
        </div>
        {error && <div className="form-error">{error}</div>}
        {notice && <div className="form-note">{notice}</div>}
        <div style={{ marginTop: 20 }}>
          <button className="btn btn--gold" type="submit" disabled={busy}>
            {busy ? 'بنكتب الاسم…' : 'سجّل'}
          </button>
        </div>
      </form>
      <GoogleButton text="signup_with" onCredential={google} />
    </AuthShell>
  );
}
