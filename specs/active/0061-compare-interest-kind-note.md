# Spec 0061 — Yöntem karşılaştırmasında faiz türü etiketi ve notu (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0061-plan.md`
- Self-critique: done
- Source: Kullanıcı onayı (Nilay Cezik, 2026-12-24): "başlat" — dört küçük spec önerisi (0060-0063).
- Supersedes: yok
- Depends on: yok (`main`)
- Sensitive area: yok

## Intent
Basit faizde eşit taksit ile eşit anapara aynı plan çıkıyor (spec 0058). Karşılaştırma tablosunda iki satırın aynı görünmesi nedensiz görünür; tablo hangi faiz türüyle hesaplandığını söylemeli.

## Changed behavior
- [ ] CB-1 — `LoanMethodCompare` tablosunun üstünde seçili faiz türü yazılır ("Faiz türü: Bileşik" ya da "Faiz türü: Basit", `tr.loan.kinds` metinleriyle).
- [ ] CB-2 — Faiz türü Basit iken tek cümlelik açıklama eklenir: "Basit faizde eşit taksit ve eşit anapara aynı planı verir; tablodaki bu iki sütun bu yüzden aynıdır." (kesin cümleyi plan yazar; tarafsız dil, spec 0002). Bileşikte bu cümle çıkmaz.
- [ ] CB-3 — Tablo değerleri ve hesap çağrıları değişmez; yalnızca etiket ve not eklenir.

## Preserved behavior
- [ ] PB-1 — Mevcut testlerin assert'leri aynen geçer; hiçbiri değiştirilmez, silinmez ya da atlanmaz (değişmesi gereken bir test çıkarsa DURULUR, plana yazılır ve kullanıcıya sorulur).
- [ ] PB-2 — Arayüz finansal sayı üretmez (BR-1 yaklaşımı): CSV'ye yalnızca sunucudan gelen metin, mevcut biçimlendirme kurallarıyla yazılır; formül enjeksiyon koruması, BOM, noktalı virgül ve ondalık virgül kuralları (spec 0050) aynen geçerli.
- [ ] PB-3 — Tarafsızlık (spec 0002), "varsayıma dayalı" (BR-8) ibaresi ve API sözleşmesi değişmez; `scripts/check` yeşil.

## Out of scope
- Hesap, tablo sütunları, başka karşılaştırma ekranları.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones proposed to the user (not written to `specs/backlog.md` unasked)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
