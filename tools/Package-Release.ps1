param(
    [Parameter(Mandatory)]
    [ValidatePattern('^v[0-9]+\.[0-9]+\.[0-9]+$')]
    [string]$Tag
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = Split-Path -Parent $PSScriptRoot
Push-Location -LiteralPath $root
try {
    $version = $Tag.Substring(1)
    $notes = "docs/releases/$Tag.md"
    if (!(Test-Path -LiteralPath $notes -PathType Leaf)) { throw 'Release notes are missing.' }
    $code = Get-Content -Raw -Encoding UTF8 -LiteralPath 'Source/Core.cs'
    $feed = Get-Content -Raw -Encoding UTF8 -LiteralPath 'Source/Updates.cs'
    $setup = Get-Content -Raw -Encoding UTF8 -LiteralPath 'Source/Packaging/Setup.cs'
    [xml]$manifest = Get-Content -Raw -LiteralPath 'Source/app.manifest'
    if (!$code.Contains('AssemblyVersion("' + $version + '.0")') -or
        !$feed.Contains('Current=Version.Parse("' + $version + '")') -or
        !$setup.Contains('title="Veylisk ' + $version + '"') -or
        $manifest.assembly.assemblyIdentity.version -ne "$version.0") {
        throw 'Release tag and source versions differ.'
    }
    & .\Source\Package.cmd
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
    $check = Start-Process -FilePath (Join-Path $root 'LiquidIsland-Setup.exe') -ArgumentList '--verify' -PassThru -WindowStyle Hidden
    if (!$check.WaitForExit(30000) -or $check.ExitCode -ne 0) { throw 'Installer verification failed.' }
    $folder = "Veylisk-$version-win-x64"
    $stage = Join-Path $root ('dist/staging-' + [guid]::NewGuid().ToString('N'))
    $payload = Join-Path $stage $folder
    $null = New-Item -ItemType Directory -Path $payload -Force
    $zip = Join-Path $root "dist/$folder.zip"
    if (Test-Path -LiteralPath $zip) { throw 'This version has already been packaged in dist.' }
    $files = @('LiquidIsland.exe', 'LiquidIsland-Setup.exe','Source/WebView2/LICENSE.txt',
               'Source/WebView2/NOTICE.txt','docs/PRIVACY.md','docs/NOTICES.md', $notes)
    foreach ($name in $files) {
        $target = Join-Path $payload $name
        $null = New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force
        Copy-Item -LiteralPath $name -Destination $target
    }
    Copy-Item -LiteralPath $notes -Destination (Join-Path $payload 'START-HERE.md')
    Compress-Archive -LiteralPath $payload -DestinationPath $zip -CompressionLevel Optimal
    $sum = (Get-FileHash -Algorithm SHA256 -LiteralPath $zip).Hash.ToLowerInvariant()
    "$sum  $folder.zip" | Set-Content -Encoding ascii -LiteralPath "$zip.sha256"
    Write-Output "Verified $folder.zip"
} finally {
    Pop-Location
}
