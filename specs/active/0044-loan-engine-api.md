# Spec 0044 — Borçlanma hesap motoru ve API: ödeme planı (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0044-plan.md`
- Self-critique: done
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-21): "yeni bir alan daha yap, borçlanma de ona da borçlanma simülasyonu, yeni ekran tasarla; 10000 borcunu şu faizle verirsem yaşlandırması ne olur". Cevaplar: ödeme planı + gecikme yaşlandırması ikisi de; taraf seçilebilir ("fon" yerine uygun kelime); eşit taksit, eşit anapara, tek ödemeli; faiz aylık ya da yıllık girilebilir. Bu spec yalnızca motor ve API (ekran 0045, yaşlandırma 0046).
- Supersedes: yok
- Sensitive area: Finansal hesaplama motoru

## Intent
Sandık bir tutarı verilen faizle borç verirse ya da borç alırsa, dönem dönem ne öder/ne alır: taksit, faiz payı, anapara payı, kalan borç ve toplamlar. Hesap saf motorda (`Twin.Simulation`), API string para taşır, arayüz hesap yapmaz. Bu bir **bağımsız hesaplayıcıdır**: kaydedilmez, Sandık'ın fon büyüklüğü projeksiyonuna karışmaz (`docs/architecture.md` "Yükümlülükler kapsam dışı" ile çelişmez; bu spec yalnızca tek bir borcun planını hesaplar).

## Changed behavior
- [ ] CB-1 — `LoanEngine.Schedule(LoanInput)` `Result<LoanSchedule>` döner. Girdi: anapara (TRY), faiz oranı (oran biçiminde, `0.03` = %3) ve dönemi (`Monthly` ya da `Annual`), vade (ay), yöntem (`Annuity` eşit taksit, `EqualPrincipal` eşit anapara, `Bullet` tek ödemeli). Çıktı: her ay için `Month`, `InstallmentTry`, `InterestTry`, `PrincipalTry`, `RemainingTry`; toplamlar `TotalInterestTry`, `TotalPaymentTry`; kullanılan aylık oran.
- [ ] CB-2 — Yıllık oran **nominaldir**: aylık oran = yıllık / 12 (bileşik eşdeğer değil; `double` kökü kullanmamak için de bu seçildi). Aylık oran girilirse olduğu gibi kullanılır. Sıfır faiz geçerlidir (eşit taksit = anapara / vade).
- [ ] CB-3 — Yöntemler: `Annuity` her ay aynı taksit; `EqualPrincipal` anapara payı sabit, taksit azalır; `Bullet` ara aylarda yalnızca faiz, son ayda faiz + anapara. Her yöntemde son ayın kalan borcu **tam 0**; anapara paylarının toplamı anaparaya, `TotalPaymentTry` de anapara + `TotalInterestTry`'ye **1e-9 TRY içinde** eşit (decimal 28 basamaktır, tekrarlı bölümde ~1e-24 sapma kalır; üç eşitliği birden tam yapmak olanaksızdır, sapma yalnızca yer değiştirir).
- [ ] CB-4 — Doğrulama `Result<T>` ile, hepsi bir arada: anapara 0'dan büyük ve en çok 1.000.000.000.000; oran 0 ile 1 (dahil) arası (aylık ve yıllık için aynı tavan, 1 = %100); vade 1..360 ay; en çok 6 ondalık basamak; bilinmeyen yöntem/dönem `outOfRange`. Taşma `resultTooLarge`. Geçersiz değer sessizce düzeltilmez.
- [ ] CB-5 — `POST /api/loan/schedule` (oturum ve antiforgery zorunlu, `/api/simulate` gibi): gövde alanları string (`principalTry`, `rate`, `ratePeriod`, `termMonths`, `method`, `side`); `side` `lender` ya da `borrower`, yalnızca yanıtta geri yansıtılır, hesabı değiştirmez. Yanıt: `source` (`Synthetic`; mevcut tüm yanıtlarla aynı ad), `side`, `method`, `monthlyRate`, `rows[]`, `totals`; parasal alanlar string. Geçersiz girişte `/api/simulate` ile aynı hata biçimi (alan + kod, Türkçe ileti `ErrorMessages`'ta).
- [ ] CB-6 — `docs/domain.md`: sözlüğe **Borç / Anapara / Taksit / Faiz oranı / Vade / Ödeme planı** terimleri ve taraf (Sandık borç veren ya da borç alan) eklenir; BR-10 (bağımsız hesaplayıcı, kaydedilmez), BR-11 (yıllık oran nominal, aylık = yıllık/12) eklenir.

## Preserved behavior
- [ ] PB-1 — Mevcut simülasyon, senaryo, karşılaştırma, asistan davranışı ve tüm mevcut testler (assert'ler) aynen kalır; `scripts/check` yeşil, BR-1 taraması (`float`/`double` yasak) ve mimari testler geçer.
- [ ] PB-2 — `Twin.Simulation` hiçbir projeye bağımlı olmaz; sistem saati ve rastgelelik yok (BR-5: aynı girdi → aynı çıktı).

## Out of scope
- Ekran (spec 0045), gecikme yaşlandırması (spec 0046), kaydetme/kalıcılık, asistan entegrasyonu, gecikme faizi/cezası, vergi/komisyon, ara ödeme (kısmi erken ödeme), farklı faiz dönemleri (değişken faiz).

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md` (kullanıcı kararıyla; B-92..B-94 aralığı ayrıldı, giriş açılmadı)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
