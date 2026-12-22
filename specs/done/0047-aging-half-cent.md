# Spec 0047 — Yaşlandırma: yarım kuruş ödeme toleransı (mini)

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0047-plan.md`
- Self-critique: done
- Source: spec 0046 review bulgusu O-2 ve kullanıcı isteği (Nilay Cezik, 2026-12-21): "4 spec daha aç, önerinle en iyi hale getir".
- Supersedes: yok
- Depends on: spec 0046 (yaşlandırma, main'de)
- Sensitive area: Finansal hesaplama motoru

## Intent
Ekran para tutarlarını 2 ondalıkla gösterir (ör. 11.347,15) ama plan gerçekte 11.347,1515 TRY'dir. Kullanıcı gösterilen tutarı yazınca bugün ya "planı aşıyor" diye reddediliyor ya da kuruşun altında bir artık yüzünden 0,00 TRY'lik gecikmiş taksit doğuyor. Ödeme tutarı **kuruşa yuvarlanmış** yazıldığında da doğru kabul edilmeli.

## Changed behavior
- [x] CB-1 — `LoanEngine.Aging`: `paidTry` üst sınırı `TotalPaymentTry + 0,005 TRY` (yarım kuruş). Bu sınır içindeki ödeme geçerlidir; planın toplamını aşan kısım (en çok yarım kuruş) yok sayılır, yani tam ödenmiş sayılır.
- [x] CB-2 — Tolerans taksit başına değil **planın toplam eksiğine** uygulanır: ödemeler en eski taksitten başlayarak dağıtılır; kümülatif eksik (`vadesi gelen toplam − ödenen`) 0,005 TRY'den küçükse eksik ödenmiş sayılır ve gecikmiş taksit sayısına/dilim tutarına girmez; 0,005 TRY ve üstü gecikme olarak görünür (sınır dahil: tam 0,005 eksik görünür). Taksit başına uygulansaydı yarım kuruştan küçük taksitli planlar (ör. 1 TRY / 360 ay, taksit 0,0028) hiç ödenmemişken tamamen gizlenirdi (yapım sırasında bulundu, review doğruladı).
- [x] CB-3 — Alt sınır/diğer doğrulamalar değişmez (0..plan toplamı + tolerans, en çok 6 ondalık). Hata kodu `outOfRange` aynı kalır; yarım kuruşu aşan fazla ödeme hâlâ reddedilir.
- [x] CB-4 — Tutarlılık: tolerans yüzünden dilim tutarları + `NotYetDueTry` toplamı ile (plan toplamı − ödenen) arasındaki fark, 0046 CB-3'teki 1e-9 yerine **en çok 0,005 TRY**'dir ve spec/`domain.md` bunu açıkça söyler. Ödeme planı ve diğer çıktılar değişmez.
- [x] CB-5 — `docs/domain.md` BR-12 güncellenir: 1e-9 toleransı yerine yarım kuruş (0,005 TRY) kuralı, gerekçesiyle (ekran 2 ondalık gösterir).
- [x] CB-6 — Arayüz: Yaşlandırma panelindeki "Bugüne dek ödenen" alanı için yardım metni "Planda gösterilen tutarı olduğu gibi yazabilirsiniz; yarım kuruşa kadar fark yoksayılır." Yeni metin `tr.ts`'e eklenir, mevcut metinler değişmez.

## Preserved behavior
- [x] PB-1 — Ödeme planı (0044) çıktıları ve 0044/0045 testleri aynen kalır. 0046 testlerinden yalnızca tolerans sınırını doğrudan sınayanlar (1e-9 sınırı) değişebilir; her biri plana yazılır, gerekçesiyle, ve yeni sınırı aynı titizlikte, yani sınırın **iki yanını** sınayarak kontrol eder. Hiçbir assert silinmez ya da atlanmaz.
- [x] PB-2 — `scripts/check` yeşil, BR-1 taraması (`double`/`float` yok) ve mimari testler geçer.

## Out of scope
- Tolerans ayarı (sabit), para birimine göre değişen tolerans, gecikme faizi.

## Definition of Done
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [x] Spec moved to `specs/done/` (immutable there)
