export const DEFAULT_KDF_ITERATIONS = 600_000;

const textEncoder = new TextEncoder();
const textDecoder = new TextDecoder();

export function toBase64(bytes: Uint8Array): string {
  let binary = '';
  const chunkSize = 0x8000;
  for (let i = 0; i < bytes.length; i += chunkSize) {
    binary += String.fromCharCode(...bytes.subarray(i, i + chunkSize));
  }
  return btoa(binary);
}

export function fromBase64(b64: string): Uint8Array<ArrayBuffer> {
  const binary = atob(b64);
  const buffer = new ArrayBuffer(binary.length);
  const bytes = new Uint8Array(buffer);
  for (let i = 0; i < binary.length; i++) {
    bytes[i] = binary.charCodeAt(i);
  }
  return bytes;
}

function randomBytes(length: number): Uint8Array<ArrayBuffer> {
  const buffer = new ArrayBuffer(length);
  const bytes = new Uint8Array(buffer);
  crypto.getRandomValues(bytes);
  return bytes;
}

function toHexGrouped(bytes: Uint8Array): string {
  const hex = Array.from(bytes)
    .map((b) => b.toString(16).padStart(2, '0'))
    .join('')
    .toUpperCase();
  return hex.match(/.{1,4}/g)?.join('-') ?? hex;
}

function fromHexGrouped(formatted: string): Uint8Array<ArrayBuffer> {
  const clean = formatted.replace(/[^0-9a-fA-F]/g, '');
  if (clean.length !== 64) {
    throw new Error('Recovery key must be 64 hexadecimal characters (32 bytes).');
  }
  const buffer = new ArrayBuffer(32);
  const bytes = new Uint8Array(buffer);
  for (let i = 0; i < 32; i++) {
    bytes[i] = parseInt(clean.slice(i * 2, i * 2 + 2), 16);
  }
  return bytes;
}

async function deriveMasterKey(
  password: string,
  salt: Uint8Array<ArrayBuffer>,
  iterations: number
): Promise<CryptoKey> {
  const baseKey = await crypto.subtle.importKey(
    'raw',
    textEncoder.encode(password),
    'PBKDF2',
    false,
    ['deriveKey']
  );

  return crypto.subtle.deriveKey(
    {
      name: 'PBKDF2',
      salt,
      iterations,
      hash: 'SHA-256',
    },
    baseKey,
    { name: 'AES-GCM', length: 256 },
    false,
    ['encrypt', 'decrypt']
  );
}

async function importRawAesKey(rawBytes: Uint8Array<ArrayBuffer>, extractable: boolean): Promise<CryptoKey> {
  return crypto.subtle.importKey(
    'raw',
    rawBytes,
    { name: 'AES-GCM', length: 256 },
    extractable,
    ['encrypt', 'decrypt']
  );
}

export interface VaultSetupCryptoResult {
  vaultKey: CryptoKey;
  recoveryKeyFormatted: string;
  payload: {
    kdfSalt: string;
    kdfIterations: number;
    encryptedVaultKey: string;
    vaultKeyNonce: string;
    recoveryEncryptedVaultKey: string;
    recoveryKeyNonce: string;
  };
}

export async function initializeVaultKeys(masterPassword: string): Promise<VaultSetupCryptoResult> {
  const kdfSalt = randomBytes(16);
  const masterKey = await deriveMasterKey(masterPassword, kdfSalt, DEFAULT_KDF_ITERATIONS);

  const rawVaultKey = randomBytes(32);
  const vaultKey = await importRawAesKey(rawVaultKey, true);

  const vaultKeyNonce = randomBytes(12);
  const encryptedVaultKeyBuf = await crypto.subtle.encrypt(
    { name: 'AES-GCM', iv: vaultKeyNonce },
    masterKey,
    rawVaultKey
  );

  const rawRecoveryKey = randomBytes(32);
  const recoveryAesKey = await importRawAesKey(rawRecoveryKey, false);
  const recoveryKeyNonce = randomBytes(12);
  const recoveryEncryptedVaultKeyBuf = await crypto.subtle.encrypt(
    { name: 'AES-GCM', iv: recoveryKeyNonce },
    recoveryAesKey,
    rawVaultKey
  );

  return {
    vaultKey,
    recoveryKeyFormatted: toHexGrouped(rawRecoveryKey),
    payload: {
      kdfSalt: toBase64(kdfSalt),
      kdfIterations: DEFAULT_KDF_ITERATIONS,
      encryptedVaultKey: toBase64(new Uint8Array(encryptedVaultKeyBuf)),
      vaultKeyNonce: toBase64(vaultKeyNonce),
      recoveryEncryptedVaultKey: toBase64(new Uint8Array(recoveryEncryptedVaultKeyBuf)),
      recoveryKeyNonce: toBase64(recoveryKeyNonce),
    },
  };
}

export async function unlockVaultWithPassword(
  masterPassword: string,
  saltB64: string,
  iterations: number,
  encryptedVaultKeyB64: string,
  vaultKeyNonceB64: string
): Promise<CryptoKey> {
  const salt = fromBase64(saltB64);
  const masterKey = await deriveMasterKey(masterPassword, salt, iterations);

  try {
    const rawVaultKeyBuf = await crypto.subtle.decrypt(
      { name: 'AES-GCM', iv: fromBase64(vaultKeyNonceB64) },
      masterKey,
      fromBase64(encryptedVaultKeyB64)
    );
    return importRawAesKey(new Uint8Array(rawVaultKeyBuf), true);
  } catch {
    throw new Error('Incorrect master password. Decryption failed.');
  }
}

