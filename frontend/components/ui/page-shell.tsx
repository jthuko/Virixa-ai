import type { ReactNode } from "react";

export function PageShell({
  children,
  className = "",
}: {
  children: ReactNode;
  className?: string;
}) {
  return (
    <div className={`min-h-screen bg-[linear-gradient(135deg,_#f8fbff_0%,_#f4f9ff_100%)] text-slate-900 ${className}`}>
      {children}
    </div>
  );
}
