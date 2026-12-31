$ErrorActionPreference = 'Stop'
$dev = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock' -Name AllowDevelopmentWithoutDevLicense -ErrorAction SilentlyContinue
if ($dev.AllowDevelopmentWithoutDevLicense -ne 1) {
    throw 'Utvecklarlaget ar av. Sla pa det i Windows installningar (sok efter "utvecklar") och kor installera.cmd igen.'
}
$target = "$env:LOCALAPPDATA\ReticleWidget"
Get-Process ReticleWidget -ErrorAction SilentlyContinue | Stop-Process
robocopy "$PSScriptRoot\app" $target /MIR /NJH /NJS /NDL /NFL | Out-Null
if ($LASTEXITCODE -ge 8) { throw "Kopieringen till $target misslyckades" }

Add-Type -AssemblyName System.IO.Compression.FileSystem
foreach ($file in Get-ChildItem "$PSScriptRoot\beroenden\*.appx") {
    $zip = [IO.Compression.ZipFile]::OpenRead($file.FullName)
    $reader = New-Object IO.StreamReader($zip.GetEntry('AppxManifest.xml').Open())
    $id = ([xml]$reader.ReadToEnd()).Package.Identity
    $zip.Dispose()
    $installed = Get-AppxPackage $id.Name | Where-Object { $_.Architecture -eq $id.ProcessorArchitecture -and [version]$_.Version -ge [version]$id.Version }
    if (-not $installed) { Add-AppxPackage $file.FullName }
}

Add-AppxPackage -Register "$target\AppxManifest.xml"
Write-Host 'Klart. Tryck Win+G och oppna Reticle i widgetmenyn.'
