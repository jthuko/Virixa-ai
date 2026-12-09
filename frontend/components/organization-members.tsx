import { useEffect, useState, type FormEvent } from "react";
import { apiRequest, authenticatedMutation } from "../lib/auth";

type Membership = { accountId: string; role: string; email: string | null };

export function OrganizationMembers({ id, role }: { id: string; role: string }) {
  const path = `/api/organizations/${id}/members`;
  const [members, setMembers] = useState<Membership[]>([]);
  const [revision, setRevision] = useState(0);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    const abort = new AbortController();
    void apiRequest(path, { signal: abort.signal }).then(async response => {
      if (!response.ok) throw new Error();
      const rows: Membership[] = await response.json();
      if (!abort.signal.aborted) setMembers(rows);
    }).catch(() => {
      if (!abort.signal.aborted) setError("Members could not be loaded.");
    });
    return () => abort.abort();
  }, [path, revision]);

  async function update(identifier: string, newRole?: string) {
    setBusy(true);
    setError("");
    try {
      const response = await authenticatedMutation(
        newRole ? path : `${path}/${encodeURIComponent(identifier)}`, newRole ? { email: identifier, role: newRole } : undefined,
        newRole ? "PUT" : "DELETE",
      );
      if (!response.ok) throw new Error();
      setRevision(value => value + 1);
    } catch {
      setError("Membership could not be updated. Check the email and your permissions.");
    } finally {
      setBusy(false);
    }
  }

  function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const fields = new FormData(event.currentTarget);
    void update(String(fields.get("email")).trim(), String(fields.get("role")));
  }

  return (
    <section className="space-y-4 rounded-xl border border-slate-200 bg-white p-5">
      <h2 className="text-lg font-semibold">Members</h2>
      <ul className="divide-y divide-slate-100">
        {members.map(member => (
          <li key={member.accountId} className="flex flex-wrap items-center justify-between gap-2 py-2 text-sm">
            <div className="min-w-0">
              <p className="break-all">{member.email ?? "Email unavailable"} ({member.role})</p>
              <p className="break-all text-xs text-slate-600">Account ID {member.accountId}</p>
            </div>
            {member.role !== "Owner" && (role === "Owner" || member.role === "Member") && (
              <button type="button" disabled={busy} onClick={() => void update(member.accountId)}
                className="font-semibold text-sky-700 hover:underline disabled:opacity-60">Remove</button>
            )}
          </li>
        ))}
      </ul>
      <form onSubmit={save} className="flex flex-wrap items-end gap-3">
        <label className="text-sm font-medium">Account email
          <input name="email" type="email" required maxLength={256} className="mt-1 block rounded border border-slate-300 px-2 py-1.5" />
        </label>
        <label className="text-sm font-medium">Role
          <select name="role" className="mt-1 block rounded border border-slate-300 px-2 py-1.5">
            <option>Member</option>
            {role === "Owner" && <option>Administrator</option>}
          </select>
        </label>
        <button type="submit" disabled={busy}
          className="rounded bg-sky-700 px-3 py-2 text-sm font-semibold text-white disabled:opacity-60">Save membership</button>
      </form>
      {error && <p role="alert" className="text-sm text-red-700">{error}</p>}
    </section>
  );
}
