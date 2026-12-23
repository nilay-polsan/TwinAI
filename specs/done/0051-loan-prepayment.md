# Spec 0051 — Erken / ek ödeme simülasyonu (mini)

- Status: Shipped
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
- [x] CB-1 — `LoanEngine.Prepay(LoanInput, extraMonth, extraTry, effect)` `Result<LoanPrepayment>` döner. `extraMonth` 1..vade−1 (o ayın taksidi ödendikten **sonra**, ay sonunda yapılır), `extraTry` > 0, en çok 6 ondalık ve o ay sonundaki kalan anaparayı en çok yarım kuruş (0,005 TRY) aşabilir; ödemeden sonra kalan yarım kuruşun altındaysa borç kapanır ve gösterilen ek ödeme kalan anaparanın kendisidir (0047 toleransı: kalan 28 basamaklı, ödeme en çok 6 ondalıklı olduğundan tam eşitlik yazılamaz). Kalan yarım kuruşun üstündeyse (ör. 0,006 TRY) faizi çok küçük bir artık ay doğar. `effect`: `shortenTerm` (taksit tutarı/anapara payı aynı kalır, vade kısalır) ya da `lowerInstallment` (vade aynı kalır, kalan plan yeni anaparayla yeniden hesaplanır).
- [x] CB-2 — Yöntemlere göre: **Eşit taksit** `shortenTerm`: taksit aynı kalır, kalan ay sayısı en küçük tam sayıya yuvarlanır ve **son taksit** kalanı kapatacak kadar (daha küçük) olur; `lowerInstallment`: kalan vade ve oranla yeni sabit taksit. **Eşit anapara** `shortenTerm`: anapara payı aynı kalır, son ay kalanı kapatır; `lowerInstallment`: yeni anapara payı = kalan / kalan ay. **Tek ödemeli**: yalnızca `lowerInstallment` (anapara düşer, faiz azalır, son ay ödemesi düşer); `shortenTerm` hata `unsupportedEffect`.
- [x] CB-3 — Çıktı: yeni plan satırları (0044'teki satır biçimi, ek ödeme ayında `extraTry` ayrı alan `extraPaymentTry`), `monthsSaved` (= vade − son ay; `lowerInstallment`'ta 0, yalnızca ek ödeme borcu kapatırsa kalan ay sayısıdır), `originalTotalInterestTry`, `newTotalInterestTry`, `interestDifferenceTry` (özgün − yeni; **ek ödeme tutarı toplam ödemeye dahildir**: `newTotalPaymentTry` = taksitler + ek ödeme), `totals`. Sıfır faizli plan geçerlidir (fark 0).
- [x] CB-4 — Doğrulama `Result<T>` ile, hepsi bir arada, sessiz düzeltme yok: plan girdisi 0044 kurallarıyla; `extraMonth` aralık dışı `outOfRange`; `extraTry` ≤ 0, kalandan büyük, 6 ondalıktan fazla; `effect` bilinmeyen `unknownEffect`; desteklenmeyen birleşim `unsupportedEffect`. Taşma `resultTooLarge`.
- [x] CB-5 — `POST /api/loan/prepayment` (oturum ve antiforgery zorunlu): `/api/loan/schedule` alanları artı `extraMonth`, `extraTry`, `effect` (string); yanıt `source` (`Synthetic`), `side`, `method`, `effect`, `rows[]`, `monthsSaved`, ve toplam alanları; parasal alanlar string; 400 yanıtı 0044 ile aynı biçim (`title`, `errors`, `codes`).
- [x] CB-6 — Borçlanma ekranına **Ek ödeme** bölümü: "Kaçıncı ayın sonunda" ve "Ek ödeme tutarı (TRY)" (0048'in para okuması), etki seçimi (Süreyi kısalt / Taksiti düşür; "Vadeyi kısalt" yazılmaz: mevcut korumalı testler vade alanını `getByLabelText(/Vade/)` ile bulur ve bu etiket eşleşmeyi belirsiz yapardı), sonuç yalnızca kendi düğmesiyle ve form değişince silinir (0046/0049 gibi); sonuç: yeni plan tablosu, kısalan ay, "Toplam faiz farkı" kutusu. **Tarafsız dil**: "tasarruf/kazanç/kâr" yok, "fark" var; renk iyi/kötü anlamı taşımaz. "ÖRNEK VERİ" ve "varsayıma dayalı" ibareleri durur.
- [x] CB-7 — `docs/domain.md`: terim **Ek ödeme** ve **BR-13** (ek ödeme ay sonunda taksitten sonra, yalnızca anapara düşürür; faiz yalnızca kalan anaparadan işler; `shortenTerm`'de son taksit küçülür; ek ödeme toplam ödemeye dahil).

## Preserved behavior
- [x] PB-1 — 0044–0050 davranışı, API ve ekran, tüm mevcut testler (assert'ler) aynen kalır; `scripts/check` yeşil, BR-1 taraması (`double`/`float`/`Math.Pow` yok) ve mimari testler geçer. `LoanScheduleUseCase` ortak ayrıştırma yardımcıları yeniden kullanılır, davranışı değişmez.
- [x] PB-2 — Arayüz finansal sayı üretmez; tüm tutarlar API'den gelir.
- [x] PB-3 — Saat yok (BR-5); `decimal` dışında sayı türü yok (BR-1).

## Out of scope
- Birden çok ek ödeme, ek ödemeye ceza/komisyon, tarih (0054), kaydetme, asistan, ek ödeme ayının planda gösterilen iki taksit gibi kısmi aylara bölünmesi.

## Definition of Done
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [x] Spec moved to `specs/done/` (immutable there)
