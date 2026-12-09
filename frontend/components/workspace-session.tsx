import { useEffect, useState, type ReactNode } from "react";
import { Navigate, useNavigate } from "react-router-dom";
import { authRequest, changeSession } from "../lib/auth";

export function WorkspaceSession({ children }: { children: ReactNode }) {
  const [status, setStatus] = useState<"loading" | "authorized" | "signedOut" | "error">("loading");
  const [accountId, setAccountId] = useState("");
  const [logoutError, setLogoutError] = useState(false);
  const [signingOut, setSigningOut] = useState(false);
  const navigate = useNavigate();

  useEffect(() => {
    const abort = new AbortController();
    void authRequest("me", { signal: abort.signal })
      .then(async response => {
        if (response.ok) {
          const account: { id: string } = await response.json();
          if (!abort.signal.aborted) setAccountId(account.id);
        }
        if (!abort.signal.aborted) setStatus(response.ok ? "authorized" : response.status === 401 ? "signedOut" : "error");
      })
      .catch(() => {
        if (!abort.signal.aborted) setStatus("error");
      });
    return () => abort.abort();
  }, []);

  async function logout() {
    setSigningOut(true);
    setLogoutError(false);
    try {
      const response = await changeSession("logout");
      if (!response.ok && response.status !== 401) throw new Error();
      sessionStorage.removeItem("virixa-organization");
      navigate("/login", { replace: true });
    } catch {
      setLogoutError(true);
      setSigningOut(false);
    }
  }

  if (status === "signedOut") return <Navigate to="/login" replace />;
  if (status === "loading") return <p role="status" className="p-6">Checking your session…</p>;
  if (status === "error") return <p role="alert" className="p-6">The account service is unavailable.</p>;

  return (
    <>
      <div className="flex items-center justify-end gap-4 border-b border-slate-200 px-6 py-2 text-sm">
        <span className="mr-auto break-all">Account ID {accountId}</span>
        {logoutError && <p role="alert">Sign-out failed. Try again.</p>}
        <button type="button" disabled={signingOut} onClick={logout} className="font-semibold text-sky-700 hover:underline">
          {signingOut ? "Signing out…" : "Sign out"}
        </button>
      </div>
      {children}
    </>
  );
}
