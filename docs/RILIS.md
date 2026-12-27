# Merilis program

Pengguna hanya perlu `KeyboardMelayang.exe`. Kode sumbernya tidak perlu mereka unduh.

## Dua repo: kode private, unduhan publik

Rilis di repo private hanya bisa diunduh oleh kolaborator. Supaya orang lain bisa mengunduh tanpa melihat kodenya, pakai dua repo:

| Repo | Sifat | Isi |
|---|---|---|
| Repo ini | Private | Kode sumber |
| Repo unduhan, misalnya `keyboard-melayang` | Publik | README, THIRD-PARTY.md, dan halaman Releases |

## Langkah setiap rilis

1. Naikkan versi di `src/AppInfo.cs` dan catat perubahannya di `CHANGELOG.md`.
2. Jalankan `build.cmd`, `test.cmd`, lalu `sign.cmd`. Catat SHA256 yang ditampilkan.
3. Di repo unduhan, buka **Releases** → **Draft a new release**, dan buat tag seperti `v14.2.0`.
4. Lampirkan `dist\KeyboardMelayang.exe`, `THIRD-PARTY.md`, dan `licenses\Apache-2.0.txt`. Dua file terakhir wajib karena data katanya memakai lisensi pihak ketiga.
5. Tulis SHA256-nya di catatan rilis, lalu **Publish release**.

Tautan yang selalu menuju versi terbaru:

```
https://github.com/NAMA-AKUN/keyboard-melayang/releases/latest/download/KeyboardMelayang.exe
```

Tautan itu juga bisa dipasang di situs sendiri sebagai tombol unduh.

## Batasannya

Program .NET bisa dibongkar kembali menjadi kode yang cukup terbaca. Repo private mencegah kodenya disalin dengan mudah, tetapi tidak membuatnya rahasia. Jangan pernah menaruh kata sandi atau kunci API di dalam program.
