[CmdletBinding()]
param([switch]$RotatePasswords, [switch]$UseExistingBuild)

. (Join-Path $PSScriptRoot 'LeadOpsTestEnvironment.Common.ps1')
if (-not $UseExistingBuild) {
    $script:UatAssembly = Join-Path $script:UatState 'cli\Virixa.Api.dll'
    Build-UatApi
}
New-Item -ItemType Directory -Path $script:UatState -Force | Out-Null
$lock = [IO.File]::Open((Join-Path $script:UatState 'credentials.lock'), 'OpenOrCreate', 'ReadWrite', 'None')
try {
    $pending = Join-Path $script:UatState 'credentials.pending.clixml'
    $credentialPath = $script:UatCredentials
    if ($RotatePasswords) {
        if (-not (Test-Path -LiteralPath $credentialPath)) { throw 'Initialize before rotating passwords.' }
        $credentialPath = $pending
    } elseif (Test-Path -LiteralPath $pending) {
        throw 'A password rotation is pending. Rerun with -RotatePasswords.'
    }

    if (-not (Test-Path -LiteralPath $credentialPath)) {
        $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
        try {
            $credentials = foreach ($account in $script:UatUsers) {
                $random = New-Object byte[] 32
                $rng.GetBytes($random)
                $password = 'Vx!9' + [Convert]::ToBase64String($random)
                [pscredential]::new("$account@virixa.test", (ConvertTo-SecureString $password -AsPlainText -Force))
            }
            $writing = $credentialPath + '.writing'
            $credentials | Export-Clixml -LiteralPath $writing
            Move-Item -LiteralPath $writing -Destination $credentialPath
        } finally { $rng.Dispose() }
    }

    $passwords = @{}
    foreach ($credential in @(Import-Clixml -LiteralPath $credentialPath)) {
        $passwords[$credential.UserName.Split('@')[0]] = $credential.GetNetworkCredential().Password
    }

    if ($RotatePasswords) {
        Invoke-UatCommand 'rotate' $passwords
        $backup = Join-Path $script:UatState 'credentials.previous.clixml'
        [IO.File]::Replace($pending, $script:UatCredentials, $backup)
        Remove-Item -LiteralPath $backup -ErrorAction SilentlyContinue
        Write-Host 'UAT passwords rotated for all nine fixture accounts.'
    } else {
        Invoke-UatCommand 'initialize' $passwords
    }
} finally {
    if ($passwords) { $passwords.Clear() }
    $lock.Dispose()
}
