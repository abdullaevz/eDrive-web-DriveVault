export interface AuthConfig {
  googleOAuthConfigured: boolean;
  maxFileSizeBytes: number;
}

export interface UserProfile {
  id: string;
  email: string;
  displayName: string;
  storageProvider: 'DemoLocal' | 'GoogleDrive';
  hasVault: boolean;
  kdfSalt: string | null;
  kdfIterations: number;
  encryptedVaultKey: string | null;
  vaultKeyNonce: string | null;
  recoveryEncryptedVaultKey: string | null;
  recoveryKeyNonce: string | null;
  totalFiles: number;
  totalEncryptedBytes: number;
}

export interface EncryptedFolderDto {
  id: string;
  parentFolderId: string | null;
  encryptedName: string;
  nameNonce: string;
  createdAt: string;
}

export interface DecryptedFolder {
  id: string;
  parentFolderId: string | null;
  name: string;
  createdAt: string;
}

export interface EncryptedFileDto {
  id: string;
  folderId: string | null;
  encryptedName: string;
  nameNonce: string;
  encryptedMimeType: string;
  mimeNonce: string;
  encryptedFileKey: string;
  fileKeyNonce: string;
  contentNonce: string;
  plainSizeBytes: number;
  encryptedSizeBytes: number;
  createdAt: string;
}

export interface DecryptedFileItem {
  id: string;
  folderId: string | null;
  name: string;
  mimeType: string;
  encryptedFileKey: string;
  fileKeyNonce: string;
  contentNonce: string;
  plainSizeBytes: number;
  encryptedSizeBytes: number;
  createdAt: string;
}
