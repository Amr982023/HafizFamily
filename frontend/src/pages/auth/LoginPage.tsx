import { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { AuthShell } from '../../layout/AuthShell';
import { GoogleButton } from '../../components/GoogleButton';
import { useAuth } from '../../auth/AuthContext';
import { ApiError } from '../../api/client';

export function LoginPage() {
  const { login, loginWithGoogle, member } = useAuth();
  const navigate = useNavigate();
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (member) navigate('/', { replace: true });
  }, [member, navigate]);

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
        setError(
          apiError.code === 'auth.inactive'
            ? 'حسابك مستني تفعيل الأدمن. هيفتح أول ما يفعّله.'
            : apiError.message,
        );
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
      await login(email, password);
      navigate('/', { replace: true });
    } catch (caught) {
      const apiError = caught as ApiError;
      setError(
        apiError.code === 'auth.inactive'
          ? 'حسابك مستني تفعيل الأدمن. هيفتح أول ما يفعّله.'
          : apiError.code === 'auth.email_unverified'
            ? 'لازم تأكد إيميلك بالكود اللي وصلك الأول.'
            : apiError.code === 'auth.use_google'
              ? 'الحساب ده معمول بجوجل وملهوش باسورد هنا. استخدم زر جوجل اللي تحت.'
              : 'الإيميل أو الباسورد غلط.',
      );
    } finally {
      setBusy(false);
    }
  }

  return (
    <AuthShell
      title="باب الدخول"
      description="الموقع مقفول على العيلة. سجّل بحسابك، وحسابك بيفضل متوقف لحد ما الأدمن يفعّله."
      footer={
        <div className="small">
          معندكش حساب؟ <Link to="/register" style={{ color: 'var(--stamp)' }}>سجّل هنا</Link>
          {' · '}
          <Link to="/forgot" style={{ color: 'var(--stamp)' }}>نسيت الباسورد؟</Link>
        </div>
      }
    >
      <form onSubmit={submit}>
        <div className="field">
          <label htmlFor="email">البريد الإلكتروني</label>
          <input id="email" type="email" required dir="ltr" value={email} onChange={(e) => setEmail(e.target.value)} />
        </div>
        <div className="field">
          <label htmlFor="password">الباسورد</label>
          <input id="password" type="password" required dir="ltr" value={password} onChange={(e) => setPassword(e.target.value)} />
        </div>
        {error && <div className="form-error">{error}</div>}
        {notice && <div className="form-note">{notice}</div>}
        <div style={{ marginTop: 20 }}>
          <button className="btn btn--gold" type="submit" disabled={busy}>
            {busy ? 'بنفتح الدفتر…' : 'دخول'}
          </button>
        </div>
      </form>
      <GoogleButton text="continue_with" onCredential={google} />
    </AuthShell>
  );
}
