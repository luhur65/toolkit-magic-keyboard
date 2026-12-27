"""Membuat ulang data/words.txt, data/words-en.txt, dan data/pairs.txt.

Hanya perlu dijalankan kalau ingin memperbarui kosakata. Untuk build biasa tidak diperlukan.

    pip install wordfreq==3.1.1
    python tools/build_data.py ind.word.bigrams

ind.word.bigrams diunduh dari https://github.com/tesseract-ocr/langdata (folder ind).
"""
import collections
import math
import pathlib
import re
import sys

from wordfreq import iter_wordlist, zipf_frequency

DATA = pathlib.Path(__file__).resolve().parent.parent / "data"
WORDS_PER_LINE = 25
NEVER_SUGGEST_EN = set("""fucking fuck fucked fucker shit bitch bitches cunt dick cock pussy whore slut
nigger nigga porn sex sexy sexual nude naked rape boobs asshole""".split())


def read(name):
    lines = (DATA / name).read_text(encoding="utf-8").splitlines()
    return [line for line in lines if line and not line.startswith("#")]


def write(name, rows):
    """Tulis ulang isinya, komentar di atas file dipertahankan."""
    path = DATA / name
    header = [line for line in path.read_text(encoding="utf-8").splitlines() if line.startswith("#")]
    path.write_text("\n".join(header + rows) + "\n", encoding="utf-8", newline="\n")
    print(f"{name}: {len(rows)} baris")


def grouped(groups):
    return [f"{score} {' '.join(words[i:i + WORDS_PER_LINE])}"
            for score, words in groups for i in range(0, len(words), WORDS_PER_LINE)]


def indonesian_words(minimum=30):
    groups = collections.OrderedDict()
    for word in iter_wordlist("id"):
        if not re.fullmatch("[a-z]{2,22}", word) or re.search(r"(.)\1\1", word):
            continue
        score = round(zipf_frequency(word, "id") * 10)
        if score < minimum:
            break
        groups.setdefault(score, []).append(word)
    return groups


def english_words(known, minimum=3.6):
    """Skornya diturunkan, supaya kata Indonesia selalu didahulukan."""
    groups = {}
    for word in iter_wordlist("en"):
        zipf = zipf_frequency(word, "en")
        if zipf < minimum:
            break
        if re.fullmatch("[a-z]{3,20}", word) and word not in known and word not in NEVER_SUGGEST_EN:
            groups.setdefault(min(31, round(zipf * 10) - 20), []).append(word)
    return sorted(groups.items(), reverse=True)


def word_pairs(path, frequency, hidden, limit=80000, minimum_lift=2):
    """Daftar sumbernya hanya berurutan tanpa jumlah, jadi peluangnya diperkirakan dari peringkat (hukum Zipf)."""
    def probability(word):
        return 10 ** (frequency[word] / 10 - 9)

    ranked = []
    with open(path, encoding="utf-8", errors="ignore") as source:
        for rank, line in enumerate(source, 1):
            parts = line.lower().split()
            if len(parts) == 2 and all(len(p) > 1 and p in frequency for p in parts):
                ranked.append((rank, parts[0], parts[1]))

    joint = collections.defaultdict(float)
    for rank, first, second in ranked:
        joint[first, second] += 0.03 / (rank + 50) ** 0.9

    following = collections.defaultdict(dict)
    for _, first, second in ranked[:limit]:
        if joint[first, second] / probability(first) / probability(second) >= minimum_lift:
            following[first][second] = joint[first, second]

    rows = []
    for first in sorted(following, key=lambda w: -probability(w)):
        if first in hidden:
            continue
        row, last = [first], None
        for second, p in sorted(following[first].items(), key=lambda item: (-item[1], item[0])):
            if second in hidden:
                continue
            score = round(10 * math.log10(min(0.9, p / probability(first))) + 90)
            if score != last:
                row.append(str(score))
                last = score
            row.append(second)
        if len(row) > 1:
            rows.append(" ".join(row))
    return rows


def main():
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    words = indonesian_words()
    frequency = {word: score for score, group in words.items() for word in group}
    known = set(frequency) | {term.lower() for term in read("terms.txt")}
    write("words.txt", grouped(words.items()))
    write("words-en.txt", grouped(english_words(known)))
    write("pairs.txt", word_pairs(sys.argv[1], frequency, set(read("hidden.txt"))))


if __name__ == "__main__":
    main()
