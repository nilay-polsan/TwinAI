# Spec 0042 — Karşılaştırma sayfası ve asistan paneli: cam efektli, canlı arka fonlu modern görünüm (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0042-plan.md`
- Self-critique: done
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-18) — "biraz daha ön yüzü güzelleştir, arka fon renkli olsun, en modern site bu görünsün"
- Design: kullanıcı isteği; 0037'nin görünümünü bir adım ileri taşır. Yön: sayfaya özgü renkli arka fon, cam efektli ama okunur (opak) tablo kartı, daha canlı sütun başlıkları, satır vurgusu, modern sohbet görünümlü asistan paneli. Görsel kanıt: önce/sonra ekran görüntüleri (plan, Build evidence).
- Supersedes: 0037/CB-1, CB-3 (kart ve başlık görünümü; sütun renginin yalnızca sıradan gelmesi kuralı aynen sürer)

## Intent
Karşılaştırma sayfası ve asistan paneli hâlâ sade kart görünümünde. Sayfa kendi renkli arka fonunu, cam efektli tablo kartını, daha canlı sütun başlıklarını ve modern bir sohbet arayüzünü alır. Sayılar, metinler ve davranış değişmez.

## Changed behavior
- [ ] CB-1 — Sayfa kendi arka fonunu eklemez: renkli zemin tek yerde, uygulama kabuğunda (spec 0039) durur ve iki katman üst üste binmez. Tablo kartı cam efektlidir ama yüzeyi okunur kalacak kadar opaktır; satır üzerine gelince satır vurgulanır. (Değişiklik: review O-1/O-2 — sayfaya özgü ikinci arka fon katmanı kaldırıldı.)
- [ ] CB-2 — Sütun başlıkları daha canlı gradyan ve ince bir parıltı çizgisi alır. Renk yalnızca sütunun sırasından gelir (altıncı senaryodan sonra palet başa döner); iyi/kötü/en iyi/önerilen anlamı taşıyan hiçbir renk ya da işaret yoktur; rose yalnızca hata içindir.
- [ ] CB-3 — Yükleniyor, hata ve geçersiz durumları cilalıdır (yükleniyor durumunda `aria-hidden` iskelet satırları; mevcut metin ve roller aynı). Asistan paneli modern sohbet görünümündedir: gradyan başlık, sorunun sağda, yanıtın solda kabarcığı, vurgulu yazma alanı, gönder simgeli düğme ve boş soru kutusunda üç örnek soru çipi (yeni `tr.assistant` anahtarları; örnek sorular tarafsızdır, hiçbiri "en iyi/en kötü" sormaz).
- [ ] CB-4 — Yarı saydam leke, cam ve bulanıklık altında tüm metin/arka plan ikilileri WCAG AA (4,5:1) sağlar; hareket yalnızca `motion-safe:` ile.

## Preserved behavior
- [ ] PB-1 — Her sayı sunucunun döndüğü gibi gösterilir; hesap yoktur. Sütun/satır sırası, `columnheader`/`rowheader`/`cell` yapısı ve metinleri, referans rozeti "(referans)", odaklanabilir kaydırma bölgesi aynıdır. `web/src` altındaki mevcut testler assert'leri değişmeden geçer.
- [ ] PB-2 — Mobil (375 px) satır başlığı sütunu 144 px, yatay kaydırma yalnızca tablo bölgesinde; sayfa taşmaz.
- [ ] PB-3 — Asistan mantığı aynıdır (tek istek, sınır 500, hata mesajları, `role="status"`/`alert`); `tr.ts`'te yalnızca yeni anahtar eklenir; yeni çalışma zamanı bağımlılığı yoktur.

## Out of scope
- Uygulama kabuğu, giriş ve simülasyon sayfaları (0039–0041 ve önceki turlar).
- "En iyi/en kötü" işareti (kapalı spec 0002 yasaklar).

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md` (rezerve B-86..B-88)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-* (UI: before/after screenshots, agent-captured, judged at SHIP)
- [ ] Spec moved to `specs/done/` (immutable there)
