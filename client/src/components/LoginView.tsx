import { useState } from 'react';
import { Shield, HardDrive, Lock, KeyRound, ArrowRight, Sparkles } from 'lucide-react';
import type { AuthConfig, UserProfile } from '../types/vault';
import { api } from '../api/client';

interface LoginViewProps {
  config: AuthConfig | null;
  authError: string | null;
  onLoggedIn: (user: UserProfile) => void;
}

export function LoginView({ config, authError, onLoggedIn }: LoginViewProps) {
  const [demoEmail, setDemoEmail] = useState('demo@drivevault.local');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(authError);

  const handleDemoLogin = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setLoading(true);
    try {
      const profile = await api.demoLogin(demoEmail.trim() || undefined, 'Demo User');
      onLoggedIn(profile);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Demo login failed.');
    } finally {
      setLoading(false);
    }
  };

  const handleGoogleLogin = () => {
    window.location.href = '/api/auth/google/login';
  };

  return (
    <div className="min-h-screen flex items-center justify-center p-6 bg-[radial-gradient(ellipse_at_top,_rgba(16,185,129,0.12),_transparent_55%)]">
      <div className="w-full max-w-4xl grid md:grid-cols-2 gap-8 items-center">
        {/* Left: Product Value & Security Guarantees */}
        <div className="space-y-6">
          <div className="inline-flex items-center gap-2.5 px-3 py-1.5 rounded-full bg-emerald-500/10 border border-emerald-500/25 text-emerald-300 text-xs font-medium">
            <Shield className="w-3.5 h-3.5" />
            Zero-Knowledge Client-Side Encryption
          </div>

          <div className="space-y-3">
            <h1 className="text-4xl font-bold tracking-tight text-white">
              Drive<span className="text-emerald-400">Vault</span>
            </h1>
            <p className="text-slate-400 text-base leading-relaxed">
              Encrypt any file in your browser with <span className="text-slate-200 font-mono text-sm">AES-256-GCM</span> before it ever reaches Google Drive. Your files stay in your own Drive — unreadable to everyone except you.
            </p>
          </div>

          <div className="space-y-3 pt-2">
            <div className="flex items-start gap-3 p-3.5 rounded-xl bg-slate-900/60 border border-slate-800/80">
              <Lock className="w-5 h-5 text-emerald-400 mt-0.5 shrink-0" />
              <div>
                <div className="text-sm font-medium text-slate-200">Envelope Encryption (PBKDF2 + AES-256-GCM)</div>
                <div className="text-xs text-slate-400 mt-0.5">
                  Unique 256-bit key per file. Master password never leaves your browser.
                </div>
              </div>
            </div>

            <div className="flex items-start gap-3 p-3.5 rounded-xl bg-slate-900/60 border border-slate-800/80">
              <KeyRound className="w-5 h-5 text-emerald-400 mt-0.5 shrink-0" />
              <div>
                <div className="text-sm font-medium text-slate-200">Multi-Device Real-Time Decryption</div>
                <div className="text-xs text-slate-400 mt-0.5">
                  Sign in from any browser, unlock your vault, and decrypt filenames & files on demand.
                </div>
              </div>
            </div>

            <div className="flex items-start gap-3 p-3.5 rounded-xl bg-slate-900/60 border border-slate-800/80">
              <HardDrive className="w-5 h-5 text-emerald-400 mt-0.5 shrink-0" />
              <div>
                <div className="text-sm font-medium text-slate-200">Your Own Storage (`drive.file` scope)</div>
                <div className="text-xs text-slate-400 mt-0.5">
                  OAuth refresh tokens encrypted at rest via ASP.NET Core Data Protection.
                </div>
              </div>
            </div>
          </div>
        </div>

        {/* Right: Sign-In Card */}
        <div className="bg-[#101622] border border-slate-800 rounded-2xl p-7 shadow-2xl space-y-6">
          <div>
            <h2 className="text-xl font-semibold text-white">Access Your Vault</h2>
            <p className="text-sm text-slate-400 mt-1">
              Connect Google Drive or launch instant Demo Mode.
            </p>
          </div>

          {error && (
            <div className="p-3 rounded-lg bg-red-500/10 border border-red-500/30 text-red-300 text-xs">
              {error}
            </div>
          )}

          {/* Google Drive OAuth Button */}
          <div className="space-y-2">
            <button
              type="button"
              onClick={handleGoogleLogin}
              disabled={!config?.googleOAuthConfigured}
              className="w-full flex items-center justify-center gap-3 px-4 py-3 rounded-xl font-medium text-sm transition bg-white text-slate-900 hover:bg-slate-100 disabled:opacity-45 disabled:cursor-not-allowed cursor-pointer"
            >
              <svg className="w-4 h-4" viewBox="0 0 24 24">
                <path fill="#4285F4" d="M23.745 12.27c0-.7-.06-1.4-.19-2.07H12v4.51h6.6c-.29 1.52-1.14 2.82-2.4 3.68v3.05h3.88c2.27-2.09 3.665-5.17 3.665-9.17z" />
                <path fill="#34A853" d="M12 24c3.24 0 5.95-1.08 7.93-2.91l-3.88-3.05c-1.08.72-2.45 1.16-4.05 1.16-3.12 0-5.77-2.11-6.72-4.96H1.29v3.14C3.26 21.3 7.31 24 12 24z" />
                <path fill="#FBBC05" d="M5.28 14.24c-.24-.72-.38-1.49-.38-2.24s.14-1.52.38-2.24V6.62H1.29C.47 8.24 0 10.06 0 12s.47 3.76 1.29 5.38l3.99-3.14z" />
                <path fill="#EA4335" d="M12 4.75c1.77 0 3.35.61 4.6 1.8l3.42-3.42C17.95 1.19 15.24 0 12 0 7.31 0 3.26 2.7 1.29 6.62l3.99 3.14c.95-2.85 3.6-4.96 6.72-4.96z" />
              </svg>
              Continue with Google Drive
            </button>
            {!config?.googleOAuthConfigured && (
              <p className="text-[11px] text-slate-500 text-center">
                Set <code className="text-slate-400">GoogleAuth:ClientId</code> &amp; <code className="text-slate-400">ClientSecret</code> to enable live Google Drive OAuth.
              </p>
            )}
          </div>

          <div className="relative flex items-center">
            <div className="flex-grow border-t border-slate-800" />
            <span className="px-3 text-xs text-slate-500 uppercase tracking-wider">or instant demo</span>
            <div className="flex-grow border-t border-slate-800" />
          </div>

          {/* Demo Mode Form */}
          <form onSubmit={handleDemoLogin} className="space-y-3">
            <div>
              <label className="block text-xs font-medium text-slate-400 mb-1.5">
                Demo Account Email
              </label>
              <input
                type="email"
                value={demoEmail}
                onChange={(e) => setDemoEmail(e.target.value)}
                required
                placeholder="demo@drivevault.local"
                className="w-full px-3.5 py-2.5 rounded-xl bg-slate-950/70 border border-slate-800 text-sm text-slate-100 placeholder:text-slate-600 focus:outline-none focus:border-emerald-500/60"
              />
            </div>

            <button
              type="submit"
              disabled={loading}
              className="w-full flex items-center justify-center gap-2 px-4 py-3 rounded-xl font-medium text-sm bg-emerald-500 hover:bg-emerald-400 text-slate-950 transition disabled:opacity-50 cursor-pointer"
            >
              <Sparkles className="w-4 h-4" />
              {loading ? 'Starting Session...' : 'Launch Demo Vault (Local Storage)'}
              <ArrowRight className="w-4 h-4" />
            </button>
            <p className="text-[11px] text-slate-500 text-center">
              Uses identical client-side AES-256-GCM encryption via <code className="text-slate-400">LocalDiskStorageProvider</code>.
            </p>
          </form>
        </div>
      </div>
    </div>
  );
}
