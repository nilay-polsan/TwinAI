# Spec 0030 — Arayüz: uygulama kabuğu ve tasarım temeli (mini)

- Status: In progress
- Mode: lite
- Plan: `specs/plans/0030-plan.md`
- Self-critique: done
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-17) — "ekran görselini sevmedim, daha güzel olabilir, daha yenilikçi olsun"
- Design: ortak tasarım yönü aşağıda (Intent); kardeş spec'ler 0031 (giriş), 0032 (simülasyon), 0033 (karşılaştırma) aynı yönü kullanır. Önce/sonra ekran görüntüleri plan'daki kanıt bölümünde.
- Supersedes: yok

## Intent
Giriş yapıldıktan sonra her sayfanın çevresindeki kabuk (kenar çubuğu, üst çubuk, sayfa arka planı) sade ve eski görünüyor. Kabuğu ortak **"ferah, modern finans panosu"** yönüne taşıyoruz: indigo-600 birincil renk, slate nötrler, emerald olumlu / amber uyarı / rose hata; slate-50 üzerinde yumuşak gradyan arka plan; kartlar `rounded-2xl` + ince kenarlık + hafif gölge; başlıklar `tracking-tight`, sayılar `tabular-nums`; indigo odak halkaları; birincil düğme dolu indigo `rounded-xl` ve `motion-safe:` geçişleri; koyu (slate-950) kenar çubuğu, indigo vurgulu etkin öğe, üst çubukta baş harfli avatar. WCAG AA kontrast, mobil öncelikli, **yeni çalışma zamanı bağımlılığı yok** (yalnızca Tailwind v4 sınıfları ve `@theme`). Bu spec yalnızca kabuğu (`Layout.tsx`) ve tasarım temelini (`index.css`) kapsar; sayfa içerikleri kardeş spec'lerdedir.

## Changed behavior
- [ ] CB-1 — Kenar çubuğu slate-950 zeminde marka işaretiyle (simge + "POLSAN Dijital İkiz") görünür; etkin menü öğesi indigo vurgulu, üzerine gelince ve odakta belirgin geri bildirim verir; menü öğesinin erişilebilir adı ("Finansal Simülasyon") ve tek bağlantı olması değişmez.
- [ ] CB-2 — Üst çubuk sayfa kaydırılırken yukarıda kalır, yarı saydam beyaz zemin ve alt kenarlıkla; kullanıcı adının yanında kullanıcı adının baş harfini gösteren, ekran okuyucudan gizli bir avatar bulunur; "Çıkış" düğmesi yuvarlak köşeli, odak halkası indigo.
- [ ] CB-3 — Sayfa arka planı slate-50'den beyaza/indigoya doğru yumuşak bir gradyandır; yazı tipi sistem yazı tipi yığını ve yumuşatma ile ayarlıdır; klavye odağı olan her öğede varsayılan indigo odak halkası görünür.
- [ ] CB-4 — 768 px altında kenar çubuğu üst şeride dönüşür (ad + menü öğesi), 768 px ve üstünde yan çubuktur; her iki genişlikte içerik taşmaz.

## Preserved behavior
- [ ] PB-1 — Davranış aynıdır: yükleme durumu, anonim ziyaretçinin `/login`'e yönlendirilmesi, çıkış akışı ve çıkış hatası uyarısı (`role="alert"`) olduğu gibi çalışır; mevcut `web/src/**/*.test.tsx` testleri assert'leri değişmeden geçer.
- [ ] PB-2 — Metinler `web/src/lib/tr.ts`'ten gelir ve değişmez; `web/package.json` değişmez (yeni bağımlılık yok); sayfa içerikleri (`pages/`, diğer `components/`) bu spec'te değişmez.

## Out of scope
- Giriş (0031), simülasyon (0032) ve karşılaştırma (0033) sayfalarının içeriği.
- Koyu tema, çoklu menü öğesi, bildirim/profil menüsü (yeni davranış).

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-* (UI: before/after screenshots, agent-captured, judged at SHIP)
- [ ] Spec moved to `specs/done/` (immutable there)
