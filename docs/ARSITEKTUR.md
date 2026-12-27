# Struktur kode

```
src/
  Program.cs          titik masuk, memastikan hanya satu program yang berjalan
  AppInfo.cs          versi dan lokasi file pengguna
  Suggest/            menebak kata; tidak bergantung pada Windows
    Suggester           mencari dan mengurutkan saran
    WordList            data kata yang ditanam di exe
    TypoIndex           mencari kata mirip dengan cara SymSpell
    EditDistance        jarak Damerau-Levenshtein dan penilaian salah ketik
    LearningStore       hasil belajar dari kebiasaan pengguna
    PersonalDictionary  kamus pribadi
    TextBuffer          tiruan teks di sekitar kursor
  Input/              tombol
    Key, KeyLayout      susunan tombol
    HoldLayer           mode tahan + huruf
    KeyCheck            cek tombol rusak
    KeyEvents           mengirim ketikan
    LowLevelHook        penangkap tombol dan klik
    HotKeys             pendaftaran tombol ke Windows (cadangan)
  Focus/              mencari kolom teks dan posisi kursornya, di thread terpisah
  Settings/           baca dan simpan pengaturan
  UI/                 kotak keyboard (KeyboardForm, dibagi per tugas) dan jendela saran
  Native/             deklarasi fungsi Windows
data/                 kosakata, ditanam ke exe saat build
tests/                TestRunner (logika) dan smoke.ps1 (buka program di GitHub Actions)
tools/                pembuat data, penentu compiler, tanda tangan
```

## Alur satu ketikan

1. `LowLevelHook` menerima tombol, `KeyboardForm.Keys` memutuskan: tombol pengganti, tahan + huruf, atau ketikan biasa.
2. Ketikan biasa dicatat di `TextBuffer`.
3. `Suggester.Find` menebak dari kata, huruf yang rusak, dan dua kata sebelumnya.
4. `CaretReader` mencari posisi kursor teks, lalu `SuggestForm` ditampilkan di sana.
5. Saat saran diterima, `TextBuffer.ReplaceWord` menghitung langkahnya dan `KeyEvents` mengirimkannya.

## Algoritma saran

Ada tiga mesin, dijalankan berurutan. Yang berikutnya hanya jalan kalau yang sebelumnya kosong:

1. **Huruf rusak** (`Suggester.Find`). Mencari kata yang menjadi seperti yang diketik kalau huruf rusaknya dibuang (*subsequence matching*). Urutannya memakai model n-gram: frekuensi kata, kata sebelumnya, lalu kebiasaan pengguna.
2. **Salah ketik biasa** (`Suggester.Correct`). Hanya kalau mesin pertama kosong dan katanya tidak dikenal. `TypoIndex` mencari kandidat dengan cara SymSpell, `EditDistance` memastikan jaraknya satu, lalu skor kata dikurangi menurut jenis kesalahannya: tertukar dan dobel paling lazim, tombol yang berjauhan paling jarang.

3. **Kata berikutnya** (`Suggester.Next`). Sesudah spasi, mencari kata yang paling mungkin menyusul dengan model n-gram yang sama: pasangan kata bawaan, lalu kebiasaan pengguna. Kata yang tidak ada di data bawaan baru ditawarkan sesudah dipakai tiga kali.

Hasil mesin kedua dan ketiga tidak pernah memakai Tab. Kata yang tidak dikenal bisa saja nama orang, dan Tab sesudah spasi biasanya untuk pindah kolom.

## Aturan yang perlu dijaga

- **Hanya C# 5.** Compiler bawaan Windows tidak mengenal `$"..."`, `?.`, atau `=>` pada anggota class.
- **Penangkap tombol harus cepat.** Windows melepas penangkap yang terlambat menjawab, tanpa pemberitahuan. Pekerjaan berat ditunda dengan `Post(...)`. `ReviveHooks` memasangnya kembali kalau tetap terjadi.
- **Klik di kotak ditelan di `OnMouseHook`.** Kalau dibiarkan sampai ke Windows, fokus berpindah dan huruf tidak sampai ke aplikasi.
- **Ketikan sendiri diberi tanda `Native.OWN`** supaya tidak ditangkap ulang.
- **Urutan metode di `UiAutomation.cs` harus sama persis** dengan `uiautomationclient.h`.
- **Log tidak boleh berisi ketikan.**

## Menambah kata

- Istilah teknis: tambahkan ke `data/terms.txt`.
- Kosakata umum: `tools/build_data.py`.
- Tambahkan kasusnya ke `tests/TestRunner.cs`, misalnya `"kill skill"`.
