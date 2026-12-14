# Local LeadOps test accounts

| Organization | Account | Organization role |
| --- | --- | --- |
| Summit Business Solutions | owner@virixa.test | Owner |
| Summit Business Solutions | admin@virixa.test | Administrator |
| Summit Business Solutions | sales@virixa.test | Member |
| Summit Business Solutions | approver@virixa.test | Member assigned to the approval workflow |
| Unpaid Business | unpaid@virixa.test | Owner |
| External Business | external@virixa.test | Owner |
| Exhausted Allowance Business | exhausted@virixa.test | Owner |
| Expired Subscription Business | expired@virixa.test | Owner |
| AI Allowance Exhausted Business | aiexhausted@virixa.test | Owner |

Retrieve the owner credential as a PSCredential from the same Windows account that initialized it. Windows DPAPI protects the password in LocalAppData. For interactive sign-in, send the password to the local clipboard, paste into the sign-in form, then clear the clipboard. Avoid shared clipboard history or sharing the credential.

```powershell
$owner = Import-Clixml (Join-Path $env:LOCALAPPDATA 'Virixa/LeadOpsUat/credentials.clixml') |
  Where-Object UserName -eq 'owner@virixa.test'
$owner.GetNetworkCredential().Password | Set-Clipboard
# After pasting into the local sign-in page
Set-Clipboard -Value ''
```

Rotate explicitly with `./scripts/Initialize-LeadOpsTestEnvironment.ps1 -RotatePasswords`. An interrupted rotation can be resumed using the same command and the protected pending file. Initialization does not rotate existing passwords.

## Phase 7 rotation verification

The development provisioning utility includes a disposable Identity rotation check that rolls back its account and membership. It verifies rejection of the old password and security stamp, successful validation of the replacement and preservation of membership. Existing UAT credentials are retained during this check. The live cookie validator uses the configured security-stamp revalidation interval.
