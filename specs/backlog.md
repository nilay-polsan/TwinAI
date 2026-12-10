# Backlog — deferred findings

Findings a human triaged as **defer**: real, but fixed later by decision (`workflows/feature-development.md`,
step 7). Nothing lands here without that decision; noise is rejected in the triage record, not parked here.

- A criterion moved out at the ship gate (R-08, `→ moved to B-<n>`) lands here too, by the
  human's ship decision; the entry names the spec and criterion.
- One entry per finding, newest last. Delete the entry in the commit of the work that closes it.
- An entry that grows into new behavior becomes a spec (`specs/active/`), not a fix.

<!-- Format (labels stay English):
- **B-<n>** — <finding, one line> — Source: spec <NNNN>, review round <n> (<file:line>) — Severity: <…>
  — Recommendation: <the reviewer's action> — Deferred by: <name>, <YYYY-MM-DD>, <why>
  A decision deferred at bootstrap (its REPORT) uses Source: bootstrap <YYYY-MM-DD>.
-->

- **B-1** — Gönderilebilecek veri kararlaştırıldı (ADR 0003: yalnızca `Synthetic`, port arkasında); kalan: sağlayıcı ürünü, fiyat ve veri konumu POLSAN'dan öğrenilecek, `Real` veri gönderimi ayrı ADR; asistan portu, sahte istemci (spec 0009) ve arayüz (spec 0010) var, kalan: gerçek sağlayıcı — Source: bootstrap 2026-11-26, ADR 0003 2026-12-08, spec 0009 2026-12-09 — Severity: decision
  — Recommendation: AI asistan spec'inden önce sağlayıcıyı ve gönderilebilecek veriyi (hassas alan 5) ADR ile karara bağla — Deferred by: nilay.cezik, 2026-11-26, öncelik sırasında AI en sonda
- **B-2** — Kimlik, yetki ve denetim izi kararı verildi (ADR 0002: üretimde kurumsal OIDC, yerel giriş yalnızca dev/test); kalan: uygulama spec'i (OIDC, grup-rol eşleme, denetim izi) ve KVKK/veri kaynağı için ayrı ADR; ikisi de POLSAN BT ve KVKK girdisi bekliyor — Source: bootstrap 2026-11-26, ADR 0002 2026-12-08 — Severity: decision
  — Recommendation: Gerçek veri entegrasyonu spec'inden önce ADR ve güvenlik spec'i yaz (hassas alan 6) — Deferred by: nilay.cezik, 2026-11-26, şimdilik yalnızca sentetik veri
- **B-18** — Asistan sayı denetiminin bilinen sınırları: sözcükle yazılmış sayılar ("yüz milyon") ve niteliksel iddialar denetlenmez; sayının işareti ters çevrilirse geçer; iki sayı arasındaki tek `:` ya da `-` etiket ayırıcısı işlem sayılıp reddedilir (`Yıl 3: 820.000.000 TRY`); işlem işareti listesi sonlu (kesir eğik çizgisi, em dash, tam genişlikli `/ + *`, görünmez çarpma) ve görünmez ayraçlar (sekme, satır sonu, birleştirici işaretler) rakamları boşluk gibi ayırır; `Yıl 3 200 üye` 3200 diye birleşip reddedilir; log testi yalnızca ILogger çıktısını görür (`Console` yazımı yakalanmaz); gerçek sağlayıcının yanıt biçimleri bilinmiyor — Source: spec 0009, review round 1 M-3 L-1, round 3 Low-1, round 4 Low-1 Low-2 Low-3, VERIFY Gap-1 (src/Twin.Application/AssistantNumbers.cs) — Severity: Low
  — Recommendation: gerçek sağlayıcı spec'inde gerçek yanıtlara bakıp beyaz liste yaklaşımını (izinli biçimler) değerlendir; sözcükle yazılmış sayı ve işaret için ya yapılandırılmış yanıt (yalnızca referanslı rakamlar) ya da ayrı denetim — Deferred by: Nilay Cezik, 2026-12-09, sahte istemci bu biçimleri üretmiyor, gerçek sağlayıcı ayrı spec
- **B-24** — Senaryo adında görünmez biçim karakterleri kabul ediliyor: sıfır genişlikli boşluk (U+200B), yön değiştirici (U+202E), satır ve paragraf ayırıcıları (U+2028, U+2029) denetim karakteri değildir, veritabanını bozmaz ama listede ve karşılaştırmada görsel olarak ayırt edilemeyen ya da ters yazılan adlara yol açar (ad taklidi) — Source: spec 0019, G-6 ve review round 1 bulgu 3 (src/Twin.Application/ScenarioNameRules.cs) — Severity: Low
  — Recommendation: ad kuralına biçim (Cf) ve U+2028/U+2029 denetimi ekle ya da görüntülemede normalleştir; önce hangi karakter kümesinin reddedileceğine karar ver (emoji ZWJ dizileri ve bayraklar bu kümeye girmemeli) — Deferred by: Nilay Cezik, 2026-12-10, kapsam dışı (kimlik doğrulamalı, veritabanı sorunu değil)
- **B-27** — Development ortamında framework'ün bağlayıcı 400'ü (bozuk JSON, boş gövde; örn. `/api/auth/login`) istisna ayrıntısıyla dönüyor: `title` istisna türü, `exception.details` yığın izi; spec 0020 bunu bilerek değiştirmedi (R-3) ve AC-5 yalnızca ham okuyan uç noktayı kapsıyor; Production'da bu yanıtın ayrıntısız olduğu sınanmadı — Source: spec 0020, VERIFY round 1 (src/Twin.Web) — Severity: Low
  — Recommendation: bağlayıcı 400'lerini Development'ta da ayrıntısız bir ProblemDetails'e çevir ya da yalnızca Development'ta kabul edilen bir davranış olarak belgeleyip Production'da ayrıntısızlığı bir testle sabitle — Deferred by: Nilay Cezik, 2026-12-10, yalnızca Development ve kimlik ya da veri sızıntısı yok; ayrı spec istenirse
