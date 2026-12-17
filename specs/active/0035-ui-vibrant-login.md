# Spec 0035 — Giriş sayfası: canlı, renkli görünüm (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0035-plan.md`
- Self-critique: done
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-17) — "arayüzü güzel yapmamışsın, renkli renkli, yenilikçi olsun"
- Design: kullanıcı isteği; 0031'in sakin görünümünü değiştirir. Yön: indigo / violet / fuchsia / cyan mesh gradyan zemin, iki sütunlu yerleşim (solda marka mesajı ve dekoratif grafik illüstrasyonu, sağda cam efektli giriş kartı), gradyan birincil düğme, `motion-safe:` hareket, yeni bağımlılık yok. Görsel kanıt: önce/sonra ekran görüntüleri (plan, Build evidence).
- Supersedes: 0031/CB-1, CB-2, CB-4, PB-2 (sakin kart + açık gradyan zemin yerine canlı iki sütunlu yerleşim)

## Intent
0031 sonrası giriş sayfası temiz ama sönük bulundu. Ürünün ilk izlenimi olan sayfanın canlı renklerle, yenilikçi ve akılda kalan bir görünüme geçmesini istiyoruz. Yalnızca görünüm değişir; giriş davranışı, hata iletileri ve erişilebilirlik aynı kalır.

## Changed behavior
- [ ] CB-1 — Sayfa zemini tam ekran, indigo/violet/fuchsia/cyan tonlarında CSS mesh gradyandır (görsel dosya yok); masaüstünde iki sütun: solda marka mesajı ve dekoratif, `aria-hidden` bir grafik illüstrasyonu (SVG/CSS), sağda cam efektli (yarı saydam, bulanık arka planlı) giriş kartı. Mobilde (375 px) tek sütun, yatay kaydırma yok.
- [ ] CB-2 — Birincil düğme gradyanlıdır (indigo→violet→fuchsia), odak halkası belirgindir, yükleme (`disabled`) durumu ayırt edilir; hareket `motion-safe:` ile yalnızca hareket tercihine saygılı.
- [ ] CB-3 — Hata iletisi (`role="alert"`) kartın içinde okunur kalır; tüm metin/arka plan ikilileri WCAG AA karşıtlığını sağlar (gradyan üzerindeki metin için ayrıca koyu yarı saydam katman).
- [ ] CB-4 — Sol sütundaki marka mesajı yeni `tr.login.*` anahtarlarıyla gelir; mevcut anahtarların metni değişmez.

## Preserved behavior
- [ ] PB-1 — Giriş akışı aynıdır: alan etiketleri, `autoComplete` değerleri, hata iletileri, gönderirken devre dışı düğme, başarıda `/`'a yönlenme, `<h1>` marka adı, `form` `aria-labelledby`. `web/src` altındaki mevcut testler assert'leri değişmeden geçer.
- [ ] PB-2 — `Field.tsx` ve diğer sayfalar değişmez (0036 ve diğerleri); `tr.ts`'te yalnızca yeni anahtar eklenir; yeni çalışma zamanı bağımlılığı yoktur.

## Out of scope
- Kabuk, simülasyon, karşılaştırma sayfaları ve `Field.tsx`; koyu tema; logo görseli.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md` (rezerve B-65..B-67)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-* (UI: before/after screenshots, agent-captured, judged at SHIP)
- [ ] Spec moved to `specs/done/` (immutable there)
