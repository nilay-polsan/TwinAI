# Spec 0034 — Arayüz: canlı renkli uygulama kabuğu (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0034-plan.md`
- Self-critique: done
- Source: kullanıcı geri bildirimi (Nilay Cezik, 2026-12-17) — "arayüzü güzel yapmamışsın, renkli renkli yenilikçi falan olsun"
- Design: kardeş spec'ler 0035 (giriş), 0036 (simülasyon), 0037 (karşılaştırma) aynı canlı yönü kullanır. Önce/sonra ekran görüntüleri plan'daki kanıt bölümünde.
- Supersedes: 0030'un yalnızca **görsel yönü** (tek indigo, sönük zemin); 0030'un davranış kriterleri (menü adı, çıkış akışı, yönlendirme, 768 px kırılımı) aynen geçerli kalır. Kapalı 0030 dosyasına dokunulmaz.

## Intent
0030 sonrası kabuk temiz ama sönük bulundu: beyaz zemin, tek bir indigo tonu, renksiz kartlar. Kabuğu **canlı, renkli ve yenilikçi** bir görünüme taşıyoruz: kenar çubuğunda indigo→violet→fuchsia koyu gradyan ve yumuşak parıltı; etkin menü öğesinde gradyan dolgu; renkli ikon rozetleri; üst çubukta cam efekti ve ince gradyan çizgi; sayfa zemininde yumuşak çok renkli "mesh" gradyan. Renk yalnızca **dekoratif/kimlik** taşır; iyi/kötü/en iyi/önerilen anlamı yoktur (kapalı spec 0002). Yeni çalışma zamanı bağımlılığı yok (Tailwind v4 sınıfları, `@theme`, `index.css`). Kapsam: `Layout.tsx` ve `index.css`; sayfa içerikleri kardeş spec'lerdedir.

## Changed behavior
- [ ] CB-1 — Kenar çubuğu indigo→violet→fuchsia koyu gradyan zeminde, yumuşak parıltı (dekoratif, `aria-hidden`) ve gradyan marka rozetiyle görünür; etkin menü öğesi gradyan dolgulu; menü öğesinin yanında renkli ikon rozeti vardır; erişilebilir ad ("Finansal Simülasyon") ve tek bağlantı olması değişmez.
- [ ] CB-2 — Üst çubuk yapışkan, cam efektli (yarı saydam + bulanıklık), altında ince indigo→fuchsia→cyan gradyan çizgiyle; avatar gradyan dolgulu ve ekran okuyucudan gizli; "Çıkış" düğmesi odakta görünür halka verir.
- [ ] CB-3 — Sayfa zemini yumuşak çok renkli mesh gradyandır (indigo, fuchsia, cyan lekeleri açık zeminde); içerik kartları üzerinde okunabilirlik korunur (metin/zemin kontrastı WCAG AA).
- [ ] CB-4 — 768 px altında kenar çubuğu üst şerit, üstünde yan çubuktur; her genişlikte içerik taşmaz; hareket yalnızca `motion-safe:` ile.

## Preserved behavior
- [ ] PB-1 — Yükleme durumu, anonim ziyaretçinin `/login`'e yönlendirilmesi, çıkış akışı ve çıkış hatası uyarısı (`role="alert"`) aynı; mevcut `web/src/**/*.test.tsx` assert'leri değişmeden geçer.
- [ ] PB-2 — Metinler `web/src/lib/tr.ts`'ten gelir ve değişmez; `web/package.json` değişmez; yalnızca `Layout.tsx`, `index.css`, spec ve plan değişir.
- [ ] PB-3 — Renk yalnızca dekoratiftir: hiçbir öğe iyi/kötü/en iyi/önerilen anlamı taşımaz (spec 0002 R-6/AC-8); klavye odak halkası her etkileşimli öğede görünür kalır.

## Out of scope
- Giriş, simülasyon ve karşılaştırma sayfalarının içeriği (0035–0037).
- Koyu tema, yeni menü öğeleri, yeni davranış.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md` (B-62..B-64 rezerve)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-* (UI: before/after screenshots, agent-captured, judged at SHIP)
- [ ] Spec moved to `specs/done/` (immutable there)
