import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import {
  Shield,
  Folder,
  FolderPlus,
  Upload,
  File as FileIcon,
  FileImage,
  FileText,
  FileVideo,
  FileArchive,
  Download,
  Eye,
  Trash2,
  Lock,
  LogOut,
  KeyRound,
  Search,
  ChevronRight,
  HardDrive,
  X,
  CheckCircle2,
} from 'lucide-react';
import type { DecryptedFileItem, DecryptedFolder, UserProfile } from '../types/vault';
import {
  decryptDownloadedFile,
  decryptText,
  encryptFileForUpload,
  encryptText,
  rewrapVaultKeyForNewPassword,
} from '../crypto/vaultCrypto';
import { api } from '../api/client';
import { PreviewBanner } from './PreviewBanner';

interface VaultWorkspaceProps {
  user: UserProfile;
  vaultKey: CryptoKey;
  maxFileSizeBytes: number;
  onLock: () => void;
  onLogout: () => void;
  onRefreshUser: () => Promise<void>;
}

function formatBytes(bytes: number): string {
  if (bytes === 0) return '0 B';
  const k = 1024;
  const sizes = ['B', 'KB', 'MB', 'GB'];
  const i = Math.floor(Math.log(bytes) / Math.log(k));
  return `${(bytes / Math.pow(k, i)).toFixed(i === 0 ? 0 : 1)} ${sizes[i]}`;
}

function getFileIcon(mime: string) {
  if (mime.startsWith('image/')) return <FileImage className="w-4 h-4 text-emerald-400" />;
  if (mime.startsWith('video/')) return <FileVideo className="w-4 h-4 text-sky-400" />;
  if (mime.includes('pdf') || mime.startsWith('text/')) return <FileText className="w-4 h-4 text-amber-400" />;
  if (mime.includes('zip') || mime.includes('tar') || mime.includes('rar')) return <FileArchive className="w-4 h-4 text-purple-400" />;
  return <FileIcon className="w-4 h-4 text-slate-400" />;
}

function isPreviewable(mime: string): boolean {
  return mime.startsWith('image/') || mime === 'application/pdf' || mime.startsWith('text/');
}

