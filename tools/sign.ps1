<#
Menandatangani KeyboardMelayang.exe secara digital. Dijalankan otomatis oleh build.cmd.

  build.cmd                      memakai sertifikat buatan sendiri (dibuat otomatis saat pertama kali)
  build.cmd -Thumbprint ABC123   memakai sertifikat lain yang sudah terpasang, misalnya yang dibeli dari CA

Kunci privatnya dibuat dan disimpan di penyimpanan sertifikat Windows milik Anda, tidak bisa diekspor,
dan tidak pernah masuk ke folder project ini.
#>
param(
    [string]$File = (Join-Path $PSScriptRoot '..\dist\KeyboardMelayang.exe'),
    [string]$Publisher = 'Keyboard Melayang',
    [string]$Thumbprint,
    [string]$TimestampServer = 'http://timestamp.digicert.com'
)
$ErrorActionPreference = 'Stop'

if (-not (Test-Path $File)) { Write-Host "File tidak ditemukan: $File. Jalankan build.cmd dulu."; exit 1 }

$certificates = Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert | Where-Object { $_.HasPrivateKey -and $_.NotAfter -gt (Get-Date) }
if ($Thumbprint) {
    $certificate = $certificates | Where-Object { $_.Thumbprint -eq $Thumbprint } | Select-Object -First 1
    if (-not $certificate) { Write-Host "Sertifikat $Thumbprint tidak ditemukan atau sudah kedaluwarsa."; exit 1 }
}
else {
    $certificate = $certificates | Where-Object { $_.Subject -eq "CN=$Publisher" } | Sort-Object NotAfter -Descending | Select-Object -First 1
    if (-not $certificate) {
        Write-Host "Membuat sertifikat buatan sendiri untuk '$Publisher' (berlaku 3 tahun) ..."
        $certificate = New-SelfSignedCertificate -Type CodeSigningCert -Subject "CN=$Publisher" -CertStoreLocation Cert:\CurrentUser\My `
            -KeyAlgorithm RSA -KeyLength 3072 -HashAlgorithm SHA256 -KeyExportPolicy NonExportable -NotAfter (Get-Date).AddYears(3)
    }
}

# Cap waktu membuat tanda tangan tetap sah sesudah sertifikatnya kedaluwarsa.
try { $null = Set-AuthenticodeSignature -FilePath $File -Certificate $certificate -HashAlgorithm SHA256 -TimestampServer $TimestampServer }
catch { Write-Host 'Server cap waktu tidak bisa dihubungi. Menandatangani tanpa cap waktu.' }
$signature = Get-AuthenticodeSignature $File
if (-not $signature.SignerCertificate) {
    $null = Set-AuthenticodeSignature -FilePath $File -Certificate $certificate -HashAlgorithm SHA256
    $signature = Get-AuthenticodeSignature $File
}
if (-not $signature.SignerCertificate -or $signature.SignerCertificate.Thumbprint -ne $certificate.Thumbprint -or $signature.Status -eq 'HashMismatch') {
    Write-Host "Gagal menandatangani: $($signature.StatusMessage)"; exit 1
}

Write-Host ''
Write-Host "Ditandatangani oleh : $($certificate.Subject)"
Write-Host "Sidik jari          : $($certificate.Thumbprint)"
Write-Host "Cap waktu           : $(if ($signature.TimeStamperCertificate) { 'ada' } else { 'tidak ada' })"
Write-Host "SHA256 file         : $((Get-FileHash $File -Algorithm SHA256).Hash)"
if ($signature.Status -ne 'Valid') {
    Write-Host ''
    Write-Host 'Catatan: Windows belum mempercayai sertifikat buatan sendiri, jadi SmartScreen masih bisa memberi peringatan.'
    Write-Host 'Lihat docs\TANDA-TANGAN.md untuk pilihan yang dipercaya Windows.'
}
exit 0
