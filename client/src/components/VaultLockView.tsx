import { useState } from 'react';
import { Lock, KeyRound, ShieldCheck, Copy, Check, Download, LogOut, AlertTriangle } from 'lucide-react';
import type { UserProfile } from '../types/vault';
import {
  initializeVaultKeys,
  unlockVaultWithPassword,
  unlockVaultWithRecoveryKey,
} from '../crypto/vaultCrypto';
import { api } from '../api/client';
import { PreviewBanner } from './PreviewBanner';

interface VaultLockViewProps {
  user: UserProfile;
  onUnlocked: (vaultKey: CryptoKey, updatedUser: UserProfile) => void;
  onLogout: () => void;
}

export function VaultLockView({ user, onUnlocked, onLogout }: VaultLockViewProps) {
  const [password, setPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [recoveryInput, setRecoveryInput] = useState('');
  const [useRecovery, setUseRecovery] = useState(false);

  const [pendingSetup, setPendingSetup] = useState<{
    vaultKey: CryptoKey;
    recoveryKey: string;
    profile: UserProfile;
  } | null>(null);
  const [savedChecked, setSavedChecked] = useState(false);
  const [copied, setCopied] = useState(false);

  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const handleSetup = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);

    if (password.length < 8) {
      setError('Master password must be at least 8 characters.');
      return;
    }
    if (password !== confirmPassword) {
      setError('Passwords do not match.');
      return;
    }

    setBusy(true);
    try {
      const cryptoResult = await initializeVaultKeys(password);
      const updatedUser = await api.setupVault(cryptoResult.payload);
      setPendingSetup({
        vaultKey: cryptoResult.vaultKey,
        recoveryKey: cryptoResult.recoveryKeyFormatted,
        profile: updatedUser,
      });
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Vault initialization failed.');
    } finally {
      setBusy(false);
    }
  };

  const handleUnlock = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setBusy(true);

    try {
      let vaultKey: CryptoKey;
      if (useRecovery) {
        if (!user.recoveryEncryptedVaultKey || !user.recoveryKeyNonce) {
          throw new Error('Recovery key is not available for this vault.');
        }
        vaultKey = await unlockVaultWithRecoveryKey(
          recoveryInput.trim(),
          user.recoveryEncryptedVaultKey,
          user.recoveryKeyNonce
        );
      } else {
        if (!user.kdfSalt || !user.encryptedVaultKey || !user.vaultKeyNonce) {
          throw new Error('Vault metadata is incomplete.');
        }
        vaultKey = await unlockVaultWithPassword(
          password,
          user.kdfSalt,
          user.kdfIterations,
          user.encryptedVaultKey,
          user.vaultKeyNonce
        );
      }

      onUnlocked(vaultKey, user);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to unlock vault.');
    } finally {
      setBusy(false);
    }
  };

  const copyRecoveryKey = async () => {
    if (!pendingSetup) return;
    await navigator.clipboard.writeText(pendingSetup.recoveryKey);
    setCopied(true);
    setTimeout(() => setCopied(false), 2000);
  };

  const downloadRecoveryKey = () => {
    if (!pendingSetup) return;
    const content = [
      'DriveVault Recovery Key',
      `Account: ${user.email}`,
      `Created: ${new Date().toISOString()}`,
      '',
      pendingSetup.recoveryKey,
      '',
      'Store this key securely offline. Anyone with this key can decrypt your vault.',
    ].join('\n');
    const blob = new Blob([content], { type: 'text/plain' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = 'drivevault-recovery-key.txt';
    a.click();
    URL.revokeObjectURL(url);
  };

  // Recovery Key confirmation step right after first-time vault creation
  if (pendingSetup) {
    return (
      <div className="min-h-screen flex items-center justify-center p-6">
        <div className="w-full max-w-lg space-y-4">
          <PreviewBanner />
          <div className="bg-[#101622] border border-slate-800 rounded-2xl p-7 shadow-2xl space-y-5">
          <div className="flex items-center gap-3">
            <div className="w-10 h-10 rounded-xl bg-emerald-500/15 border border-emerald-500/30 flex items-center justify-center text-emerald-400">
              <ShieldCheck className="w-5 h-5" />
            </div>
            <div>
              <h2 className="text-lg font-semibold text-white">Save Your Recovery Key</h2>
              <p className="text-xs text-slate-400">Shown once. Needed if you ever forget your Master Password.</p>
            </div>
          </div>

          <div className="p-4 rounded-xl bg-slate-950 border border-emerald-500/30 font-mono text-xs text-emerald-300 break-all leading-relaxed select-all">
            {pendingSetup.recoveryKey}
          </div>

          <div className="flex gap-2.5">
            <button
              type="button"
              onClick={copyRecoveryKey}
              className="flex-1 flex items-center justify-center gap-2 py-2.5 rounded-xl bg-slate-800 hover:bg-slate-700 text-xs font-medium text-slate-200 transition cursor-pointer"
            >
              {copied ? <Check className="w-4 h-4 text-emerald-400" /> : <Copy className="w-4 h-4" />}
              {copied ? 'Copied' : 'Copy Key'}
            </button>
            <button
              type="button"
              onClick={downloadRecoveryKey}
              className="flex-1 flex items-center justify-center gap-2 py-2.5 rounded-xl bg-slate-800 hover:bg-slate-700 text-xs font-medium text-slate-200 transition cursor-pointer"
            >
              <Download className="w-4 h-4" />
              Download .txt
            </button>
          </div>

          <label className="flex items-center gap-2.5 text-xs text-slate-300 cursor-pointer pt-1">
            <input
              type="checkbox"
              checked={savedChecked}
              onChange={(e) => setSavedChecked(e.target.checked)}
              className="rounded border-slate-700 accent-emerald-500"
            />
            I have safely stored my Recovery Key offline.
          </label>

          <button
            type="button"
            disabled={!savedChecked}
            onClick={() => onUnlocked(pendingSetup.vaultKey, pendingSetup.profile)}
            className="w-full py-3 rounded-xl font-medium text-sm bg-emerald-500 hover:bg-emerald-400 text-slate-950 transition disabled:opacity-40 cursor-pointer"
          >
            Enter Encrypted Vault
          </button>
          </div>
        </div>
      </div>
    );
  }

  return (
    <div className="min-h-screen flex items-center justify-center p-6">
      <div className="w-full max-w-md space-y-4">
        <PreviewBanner />
        <div className="bg-[#101622] border border-slate-800 rounded-2xl p-7 shadow-2xl space-y-5">
        <div className="flex items-center justify-between">
          <div className="flex items-center gap-3">
            <div className="w-10 h-10 rounded-xl bg-emerald-500/15 border border-emerald-500/30 flex items-center justify-center text-emerald-400">
              {user.hasVault ? <Lock className="w-5 h-5" /> : <KeyRound className="w-5 h-5" />}
            </div>
            <div>
              <h2 className="text-lg font-semibold text-white">
                {user.hasVault ? 'Unlock Your Vault' : 'Create Vault Master Password'}
              </h2>
              <p className="text-xs text-slate-400">{user.email}</p>
            </div>
          </div>

          <button
            type="button"
            onClick={onLogout}
            title="Sign out"
            className="p-2 rounded-lg text-slate-400 hover:text-slate-200 hover:bg-slate-800 transition cursor-pointer"
          >
            <LogOut className="w-4 h-4" />
          </button>
        </div>

        {!user.hasVault && (
          <div className="flex items-start gap-2.5 p-3 rounded-xl bg-amber-500/10 border border-amber-500/25 text-amber-200 text-xs leading-relaxed">
            <AlertTriangle className="w-4 h-4 shrink-0 mt-0.5 text-amber-400" />
            <span>
              Zero-Knowledge mode: your Master Password is never sent to the server. A 256-bit VaultKey will be generated and encrypted locally in your browser.
            </span>
          </div>
        )}

        {error && (
          <div className="p-3 rounded-lg bg-red-500/10 border border-red-500/30 text-red-300 text-xs">
            {error}
          </div>
        )}

        {!user.hasVault ? (
          <form onSubmit={handleSetup} className="space-y-3.5">
            <div>
              <label className="block text-xs font-medium text-slate-400 mb-1.5">
                Master Password (min 8 chars)
              </label>
              <input
                type="password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                required
                minLength={8}
                autoFocus
                placeholder="••••••••••••"
                className="w-full px-3.5 py-2.5 rounded-xl bg-slate-950/70 border border-slate-800 text-sm text-slate-100 focus:outline-none focus:border-emerald-500/60"
              />
            </div>

            <div>
              <label className="block text-xs font-medium text-slate-400 mb-1.5">
                Confirm Master Password
              </label>
              <input
                type="password"
                value={confirmPassword}
                onChange={(e) => setConfirmPassword(e.target.value)}
                required
                minLength={8}
                placeholder="••••••••••••"
                className="w-full px-3.5 py-2.5 rounded-xl bg-slate-950/70 border border-slate-800 text-sm text-slate-100 focus:outline-none focus:border-emerald-500/60"
              />
            </div>

            <button
              type="submit"
              disabled={busy}
              className="w-full py-3 rounded-xl font-medium text-sm bg-emerald-500 hover:bg-emerald-400 text-slate-950 transition disabled:opacity-50 cursor-pointer"
            >
              {busy ? 'Deriving PBKDF2 Key (600,000 rounds)...' : 'Initialize Encrypted Vault'}
            </button>
          </form>
        ) : (
          <form onSubmit={handleUnlock} className="space-y-4">
            <div className="flex rounded-xl bg-slate-950 p-1 border border-slate-800 text-xs">
              <button
                type="button"
                onClick={() => { setUseRecovery(false); setError(null); }}
                className={`flex-1 py-1.5 rounded-lg font-medium transition cursor-pointer ${
                  !useRecovery ? 'bg-slate-800 text-white' : 'text-slate-400 hover:text-slate-200'
                }`}
              >
                Master Password
              </button>
              <button
                type="button"
                onClick={() => { setUseRecovery(true); setError(null); }}
                className={`flex-1 py-1.5 rounded-lg font-medium transition cursor-pointer ${
                  useRecovery ? 'bg-slate-800 text-white' : 'text-slate-400 hover:text-slate-200'
                }`}
              >
                Recovery Key
              </button>
            </div>

            {!useRecovery ? (
              <div>
                <label className="block text-xs font-medium text-slate-400 mb-1.5">
                  Master Password
                </label>
                <input
                  type="password"
                  value={password}
                  onChange={(e) => setPassword(e.target.value)}
                  required
                  autoFocus
                  placeholder="Enter your master password"
                  className="w-full px-3.5 py-2.5 rounded-xl bg-slate-950/70 border border-slate-800 text-sm text-slate-100 focus:outline-none focus:border-emerald-500/60"
                />
              </div>
            ) : (
              <div>
                <label className="block text-xs font-medium text-slate-400 mb-1.5">
                  64-Character Recovery Key
                </label>
                <textarea
                  rows={3}
                  value={recoveryInput}
                  onChange={(e) => setRecoveryInput(e.target.value)}
                  required
                  autoFocus
                  placeholder="XXXX-XXXX-XXXX-..."
                  className="w-full px-3.5 py-2.5 rounded-xl bg-slate-950/70 border border-slate-800 font-mono text-xs text-slate-100 focus:outline-none focus:border-emerald-500/60"
                />
              </div>
            )}

            <button
              type="submit"
              disabled={busy}
              className="w-full py-3 rounded-xl font-medium text-sm bg-emerald-500 hover:bg-emerald-400 text-slate-950 transition disabled:opacity-50 cursor-pointer"
            >
              {busy ? 'Decrypting VaultKey...' : 'Unlock Vault'}
            </button>
          </form>
        )}
        </div>
      </div>
    </div>
  );
}