export function VaultWorkspace({
  user,
  vaultKey,
  maxFileSizeBytes,
  onLock,
  onLogout,
  onRefreshUser,
}: VaultWorkspaceProps) {
  const [folders, setFolders] = useState<DecryptedFolder[]>([]);
  const [files, setFiles] = useState<DecryptedFileItem[]>([]);
  const [currentFolderId, setCurrentFolderId] = useState<string | null>(null);
  const [searchQuery, setSearchQuery] = useState('');
  const [loading, setLoading] = useState(true);
  const [statusMessage, setStatusMessage] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  // Upload state
  const [isDragging, setIsDragging] = useState(false);
  const [uploadStage, setUploadStage] = useState<{ fileName: string; phase: string; percent: number } | null>(null);
  const fileInputRef = useRef<HTMLInputElement>(null);

  // Active file download/preview state
  const [busyFileId, setBusyFileId] = useState<string | null>(null);
  const [preview, setPreview] = useState<{ name: string; mime: string; url: string; text?: string } | null>(null);

  // Modals
  const [showNewFolder, setShowNewFolder] = useState(false);
  const [newFolderName, setNewFolderName] = useState('');
  const [showChangePassword, setShowChangePassword] = useState(false);
  const [newPassword, setNewPassword] = useState('');
  const [confirmNewPassword, setConfirmNewPassword] = useState('');
  const [modalBusy, setModalBusy] = useState(false);

  const loadFolders = useCallback(async () => {
    const encryptedFolders = await api.getFolders();
    const decrypted = await Promise.all(
      encryptedFolders.map(async (f) => ({
        id: f.id,
        parentFolderId: f.parentFolderId,
        name: await decryptText(vaultKey, f.encryptedName, f.nameNonce).catch(() => '[Decryption Error]'),
        createdAt: f.createdAt,
      }))
    );
    setFolders(decrypted);
  }, [vaultKey]);

  const loadFiles = useCallback(
    async (folderId: string | null) => {
      const encryptedFiles = await api.getFiles(folderId);
      const decrypted = await Promise.all(
        encryptedFiles.map(async (f) => ({
          id: f.id,
          folderId: f.folderId,
          name: await decryptText(vaultKey, f.encryptedName, f.nameNonce).catch(() => '[Decryption Error]'),
          mimeType: await decryptText(vaultKey, f.encryptedMimeType, f.mimeNonce).catch(() => 'application/octet-stream'),
          encryptedFileKey: f.encryptedFileKey,
          fileKeyNonce: f.fileKeyNonce,
          contentNonce: f.contentNonce,
          plainSizeBytes: f.plainSizeBytes,
          encryptedSizeBytes: f.encryptedSizeBytes,
          createdAt: f.createdAt,
        }))
      );
      setFiles(decrypted);
    },
    [vaultKey]
  );

  useEffect(() => {
    let active = true;
    (async () => {
      setLoading(true);
      setError(null);
      try {
        await Promise.all([loadFolders(), loadFiles(currentFolderId)]);
      } catch (err) {
        if (active) setError(err instanceof Error ? err.message : 'Failed to load vault contents.');
      } finally {
        if (active) setLoading(false);
      }
    })();
    return () => { active = false; };
  }, [currentFolderId, loadFolders, loadFiles]);

  const breadcrumbs = useMemo(() => {
    const map = new Map(folders.map((f) => [f.id, f]));
    const chain: DecryptedFolder[] = [];
    let cur = currentFolderId ? map.get(currentFolderId) : undefined;
    while (cur) {
      chain.unshift(cur);
      cur = cur.parentFolderId ? map.get(cur.parentFolderId) : undefined;
    }
    return chain;
  }, [folders, currentFolderId]);

  const childFolders = useMemo(
    () =>
      folders.filter(
        (f) =>
          f.parentFolderId === currentFolderId &&
          f.name.toLowerCase().includes(searchQuery.trim().toLowerCase())
      ),
    [folders, currentFolderId, searchQuery]
  );

  const visibleFiles = useMemo(
    () =>
      files.filter((f) =>
        f.name.toLowerCase().includes(searchQuery.trim().toLowerCase())
      ),
    [files, searchQuery]
  );

  const showToast = (msg: string) => {
    setStatusMessage(msg);
    setTimeout(() => setStatusMessage((cur) => (cur === msg ? null : cur)), 3500);
  };

  const handleUploadFiles = async (selected: FileList | File[]) => {
    setError(null);
    const list = Array.from(selected);
    for (const file of list) {
      if (file.size > maxFileSizeBytes) {
        setError(`"${file.name}" exceeds the ${formatBytes(maxFileSizeBytes)} limit.`);
        continue;
      }

      try {
        setUploadStage({ fileName: file.name, phase: 'Encrypting in browser (AES-256-GCM)...', percent: 15 });
        const encryptedPayload = await encryptFileForUpload(vaultKey, file);

        setUploadStage({ fileName: file.name, phase: 'Uploading ciphertext...', percent: 35 });
        await api.uploadEncryptedFile(currentFolderId, encryptedPayload, (p) => {
          setUploadStage({
            fileName: file.name,
            phase: 'Uploading ciphertext...',
            percent: Math.max(35, Math.min(99, p)),
          });
        });

        showToast(`Encrypted & uploaded "${file.name}"`);
      } catch (err) {
        setError(err instanceof Error ? err.message : `Failed to upload "${file.name}"`);
      } finally {
        setUploadStage(null);
      }
    }

    await Promise.all([loadFiles(currentFolderId), onRefreshUser()]);
  };

  const handleCreateFolder = async (e: React.FormEvent) => {
    e.preventDefault();
    const trimmed = newFolderName.trim();
    if (!trimmed) return;

    setModalBusy(true);
    setError(null);
    try {
      const enc = await encryptText(vaultKey, trimmed);
      await api.createFolder({
        parentFolderId: currentFolderId,
        encryptedName: enc.ciphertext,
        nameNonce: enc.nonce,
      });
      setNewFolderName('');
      setShowNewFolder(false);
      await loadFolders();
      showToast(`Created encrypted folder "${trimmed}"`);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to create folder.');
    } finally {
      setModalBusy(false);
    }
  };

  const handleDeleteFolder = async (folder: DecryptedFolder) => {
    if (!confirm(`Delete folder "${folder.name}" and all encrypted files inside it?`)) return;
    setError(null);
    try {
      await api.deleteFolder(folder.id);
      if (currentFolderId === folder.id) setCurrentFolderId(folder.parentFolderId);
      await Promise.all([loadFolders(), loadFiles(currentFolderId), onRefreshUser()]);
      showToast(`Deleted "${folder.name}"`);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to delete folder.');
    }
  };

  const handleDownloadOrPreview = async (file: DecryptedFileItem, mode: 'download' | 'preview') => {
    setBusyFileId(file.id);
    setError(null);
    try {
      const encryptedBuf = await api.downloadEncryptedBlob(file.id);
      const plainBlob = await decryptDownloadedFile(
        vaultKey,
        encryptedBuf,
        file.encryptedFileKey,
        file.fileKeyNonce,
        file.contentNonce,
        file.mimeType
      );

      const url = URL.createObjectURL(plainBlob);
      if (mode === 'download') {
        const a = document.createElement('a');
        a.href = url;
        a.download = file.name;
        a.click();
        setTimeout(() => URL.revokeObjectURL(url), 5000);
        showToast(`Decrypted & downloaded "${file.name}"`);
      } else {
        const text = file.mimeType.startsWith('text/') ? await plainBlob.text() : undefined;
        setPreview({ name: file.name, mime: file.mimeType, url, text });
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Decryption or download failed.');
    } finally {
      setBusyFileId(null);
    }
  };

  const closePreview = () => {
    if (preview) URL.revokeObjectURL(preview.url);
    setPreview(null);
  };

  const handleDeleteFile = async (file: DecryptedFileItem) => {
    if (!confirm(`Permanently delete "${file.name}"?`)) return;
    setError(null);
    try {
      await api.deleteFile(file.id);
      await Promise.all([loadFiles(currentFolderId), onRefreshUser()]);
      showToast(`Deleted "${file.name}"`);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to delete file.');
    }
  };

  const handleChangePassword = async (e: React.FormEvent) => {
    e.preventDefault();
    if (newPassword.length < 8) {
      setError('New password must be at least 8 characters.');
      return;
    }
    if (newPassword !== confirmNewPassword) {
      setError('New passwords do not match.');
      return;
    }

    setModalBusy(true);
    setError(null);
    try {
      const rewrapped = await rewrapVaultKeyForNewPassword(vaultKey, newPassword);
      await api.changeVaultPassword(rewrapped);
      await onRefreshUser();
      setNewPassword('');
      setConfirmNewPassword('');
      setShowChangePassword(false);
      showToast('Master password updated (VaultKey re-wrapped without re-uploading files).');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Password change failed.');
    } finally {
      setModalBusy(false);
    }
  };

  return (
    <div className="min-h-screen flex flex-col bg-[#090d14]">
      {/* Top Bar */}
      <header className="sticky top-0 z-20 h-16 px-6 border-b border-slate-800/80 bg-[#0c111b]/90 backdrop-blur flex items-center justify-between gap-4">
        <div className="flex items-center gap-3">
          <div className="w-9 h-9 rounded-xl bg-emerald-500/15 border border-emerald-500/30 flex items-center justify-center text-emerald-400">
            <Shield className="w-5 h-5" />
          </div>
          <div>
            <div className="font-semibold text-white leading-tight">
              Drive<span className="text-emerald-400">Vault</span>
            </div>
            <div className="text-[11px] text-slate-400 flex items-center gap-1.5">
              <span className="w-1.5 h-1.5 rounded-full bg-emerald-400" />
              AES-256-GCM Active • {user.storageProvider === 'GoogleDrive' ? 'Google Drive' : 'Demo Local Storage'}
            </div>
          </div>
        </div>

        <div className="flex items-center gap-2">
          <div className="hidden md:flex items-center gap-2 px-3 py-1.5 rounded-lg bg-slate-900 border border-slate-800 text-xs text-slate-300">
            <HardDrive className="w-3.5 h-3.5 text-emerald-400" />
            <span>{user.totalFiles} files</span>
            <span className="text-slate-600">•</span>
            <span className="font-mono text-slate-400">{formatBytes(user.totalEncryptedBytes)}</span>
          </div>

          <button
            type="button"
            onClick={() => setShowChangePassword(true)}
            className="flex items-center gap-1.5 px-3 py-1.5 rounded-lg bg-slate-900 hover:bg-slate-800 border border-slate-800 text-xs text-slate-300 transition cursor-pointer"
          >
            <KeyRound className="w-3.5 h-3.5" />
            <span className="hidden sm:inline">Change Password</span>
          </button>

          <button
            type="button"
            onClick={onLock}
            title="Lock Vault (wipe key from memory)"
            className="flex items-center gap-1.5 px-3 py-1.5 rounded-lg bg-amber-500/10 hover:bg-amber-500/20 border border-amber-500/25 text-xs text-amber-300 transition cursor-pointer"
          >
            <Lock className="w-3.5 h-3.5" />
            Lock
          </button>

          <button
            type="button"
            onClick={onLogout}
            title="Sign out"
            className="p-2 rounded-lg text-slate-400 hover:text-slate-200 hover:bg-slate-800 transition cursor-pointer"
          >
            <LogOut className="w-4 h-4" />
          </button>
        </div>
      </header>

      {/* Main Content */}
      <main className="flex-1 max-w-6xl w-full mx-auto p-6 space-y-5">
        <PreviewBanner />
        {/* Notifications */}
        {statusMessage && (
          <div className="flex items-center gap-2 px-4 py-2.5 rounded-xl bg-emerald-500/10 border border-emerald-500/30 text-emerald-300 text-xs">
            <CheckCircle2 className="w-4 h-4 shrink-0" />
            {statusMessage}
          </div>
        )}
        {error && (
          <div className="flex items-center justify-between gap-2 px-4 py-2.5 rounded-xl bg-red-500/10 border border-red-500/30 text-red-300 text-xs">
            <span>{error}</span>
            <button type="button" onClick={() => setError(null)} className="cursor-pointer">
              <X className="w-4 h-4" />
            </button>
          </div>
        )}

        {/* Toolbar: Breadcrumbs + Search + Actions */}
        <div className="flex flex-wrap items-center justify-between gap-3">
          <nav className="flex items-center gap-1 text-sm">
            <button
              type="button"
              onClick={() => setCurrentFolderId(null)}
              className={`px-2 py-1 rounded-lg transition cursor-pointer ${
                currentFolderId === null
                  ? 'text-white font-medium bg-slate-800/70'
                  : 'text-slate-400 hover:text-white'
              }`}
            >
              My Vault
            </button>
            {breadcrumbs.map((crumb) => (
              <div key={crumb.id} className="flex items-center gap-1">
                <ChevronRight className="w-4 h-4 text-slate-600" />
                <button
                  type="button"
                  onClick={() => setCurrentFolderId(crumb.id)}
                  className={`px-2 py-1 rounded-lg transition cursor-pointer ${
                    crumb.id === currentFolderId
                      ? 'text-white font-medium bg-slate-800/70'
                      : 'text-slate-400 hover:text-white'
                  }`}
                >
                  {crumb.name}
                </button>
              </div>
            ))}
          </nav>

          <div className="flex items-center gap-2.5">
            <div className="relative">
              <Search className="w-3.5 h-3.5 text-slate-500 absolute left-3 top-1/2 -translate-y-1/2" />
              <input
                type="text"
                value={searchQuery}
                onChange={(e) => setSearchQuery(e.target.value)}
                placeholder="Search decrypted names..."
                className="pl-8 pr-3 py-2 rounded-xl bg-slate-900 border border-slate-800 text-xs text-slate-200 placeholder:text-slate-500 focus:outline-none focus:border-emerald-500/60 w-52"
              />
            </div>

            <button
              type="button"
              onClick={() => setShowNewFolder(true)}
              className="flex items-center gap-1.5 px-3.5 py-2 rounded-xl bg-slate-900 hover:bg-slate-800 border border-slate-800 text-xs font-medium text-slate-200 transition cursor-pointer"
            >
              <FolderPlus className="w-4 h-4 text-emerald-400" />
              New Folder
            </button>

            <button
              type="button"
              onClick={() => fileInputRef.current?.click()}
              className="flex items-center gap-1.5 px-4 py-2 rounded-xl bg-emerald-500 hover:bg-emerald-400 text-xs font-semibold text-slate-950 transition cursor-pointer"
            >
              <Upload className="w-4 h-4" />
              Encrypt &amp; Upload
            </button>
            <input
              ref={fileInputRef}
              type="file"
              multiple
              className="hidden"
              onChange={(e) => {
                if (e.target.files?.length) {
                  handleUploadFiles(e.target.files);
                  e.target.value = '';
                }
              }}
            />
          </div>
        </div>

        {/* Drag & Drop Upload Zone */}
        <div
          onDragOver={(e) => {
            e.preventDefault();
            setIsDragging(true);
          }}
          onDragLeave={() => setIsDragging(false)}
          onDrop={(e) => {
            e.preventDefault();
            setIsDragging(false);
            if (e.dataTransfer.files.length) handleUploadFiles(e.dataTransfer.files);
          }}
          className={`rounded-2xl border-2 border-dashed p-5 text-center transition ${
            isDragging
              ? 'border-emerald-400 bg-emerald-500/10'
              : 'border-slate-800 bg-slate-900/30 hover:border-slate-700'
          }`}
        >
          {uploadStage ? (
            <div className="max-w-md mx-auto space-y-2">
              <div className="flex items-center justify-between text-xs">
                <span className="text-slate-200 truncate font-medium">{uploadStage.fileName}</span>
                <span className="font-mono text-emerald-400">{uploadStage.percent}%</span>
              </div>
              <div className="h-2 rounded-full bg-slate-800 overflow-hidden">
                <div
                  className="h-full bg-emerald-500 transition-all duration-200"
                  style={{ width: `${uploadStage.percent}%` }}
                />
              </div>
              <div className="text-[11px] text-slate-400">{uploadStage.phase}</div>
            </div>
          ) : (
            <div className="text-xs text-slate-400">
              Drag &amp; drop any file here to encrypt locally with <span className="font-mono text-emerald-400">AES-256-GCM</span> before uploading (max {formatBytes(maxFileSizeBytes)})
            </div>
          )}
        </div>

        {/* Folders + Files List */}
        {loading ? (
          <div className="py-16 text-center text-sm text-slate-500">Decrypting vault metadata...</div>
        ) : childFolders.length === 0 && visibleFiles.length === 0 ? (
          <div className="py-16 text-center rounded-2xl bg-[#0e1420] border border-slate-800/80 space-y-2">
            <Lock className="w-8 h-8 text-slate-600 mx-auto" />
            <div className="text-sm font-medium text-slate-300">This folder is empty</div>
            <div className="text-xs text-slate-500">
              Upload a file or create a folder — everything is encrypted before leaving your browser.
            </div>
          </div>
        ) : (
          <div className="space-y-5">
            {/* Folders Grid */}
            {childFolders.length > 0 && (
              <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 lg:grid-cols-4 gap-3">
                {childFolders.map((folder) => (
                  <div
                    key={folder.id}
                    className="group flex items-center justify-between p-3.5 rounded-xl bg-[#101622] border border-slate-800/80 hover:border-emerald-500/40 transition"
                  >
                    <button
                      type="button"
                      onClick={() => setCurrentFolderId(folder.id)}
                      className="flex items-center gap-2.5 min-w-0 flex-1 text-left cursor-pointer"
                    >
                      <Folder className="w-5 h-5 text-emerald-400 shrink-0" />
                      <span className="text-sm text-slate-200 font-medium truncate">{folder.name}</span>
                    </button>
                    <button
                      type="button"
                      onClick={() => handleDeleteFolder(folder)}
                      title="Delete folder"
                      className="opacity-0 group-hover:opacity-100 p-1.5 rounded-lg text-slate-500 hover:text-red-400 hover:bg-red-500/10 transition cursor-pointer"
                    >
                      <Trash2 className="w-3.5 h-3.5" />
                    </button>
                  </div>
                ))}
              </div>
            )}

            {/* Files Table */}
            {visibleFiles.length > 0 && (
              <div className="rounded-2xl bg-[#101622] border border-slate-800/80 overflow-hidden">
                <table className="w-full text-left border-collapse">
                  <thead>
                    <tr className="border-b border-slate-800/80 text-[11px] uppercase tracking-wider text-slate-500">
                      <th className="py-3 px-4 font-medium">Decrypted File Name</th>
                      <th className="py-3 px-4 font-medium hidden sm:table-cell">Size</th>
                      <th className="py-3 px-4 font-medium hidden md:table-cell">Uploaded</th>
                      <th className="py-3 px-4 font-medium text-right">Actions</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-800/60 text-sm">
                    {visibleFiles.map((file) => {
                      const isBusy = busyFileId === file.id;
                      return (
                        <tr key={file.id} className="hover:bg-slate-900/50 transition">
                          <td className="py-3 px-4">
                            <div className="flex items-center gap-3 min-w-0">
                              {getFileIcon(file.mimeType)}
                              <div className="min-w-0">
                                <div className="text-slate-200 font-medium truncate max-w-xs sm:max-w-md">
                                  {file.name}
                                </div>
                                <div className="text-[11px] text-slate-500 font-mono truncate">
                                  {file.mimeType}
                                </div>
                              </div>
                            </div>
                          </td>
                          <td className="py-3 px-4 hidden sm:table-cell">
                            <div className="text-xs font-mono text-slate-300">{formatBytes(file.plainSizeBytes)}</div>
                            <div className="text-[10px] text-slate-500 font-mono">
                              enc: {formatBytes(file.encryptedSizeBytes)}
                            </div>
                          </td>
                          <td className="py-3 px-4 hidden md:table-cell text-xs text-slate-400">
                            {new Date(file.createdAt).toLocaleString()}
                          </td>
                          <td className="py-3 px-4">
                            <div className="flex items-center justify-end gap-1.5">
                              {isPreviewable(file.mimeType) && (
                                <button
                                  type="button"
                                  disabled={isBusy}
                                  onClick={() => handleDownloadOrPreview(file, 'preview')}
                                  title="Decrypt & Preview"
                                  className="p-2 rounded-lg text-slate-400 hover:text-emerald-300 hover:bg-emerald-500/10 transition disabled:opacity-40 cursor-pointer"
                                >
                                  <Eye className="w-4 h-4" />
                                </button>
                              )}
                              <button
                                type="button"
                                disabled={isBusy}
                                onClick={() => handleDownloadOrPreview(file, 'download')}
                                title="Decrypt & Download"
                                className="flex items-center gap-1.5 px-2.5 py-1.5 rounded-lg bg-slate-800 hover:bg-slate-700 text-xs text-slate-200 transition disabled:opacity-40 cursor-pointer"
                              >
                                <Download className="w-3.5 h-3.5 text-emerald-400" />
                                {isBusy ? 'Decrypting...' : 'Download'}
                              </button>
                              <button
                                type="button"
                                disabled={isBusy}
                                onClick={() => handleDeleteFile(file)}
                                title="Delete file"
                                className="p-2 rounded-lg text-slate-400 hover:text-red-400 hover:bg-red-500/10 transition disabled:opacity-40 cursor-pointer"
                              >
                                <Trash2 className="w-4 h-4" />
                              </button>
                            </div>
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        )}
      </main>

      {/* New Folder Modal */}
      {showNewFolder && (
        <div className="fixed inset-0 z-50 bg-black/70 backdrop-blur-sm flex items-center justify-center p-4">
          <form
            onSubmit={handleCreateFolder}
            className="w-full max-w-sm bg-[#101622] border border-slate-800 rounded-2xl p-6 space-y-4"
          >
            <div className="flex items-center justify-between">
              <h3 className="font-semibold text-white">New Encrypted Folder</h3>
              <button type="button" onClick={() => setShowNewFolder(false)} className="text-slate-400 hover:text-white cursor-pointer">
                <X className="w-4 h-4" />
              </button>
            </div>
            <input
              type="text"
              value={newFolderName}
              onChange={(e) => setNewFolderName(e.target.value)}
              required
              autoFocus
              placeholder="Folder name (encrypted before saving)"
              className="w-full px-3.5 py-2.5 rounded-xl bg-slate-950 border border-slate-800 text-sm text-slate-100 focus:outline-none focus:border-emerald-500/60"
            />
            <div className="flex justify-end gap-2">
              <button
                type="button"
                onClick={() => setShowNewFolder(false)}
                className="px-4 py-2 rounded-xl text-xs text-slate-400 hover:text-white cursor-pointer"
              >
                Cancel
              </button>
              <button
                type="submit"
                disabled={modalBusy}
                className="px-4 py-2 rounded-xl bg-emerald-500 hover:bg-emerald-400 text-xs font-semibold text-slate-950 transition disabled:opacity-50 cursor-pointer"
              >
                {modalBusy ? 'Encrypting...' : 'Create'}
              </button>
            </div>
          </form>
        </div>
      )}

      {/* Change Master Password Modal */}
      {showChangePassword && (
        <div className="fixed inset-0 z-50 bg-black/70 backdrop-blur-sm flex items-center justify-center p-4">
          <form
            onSubmit={handleChangePassword}
            className="w-full max-w-sm bg-[#101622] border border-slate-800 rounded-2xl p-6 space-y-4"
          >
            <div className="flex items-center justify-between">
              <h3 className="font-semibold text-white">Change Master Password</h3>
              <button type="button" onClick={() => setShowChangePassword(false)} className="text-slate-400 hover:text-white cursor-pointer">
                <X className="w-4 h-4" />
              </button>
            </div>
            <p className="text-xs text-slate-400">
              Only your <code className="text-emerald-400">VaultKey</code> is re-wrapped with a new PBKDF2 salt. Stored encrypted files are untouched.
            </p>
            <input
              type="password"
              value={newPassword}
              onChange={(e) => setNewPassword(e.target.value)}
              required
              minLength={8}
              placeholder="New master password (min 8 chars)"
              className="w-full px-3.5 py-2.5 rounded-xl bg-slate-950 border border-slate-800 text-sm text-slate-100 focus:outline-none focus:border-emerald-500/60"
            />
            <input
              type="password"
              value={confirmNewPassword}
              onChange={(e) => setConfirmNewPassword(e.target.value)}
              required
              minLength={8}
              placeholder="Confirm new master password"
              className="w-full px-3.5 py-2.5 rounded-xl bg-slate-950 border border-slate-800 text-sm text-slate-100 focus:outline-none focus:border-emerald-500/60"
            />
            <div className="flex justify-end gap-2">
              <button
                type="button"
                onClick={() => setShowChangePassword(false)}
                className="px-4 py-2 rounded-xl text-xs text-slate-400 hover:text-white cursor-pointer"
              >
                Cancel
              </button>
              <button
                type="submit"
                disabled={modalBusy}
                className="px-4 py-2 rounded-xl bg-emerald-500 hover:bg-emerald-400 text-xs font-semibold text-slate-950 transition disabled:opacity-50 cursor-pointer"
              >
                {modalBusy ? 'Re-wrapping Key...' : 'Update Password'}
              </button>
            </div>
          </form>
        </div>
      )}

      {/* Decrypted Preview Modal */}
      {preview && (
        <div className="fixed inset-0 z-50 bg-black/80 backdrop-blur-sm flex items-center justify-center p-4">
          <div className="w-full max-w-4xl max-h-[90vh] bg-[#101622] border border-slate-800 rounded-2xl flex flex-col overflow-hidden">
            <div className="px-5 py-3.5 border-b border-slate-800 flex items-center justify-between">
              <div>
                <div className="text-sm font-medium text-white">{preview.name}</div>
                <div className="text-[11px] text-emerald-400">Decrypted in browser memory</div>
              </div>
              <button type="button" onClick={closePreview} className="p-1.5 rounded-lg text-slate-400 hover:text-white hover:bg-slate-800 cursor-pointer">
                <X className="w-4 h-4" />
              </button>
            </div>
            <div className="flex-1 overflow-auto p-4 flex items-center justify-center bg-slate-950/60">
              {preview.mime.startsWith('image/') && (
                <img src={preview.url} alt={preview.name} className="max-h-[75vh] max-w-full rounded-lg object-contain" />
              )}
              {preview.mime === 'application/pdf' && (
                <iframe src={preview.url} title={preview.name} className="w-full h-[75vh] rounded-lg border-0 bg-white" />
              )}
              {preview.text !== undefined && (
                <pre className="w-full max-h-[75vh] overflow-auto p-4 rounded-xl bg-slate-950 text-xs font-mono text-slate-200 whitespace-pre-wrap">
                  {preview.text}
                </pre>
              )}
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
