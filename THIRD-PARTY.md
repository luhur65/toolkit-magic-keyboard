# Sumber data pihak ketiga

Kode Keyboard Melayang ditulis untuk project ini. Data katanya diolah dari sumber berikut, dan ikut tertanam di `KeyboardMelayang.exe`.

## Kosakata: `data/words.txt` dan `data/words-en.txt`

- Sumber: **wordfreq 3.1.1** oleh Robyn Speer, <https://github.com/rspeer/wordfreq>
- Lisensi data: **Creative Commons Attribution-ShareAlike 4.0**, <https://creativecommons.org/licenses/by-sa/4.0/>
- Perubahan: hanya kata berhuruf a-z yang diambil, frekuensi dibulatkan, dan skor kata Inggris diturunkan.
- Kedua file ini, sebagai turunannya, juga berlisensi **CC BY-SA 4.0**. Kalau dibagikan atau diubah, cantumkan sumbernya dan pakai lisensi yang sama.
- Sitasi: Robyn Speer. (2022). rspeer/wordfreq: v3.0 (v3.0.2). Zenodo. <https://doi.org/10.5281/zenodo.7199437>

wordfreq sendiri disusun dari data berikut:

- Google Books Ngrams, <http://books.google.com/ngrams>
- The Leeds Internet Corpus, University of Leeds Centre for Translation Studies, <http://corpus.leeds.ac.uk/list.html>
- Wikipedia, <http://www.wikipedia.org>
- ParaCrawl, <https://paracrawl.eu>
- OPUS OpenSubtitles 2018, <http://opus.nlpl.eu/OpenSubtitles.php>, dari <http://www.opensubtitles.org/>
- SUBTLEX oleh Marc Brysbaert dkk., data yang tersedia bebas, <http://crr.ugent.be/programs-data/subtitle-frequencies>
- Statistik kata dari Twitter

## Pasangan kata: `data/pairs.txt`

- Sumber: `ind.word.bigrams` dari **Tesseract langdata**, <https://github.com/tesseract-ocr/langdata>
- Lisensi: **Apache License 2.0**, teks lengkapnya di [`licenses/Apache-2.0.txt`](licenses/Apache-2.0.txt)
- Perubahan: disaring ke kata yang ada di `words.txt`, lalu peringkatnya diubah menjadi perkiraan peluang. Peluang itu dihitung memakai frekuensi dari wordfreq, jadi perlakukan file ini juga sebagai CC BY-SA 4.0.

## Disusun untuk project ini

- `data/terms.txt`: istilah komputer dan singkatan
- `data/command-pairs.txt`: kata yang wajar sesudah sebuah perintah terminal
- `data/dimension-words.txt`: kata yang wajar di dekat "3D"
- `data/hidden.txt`: kata yang tidak ditawarkan sebagai saran

## Tidak dipakai

Isi KBBI tidak disalin ke project ini. Tombol **KBBI** hanya membuka halaman kata di situs resminya, <https://kbbi.kemendikdasmen.go.id>.

## Ide algoritma (tanpa menyalin kode)

- **SymSpell** (Wolf Garbe, https://github.com/wolfgarbe/SymSpell): cara mencari kata mirip dengan menghapus huruf di kedua sisi. `TypoIndex.cs` ditulis sendiri dari ide itu.
- **Jarak Damerau-Levenshtein** (Frederick J. Damerau dan Vladimir Levenshtein): `EditDistance.cs` ditulis sendiri.
