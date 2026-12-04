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
- **B-5** — Oturum ve antiforgery çerezleri `SecurePolicy.SameAsRequest`; TLS sonlandıran proxy arkasında `Secure` olmadan verilebilir — Source: spec 0001, review round 1 (src/Twin.Web/Program.cs:34, :19-25) — Severity: Low
  — Recommendation: dağıtımdan önce `Always` yap veya ForwardedHeaders yapılandır — Deferred by: Nilay Cezik, 2026-12-02, dağıtım bu spec'in kapsamı dışında
- **B-6** — Logout yalnızca tarayıcı çerezini siler; kopyalanmış çerez süre dolana kadar geçerli (sunucu tarafı oturum/security stamp yok) — Source: spec 0001, review round 1 (src/Twin.Web/Api/ApiEndpoints.cs:24-28) — Severity: Low
  — Recommendation: gerçek veri öncesi sunucu tarafı oturum veya Identity security-stamp doğrulaması ekle (B-3 ile birlikte) — Deferred by: Nilay Cezik, 2026-12-02, sentetik veri aşamasında kapsam dışı
- **B-7** — `percentToRatio` `+`-işaretli yüzdeyi (`+.5`, `+0,5`) kaydırmadan gönderiyor; sunucu 0.5 oran (%50) sayar — Source: spec 0001, review round 2 (web/src/lib/inputs.ts:2) — Severity: Low
  — Recommendation: regexe `[-+]?` ekle veya sunucuda `+` önekini reddet; `ratioToPercent` için de test ekle — Deferred by: Nilay Cezik, 2026-12-02, sessiz çıkış yalnızca bilerek `+` yazan kullanıcıda
- **B-8** — Motor kaynak taramasında `float`/`double` yasağı yok; `decimal`→`float` ile toplama kuruş testini kırmızıya düşürmedi, NetArchTest tek başına tür referansını görmüyor — Source: spec 0001, VERIFY (ProjectionEngine.cs, ForbiddenDependencyTests.cs) — Severity: Info
  — Recommendation: Simulation kaynak taramasının yasaklı token listesine `float` ve `double` ekle (BR-1 korumasını güçlendirir) — Deferred by: Nilay Cezik, 2026-12-03, tip sistemi `decimal` kullanımını zaten zorluyor
- **B-9** — Dosyası olmayan noktalı yol (`/assets/missing.js`) 404 yerine SPA'nın `index.html`'i ile 200 dönüyor; dağıtımdan sonra eski hash'li bundle isteyen tarayıcı MIME hatası görür — Source: spec 0001, review round 3 (src/Twin.Web/Program.cs:89) — Severity: Info
  — Recommendation: fallback'ten dosya uzantılı yolları dışla (`nonfile` kısıtı gibi) ve bunun için test ekle — Deferred by: Nilay Cezik, 2026-12-03, güvenlik etkisi yok, dağıtım kapsam dışı
- **B-10** — `scripts/check.conf` `backend format` adımı (`dotnet format --verify-no-changes`) MSBuild node-reuse çalışanlarını arkada bırakıyor; temiz makinede `./scripts/residue --fast` `RESIDUE FOUND` verebilir (`MSBUILDDISABLENODEREUSE=1` ile temiz). Source: spec 0002, VERIFY F-2 (QA ajanı raporu; yazar yeniden üretmedi) — Severity: Medium
  — Recommendation: adıma `MSBUILDDISABLENODEREUSE=1` ekleyen ayrı bir CHANGE; sonra residue her iki profilde temiz makinede yeniden kanıtlanmalı — Deferred by: Nilay Cezik, 2026-12-03, 0002 kodundan değil `check.conf`'tan kaynaklanıyor
- **B-11** — Backend/Application testleri yalnızca `Synthetic` kaynakla koşuyor; kaynak etiketini sabitleyen bir bozma hiçbir testi kırmıyor (`Contracts.cs` `s.Source.ToString()`, `ScenarioQueries.ToDetails`) — Source: spec 0002, VERIFY F-3 — Severity: Low
  — Recommendation: `Real` kaynaklı bir senaryoyu doğrudan repo'ya yazıp karşılaştırmada `Real` etiketini doğrulayan Application/entegrasyon testi, gerçek veri spec'inden önce — Deferred by: Nilay Cezik, 2026-12-03, bugün tüm veri sentetik
- **B-12** — Dar ekranda (390 px) kenar çubuğu sabit 224 px (`w-56 shrink-0`, `web/src/components/Layout.tsx:24`): içerik sütunu ~166 px kalır, karşılaştırma tablosunda yalnız etiket sütunu görünür, ana sayfa formu ~65 px taşar — Source: spec 0002, VERIFY turu 3 (QA ölçümü) — Severity: Medium
  — Recommendation: dar ekranda kenar çubuğunu daralt/gizle (ürün kararı: menü düğmesi, üst şerit); sonra 390 px ölçümü yenilensin — Deferred by: Nilay Cezik, 2026-12-03, spec 0002 tablo kaydırmasını tarif eder, kenar çubuğu davranışı kapsam dışı ve önceden vardı
- **B-13** — 100 karakterlik boşluksuz senaryo adı ana sayfadaki kayıtlı senaryolar listesinde 390 px'te yatay taşabilir (`web/src/pages/SimulationPage.tsx` liste satırı, `break-words` min-content genişliğini düşürmez) — Source: spec 0002, review round 3 (L-1) — Severity: Low
  — Recommendation: etikete `min-w-0` ve `[overflow-wrap:anywhere]`; B-12 ile birlikte ele al — Deferred by: Nilay Cezik, 2026-12-03, mevcut davranış, hiçbir kriteri etkilemiyor
