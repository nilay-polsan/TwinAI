# Spec 0056 — Borçlanma: geri ödeme yöntemi açıklayıcı olsun (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0056-plan.md`
- Self-critique: done
- Source: Kullanıcı isteği (Nilay Cezik, 2026-12-23): canlı ekranı gördükten sonra istenen düzeltme.
- Supersedes: yok
- Depends on: yok (`main`)
- Sensitive area: yok

## Intent
"Geri ödeme yöntemi" listesinde yalnızca "Eşit taksit / Eşit anapara / Tek ödemeli" yazıyor; ne anlama geldikleri anlaşılmıyor. Seçili yöntemin ne yaptığı forma kısaca açıklanmalı.

## Changed behavior
- [ ] CB-1 — Yöntem seçiminin altında, **seçili yönteme göre değişen** tek cümlelik açıklama görünür (`aria-describedby` ile bağlı, `tr.loan.methodHelp`): eşit taksit = "Her ay aynı tutar ödenir; ilk aylarda faiz payı, sonraki aylarda anapara payı büyüktür."; eşit anapara = "Anapara her ay eşit bölünür; faiz kalan borca işlediği için taksit ay ay azalır."; tek ödemeli = bugünkü hesabın gerçek davranışına uygun cümle (plan, `LoanEngine` bullet davranışını okuyup yazar; doğrulanmamış bir şey yazılmaz).
- [ ] CB-2 — Seçenek metinleri ("Eşit taksit", "Eşit anapara", "Tek ödemeli") **değişmez**; böylece mevcut testler ve karşılaştırma tablosu bozulmaz.
- [ ] CB-3 — Açıklama tarafsızdır (spec 0002): "en ucuz/en iyi" gibi ifade yok; yalnızca ne olduğunu söyler.
- [ ] CB-4 — Aynı açıklamalar Yöntem Karşılaştırma tablosunda başlık ipucu olarak **kullanılmaz** (kapsam dışı).

## Preserved behavior
- [ ] PB-1 — Mevcut testlerin assert'leri aynen geçer; bu spec'in **bilerek** değiştirdiği metin/davranışı sınayan testler dışında hiçbiri değiştirilmez, silinmez ya da atlanmaz. Değiştirilen her test planın "Build notes" bölümünde tek tek sayılır (eski → yeni, neden); bağımsız review bunu ayrıca denetler.
- [ ] PB-2 — API sözleşmesi ve hesap sonuçları, aksi belirtilmedikçe, değişmez; arayüz finansal sayı üretmez (BR-1).
- [ ] PB-3 — `scripts/check` yeşil; tarafsızlık (spec 0002) ve "varsayıma dayalı" (BR-8) ibaresi durur.

## Out of scope
- Yöntemlerin hesabı, yeni yöntem eklemek, karşılaştırma tablosu.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones proposed to the user (not written to `specs/backlog.md` unasked)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
