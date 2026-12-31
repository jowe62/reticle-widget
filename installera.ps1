$ErrorActionPreference = 'Stop'
$dev = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock' -Name AllowDevelopmentWithoutDevLicense -ErrorAction SilentlyContinue
if ($dev.AllowDevelopmentWithoutDevLicense -ne 1) {
    throw 'Utvecklarlaget ar av. Sla pa det i Windows installningar (sok efter "utvecklar") och kor installera.cmd igen.'
}
$target = "$env:LOCALAPPDATA\ReticleWidget"
Get-Process ReticleWidget -ErrorAction SilentlyContinue | Stop-Process
robocopy "$PSScriptRoot\app" $target /MIR /NJH /NJS /NDL /NFL | Out-Null
if ($LASTEXITCODE -ge 8) { throw "Kopieringen till $target misslyckades" }
$deps = (Get-ChildItem "$PSScriptRoot\beroenden" -File).FullName
Add-AppxPackage -Register "$target\AppxManifest.xml" -DependencyPath $deps
Write-Host 'Klart. Tryck Win+G och oppna Reticle i widgetmenyn.'
