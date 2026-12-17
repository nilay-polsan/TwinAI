# Spec 0036 — Simülasyon sayfası: canlı, renkli görünüm (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0036-plan.md`
- Self-critique: done
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-17) — "arayüzü güzel yapmamışsın, renkli renkli, yenilikçi olsun"
- Design: yok (tasarım dosyası yok); yön aşağıdaki Intent'te yazılı, önce/sonra ekran görüntüleri SHIP'te yargılanır
- Supersedes: 0032/CB-3 (renk yönü: sönük indigo/slate yerine canlı gradyan paleti; 0032 `done/` içinde olduğu gibi kalır)

## Intent
0032'nin sade, tek tonlu (indigo/slate) görünümü kullanıcı tarafından sönük bulundu. Simülasyon sayfası canlı bir görünüme geçer: gradyanlı sayfa başlığı bandı, renkli ikon rozetli form alanları, her yıl için ayrı renk kimliğine sahip gradyan sonuç kutuları, çok renkli gradyan alan dolgulu grafik, kayıtlı senaryolarda renkli kimlik noktaları. Renk yalnızca süs ve kimliktir: hiçbir rakam ya da senaryo "iyi/kötü/en iyi" diye renklenmez (kapalı spec 0002 R-6, AC-8). Yeni çalışma zamanı bağımlılığı yoktur.

## Changed behavior
- [ ] CB-1 — Sayfa başlığı gradyan bir bantta (beyaz yazı, WCAG AA kontrast) görünür; form alanlarının etiketlerinde renkli ikon rozetleri vardır (ikonlar `aria-hidden`, etiket adı değişmez); birincil düğmeler gradyandır.
- [ ] CB-2 — Sonuç kartında her sonuç noktası (1./3./5. yıl) için ayrı renk kimliğine sahip gradyan bir kutu bulunur: yıl, "Aidat artışlı" tutarı ve "Baz" tutarı, tutarlar özgün metinden `formatMoney` ile yazılır; renkler noktanın sırasına bağlıdır, değere bağlı değildir.
- [ ] CB-3 — Grafik canlı paleti kullanır (senaryo: mor→fuşya gradyan çizgi ve altında gradyan alan dolgusu; baz: gök mavisi kesikli çizgi); seriler hâlâ yalnızca renkle değil çizgi stili (düz/kesikli), işaret şekli (daire/kare) ve göstergeyle ayırt edilir; eksen sıfırdan başlar; alan dolgusu `NaN`/taşma üretmez. Grafik sonuç kartında masaüstünde kutularla yan yana tüm genişliği kullanır (sağ yarı boş kalmaz), 375 px'te okunur boyutta ve yatay taşmasız kalır.
- [ ] CB-4 — Kayıtlı senaryo listesinde her senaryonun kimliğinden türeyen renkli bir nokta (`aria-hidden`) vardır; seçim, açma ve karşılaştırma davranışı aynıdır.

## Preserved behavior
- [ ] PB-1 — Mevcut web testleri (`App.test.tsx`, `AssistantAfterSave.test.tsx`, `AssistantPanel.test.tsx`, `ComparisonPage.test.tsx`, `ProjectionChart.test.tsx`) assert'leri değişmeden geçer: roller, etiketler, metinler, form davranışı, kaydetme/açma/karşılaştırma seçimi aynıdır.
- [ ] PB-2 — Hesap, API, tablo değerleri ve para biçimi (`formatMoney`) değişmez; sonuç tablosu aynen durur. Hiçbir renk bir değeri ya da senaryoyu iyi/kötü/en iyi diye işaretlemez (spec 0002).

## Out of scope
- Kabuk/kenar çubuğu, giriş sayfası, karşılaştırma sayfası ve asistan paneli (paralel diğer spec'ler).
- Grafik kütüphanesi, etkileşimli ipucu, koyu tema, yeni API alanı ya da hesap.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-* (UI: before/after screenshots, agent-captured, judged at SHIP)
- [ ] Spec moved to `specs/done/` (immutable there)
