# Spec 0032 — Simülasyon sayfası: yeni görünüm ve fon projeksiyonu grafiği (mini)

- Status: In progress
- Mode: lite
- Plan: `specs/plans/0032-plan.md`
- Self-critique: done
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-17) — "ekran görselini sevmedim, daha güzel olabilir, daha yenilikçi olsun"
- Design: yok (tasarım dosyası yok); yön aşağıdaki Intent'te yazılı, önce/sonra ekran görüntüleri SHIP'te yargılanır
- Supersedes: yok

## Intent
Simülasyon sayfası (form, sonuç, kayıtlı senaryolar) sade bir formdan ferah, modern bir finans panosuna dönüşür; sonuçlara tablonun yanında bir fon projeksiyonu grafiği eklenir. Ortak tasarım yönü (0030–0033'te aynı): indigo birincil, slate nötr, emerald olumlu, amber uyarı, rose hata; kartlar `rounded-2xl` + ince kenarlık + hafif gölge; başlıklar `tracking-tight`; sayılar `tabular-nums`; indigo odak halkaları; dolu indigo birincil düğme; geçişler yalnızca `motion-safe`. Yeni çalışma zamanı bağımlılığı yoktur; grafik elle yazılmış SVG'dir.

## Changed behavior
- [ ] CB-1 — Sonuç kartında, hesaplanmış (ya da açılmış) sonucun noktalarından çizilen "Baz" ve "Aidat artışlı" fon büyüklüğü grafiği görünür: yatay eksen yıllar, dikey eksen fon büyüklüğü; her serinin uçlarında ve eksenin alt/üst sınırında değerler `formatMoney` ile yazılır; grafik yalnızca sonuç noktalarını çizer, değer üretmez.
- [ ] CB-2 — Grafik yardımcı teknolojiye `role="img"` ve yıl aralığını söyleyen bir adla sunulur; iki seri yalnızca renkle değil çizgi stili (düz / kesikli), işaret şekli (daire / kare) ve görünür bir göstergeyle de ayırt edilir; sabit, azalan (negatif fark) ve tek noktalı seriler `NaN`/taşma üretmez.
- [ ] CB-3 — Sayfa yeni görünümdedir: form, sonuç ve kayıtlı senaryolar ayrı kartlardadır; birincil düğmeler dolu indigo, hata iletileri rose, odak halkaları indigo, "örnek veri" ve projeksiyon rozetleri belirgindir; 375 px genişlikte sayfa yatay taşmaz (tablo kendi bölgesinde kayar).

## Preserved behavior
- [ ] PB-1 — Mevcut web testleri (`SimulationPage` dolaylı testleri dahil: `App.test.tsx`, `AssistantAfterSave.test.tsx`, `AssistantPanel.test.tsx`, `ComparisonPage.test.tsx`) assert'leri değişmeden geçer: roller, etiketler, metinler, form davranışı, kaydetme/açma/karşılaştırma seçimi aynıdır.
- [ ] PB-2 — Hesap, API, tablo değerleri ve para biçimi (`formatMoney`) değişmez; tablo olduğu gibi durur ve grafiğin metinsel karşılığıdır.

## Out of scope
- Kabuk/kenar çubuğu (0030), giriş sayfası (0031), karşılaştırma sayfası ve asistan paneli (0033).
- Grafik kütüphanesi eklemek, etkileşimli ipucu kutusu, dışa aktarma; koyu tema.
- Yeni API alanı ya da yeni hesap.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-* (UI: before/after screenshots, agent-captured, judged at SHIP)
- [ ] Spec moved to `specs/done/` (immutable there)
