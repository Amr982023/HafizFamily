import { useCallback, useEffect, useRef, useState } from 'react';

/**
 * Google's own button, on our paper. Google Identity Services hands the page a signed ID
 * token; the API is the one that decides whether it means anything. The button only shows
 * when a client id is configured, so a build without one looks exactly as it did before.
 */
const CLIENT_ID = ((import.meta.env.VITE_GOOGLE_CLIENT_ID as string | undefined) ?? '').trim();
const SCRIPT_SRC = 'https://accounts.google.com/gsi/client';

type CredentialResponse = { credential?: string; select_by?: string };

type GoogleIdentity = {
  accounts: {
    id: {
      initialize: (config: {
        client_id: string;
        callback: (response: CredentialResponse) => void;
        locale?: string;
      }) => void;
      renderButton: (parent: HTMLElement, options: Record<string, unknown>) => void;
    };
  };
};

declare global {
  interface Window {
    google?: GoogleIdentity;
  }
}

let pending: Promise<void> | null = null;

function loadGoogle(): Promise<void> {
  if (window.google?.accounts?.id) return Promise.resolve();
  pending ??= new Promise<void>((resolve, reject) => {
    const script = document.createElement('script');
    script.src = SCRIPT_SRC;
    script.async = true;
    script.defer = true;
    script.addEventListener('load', () => resolve());
    script.addEventListener('error', () => {
      pending = null;
      reject(new Error('google identity script failed to load'));
    });
    document.head.appendChild(script);
  });
  return pending;
}

export function GoogleButton({
  text,
  onCredential,
}: {
  text: 'continue_with' | 'signup_with';
  onCredential: (credential: string) => void;
}) {
  const holder = useRef<HTMLDivElement>(null);
  const [ready, setReady] = useState(false);
  const [failed, setFailed] = useState(false);

  const handle = useCallback(
    (response: CredentialResponse) => {
      if (response.credential) onCredential(response.credential);
    },
    [onCredential],
  );

  useEffect(() => {
    if (!CLIENT_ID) return;
    let alive = true;
    loadGoogle()
      .then(() => {
        if (alive) setReady(true);
      })
      .catch(() => {
        if (alive) setFailed(true);
      });
    return () => {
      alive = false;
    };
  }, []);

  useEffect(() => {
    if (!ready || !window.google?.accounts?.id || !holder.current) return;
    window.google.accounts.id.initialize({ client_id: CLIENT_ID, callback: handle, locale: 'ar' });
    window.google.accounts.id.renderButton(holder.current, {
      type: 'standard',
      theme: 'outline',
      size: 'large',
      shape: 'pill',
      text,
      locale: 'ar',
      width: 320,
    });
  }, [ready, handle, text]);

  if (!CLIENT_ID) return null;

  return (
    <div className="google-signin">
      <div className="auth-divider">
        <span>أو</span>
      </div>
      <div className="google-signin__button" ref={holder} />
      {failed && <div className="form-error">زر جوجل مش راضي يحمّل. حدّث الصفحة وجرّب تاني.</div>}
    </div>
  );
}
