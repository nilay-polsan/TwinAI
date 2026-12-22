# Spec 0052 — Yaşlandırma: gecikme faizi (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0052-plan.md`
- Self-critique: done
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-22): "4 spec daha aç, önerinle devam et pusha kadar"; öneri: spec 0046'da kapsam dışı bırakılan gecikme faizi, isteğe bağlı olarak.
- Supersedes: yok
- Depends on: spec 0046/0047 (yaşlandırma, main'de), 0048–0051 (bu dal 0050'nin üstüne kuruludur; sıra 0048 → 0049 → 0050 → 0051 → 0052 → 0053 → 0054)
- Sensitive area: Finansal hesaplama motoru

## Intent
Yaşlandırma bugün yalnızca gecikmiş tutarı dilimlere böler. Kullanıcı, **isteğe bağlı** bir gecikme faizi oranı girerek her gecikmiş taksit için işlemiş gecikme faizini de görmek ister. Oran girilmezse hiçbir şey değişmez.

## Changed behavior
- [ ] CB-1 — `LoanEngine.Aging` isteğe bağlı `lateRate` (oran, 0..1) ve `lateRatePeriod` (`monthly`|`annual`, yıllık oran nominaldir: aylık = yıllık / 12, BR-11 gibi) alır. **Verilmezse** (ikisi de yok) sonuç 0046/0047 ile birebir aynıdır ve yanıtta gecikme faizi alanı **bulunmaz**.
- [ ] CB-2 — Hesap (BR-14): bir taksidin ödenmemiş kısmı için gecikme faizi = **ödenmemiş tutar × aylık gecikme oranı × (gecikme günü / 30)**, basit faiz (bileşik değil), gecikme günü 0046'daki ay farkı × 30 olduğundan sonuç ödenmemiş × aylık oran × gecikmiş ay sayısıdır. Güncel dilim (0 gün) faiz taşımaz. 0047'deki yarım kuruş toleransıyla bağışlanan eksik faiz **işletmez**. Faiz, gecikmiş tutara eklenmez (ana tutar ile faiz ayrı raporlanır); faize faiz yoktur.
- [ ] CB-3 — Çıktı (yalnızca oran verilmişse): her dilim için `lateInterestTry`, ve `totals.totalLateInterestTry`, `totals.totalDueWithLateInterestTry` (= `totalOverdueTry` + toplam gecikme faizi). Sıfır oran geçerlidir (hepsi 0).
- [ ] CB-4 — Doğrulama: `lateRate` ve `lateRatePeriod` ya ikisi birden verilir ya hiçbiri (`incompleteLateRate`); oran 0..1 ve en çok 6 ondalık (0044'ün oran kuralları); taşma `resultTooLarge`. Hepsi bir arada, sessiz düzeltme yok.
- [ ] CB-5 — `POST /api/loan/aging` aynı uç nokta, iki isteğe bağlı alan: `lateRate`, `lateRatePeriod` (string); mevcut istek ve yanıt biçimi, oran yokken, **aynen** kalır; 400 hata kodları 0046 ile aynı artı yenisi.
- [ ] CB-6 — Yaşlandırma paneline isteğe bağlı **Gecikme faizi** alanı (yüzde, aylık/yıllık seçimi, varsayılan boş = hesaplanmaz) ve oran verilince tabloya **Gecikme faizi (TRY)** sütunu ve iki toplam kutusu. Sonuç yalnızca kendi düğmesiyle, düzenleyince silinir (0046). Tarafsız dil: iyi/kötü işareti yok. "ÖRNEK VERİ", "varsayıma dayalı" durur. Yardım metni: "Basit faiz, ödenmemiş tutar üzerinden, gecikmiş ay sayısıyla."
- [ ] CB-7 — `docs/domain.md`: terim **Gecikme faizi**, **BR-14** (basit faiz, ödenmemiş tutar × aylık oran × gecikmiş ay; bağışlanan yarım kuruş faiz işletmez; oran girilmezse hesaplanmaz) ve BR-12'deki "gecikme faizi hesaplanmaz" cümlesi "oran girilmedikçe hesaplanmaz" olarak güncellenir.

## Preserved behavior
- [ ] PB-1 — Oran verilmediğinde 0046/0047 çıktıları ve tüm mevcut testler (assert'ler) aynen kalır; `scripts/check` yeşil, BR-1 taraması ve mimari testler geçer.
- [ ] PB-2 — Arayüz finansal sayı üretmez; faiz API'den gelir.
- [ ] PB-3 — Saat yok (BR-5); yalnızca `decimal` (BR-1).

## Out of scope
- Bileşik/günlük faiz, gecikme faizine faiz, ceza/komisyon, gerçek takvim günü (0054'te ele alınır), dilim bazlı farklı oranlar, kaydetme.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
