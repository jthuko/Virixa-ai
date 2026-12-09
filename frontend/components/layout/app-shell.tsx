import type { ReactNode } from "react";
import { Link, NavLink } from "react-router-dom";

export const workspaceNavigation = [
  ["Overview", "/dashboard"], ["Solutions", "/solutions"], ["Workflows", "/workflows"],
  ["Leads", "/leads"], ["Schedules", "/schedules"], ["Executions", "/executions"], ["Approvals", "/approvals"],
  ["Integrations", "/integrations"], ["Usage", "/usage"], ["Billing", "/billing"], ["Settings", "/settings"],
] as const;

export function AppShell({ children, title }: { children: ReactNode; title?: string }) {
  return (
    <div className="min-h-screen bg-slate-50 text-slate-950">
      <header className="border-b border-slate-200 bg-white">
        <div className="mx-auto max-w-7xl px-6 py-5 lg:px-8">
          <Link to="/" className="text-xl font-bold">Virixa <span className="text-sky-700">AI</span></Link>
          <nav aria-label="Workspace" className="mt-4 flex flex-wrap gap-x-5 gap-y-2 text-sm font-semibold">
            {workspaceNavigation.map(([label, to]) => (
              <NavLink key={to} to={to} end className={({ isActive }) => isActive ? "text-sky-700 underline underline-offset-4" : "text-slate-600 hover:text-sky-700"}>
                {label}
              </NavLink>
            ))}
          </nav>
        </div>
      </header>
      <main className="mx-auto max-w-7xl px-6 py-10 lg:px-8">
        {title && <h1 className="mb-6 text-4xl font-semibold tracking-tight">{title}</h1>}
        {children}
      </main>
    </div>
  );
}
