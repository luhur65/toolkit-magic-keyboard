# Keyboard Melayang

On-screen keyboard untuk Windows, dibuat untuk keyboard fisik yang sebagian tombolnya rusak. Tidak pernah mengambil fokus, jadi kursor tetap di aplikasi yang sedang dipakai.

## Fitur

- **Tombol pengganti**: tombol rusak dipindah ke tombol lain, misalnya F8 = S dan F9 = D. Shift dan Ctrl tetap berlaku.
- **Saran kata**: "aya" → **saya**, "sumber aya" → **daya**, "kill" → **skill**, "asset 3" → **asset 3D**. Muncul di dekat teks.
- **Koreksi salah ketik**: "sayq" → **saya**, "tidka" → **tidak**. Ditawarkan setelah spasi, lewat Ctrl+1.
- **Tebak kata berikutnya**: "terima" + spasi → **kasih**. Makin sering dipakai, makin mengikuti kebiasaan Anda.
- **Tahan + huruf**: tahan Alt kanan (atau CapsLock) lalu tekan tombol sehat di dekat tombol yang rusak. Untuk yang tombol rusaknya banyak.
- **Cek tombol**: tekan semua tombol dua kali, yang tidak merespons langsung ditandai.
- **Kamus pribadi**: nama, istilah, dan singkatan seperti `tks = terima kasih`.
- **Kotak keyboard** di sudut layar, muncul saat kolom teks diklik.

## Membuat programnya

Tidak perlu memasang apa pun. Compiler-nya sudah ada di Windows 10 dan 11.

1. Klik dua kali `build.cmd`. Tes otomatis dijalankan dulu; kalau semuanya lolos, `dist\KeyboardMelayang.exe` dibuat dan ditandatangani.
2. Tentang tanda tangan digitalnya, lihat [docs/TANDA-TANGAN.md](docs/TANDA-TANGAN.md).

`KeyboardMelayang.exe` bisa dipindah ke mana saja; tidak butuh file lain.

## Tombol

| Tombol | Fungsi |
|---|---|
| Pengganti (bawaan F8, F9, F10, ...) | Mengetik huruf yang rusak |
| Tab | Terima saran berwarna kuning. Di terminal hanya untuk perintah yang jelas |
| Ctrl+1, Ctrl+2, ... | Pilih saran tertentu |
| Ctrl+0 | Tampilkan kemungkinan lain, sampai 9 kata |
| Esc | Tutup saran |
| Ctrl+Alt+K | Tampilkan atau sembunyikan kotak |

## Privasi

Program ini membaca ketikan supaya bisa menebak kata, jadi inilah batasnya:

- Tidak ada yang dikirim ke internet. Satu-satunya pengecualian adalah tombol **KBBI**, yang membuka satu kata di browser saat diklik.
- Teks di sekitar kursor hanya ada di memori, paling banyak 200 huruf.
- Yang disimpan hanya hitungan kata yang sudah dikenal program, bersama paling banyak dua kata sebelumnya. Selama **Tebak** aktif, semua kata yang dikenal dihitung; kalau mati, hanya yang berhubungan dengan huruf rusak. Bisa dimatikan (**Belajar**) atau dihapus (**Hapus data**) di menu **Atur**.
- Kolom password yang dikenali Windows dilewati. Tidak semua aplikasi melaporkannya, jadi matikan **Saran** saat mengetik password penting.

File milik pengguna, semuanya di `%APPDATA%`:

| File | Isi |
|---|---|
| `KeyboardMelayang.txt` | Pengaturan |
| `KeyboardMelayang-kamus.txt` | Kamus pribadi |
| `KeyboardMelayang-belajar.txt` | Hasil belajar |
| `KeyboardMelayang-log.txt` | Catatan teknis untuk mencari masalah, tanpa isi ketikan |

## Batasan

- Aplikasi yang berjalan sebagai Administrator tidak menerima ketikan dari program ini, kecuali program ini juga dijalankan sebagai Administrator.
- Belum aktif di layar login Windows.
- Tombol yang mati total tidak bisa dideteksi saat ditekan, karena tidak mengirim sinyal.

## Dokumentasi

- [Struktur kode](docs/ARSITEKTUR.md)
- [Tanda tangan digital](docs/TANDA-TANGAN.md)
- [Merilis program](docs/RILIS.md)
- [Sumber data pihak ketiga](THIRD-PARTY.md)
- [Riwayat perubahan](CHANGELOG.md)

## Lisensi

Lisensi untuk kode program belum ditentukan. Data kata memakai lisensi masing-masing, lihat [THIRD-PARTY.md](THIRD-PARTY.md).
