# Spec 0031 — Giriş sayfası: yeni, ferah görünüm (mini)

- Status: In progress
- Mode: lite
- Plan: `specs/plans/0031-plan.md`
- Self-critique: done
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-17) — "ekran görüntüsünü sevmedim, daha güzel ve daha yenilikçi olsun"
- Design: kullanıcı isteği; ortak yön (0030–0033 aynı): ferah, modern finans panosu. Palet indigo-600 birincil, slate nötr, rose hata; kartlar `rounded-2xl` + ince kenarlık + yumuşak gölge; başlıklar `tracking-tight`; odak halkaları indigo; düğme dolu indigo `rounded-xl`, geçişler `motion-safe:`; yeni çalışma zamanı bağımlılığı yok. Bu spec yalnızca giriş sayfasıdır. Görsel kanıt: önce/sonra ekran görüntüleri (plan, Build evidence).
- Supersedes: yok

## Intent
Giriş sayfası bugün düz, kartsız bir form. Giriş, ürünün ilk izlenimi: ortalanmış bir kart, marka başlığı ve CSS ile çizilmiş yumuşak bir gradyan arka planla daha modern ve ferah görünmesini istiyoruz. Yalnızca görünüm değişir; davranış, metinler ve erişilebilirlik aynı kalır.

## Changed behavior
- [ ] CB-1 — Giriş formu, ortalanmış `rounded-2xl` bir kart içinde görünür; sayfa arka planı CSS gradyanıdır (görsel dosya yok); marka başlığı kartın üstünde yer alır.
- [ ] CB-2 — Birincil düğme dolu indigo `rounded-xl`'dir; odak halkası indigo, yükleme (`disabled`) durumu belirgindir; geçişler `motion-safe:` ile yalnızca hareket tercihine saygılı.
- [ ] CB-3 — Hata iletisi (`role="alert"`) rose tonlu bir kutu olarak görünür; yazı ile arka plan karşıtlığı WCAG AA'yı sağlar.
- [ ] CB-4 — Sayfa 375 px genişlikte yatay kaydırma olmadan, masaüstünde ortalanmış okunur.

## Preserved behavior
- [ ] PB-1 — Giriş akışı aynıdır: alan etiketleri, `autoComplete` değerleri, hata iletileri (`tr.login.*`, `tr.networkError`, `tr.unexpectedError`), gönderirken devre dışı düğme, başarıda `/`'a yönlenme. `web/src` altındaki mevcut testler (özellikle `App.test.tsx`) assert'leri değişmeden geçer.
- [ ] PB-2 — Yalnızca `web/src/pages/LoginPage.tsx` (ve spec/plan) değişir; `Field`, `index.css`, `tr.ts` ve diğer sayfalar aynı kalır.

## Out of scope
- Kabuk, simülasyon ve karşılaştırma sayfaları (0030, 0032, 0033); `Field.tsx` (0032).
- Koyu tema, logo görseli, yeni metinler.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-* (UI: before/after screenshots, agent-captured, judged at SHIP)
- [ ] Spec moved to `specs/done/` (immutable there)
