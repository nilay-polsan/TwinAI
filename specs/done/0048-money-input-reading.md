# Spec 0048 — Para girişi: binlik noktayı doğru oku ve okunan değeri göster (mini)

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0048-plan.md`
- Self-critique: done
- Source: spec 0046/0045 review bulgusu (D-3: "10.000" 10 okunuyor) ve kullanıcı isteği (Nilay Cezik, 2026-12-21): "4 spec daha aç, önerinle en iyi hale getir".
- Supersedes: yok
- Depends on: yok (arayüz katmanı; `main`)
- Sensitive area: yok

## Intent
Türkçe yazan kullanıcı "10.000" yazınca on bin kastediyor; uygulama bugün noktayı ondalık sayıp **10** okuyor ve sessizce yanlış hesaplıyor. Para alanlarında binlik nokta doğru okunmalı, ve kullanıcı uygulamanın ne okuduğunu yazdığı anda **görmeli**.

## Changed behavior
- [x] CB-1 — `web/src/lib/inputs.ts`: yeni `normalizeMoney(text)` (yalnızca **para** alanları için). Kurallar (metin işlemidir, aritmetik yok): (a) birden çok nokta içeren ve `1.000.000` ya da `1.234.567,89` biçimine uyan metin binlik gruplu sayılır (noktalar atılır, virgül ondalık olur); (b) tek nokta ve tam üç basamak izleyen (`10.000`, `250.000`) ve tamsayı kısmı 1–3 basamaklı, **0 ile başlamayan** metin binlik sayılır → `10000`; (c) `0.125`, `1.5`, `12.50`, `1.2345` gibi diğerleri **ondalık** nokta kalır (mevcut davranış); (d) virgül ondalık kalır (mevcut davranış). Biçime uymayan metin olduğu gibi (sunucu reddeder).
- [x] CB-2 — Para alanları `normalizeMoney` kullanır: Borçlanma "Anapara (TRY)" ve "Bugüne dek ödenen (TRY)"; Finansal Simülasyon'daki TRY tutar alanları (başlangıç fonu, katkılar vb., hangileri olduğu plana yazılır). Oran, vade, ay, yüzde alanları **değişmez** (`normalizeNumber`/`percentToRatio`).
- [x] CB-3 — Para alanının altında, yazı varsa "Okunan değer: 10.000,00 TRY" (Türkçe biçim, `format.ts` ile; sayı üretilmez, yalnızca normalize edilmiş metin biçimlendirilir) satırı görünür; metin sayı değilse satır görünmez (hata mesajını sunucu verir). Satır `aria-live="polite"` içindedir; boş alanda boş.
- [x] CB-4 — Belirsizlik açıkça belgelenir: `1.500` binlik okunur (→ 1500); bir buçuk TRY kastedenler `1,5` ya da `1.5` yazar. Bu, alanın yardım metnine kısaca yazılır ("Binlik ayırıcı nokta kullanabilirsiniz; ondalık için virgül.").
- [x] CB-5 — Mevcut `normalizeNumber`/`percentToRatio` davranışı ve testleri aynen kalır; `normalizeMoney` kendi test dosyasında tablo-testle (en az 25 örnek: sınırlar, `0.125`, `1.000,5`, `1.0000`, boş, `+`, eksi, harf) sınanır.

## Preserved behavior
- [x] PB-1 — Mevcut tüm testler (assert'ler) aynen geçer; bir tanesi eski davranışı ("10.000" → 10) sınıyorsa **durulur, silinmez/değiştirilmez**, plana yazılıp kullanıcıya sorulur.
- [x] PB-2 — API sözleşmesi değişmez; sunucuya giden para metni noktalı ondalık, binlik noktasız. Arayüz finansal sayı üretmez (BR-1 yaklaşımı).
- [x] PB-3 — `scripts/check` yeşil; tarafsızlık (spec 0002), "ÖRNEK VERİ", "varsayıma dayalı" ibareleri durur.

## Out of scope
- Alan içinde yazarken otomatik biçimlendirme (imleç sorunları), ondalık ayırıcı seçimi, yerel ayara göre davranış (uygulama Türkçe).

## Definition of Done
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [x] Spec moved to `specs/done/` (immutable there)