export async function unlockVaultWithRecoveryKey(
  recoveryKeyFormatted: string,
  recoveryEncryptedVaultKeyB64: string,
  recoveryKeyNonceB64: string
): Promise<CryptoKey> {
  const rawRecoveryBytes = fromHexGrouped(recoveryKeyFormatted);
  const recoveryAesKey = await importRawAesKey(rawRecoveryBytes, false);

  try {
    const rawVaultKeyBuf = await crypto.subtle.decrypt(
      { name: 'AES-GCM', iv: fromBase64(recoveryKeyNonceB64) },
      recoveryAesKey,
      fromBase64(recoveryEncryptedVaultKeyB64)
    );
    return importRawAesKey(new Uint8Array(rawVaultKeyBuf), true);
  } catch {
    throw new Error('Invalid recovery key. Decryption failed.');
  }
}

export async function rewrapVaultKeyForNewPassword(
  vaultKey: CryptoKey,
  newMasterPassword: string
): Promise<{
  kdfSalt: string;
  kdfIterations: number;
  encryptedVaultKey: string;
  vaultKeyNonce: string;
}> {
  const rawVaultKeyBuf = await crypto.subtle.exportKey('raw', vaultKey);
  const kdfSalt = randomBytes(16);
  const newMasterKey = await deriveMasterKey(newMasterPassword, kdfSalt, DEFAULT_KDF_ITERATIONS);
  const vaultKeyNonce = randomBytes(12);

  const encryptedVaultKeyBuf = await crypto.subtle.encrypt(
    { name: 'AES-GCM', iv: vaultKeyNonce },
    newMasterKey,
    rawVaultKeyBuf
  );

  return {
    kdfSalt: toBase64(kdfSalt),
    kdfIterations: DEFAULT_KDF_ITERATIONS,
    encryptedVaultKey: toBase64(new Uint8Array(encryptedVaultKeyBuf)),
    vaultKeyNonce: toBase64(vaultKeyNonce),
  };
}

export async function encryptText(
  vaultKey: CryptoKey,
  plainText: string
): Promise<{ ciphertext: string; nonce: string }> {
  const nonce = randomBytes(12);
  const encryptedBuf = await crypto.subtle.encrypt(
    { name: 'AES-GCM', iv: nonce },
    vaultKey,
    textEncoder.encode(plainText)
  );
  return {
    ciphertext: toBase64(new Uint8Array(encryptedBuf)),
    nonce: toBase64(nonce),
  };
}

export async function decryptText(
  vaultKey: CryptoKey,
  ciphertextB64: string,
  nonceB64: string
): Promise<string> {
  const plainBuf = await crypto.subtle.decrypt(
    { name: 'AES-GCM', iv: fromBase64(nonceB64) },
    vaultKey,
    fromBase64(ciphertextB64)
  );
  return textDecoder.decode(plainBuf);
}

export interface EncryptedFilePayload {
  encryptedBlob: Blob;
  encryptedName: string;
  nameNonce: string;
  encryptedMimeType: string;
  mimeNonce: string;
  encryptedFileKey: string;
  fileKeyNonce: string;
  contentNonce: string;
  plainSizeBytes: number;
}

export async function encryptFileForUpload(
  vaultKey: CryptoKey,
  file: File
): Promise<EncryptedFilePayload> {
  // Envelope Encryption: fresh random 256-bit AES key per file
  const rawFileKey = randomBytes(32);
  const fileKey = await importRawAesKey(rawFileKey, false);

  const fileKeyNonce = randomBytes(12);
  const wrappedFileKeyBuf = await crypto.subtle.encrypt(
    { name: 'AES-GCM', iv: fileKeyNonce },
    vaultKey,
    rawFileKey
  );

  const encName = await encryptText(vaultKey, file.name);
  const encMime = await encryptText(vaultKey, file.type || 'application/octet-stream');

  const plainBuffer = await file.arrayBuffer();
  const contentNonce = randomBytes(12);
  const encryptedContentBuf = await crypto.subtle.encrypt(
    { name: 'AES-GCM', iv: contentNonce },
    fileKey,
    plainBuffer
  );

  return {
    encryptedBlob: new Blob([encryptedContentBuf], { type: 'application/octet-stream' }),
    encryptedName: encName.ciphertext,
    nameNonce: encName.nonce,
    encryptedMimeType: encMime.ciphertext,
    mimeNonce: encMime.nonce,
    encryptedFileKey: toBase64(new Uint8Array(wrappedFileKeyBuf)),
    fileKeyNonce: toBase64(fileKeyNonce),
    contentNonce: toBase64(contentNonce),
    plainSizeBytes: file.size,
  };
}

export async function decryptDownloadedFile(
  vaultKey: CryptoKey,
  encryptedBuffer: ArrayBuffer,
  encryptedFileKeyB64: string,
  fileKeyNonceB64: string,
  contentNonceB64: string,
  mimeType: string
): Promise<Blob> {
  const rawFileKeyBuf = await crypto.subtle.decrypt(
    { name: 'AES-GCM', iv: fromBase64(fileKeyNonceB64) },
    vaultKey,
    fromBase64(encryptedFileKeyB64)
  );
  const fileKey = await importRawAesKey(new Uint8Array(rawFileKeyBuf), false);

  const plainBuffer = await crypto.subtle.decrypt(
    { name: 'AES-GCM', iv: fromBase64(contentNonceB64) },
    fileKey,
    encryptedBuffer
  );

  return new Blob([plainBuffer], { type: mimeType || 'application/octet-stream' });
}
