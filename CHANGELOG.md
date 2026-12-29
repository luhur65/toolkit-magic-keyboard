# Riwayat perubahan

## 14.6.1 - 2026-12-30

### Diperbaiki
- Saran kata tidak terlihat di Pencarian Windows dan menu Start. Windows menaruh panel itu di atas semua program biasa, jadi sarannya sekarang tampil di samping atau di atas panel.

## 14.6.0 - 2026-12-28

### Ditambahkan
- Tebak kata berikutnya: "terima" lalu spasi menawarkan "kasih". Hanya muncul kalau cukup yakin, diterima dengan Ctrl+1 sampai Ctrl+3, dan bisa dimatikan lewat tombol Tebak di menu Atur.

### Diubah
- Selama Tebak aktif, Belajar mencatat hitungan semua kata yang dikenal, bukan hanya yang mengandung huruf rusak. Tetap hanya di komputer sendiri.
- `sign.cmd` digabung ke `build.cmd`: `.exe` langsung ditandatangani sesudah dibuat.

## 14.5.0 - 2026-12-27

### Ditambahkan
- Koreksi salah ketik biasa: "sayq" menjadi "saya", "tidka" menjadi "tidak". Muncul setelah spasi, diterima dengan Ctrl+1, dan bisa dimatikan lewat tombol Koreksi di menu Atur.
- Dengan itu, saran kata juga berfungsi untuk keyboard yang semua tombolnya normal.

## 14.4.0 - 2026-12-27

### Ditambahkan
- Ctrl+0 menampilkan sampai 9 kemungkinan. Berguna kalau huruf rusaknya muncul dua kali, seperti "sys", "sis", atau "CSS".
- Satu huruf yang diikuti spasi ("y ") langsung ditawari kemungkinannya.
- Kata pendek yang pernah dipilih langsung muncul berikutnya.
- Istilah sys, syslog, stdin, dan sejenisnya, serta konteks "import" di Python.

## 14.3.0 - 2026-12-27

### Ditambahkan
- Terminal dikenali (VS Code, Windows Terminal, cmd, PowerShell, Git Bash). Di awal baris, "c" menjadi "cd", "l" menjadi "ls", dan "uo" menjadi "sudo".

### Diperbaiki
- Saran di terminal VS Code muncul di luar layar, karena VS Code menaruh kolom ketiknya di sana.

### Diubah
- `test.cmd` digabung ke `build.cmd`: tes dijalankan dulu, dan `.exe` hanya dibuat kalau semuanya lolos.
- Di terminal, Tab hanya menerima perintah yang jelas. Saran lain lewat Ctrl+1, supaya Tab tetap bisa melengkapi nama file.

## 14.2.0 - 2026-12-27

### Ditambahkan
- Konteks perintah terminal: "git a" menjadi "git add", "docker compose own" menjadi "docker compose down".

### Diperbaiki
- GitHub Actions berjalan di cabang `master`.

## 14.1.0 - 2026-12-27

### Ditambahkan
- Angka 3 dan 2 ditawari menjadi 3D dan 2D kalau konteksnya cocok: "asset 3", "3 design".
- Istilah game, desain, dan istilah berangka seperti Godot, MP3, dan SHA256.

## 14.0.0 - 2026-12-27

Kode dipecah dari satu file `.cmd` menjadi struktur project. Pengaturan, kamus pribadi, dan hasil belajar yang lama tetap terpakai.

### Diperbaiki
- Saran kata bisa berhenti tanpa tanda setelah Windows melepas penangkap tombol. Sekarang dipasang ulang otomatis.
- Saran kata tetap mati setelah login, kalau halamannya pindah ke kolom lain tanpa diklik.
- Saran bisa muncul jauh dari teks kalau browser terlambat memberi posisi kursor.

### Ditambahkan
- Sekitar 7.300 kata Inggris yang umum.
- Tes otomatis, build di GitHub Actions, dan skrip tanda tangan digital.

## 13
- Tombol KBBI, dan penawaran untuk menyimpan kata baru.

## 12
- Mode tahan + huruf memakai Alt kanan secara bawaan.

## 11
- Tebakan memakai konteks kalimat, cek tombol rusak, mode tahan + huruf, dan imbuhan.

## 10
- Belajar dari saran yang dipilih.

## 1-9
- Kotak keyboard tanpa mengambil fokus, tombol pengganti, saran kata, kamus pribadi, dan istilah komputer.
