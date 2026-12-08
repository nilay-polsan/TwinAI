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

- **B-1** — Gönderilebilecek veri kararlaştırıldı (ADR 0003: yalnızca `Synthetic`, port arkasında); kalan: sağlayıcı ürünü, fiyat ve veri konumu POLSAN'dan öğrenilecek, `Real` veri gönderimi ayrı ADR — Source: bootstrap 2026-11-26, ADR 0003 2026-12-08 — Severity: decision
  — Recommendation: AI asistan spec'inden önce sağlayıcıyı ve gönderilebilecek veriyi (hassas alan 5) ADR ile karara bağla — Deferred by: nilay.cezik, 2026-11-26, öncelik sırasında AI en sonda
- **B-2** — Kimlik, yetki ve denetim izi kararı verildi (ADR 0002: üretimde kurumsal OIDC, yerel giriş yalnızca dev/test); kalan: uygulama spec'i (OIDC, grup-rol eşleme, denetim izi) ve KVKK/veri kaynağı için ayrı ADR; ikisi de POLSAN BT ve KVKK girdisi bekliyor — Source: bootstrap 2026-11-26, ADR 0002 2026-12-08 — Severity: decision
  — Recommendation: Gerçek veri entegrasyonu spec'inden önce ADR ve güvenlik spec'i yaz (hassas alan 6) — Deferred by: nilay.cezik, 2026-11-26, şimdilik yalnızca sentetik veri
- **B-14** — Yanlış parola yolu ek veritabanı yazması yapıyor; yanıt süresi var olan kullanıcıyı var olmayandan milisaniye farkıyla ayırt ettirebilir — Source: spec 0005, review round 1 (src/Twin.Web/Api/LoginAttempts.cs) — Severity: Medium
  — Recommendation: gerçek veri öncesi sabit süreli yanıt veya kayıt işini yanıttan sonraya taşı; ADR 0002 gereği üretimde yerel giriş kapanınca kendiliğinden kapanır; yerel girişte açık kalırsa B-2 uygulama spec'iyle birlikte ele al — Deferred by: Nilay Cezik, 2026-12-04, fark küçük ve gürültülü, sentetik veri aşamasında kapsam dışı
- **B-15** — Sunucu (`InputParser`) `+` önekli sayıyı kabul ediyor (`AllowLeadingSign`); doğrudan API çağrısında `+20` oran 20 sayılır — Source: spec 0006, self-critique — Severity: Info
  — Recommendation: gerçek veri / dış istemci öncesi sunucuda `+` önekini reddetmeyi veya açıkça belgelemeyi değerlendir — Deferred by: Nilay Cezik, 2026-12-07, tek istemci SPA ve o oran gönderir
- **B-16** — Kayan nokta taraması soneksiz sabitleri (`0.5`, `2.0`, `1e5`) ve `Convert.ToDouble`/`ToSingle`/`Math.*` çağrılarını yakalamıyor — Source: spec 0007, review round 1 (tests/Twin.Architecture.Tests/FloatingPointScan.cs:14) — Severity: Low
  — Recommendation: sabit ve çağrı taramasını ayrı bir tasarımla ekle; dize/yorum içinde yanlış alarmı önlemek için kaynağı gerçekten ayrıştır (Roslyn sözdizimi ağacı) — Deferred by: Nilay Cezik, 2026-12-07, spec yalnızca f/d sonekini istiyor; soneksiz sabit decimal'e atanamaz
