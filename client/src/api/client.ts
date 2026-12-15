import type {
  AuthConfig,
  EncryptedFileDto,
  EncryptedFolderDto,
  UserProfile,
} from '../types/vault';
import type { EncryptedFilePayload } from '../crypto/vaultCrypto';

async function handleResponse<T>(res: Response): Promise<T> {
  if (!res.ok) {
    let message = `Request failed (${res.status})`;
    try {
      const problem = await res.json();
      message = problem.detail || problem.title || message;
    } catch {
      // ignore non-json error body
    }
    throw new Error(message);
  }
  if (res.status === 204) return undefined as T;
  return res.json() as Promise<T>;
}

export const api = {
  getAuthConfig: (): Promise<AuthConfig> =>
    fetch('/api/auth/config', { credentials: 'include' }).then((r) => handleResponse<AuthConfig>(r)),

  demoLogin: (email?: string, displayName?: string): Promise<UserProfile> =>
    fetch('/api/auth/demo-login', {
      method: 'POST',
      credentials: 'include',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ email, displayName }),
    }).then((r) => handleResponse<UserProfile>(r)),

  getMe: async (): Promise<UserProfile | null> => {
    const res = await fetch('/api/auth/me', { credentials: 'include' });
    if (res.status === 401) return null;
    return handleResponse<UserProfile>(res);
  },

  setupVault: (payload: {
    kdfSalt: string;
    kdfIterations: number;
    encryptedVaultKey: string;
    vaultKeyNonce: string;
    recoveryEncryptedVaultKey: string;
    recoveryKeyNonce: string;
  }): Promise<UserProfile> =>
    fetch('/api/auth/vault/setup', {
      method: 'POST',
      credentials: 'include',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload),
    }).then((r) => handleResponse<UserProfile>(r)),

  changeVaultPassword: (payload: {
    kdfSalt: string;
    kdfIterations: number;
    encryptedVaultKey: string;
    vaultKeyNonce: string;
  }): Promise<void> =>
    fetch('/api/auth/vault/password', {
      method: 'PUT',
      credentials: 'include',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload),
    }).then((r) => handleResponse<void>(r)),

  logout: (): Promise<void> =>
    fetch('/api/auth/logout', { method: 'POST', credentials: 'include' }).then((r) =>
      handleResponse<void>(r)
    ),

  getFolders: (): Promise<EncryptedFolderDto[]> =>
    fetch('/api/folders', { credentials: 'include' }).then((r) =>
      handleResponse<EncryptedFolderDto[]>(r)
    ),

  createFolder: (payload: {
    parentFolderId: string | null;
    encryptedName: string;
    nameNonce: string;
  }): Promise<EncryptedFolderDto> =>
    fetch('/api/folders', {
      method: 'POST',
      credentials: 'include',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload),
    }).then((r) => handleResponse<EncryptedFolderDto>(r)),

  deleteFolder: (id: string): Promise<void> =>
    fetch(`/api/folders/${id}`, { method: 'DELETE', credentials: 'include' }).then((r) =>
      handleResponse<void>(r)
    ),

  getFiles: (folderId: string | null): Promise<EncryptedFileDto[]> => {
    const qs = folderId ? `?folderId=${encodeURIComponent(folderId)}` : '';
    return fetch(`/api/files${qs}`, { credentials: 'include' }).then((r) =>
      handleResponse<EncryptedFileDto[]>(r)
    );
  },

  uploadEncryptedFile: (
    folderId: string | null,
    payload: EncryptedFilePayload,
    onProgress?: (percent: number) => void
  ): Promise<EncryptedFileDto> => {
    return new Promise((resolve, reject) => {
      const form = new FormData();
      form.append('EncryptedFile', payload.encryptedBlob, 'payload.enc');
      if (folderId) form.append('FolderId', folderId);
      form.append('EncryptedName', payload.encryptedName);
      form.append('NameNonce', payload.nameNonce);
      form.append('EncryptedMimeType', payload.encryptedMimeType);
      form.append('MimeNonce', payload.mimeNonce);
      form.append('EncryptedFileKey', payload.encryptedFileKey);
      form.append('FileKeyNonce', payload.fileKeyNonce);
      form.append('ContentNonce', payload.contentNonce);
      form.append('PlainSizeBytes', String(payload.plainSizeBytes));

      const xhr = new XMLHttpRequest();
      xhr.open('POST', '/api/files/upload');
      xhr.withCredentials = true;

      xhr.upload.onprogress = (ev) => {
        if (ev.lengthComputable && onProgress) {
          onProgress(Math.round((ev.loaded / ev.total) * 100));
        }
      };

      xhr.onload = () => {
        if (xhr.status >= 200 && xhr.status < 300) {
          try {
            resolve(JSON.parse(xhr.responseText) as EncryptedFileDto);
          } catch {
            reject(new Error('Invalid server response'));
          }
        } else {
          try {
            const problem = JSON.parse(xhr.responseText);
            reject(new Error(problem.detail || problem.title || `Upload failed (${xhr.status})`));
          } catch {
            reject(new Error(`Upload failed (${xhr.status})`));
          }
        }
      };

      xhr.onerror = () => reject(new Error('Network error while uploading encrypted file.'));
      xhr.send(form);
    });
  },

  downloadEncryptedBlob: async (fileId: string): Promise<ArrayBuffer> => {
    const res = await fetch(`/api/files/${fileId}/download`, { credentials: 'include' });
    if (!res.ok) {
      let msg = `Download failed (${res.status})`;
      try {
        const problem = await res.json();
        msg = problem.detail || problem.title || msg;
      } catch {
        // ignore
      }
      throw new Error(msg);
    }
    return res.arrayBuffer();
  },

  deleteFile: (id: string): Promise<void> =>
    fetch(`/api/files/${id}`, { method: 'DELETE', credentials: 'include' }).then((r) =>
      handleResponse<void>(r)
    ),
};
