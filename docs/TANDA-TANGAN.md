# Tanda tangan digital

Tanda tangan digital membuktikan dua hal: siapa penerbit `KeyboardMelayang.exe`, dan bahwa isinya tidak berubah sejak ditandatangani.

## Cara menandatangani

1. Jalankan `build.cmd`.
2. Jalankan `sign.cmd`.

Saat pertama kali, skrip membuat sertifikat buatan sendiri di penyimpanan sertifikat Windows Anda. Kunci privatnya tidak bisa diekspor dan tidak masuk ke folder project, jadi tidak mungkin ikut terunggah ke GitHub.

Setiap build menghasilkan file baru, jadi tanda tangani ulang sesudah `build.cmd`.

Hasilnya bisa dilihat dengan klik kanan `KeyboardMelayang.exe` → **Properties** → **Digital Signatures**.

## Yang perlu dipahami

**Sertifikat buatan sendiri tidak menghilangkan peringatan SmartScreen di komputer orang lain.** Windows hanya mempercayai penerbit yang identitasnya sudah diperiksa pihak berwenang (CA). Gunanya sebatas memastikan file tidak diubah, selama penerima tahu sidik jari sertifikat Anda.

Jangan meminta pengguna memasang sertifikat ini ke "Trusted Root". Itu melemahkan keamanan komputer mereka.

## Pilihan yang dipercaya Windows

| Pilihan | Cocok untuk |
|---|---|
| Program tanda tangan gratis untuk open source, misalnya SignPath Foundation | Project publik dengan lisensi open source |
| Layanan tanda tangan Microsoft (Azure) | Berlangganan, ketersediaannya tergantung negara |
| Sertifikat code signing dari CA | Project komersial |

Periksa syarat dan harganya langsung di situs masing-masing. Reputasi SmartScreen juga perlu waktu, walau sertifikatnya sudah dipercaya.

Kalau sertifikatnya sudah terpasang di Windows:

```
sign.cmd -Thumbprint SIDIK_JARI_SERTIFIKAT
```

## Aturan keamanan

- Jangan pernah menyimpan `.pfx`, `.p12`, atau kata sandi sertifikat di repo. `.gitignore` sudah menolaknya.
- Cantumkan SHA256 file di halaman rilis, supaya unduhan bisa dicocokkan.
