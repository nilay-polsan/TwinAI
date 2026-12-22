# Spec 0051 — Erken / ek ödeme simülasyonu (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0051-plan.md`
- Self-critique: done
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-22): "4 spec daha aç, önerinle devam et pusha kadar"; öneri: "şu ayda fazladan şu kadar yatırırsam ne olur?"
- Supersedes: yok
- Depends on: spec 0044 (motor, `/api/loan/schedule`), 0045 (ekran), 0048–0050 (bu dal 0050'nin üstüne kuruludur; sıra 0048 → 0049 → 0050 → 0051 → 0052 → 0053 → 0054)
- Sensitive area: Finansal hesaplama motoru

## Intent
Borçlu ya da alacaklı, planın bir ayında **fazladan bir anapara ödemesi** yapıldığında kalan planın nasıl değiştiğini ve toplam faizin ne kadar farklı olduğunu görmek ister. Hesap motorda yapılır, ekran gösterir.

## Changed behavior
- [ ] CB-1 — `LoanEngine.Prepay(LoanInput, extraMonth, extraTry, effect)` `Result<LoanPrepayment>` döner. `extraMonth` 1..vade−1 (o ayın taksidi ödendikten **sonra**, ay sonunda yapılır), `extraTry` > 0 ve o ay sonundaki kalan anaparadan küçük ya da eşit (eşitse borç kapanır), en çok 6 ondalık. `effect`: `shortenTerm` (taksit tutarı/anapara payı aynı kalır, vade kısalır) ya da `lowerInstallment` (vade aynı kalır, kalan plan yeni anaparayla yeniden hesaplanır).
- [ ] CB-2 — Yöntemlere göre: **Eşit taksit** `shortenTerm`: taksit aynı kalır, kalan ay sayısı en küçük tam sayıya yuvarlanır ve **son taksit** kalanı kapatacak kadar (daha küçük) olur; `lowerInstallment`: kalan vade ve oranla yeni sabit taksit. **Eşit anapara** `shortenTerm`: anapara payı aynı kalır, son ay kalanı kapatır; `lowerInstallment`: yeni anapara payı = kalan / kalan ay. **Tek ödemeli**: yalnızca `lowerInstallment` (anapara düşer, faiz azalır, son ay ödemesi düşer); `shortenTerm` hata `unsupportedEffect`.
- [ ] CB-3 — Çıktı: yeni plan satırları (0044'teki satır biçimi, ek ödeme ayında `extraTry` ayrı alan `extraPaymentTry`), `monthsSaved` (kısalan ay sayısı, `lowerInstallment`'ta 0), `originalTotalInterestTry`, `newTotalInterestTry`, `interestDifferenceTry` (özgün − yeni; **ek ödeme tutarı toplam ödemeye dahildir**: `newTotalPaymentTry` = taksitler + ek ödeme), `totals`. Sıfır faizli plan geçerlidir (fark 0).
- [ ] CB-4 — Doğrulama `Result<T>` ile, hepsi bir arada, sessiz düzeltme yok: plan girdisi 0044 kurallarıyla; `extraMonth` aralık dışı `outOfRange`; `extraTry` ≤ 0, kalandan büyük, 6 ondalıktan fazla; `effect` bilinmeyen `unknownEffect`; desteklenmeyen birleşim `unsupportedEffect`. Taşma `resultTooLarge`.
- [ ] CB-5 — `POST /api/loan/prepayment` (oturum ve antiforgery zorunlu): `/api/loan/schedule` alanları artı `extraMonth`, `extraTry`, `effect` (string); yanıt `source` (`Synthetic`), `side`, `method`, `effect`, `rows[]`, `monthsSaved`, ve toplam alanları; parasal alanlar string; 400 yanıtı 0044 ile aynı biçim (`title`, `errors`, `codes`).
- [ ] CB-6 — Borçlanma ekranına **Ek ödeme** bölümü: "Kaçıncı ayın sonunda" ve "Ek ödeme tutarı (TRY)" (0048'in para okuması), etki seçimi (Vadeyi kısalt / Taksiti düşür), sonuç yalnızca kendi düğmesiyle ve form değişince silinir (0046/0049 gibi); sonuç: yeni plan tablosu, kısalan ay, "Toplam faiz farkı" kutusu. **Tarafsız dil**: "tasarruf/kazanç/kâr" yok, "fark" var; renk iyi/kötü anlamı taşımaz. "ÖRNEK VERİ" ve "varsayıma dayalı" ibareleri durur.
- [ ] CB-7 — `docs/domain.md`: terim **Ek ödeme** ve **BR-13** (ek ödeme ay sonunda taksitten sonra, yalnızca anapara düşürür; faiz yalnızca kalan anaparadan işler; `shortenTerm`'de son taksit küçülür; ek ödeme toplam ödemeye dahil).

## Preserved behavior
- [ ] PB-1 — 0044–0050 davranışı, API ve ekran, tüm mevcut testler (assert'ler) aynen kalır; `scripts/check` yeşil, BR-1 taraması (`double`/`float`/`Math.Pow` yok) ve mimari testler geçer. `LoanScheduleUseCase` ortak ayrıştırma yardımcıları yeniden kullanılır, davranışı değişmez.
- [ ] PB-2 — Arayüz finansal sayı üretmez; tüm tutarlar API'den gelir.
- [ ] PB-3 — Saat yok (BR-5); `decimal` dışında sayı türü yok (BR-1).

## Out of scope
- Birden çok ek ödeme, ek ödemeye ceza/komisyon, tarih (0054), kaydetme, asistan, ek ödeme ayının planda gösterilen iki taksit gibi kısmi aylara bölünmesi.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
