# Builds the signed Android release APK (publish\Tradewatch-<version>.apk).
# Run from PowerShell in this folder:  .\build-android.ps1
#
# Signed with the same permanent key as CLN (one key can sign several apps, each with its
# own package id). The key's location and password are read from the secrets file at build
# time and handed to MSBuild as environment variables, so they never end up in this repo.
# Every future update of Tradewatch for Android must be signed with this same key.

$ErrorActionPreference = 'Stop'

$secretsFile = 'C:\Users\DELL\secrets\cln.txt'
foreach ($name in 'CLN_ANDROID_KEYSTORE_PATH', 'CLN_ANDROID_KEYSTORE_ALIAS', 'CLN_ANDROID_KEYSTORE_PASSWORD') {
    $line = Get-Content $secretsFile | Where-Object { $_ -match "^$name\s*=" } | Select-Object -First 1
    if (-not $line) { throw "$name not found in $secretsFile" }
    Set-Item "env:$name" ($line -replace "^$name\s*=\s*", '').Trim()
}
if (-not (Test-Path $env:CLN_ANDROID_KEYSTORE_PATH)) { throw "Keystore not found: $env:CLN_ANDROID_KEYSTORE_PATH" }

$project = "$PSScriptRoot\Tradewatch.Mobile\Tradewatch.Mobile.csproj"
$version = ([xml](Get-Content $project)).Project.PropertyGroup.ApplicationDisplayVersion | Where-Object { $_ } | Select-Object -First 1

# "env:NAME" makes MSBuild read the password from the environment instead of the command line.
dotnet publish $project -c Release -f net10.0-android `
    -p:AndroidKeyStore=true `
    -p:AndroidSigningKeyStore="$env:CLN_ANDROID_KEYSTORE_PATH" `
    -p:AndroidSigningKeyAlias="$env:CLN_ANDROID_KEYSTORE_ALIAS" `
    -p:AndroidSigningStorePass=env:CLN_ANDROID_KEYSTORE_PASSWORD `
    -p:AndroidSigningKeyPass=env:CLN_ANDROID_KEYSTORE_PASSWORD
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }

$built = Get-ChildItem "$PSScriptRoot\Tradewatch.Mobile\bin\Release\net10.0-android\publish\*-Signed.apk" | Select-Object -First 1
New-Item -ItemType Directory -Force "$PSScriptRoot\publish" | Out-Null
$out = "$PSScriptRoot\publish\Tradewatch-$version.apk"
Copy-Item $built.FullName $out -Force
$sha = (Get-FileHash $out -Algorithm SHA256).Hash.ToLower()
Write-Host "Built: $out"
Write-Host "Size:  $([math]::Round((Get-Item $out).Length / 1MB, 1)) MB"
Write-Host "SHA256: $sha"
