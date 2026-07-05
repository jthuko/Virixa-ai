import type { ReactNode } from "react";
import { Link, NavLink } from "react-router-dom";

const navItems = [
  { to: "/dashboard", label: "Dashboard" },
  { to: "/projects", label: "Projects" },
  { to: "/billing", label: "Billing" },
  { to: "/settings", label: "Settings" },
];

export function AppShell({
  children,
  title,
}: {
  children: ReactNode;
  title?: string;
}) {
  return (
    <div className="min-h-screen bg-slate-50 text-slate-900">
      <header className="border-b border-slate-200 bg-white/80 backdrop-blur">
        <div className="mx-auto flex max-w-7xl items-center justify-between px-6 py-4 lg:px-8">
          <Link to="/" className="text-xl font-semibold tracking-tight text-slate-950">
            Virixa AI
          </Link>
          <nav className="hidden items-center gap-6 text-sm font-medium text-slate-600 md:flex">
            {navItems.map((item) => (
              <NavLink
                key={item.to}
                to={item.to}
                className={({ isActive }) =>
                  isActive ? "text-sky-600" : "transition hover:text-sky-600"
                }
              >
                {item.label}
              </NavLink>
            ))}
          </nav>
          <div className="flex items-center gap-3">
            <Link
              to="/login"
              className="rounded-full border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 transition hover:border-sky-400 hover:text-sky-700"
            >
              Logout
            </Link>
          </div>
        </div>
      </header>

      <main className="mx-auto flex max-w-7xl flex-col gap-8 px-6 py-8 lg:px-8">
        {title ? <h1 className="text-3xl font-semibold tracking-tight">{title}</h1> : null}
        {children}
      </main>

      <footer className="border-t border-slate-200 bg-white/70">
        <div className="mx-auto flex max-w-7xl flex-col gap-3 px-6 py-6 text-sm text-slate-600 sm:flex-row sm:items-center sm:justify-between lg:px-8">
          <p>© 2026 Virixa AI</p>
          <div className="flex gap-4">
            <Link to="/privacy-policy" className="hover:text-sky-600">
              Privacy Policy
            </Link>
            <Link to="/terms" className="hover:text-sky-600">
              Terms of Service
            </Link>
            <Link to="/contact" className="hover:text-sky-600">
              Contact Us
            </Link>
          </div>
        </div>
      </footer>
    </div>
  );
}
