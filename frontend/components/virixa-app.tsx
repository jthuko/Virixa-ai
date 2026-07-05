"use client";

import { BrowserRouter, Navigate, Route, Routes } from "react-router-dom";
import { LandingPage } from "./pages/landing-page";
import { SignUpPage } from "./pages/auth/signup-page";
import { LoginPage } from "./pages/auth/login-page";
import { DashboardPage } from "./pages/dashboard-page";
import { DashboardPreviewPage } from "./pages/dashboard-preview-page";
import { ProjectsPage } from "./pages/projects-page";
import { NewProjectPage } from "./pages/new-project-page";
import { BillingPage } from "./pages/billing-page";
import { SettingsPage } from "./pages/settings-page";
import { PaymentPage } from "./pages/payment-page";
import { PrivacyPolicyPage } from "./pages/footer/privacy-policy-page";
import { TermsPage } from "./pages/footer/terms-page";
import { ContactPage } from "./pages/footer/contact-page";

function AppRoutes() {
  return (
    <Routes>
      <Route path="/" element={<LandingPage />} />
      <Route path="/signup" element={<SignUpPage />} />
      <Route path="/login" element={<LoginPage />} />
      <Route path="/dashboard" element={<DashboardPage />} />
      <Route path="/dashboard-preview" element={<DashboardPreviewPage />} />
      <Route path="/projects" element={<ProjectsPage />} />
      <Route path="/new-project" element={<NewProjectPage />} />
      <Route path="/billing" element={<BillingPage />} />
      <Route path="/settings" element={<SettingsPage />} />
      <Route path="/payment" element={<PaymentPage />} />
      <Route path="/privacy-policy" element={<PrivacyPolicyPage />} />
      <Route path="/terms" element={<TermsPage />} />
      <Route path="/contact" element={<ContactPage />} />
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  );
}

export function VirixaApp() {
  return (
    <BrowserRouter>
      <AppRoutes />
    </BrowserRouter>
  );
}
