import { AlertTriangle, ArrowUpRight } from 'lucide-react';

const EDRIVE_REPO_URL = 'https://github.com/abdullaevz/eDrive';

export function PreviewBanner() {
  return (
    <div
      role="status"
      className="w-full rounded-2xl px-4 py-3 bg-amber-500/10 border border-amber-500/25 text-amber-200 shadow-lg"
    >
      <div className="flex items-start sm:items-center gap-3 text-xs leading-relaxed">
        <AlertTriangle className="w-4 h-4 text-amber-400 shrink-0 mt-0.5 sm:mt-0" />
        <p>
          <span className="font-semibold text-amber-300">Preview Version:</span>{' '}
          This is a demonstration release of DriveVault. Future updates may introduce structural
          changes to align with the <span className="font-semibold text-amber-100">eDrive</span>{' '}
          project — please do not rely on this site for long-term storage of important files. For
          more details, check the{' '}
          <a
            href={EDRIVE_REPO_URL}
            target="_blank"
            rel="noopener noreferrer"
            className="inline-flex items-center gap-0.5 font-medium text-amber-300 underline underline-offset-2 hover:text-amber-100 transition"
          >
            eDrive repository
            <ArrowUpRight className="w-3 h-3" />
          </a>
          .
        </p>
      </div>
    </div>
  );
}
