import { useCallback, useEffect, useState } from 'react';
import type { AuthConfig, UserProfile } from './types/vault';
import { api } from './api/client';
import { LoginView } from './components/LoginView';
import { VaultLockView } from './components/VaultLockView';
import { VaultWorkspace } from './components/VaultWorkspace';

export function App() {
  const [config, setConfig] = useState<AuthConfig | null>(null);
  const [user, setUser] = useState<UserProfile | null>(null);
  const [vaultKey, setVaultKey] = useState<CryptoKey | null>(null);
  const [initializing, setInitializing] = useState(true);
  const [authError, setAuthError] = useState<string | null>(null);

  const loadSession = useCallback(async () => {
    const [cfg, profile] = await Promise.all([
      api.getAuthConfig().catch(() => ({ googleOAuthConfigured: false, maxFileSizeBytes: 100 * 1024 * 1024 })),
      api.getMe().catch(() => null),
    ]);
    setConfig(cfg);
    setUser(profile);
  }, []);

  useEffect(() => {
    const params = new URLSearchParams(window.location.search);
    const err = params.get('authError');
    if (err) {
      setAuthError(`Google sign-in error: ${err}`);
      window.history.replaceState({}, '', window.location.pathname);
    }

    loadSession().finally(() => setInitializing(false));
  }, [loadSession]);

  const handleLogout = async () => {
    setVaultKey(null);
    await api.logout().catch(() => {});
    setUser(null);
  };

  if (initializing) {
    return (
      <div className="min-h-screen flex items-center justify-center text-sm text-slate-400">
        Loading DriveVault...
      </div>
    );
  }

  if (!user) {
    return (
      <LoginView
        config={config}
        authError={authError}
        onLoggedIn={(profile) => {
          setUser(profile);
          setVaultKey(null);
        }}
      />
    );
  }

  if (!vaultKey) {
    return (
      <VaultLockView
        user={user}
        onUnlocked={(key, updatedProfile) => {
          setUser(updatedProfile);
          setVaultKey(key);
        }}
        onLogout={handleLogout}
      />
    );
  }

  return (
    <VaultWorkspace
      user={user}
      vaultKey={vaultKey}
      maxFileSizeBytes={config?.maxFileSizeBytes ?? 100 * 1024 * 1024}
      onLock={() => setVaultKey(null)}
      onLogout={handleLogout}
      onRefreshUser={async () => {
        const refreshed = await api.getMe();
        if (refreshed) setUser(refreshed);
      }}
    />
  );
}
