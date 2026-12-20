# Proves that a captured Identity cookie still authenticates after SignOutAsync.
# Start the app first (dotnet run), then run this with PowerShell 7.
#
#   .\prove.ps1                   sign in, sign out, replay the cookie
#   .\prove.ps1 -Cookie '<...>'   only replay a cookie copied from the app's console (name=value)
param(
    [string] $Cookie,
    [string] $BaseUrl = 'http://localhost:5080'
)

$ErrorActionPreference = 'Stop'

function Show-Me([string] $Step, [hashtable] $Headers = @{}) {
    $response = Invoke-WebRequest "$BaseUrl/me" -Headers $Headers -SkipHttpErrorCheck -MaximumRedirection 0
    Write-Host "`n$Step => $($response.StatusCode)" -ForegroundColor Cyan
    if ($response.StatusCode -eq 200) { $response.Content | ConvertFrom-Json | ConvertTo-Json }
}

if ($Cookie) {
    Show-Me 'GET /me with the given cookie' @{ Cookie = $Cookie }
    return
}

Show-Me 'GET /me without a cookie'

$signIn = Invoke-WebRequest "$BaseUrl/signin" -Method Post -ContentType 'application/json' `
    -Body '{ "userName": "demo", "password": "Passw0rd!" }'
$Cookie = ($signIn.Headers['Set-Cookie'][0] -split ';')[0]
Show-Me 'GET /me after SignInAsync' @{ Cookie = $Cookie }

$signOut = Invoke-WebRequest "$BaseUrl/signout" -Method Post -Headers @{ Cookie = $Cookie }
Write-Host "`nSignOutAsync => Set-Cookie: $($signOut.Headers['Set-Cookie'][0])" -ForegroundColor Cyan

Show-Me 'GET /me with the OLD cookie, after SignOutAsync' @{ Cookie = $Cookie }
