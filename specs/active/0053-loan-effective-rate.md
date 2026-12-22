# Spec 0053 — Efektif yıllık faiz ve yıllık özet (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0053-plan.md`
- Self-critique: done
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-22): "4 spec daha aç, önerinle devam et pusha kadar"; öneri: aylık %2 ile yıllık %24'ün aynı şey olmadığını görünür kılmak, ve uzun vadeli planı yıl yıl özetlemek.
- Supersedes: yok
- Depends on: spec 0044/0045 (plan, ekran), 0048–0052 (bu dal 0050'nin üstüne kuruludur; sıra 0048 → 0049 → 0050 → 0051 → 0052 → 0053 → 0054)
- Sensitive area: Finansal hesaplama motoru

## Intent
Kullanıcı bir borcun faizini aylık ya da nominal yıllık girer (BR-11); ama **gerçek yıllık maliyet** aylık bileşikleşme yüzünden farklıdır. Plan ekranı bunu gösterir ve 30 yıllık planı 360 satır yerine **yıllık toplamlarla** özetler. Hesap motorda yapılır; ekran gösterir.

## Changed behavior
- [ ] CB-1 — Ödeme planı yanıtına (`POST /api/loan/schedule`, 0044) iki **ek** alan: `effectiveAnnualRate` (oran, ondalık metin; efektif yıllık = (1 + aylık oran)^12 − 1) ve `yearly[]` (her 12 aylık blok için `year` 1..n, `interestTry`, `principalTry`, `paymentTry`, `endingBalanceTry`). Mevcut alanlar ve değerleri **değişmez**.
- [ ] CB-2 — `(1 + r)^12` **`decimal` ile, 12 çarpmayla** hesaplanır (`Math.Pow`/`double` yasak, BR-1); sıfır oran için 0. Taşma `resultTooLarge` (mevcut kural). Sonuç yuvarlanmaz (ekran gösterimde 2 ondalık yüzde).
- [ ] CB-3 — Yıllık özet: yıl k, ay 12(k−1)+1 .. min(12k, vade) aralığını kapsar; `months` o yıldaki ay sayısıdır (son yıl 12 aydan kısa olabilir). `endingBalanceTry` o yılın son satırındaki kalandır. Bir yılın faiz, anapara ve ödeme değeri, planın koşan toplamının (satır satır, `totals` ile aynı sırada biriktirilen) o yılın son satırındaki değeri eksi bir önceki yılın son satırındaki değerdir. Böylece bir yıl, kendi satırlarının toplamına decimal kalıntısı (28 basamak; 1e-9 TRY'nin altında, pratikte ~1e-24) dışında eşittir. Yılların faiz ve ödeme toplamları `totals.totalInterestTry` ve `totals.totalPaymentTry`'ye **tam eşittir** (decimal, yuvarlama yok); bu test edilir ve inceleme ~60.000 plan birleşiminde doğruladı, kuramsal olarak kanıtlanmış değildir (anapara toplamı `totals`'ta olmadığından ~1e-27 sapabilir). Ekranda her hücre ayrı yuvarlandığı için gösterilen yıllar toplamı gösterilen toplamdan bir kuruş farklı görünebilir (yalnızca sunum).
- [ ] CB-4 — Ekran (Borçlanma, plan sonucunda): "Efektif yıllık faiz: %26,82" biçiminde tek satır (yüzde yalnızca gösterimde: API oranı metin olarak yüzdeye kaydırılır, aritmetik yok, 0045'teki yöntemle), yanında kısa açıklama "Aylık bileşikleşmeyle yıllık maliyet; nominal yıllık orandan farklıdır. Komisyon ve masraf dahil değildir." ve **Yıllık özet** tablosu (yıl, ay sayısı, faiz, anapara, ödeme, dönem sonu kalan). Yıllık özet yalnızca vade > 12 ay iken gösterilir. Tarafsız dil; "ÖRNEK VERİ" ve "varsayıma dayalı" durur.
- [ ] CB-5 — Yıllık özet tablosu erişilebilirdir (`scope`, başlık, 390 px'te kart içinde yatay kaydırma); CSV dışa aktarma (0050) yıllık özeti **içermez** (kapsam dışı), mevcut dosya aynen kalır.
- [ ] CB-6 — `docs/domain.md`: terim **Efektif yıllık faiz** ve **BR-15** ((1 + aylık oran)^12 − 1; yıllık nominal girişte aylık oran = yıllık / 12; yıllık özet 12 aylık bloklardır; toplamlar plan toplamına eşittir).

## Preserved behavior
- [ ] PB-1 — 0044–0052 davranışı ve tüm mevcut testler (assert'ler) aynen kalır. Plan yanıtına alan eklendiği için **tam JSON eşitliği** kullanan mevcut bir test varsa (grep ile bulunur) **değiştirilmez, silinmez**: durulur, plana yazılır ve sorulur.
- [ ] PB-2 — Arayüz finansal sayı üretmez; efektif oran ve yıllık toplamlar API'den gelir, yalnızca metin biçimlendirilir.
- [ ] PB-3 — `scripts/check` yeşil; BR-1 taraması ve mimari testler geçer; saat yok (BR-5).

## Out of scope
- Efektif oranın yıllık girişte "bileşik eşdeğer" olarak yorumlanması (BR-11 nominal kalır), APR/komisyon/masraf dahil toplam maliyet, yıllık özeti CSV'ye alma, grafik.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
