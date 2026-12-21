# Spec 0046 — Borç yaşlandırması: gecikme dilimleri (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0046-plan.md`
- Self-critique: done
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-21): "10000 borcunu şu faizle verirsem yaşlandırması ne olur"; cevap: ödeme planı ve gecikme yaşlandırması ikisi de.
- Supersedes: yok
- Depends on: spec 0044 (motor, `LoanEngine`) ve spec 0045 (ekran); bu dal 0045'in üstüne kuruludur, sıra 0044 → 0045 → 0046.
- Sensitive area: Finansal hesaplama motoru

## Intent
Bir borç planı verildiğinde, belirli bir ayda (bugün) ne kadarı ödenmişse, vadesi geçmiş taksitlerin ne kadarı kaç gündür gecikmiş: yaşlandırma dilimleri. Veren taraf için "alacak yaşlandırması", alan taraf için "borç yaşlandırması". Hesap motorda (saat yok: "bugün" bir girdidir, BR-5), ekran gösterir.

## Changed behavior
- [ ] CB-1 — `LoanEngine.Aging(LoanInput, asOfMonth, paidTry)` `Result<LoanAging>` döner. `asOfMonth` 0..vade (ödeme planındaki ay numarası: "bugün" o ayın sonudur), `paidTry` bugüne dek ödenen toplam tutar (0..planın `TotalPaymentTry`'si).
- [ ] CB-2 — Ödemeler taksitlere **en eskiden başlayarak** dağıtılır (kısmi ödeme mümkün). Vadesi `asOfMonth`'a kadar gelmiş (ay ≤ `asOfMonth`) ve tam ödenmemiş her taksit için ödenmemiş kısım **gecikmiştir**; gecikme günü = (`asOfMonth` − taksit ayı) × 30 (her ay 30 gün sayılır, takvim yok). Vadesi `asOfMonth` içinde olan taksit gecikme günü 0 olduğundan "Güncel" sayılır.
- [ ] CB-3 — Dilimler: **Güncel (0 gün)**, **1–30**, **31–60**, **61–90**, **90+ gün**. Çıktı: her dilim için gecikmiş tutar (TRY) ve taksit sayısı; `TotalOverdueTry`; `RemainingPrincipalTry` (planın `asOfMonth` sonundaki kalan anaparası; **ödemelerden bağımsızdır**, tamamı ödenmiş bir planda da planın o ayki bakiyesini gösterir); vadesi henüz gelmemiş taksitlerin toplamı `NotYetDueTry`. Dilim tutarları toplamı ile `NotYetDueTry` toplamı, planın `TotalPaymentTry`'sinden `paidTry`'yi çıkarınca bulunan tutara **1e-9 TRY içinde** eşittir (decimal 28 basamaktır, 0044'teki gibi ~1e-24 kalıntı kalır). `TotalOverdueTry` vadesi gelmiş ve ödenmemiş her taksittir, Güncel dilim dahil.
- [ ] CB-4 — Doğrulama `Result<T>` ile ve hepsi bir arada: plan girdisi 0044 kurallarıyla; `asOfMonth` 0..vade; `paidTry` 0..`TotalPaymentTry` (1e-9 TRY üstü kabul edilir: plan toplamı yazılabilir bir tutardan ~1e-24 sapabilir, bu yüzden tam ödemeyi yazan kullanıcı reddedilmez ve 1e-9 altındaki artık taksit gecikmiş sayılmaz; 1e-9 TRY'den (bir liranın milyarda biri) küçük bir fark ödenmiş sayılır; bunun üstündeki her eksik gecikme olarak görünür), en çok 6 ondalık. Sessiz düzeltme yok.
- [ ] CB-5 — `POST /api/loan/aging` (oturum ve antiforgery zorunlu): `/api/loan/schedule` alanları artı `asOfMonth`, `paidTry` (string); yanıt: `source` (`Synthetic`; mevcut tüm yanıtlarla aynı ad), `side`, `method`, `asOfMonth`, `buckets[]` (`band` kodu `current`/`days1To30`/`days31To60`/`days61To90`/`over90`, `overdueTry`, `installmentCount`), `totals` (`totalOverdueTry`, `notYetDueTry`, `remainingPrincipalTry`); parasal alanlar string.
- [ ] CB-6 — Borçlanma ekranına (0045) **Yaşlandırma** bölümü: "Kaçıncı ay (bugün)" ve "Bugüne dek ödenen (TRY)" alanları, dilimlerin yatay çubuk grafiği ve tablosu; başlık tarafa göre ("Alacak yaşlandırması" / "Borç yaşlandırması"). 90+ dilim "en riskli" gibi iyi/kötü damgası taşımaz; renkler yalnızca sıra kimliğidir (spec 0002 tarafsızlık). "ÖRNEK VERİ" ve "varsayıma dayalı" ibareleri durur.
- [ ] CB-7 — `docs/domain.md`: **Gecikme (yaşlandırma)** terimi ve BR-12 (gün = ay farkı × 30; ödeme en eski taksitten başlar; gecikme faizi/cezası yoktur; 1e-9 TRY toleransı).

## Preserved behavior
- [ ] PB-1 — 0044 ödeme planı davranışı ve 0045 ekranı, tüm mevcut testler (assert'ler) aynen kalır; `scripts/check` yeşil, BR-1 taraması (`double`/`float` yok) ve mimari testler geçer.
- [ ] PB-2 — Arayüz finansal sayı üretmez; dilim tutarları API'den gelir.

## Out of scope
- Gecikme faizi, ceza, yeniden yapılandırma, ödeme tarihli takvim (gerçek tarih), kaydetme, asistan.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md` (kullanıcı kararıyla; B-98..B-100 aralığı ayrıldı, giriş açılmadı)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
