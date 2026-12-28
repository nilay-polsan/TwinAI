# Spec 0074 — Yöntem karşılaştırma ve ek ödemeli plan CSV olarak indirilir (mini)

- Status: In progress
- Mode: lite
- Plan: `specs/plans/0074-plan.md`
- Self-critique: done
- Source: Kullanıcı onayı (Nilay Cezik, 2026-12-28): "küçükleri önce başlat" — öneri A (karşılaştırma ve ek ödeme planı için CSV); canlı kontrol bu iki tablonun CSV düğmesi olmadığını gösterdi.
- Supersedes: yok
- Depends on: yok (`main`)
- Sensitive area: yok

## Intent
Ödeme planı, yaşlandırma ve yıllık özet CSV olarak indirilebiliyor (spec 0050, 0060, 0062) ama yöntem karşılaştırma tablosu (spec 0049) ve ek ödemeli ödeme planı (spec 0051) indirilemiyor. İkisine de aynı kurallarla (BR-18, spec 0066) birer indirme düğmesi eklenir; ekrandaki değerler ekrandaki sırayla dosyaya yazılır.

## Changed behavior
- [x] CB-1 — `compareCsv` (`web/src/lib/loanCsv.ts`): bilgi satırları ("varsayıma dayalı projeksiyon", `Faiz türü;Bileşik|Basit`; basit faizde ekrandaki "bu iki satır" notu da), ardından ekrandaki başlıklarla tablo (Yöntem, İlk taksit (TRY), Son taksit (TRY), Toplam faiz (TRY), Toplam ödeme (TRY)) ve ekrandaki sırayla her yöntem için bir satır. Ekran `Faiz türü` etiketini her zaman gösterdiği için dosya da bileşikte bu satırı yazar (diğer CSV'lerde yalnız Basit yazılır).
- [x] CB-2 — `prepaymentCsv`: bilgi satırı, yöntem, ek ödemenin etkisi, ek ödeme ayı ve tutarı (formun o hesaptaki değerleri), ekrandaki başlıklarla plan satırları (ek ödeme hücresi ekrandaki gibi ödeme olmayan aylarda boş) ve dört özet satırı (kısalan ay sayısı, toplam faiz farkı, yeni toplam faiz, yeni toplam ödeme).
- [x] CB-3 — Karşılaştırma tablosunun ve ek ödemeli planın yanında birer "CSV olarak indir" düğmesi (`CsvDownloadButton`; BOM, `;`, ondalık virgül, formül koruması); sabit dosya adları `yontem-karsilastirma.csv` ve `ek-odemeli-plan.csv`. Para hücreleri BR-18 gibi 2 ondalık (yarım-çift, binlik ayracı yok); ay, adet ve etiket hücreleri olduğu gibi.
- [x] CB-4 — Karşılaştırma dosyası tarafsızdır (spec 0002): en iyi, en ucuz ya da öneri sözcüğü ve işareti yoktur; satırlar sabit yöntem sırasındadır, sıralanmaz, fark hesaplanmaz.

## Preserved behavior
- [x] PB-1 — Mevcut testlerin assert'leri aynen geçer; hiçbiri değiştirilmez, silinmez ya da atlanmaz (değişmesi gereken bir test çıkarsa DURULUR, plana yazılır ve kullanıcıya sorulur).
- [x] PB-2 — Arayüz finansal sayı üretmez (BR-1 yaklaşımı): dosyaya yalnızca ekrandaki sunucu metni, mevcut biçimlendirme kurallarıyla yazılır; ek istek atılmaz.
- [x] PB-3 — Mevcut üç CSV (plan, yaşlandırma, yıllık özet), tarafsızlık (spec 0002), "varsayıma dayalı" (BR-8) ibaresi ve API sözleşmesi değişmez; `scripts/check` yeşil.

## Out of scope
- Yazdırma görünümü (spec 0075), grafik, efektif oranın biçimi, basit faizde ek ödeme (desteklenmiyor, BR-17), CSV dışı dosya biçimleri.

## Definition of Done
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones proposed to the user (not written to `specs/backlog.md` unasked)
- [x] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [x] Spec moved to `specs/done/` (immutable there)
