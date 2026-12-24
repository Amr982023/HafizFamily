import { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { AuthShell } from '../../layout/AuthShell';
import { api } from '../../api/client';

export function ForgotPage() {
  const navigate = useNavigate();
  const [email, setEmail] = useState('');
  const [busy, setBusy] = useState(false);

  async function submit(event: React.FormEvent) {
    event.preventDefault();
    setBusy(true);
    try {
      const result = (await api.forgot({ email })) as { otpBindingId?: string } | null;
      navigate('/reset', { state: { email, otpBindingId: result?.otpBindingId ?? '' } });
    } finally {
      setBusy(false);
    }
  }

  return (
    <AuthShell
      title="نسيت الباسورد"
      description="اكتب إيميلك، وهيوصلك كود تغيّر بيه الباسورد. الرد واحد سواء الإيميل موجود أو لأ."
      footer={<div className="small"><Link to="/login" style={{ color: 'var(--stamp)' }}>رجوع للدخول</Link></div>}
    >
      <form onSubmit={submit}>
        <div className="field">
          <label htmlFor="email">البريد الإلكتروني</label>
          <input id="email" type="email" required dir="ltr" value={email} onChange={(e) => setEmail(e.target.value)} />
        </div>
        <div style={{ marginTop: 18 }}>
          <button className="btn btn--gold" type="submit" disabled={busy}>
            {busy ? 'بنبعت…' : 'ابعت الكود'}
          </button>
        </div>
      </form>
    </AuthShell>
  );
}
