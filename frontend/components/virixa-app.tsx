"use client";

import { BrowserRouter, Link, Navigate, Route, Routes } from "react-router-dom";
import { LandingPage } from "./pages/landing-page";
import { DashboardPreviewPage } from "./pages/dashboard-preview-page";
import { AccessPage } from "./pages/auth/access-page";
import { SolutionCards } from "./ui/solution-cards";
import { WorkspaceSession } from "./workspace-session";
import { OrganizationWorkspace } from "./organization-workspace";
import { AppShell, workspaceNavigation } from "./layout/app-shell";
import { PrivacyPolicyPage } from "./pages/footer/privacy-policy-page";
import { TermsPage } from "./pages/footer/terms-page";
import { ContactPage } from "./pages/footer/contact-page";

export function VirixaApp() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/" element={<LandingPage />} />
        <Route path="/dashboard-preview" element={<DashboardPreviewPage />} />
        <Route path="/login" element={<AccessPage key="login" mode="login" />} />
        <Route path="/signup" element={<AccessPage key="signup" mode="signup" />} />
        <Route path="/solutions" element={
          <WorkspaceSession>
            <AppShell title="Solutions">
              <SolutionCards workspace />
            </AppShell>
          </WorkspaceSession>
        } />
        {workspaceNavigation.filter(([, path]) => path !== "/solutions").map(([label, path]) => (
          <Route key={path} path={path} element={
            <WorkspaceSession>
              <AppShell title={label}>
                <OrganizationWorkspace showMembers={path === "/settings"} showUsage={path === "/usage" || path === "/billing"}
                  leadOpsView={path === "/leads" ? "leads" : path === "/workflows" ? "workflows" : path === "/executions" ? "executions" : path === "/approvals" ? "approvals" : undefined}>
                  <p className="text-slate-700">LeadOps is in development.</p>
                  <Link to="/dashboard-preview" className="mt-4 inline-block font-semibold text-sky-700 hover:underline">View dashboard preview</Link>
                </OrganizationWorkspace>
              </AppShell>
            </WorkspaceSession>
          } />
        ))}
        <Route path="/projects" element={<Navigate to="/workflows" replace />} />
        <Route path="/new-project" element={<Navigate to="/workflows" replace />} />
        <Route path="/payment" element={<Navigate to="/#pricing" replace />} />
        <Route path="/privacy-policy" element={<PrivacyPolicyPage />} />
        <Route path="/terms" element={<TermsPage />} />
        <Route path="/contact" element={<ContactPage />} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </BrowserRouter>
  );
}
