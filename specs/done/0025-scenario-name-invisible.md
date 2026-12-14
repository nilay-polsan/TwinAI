# Spec 0025 — Senaryo adında görünmez biçim karakterleri (mini)

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0025-plan.md`
- Self-critique: done
- Source: B-24 (spec 0019, G-6 ve review round 1 bulgu 3; `specs/backlog.md`); onay: Nilay Cezik, 2026-12-14 (genel onay: PR aşamasına kadar)
- Supersedes: yok (spec 0019 AC-1..AC-9 aynen geçerli; 0019 yalnızca bu karakterleri kapsam dışı bırakmıştı)

## Intent
Senaryo adına sıfır genişlikli boşluk (U+200B), yön değiştirici (U+202E), satır ve paragraf ayırıcısı (U+2028/U+2029) gibi görünmez karakterler yazılabiliyor; liste ve karşılaştırmada ayırt edilemeyen ya da ters yazılan adlar (ad taklidi) doğuyor. Ad kuralı, spec 0019'un denetim karakterlerini reddettiği gibi bu karakterleri de reddetsin: kayıt anlaşılır bir ad hatasıyla geri çevrilsin, hiçbir şey saklanmasın.

## Changed behavior
- [x] CB-1 — Kırpmadan sonra adın içinde (ya da kırpılmayan bir uçta) Unicode "Cf" (biçim) kategorisinden bir karakter (örn. U+00AD, U+200B, U+200E/F, U+202A–202E, U+2060, U+2066–2069, U+061C, U+FEFF, etiket karakterleri U+E0000 aralığı) ya da U+2028/U+2029 bulunursa kayıt 400 ile ve ad alanına bağlı yeni `nameInvisibleCharacters` koduyla reddedilir; hiçbir şey saklanmaz, 500 olmaz.
- [x] CB-2 — Yeni kodun Türkçe metni "Senaryo adı görünmez biçim karakteri içeremez." olur ve ad alanının altında mevcut ad hataları gibi görünür.
- [x] CB-3 — Tek ad hatası, belirli sıra: boş → çok uzun → denetim karakteri/eşlenmemiş vekil (`nameInvalidCharacters`) → görünmez biçim karakteri (`nameInvisibleCharacters`). Hem denetim hem görünmez karakter içeren ad `nameInvalidCharacters` alır.
- [x] CB-4 — Tasarım kararı (öneri, kabul): U+200C (ZWNJ) ve U+200D (ZWJ) Cf olduğu hâlde **serbest kalır**; emoji dizileri (👨‍👩‍👧) ve Farsça/Hint yazıları bunlara bağlıdır (0019 R-4: emoji adları çalışır). Aralarında yalnız bu iki karakter geçen ad bugünkü gibi kaydedilir.

## Preserved behavior
- [x] PB-1 — Spec 0019 davranışı değişmez: denetim karakteri ve eşlenmemiş vekil `nameInvalidCharacters` ("Senaryo adı denetim karakteri içeremez."), baştaki/sondaki boşluk kırpılır, 100 karakter geçer, 101 `nameTooLong`, boş `nameRequired`, alınmış `nameTaken`; `ScenarioNameControlCharacterTests` ve `ScenarioNameApiTests` değişmeden yeşil.
- [x] PB-2 — Sıradan adlar (Türkçe/aksanlı harf, noktalama, geçerli vekil çifti/emoji, birleştirici işaretler, varyasyon seçicileri U+FE0F) aynen kaydedilir; daha önce saklanmış adlar (içinde görünmez karakter olanlar dahil) bugünkü gibi listelenir ve açılır; oturumsuz kayıt 401.

## Out of scope
- Mevcut kayıtların taranıp temizlenmesi (0019 R-6 gibi).
- Boş görünen ama Cf olmayan karakterler (U+3164 Hangul dolgu, U+2800 Braille boşluk, U+115F/U+1160, geniş boşluklar) ve görsel benzerler (kimlik taklidi) → B-41, B-42.
- ZWJ/ZWNJ ile yapılabilecek taklit (iki harf arasına serbest ZWJ) → B-43.
- Kullanıcı adı ve asistan sayı taraması (ayrı kurallar; B-36 asistan tarafıdır).

## Definition of Done
- [x] `scripts/check` green (CHECK GREEN (full, 8 steps, 254 s))
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Criterion ↔ evidence table complete for CB-* **and** PB-* (UI: before/after screenshots, agent-captured, judged at SHIP)
- [x] Spec moved to `specs/done/` (immutable there)

## Self-critique
- Yeni kod mu, mevcut kod mu? Mevcut `nameInvalidCharacters` metni "denetim karakteri" diyor ve 0019 testi onu sabitliyor; kodu genişletmek ya metni yanlış bırakır ya korunan testi değiştirirdi. Öneri: yeni kod (kabul).
- ZWJ/ZWNJ serbest bırakmak taklit boşluğu bırakır ama emoji adlarını kırmak 0019 R-4'ü bozardı; boşluk B-43'te izlenir.
- Etiket karakterleri (U+E0020…) bayrak emojilerinin (🏴󠁧󠁢󠁥󠁮󠁧󠁿) parçasıdır; ad bunlarla reddedilir. Bilinen kayıp, taklit riski (gizli metin) ağır bastığı için kabul.
