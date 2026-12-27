# Uji nyata di Windows: buka programnya, pastikan tetap hidup dan penangkap tombol serta kliknya terpasang.
# Hanya untuk GitHub Actions, karena menimpa file pengaturan.
$ErrorActionPreference = 'Stop'
$exe = Join-Path $PSScriptRoot '..\dist\KeyboardMelayang.exe'
$log = Join-Path $env:APPDATA 'KeyboardMelayang-log.txt'
if (Get-Process KeyboardMelayang -ErrorAction SilentlyContinue) { Write-Host 'Tutup Keyboard Melayang dulu.'; exit 1 }
if (-not $env:CI) { Write-Host 'Skrip ini ditujukan untuk GitHub Actions. Di komputer sendiri cukup buka programnya.'; exit 1 }

Set-Content (Join-Path $env:APPDATA 'KeyboardMelayang.txt') "mark`ts`t119`r`nmark`td`t120"
$process = Start-Process $exe -PassThru
Start-Sleep -Seconds 8
$alive = -not $process.HasExited
if ($alive) { Stop-Process -Id $process.Id }
$text = if (Test-Path $log) { Get-Content $log -Raw } else { '' }
Write-Host $text
if (-not $alive) { Write-Host 'GAGAL: program berhenti sendiri.'; exit 1 }
foreach ($expected in 'penangkap klik=True', 'penangkap tombol=True', 'F8=s', 'F9=d') {
    if (-not $text.Contains($expected)) { Write-Host "GAGAL: '$expected' tidak ada di log."; exit 1 }
}
Write-Host 'Lolos.'
exit 0
