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

- **B-1** — AI asistan için LLM sağlayıcısı seçilmedi; seçim ADR ile yapılır, o zamana kadar sahte istemci — Source: bootstrap 2026-11-26 — Severity: decision
  — Recommendation: AI asistan spec'inden önce sağlayıcıyı ve gönderilebilecek veriyi (hassas alan 5) ADR ile karara bağla — Deferred by: nilay.cezik, 2026-11-26, öncelik sırasında AI en sonda
- **B-2** — Kurumsal SSO ve gerçek veri erişimi (kimlik doğrulama, yetki, denetim izi, KVKK) kararlaştırılmadı — Source: bootstrap 2026-11-26 — Severity: decision
  — Recommendation: Gerçek veri entegrasyonu spec'inden önce ADR ve güvenlik spec'i yaz (hassas alan 6) — Deferred by: nilay.cezik, 2026-11-26, şimdilik yalnızca sentetik veri
- **B-3** — Hatalı giriş denemesi sınırlaması (brute-force koruması) yok — Source: spec 0001, self-critique 2026-11-30 — Severity: Medium
  — Recommendation: gerçek veri öncesi zorunlu; kilitleme/gecikme politikasını güvenlik spec'inde tanımla — Deferred by: nilay.cezik, 2026-11-30, sentetik veri aşamasında kapsam dışı
- **B-4** — `.github/workflows/check.yml` toolchain adımları (setup-dotnet, setup-node, Docker) eklenmedi — Source: plan 0001, plan approval 2026-12-01 — Severity: Low
  — Recommendation: uzak depo ve CI bağlandığında ayrı bir spec ile ekle; CI full profili çalıştırmalı (docs/testing.md) — Deferred by: Nilay Cezik, 2026-12-01, walking skeleton kapsamı dışında
