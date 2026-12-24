# Spec 0064 — Tablo taşması: yıllık tablo kesilmesi ve telefonda kaydırma ipucu (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0064-plan.md`
- Self-critique: done
- Source: Canlı doğrulama bulguları (2026-12-24, main) ve kullanıcı onayı (Nilay Cezik): bulgular için küçük düzeltme spec'leri açılması.
- Supersedes: yok
- Depends on: yok (`main`)
- Sensitive area: yok

## Intent
Canlı doğrulamada (ekran görüntüleri `C:\Users\ncezik\AppData\Local\Temp\claude\s\082095313645\scratchpad\verify`, örn. `yearly-viewport-1024.png`, `compare-viewport-390.png`): (1) yıllık özet tablosu 1024 px genişlikte sağdan kesiliyor, "Dönem sonu kalan (TRY)" sütunundaki sayılar yarıda bölünüyor (`74.204,7`); (2) telefonda (390 px) karşılaştırma ve ödeme planı tabloları kendi içinde yatay kaydırılıyor ama kaydırılabildiğini gösteren hiçbir ipucu yok.

## Changed behavior
- [ ] CB-1 — Yıllık özet tablosu 1024 px ve üstünde hiçbir sayıyı ortadan bölmez: tablo kartına sığar ya da bütün olarak kaydırılır ve kesim sütun sınırındadır. Kök neden BUILD'de ekran görüntüsüyle tespit edilir (sütun genişliği, `whitespace-nowrap`, kart doluluğu) ve plana yazılır.
- [ ] CB-2 — Yatay kaydırılan tüm borçlanma tabloları (ödeme planı, yıllık özet, yöntem karşılaştırma, yaşlandırma) 1024 px altında (`lg` altı) tablonun altında, yalnızca dar ekranda görünen tek cümlelik bir ipucu taşır ("Tabloyu yana kaydırarak tüm sütunları görebilirsiniz."). `lg` ve üstünde ipucu görünmez. Ortak bileşen/sınıf kullanılır; tekrar yok.
- [ ] CB-3 — İpucu satır içi stil ya da betik gerektirmez (yalnızca Tailwind sınıfı); `lg` ve üstünde `hidden`.
- [ ] CB-4 — Her iki düzeltme için önce/sonra ekran görüntüsü (1024 ve 390 px) plana yazılır; BUILD kendi uygulamasını ayrı porta ve kendi Postgres konteynerine kurar, kullanıcının `twinai-db-1`, minio ve 5080/5432 kaynaklarına dokunmaz.

## Preserved behavior
- [ ] PB-1 — Mevcut testlerin assert'leri aynen geçer; hiçbiri değiştirilmez, silinmez ya da atlanmaz (değişmesi gereken bir test çıkarsa DURULUR, plana yazılır ve kullanıcıya sorulur).
- [ ] PB-2 — Hesaplar, API ve para biçimlendirme değişmez; yalnızca yerleşim ve metin.
- [ ] PB-3 — Stil kuralları: metin >= slate-700, hata metni >= rose-900, beyaz/opak kartlar, satır içi `<style>` yok (CSP `style-src` tanımsız), SVG gradyanları `userSpaceOnUse`; tarafsızlık (spec 0002), BR-8 ibaresi durur; `scripts/check` yeşil.

## Out of scope
- Tabloların sütun içeriği, sayfalama, sanal kaydırma, Simülasyon ekranının tabloları.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones proposed to the user (not written to `specs/backlog.md` unasked)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
