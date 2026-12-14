# Spec 0024 — Asistan sayı denetimi: çift yönlü denetim karakterleri (mini)

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0024-plan.md`
- Self-critique: done
- Source: backlog B-36 (spec 0022, VERIFY round 1 F-1); kullanıcı talebi (Nilay Cezik, 2026-12-14: "4 spec daha", PR aşamasına kadar genel onay)
- Supersedes: yok

## Intent
Asistan yanıtındaki her sayı senaryonun saklı bir değerine eşit olmak zorundadır (spec 0009, R-2). Çift yönlü denetim karakterleri (U+202E "sağdan sola geçersiz kıl" gibi) biçim karakteri (Cf) olduğundan sayı denetimi onları yok sayar ve rakamları "göründüğü gibi" okur; oysa ön yüz bu karakterleri işlerse kullanıcı başka bir sayı görür (`820.000.000` yerine `000.000.028`). Bu iş, rakam içeren bir yanıtta bu karakterlerden birini reddederek denetlenen sayı ile ekranda okunan sayının aynı olmasını sağlar.

## Changed behavior
- [x] CB-1 — Yanıt metni en az bir ASCII rakam içeriyorsa ve çift yönlü denetim karakterlerinden birini içeriyorsa (U+061C, U+200E, U+200F, U+202A–U+202E, U+2066–U+2069) metin, sayıları saklı değerlere eşit olsa bile reddedilir ve sabit "veri yok" yanıtı döner (sayı ve referans yok).
- [x] CB-2 — Karakter metnin başında, sonunda, bir sayının içinde ya da sayıdan uzakta olsa da aynı sonuç geçerlidir (geçersiz kılma ve izolasyon karakterleri, sonraki tüm rakamların görünümünü değiştirir); tek senaryolu ve karşılaştırma asistanı aynı denetimi kullanır.

## Preserved behavior
- [x] PB-1 — Rakam içermeyen bir yanıt (örn. `Veri bulunamadı <U+202E>`), bu karakterler yüzünden ek bir ret almaz; sayı denetiminin bugünkü sonucu geçerlidir.
- [x] PB-2 — Diğer biçim karakterleri bugünkü gibi yok sayılır: `82<U+200B>0.000.000` (sıfır genişlikli boşluk) ve `820<U+200D>.000.000` saklı değer iken kabul edilir; yeni bir ret oluşmaz.
- [x] PB-3 — Mevcut sayı denetimi testlerinin hiçbir assert'i değişmez ya da zayıflamaz (yalnızca yeni testler eklenir); `scripts/check` yeşil.

## Out of scope
- Rakam içermeyen ama sözcükle yazılmış sayı içeren yanıtta (`sekiz yüz yirmi`) çift yönlü karakter: sözcük taraması ayrı iştir (B-31 ile birlikte ele alınır); ship'te B-38 olarak kaydedilir.
- B-24 (senaryo adındaki görünmez karakterler, spec 0025) ve ön yüzün bu karakterleri nasıl işlediği.
- Çift yönlü karakterlerin yok sayılması: bu spec reddeder, kabul edip temizlemez (güvenli yön).

## Kararlar (Claude önerisi, genel onay: Nilay Cezik, 2026-12-14)
- K-1 — Reddet, temizleme: ekranda okunan sayı denetlenen sayıyla aynı olmalı; kabul edip karakteri silmek "görüneni" değil "yazılanı" doğrular.
- K-2 — Yalnızca rakam varsa ret: Arapça/İbranice metin ya da yön işareti taşıyan ama sayı içermeyen yanıt zarar görmez (yanlış ret en aza iner). Karakter sayıdan uzakta olsa da reddedilir, çünkü U+202A–202E ve U+2066–2069 sonraki tüm rakamları etkiler.
- K-3 — Küme: B-36'daki U+202A–202E, U+2066–2069, U+061C; ek olarak U+200E ve U+200F (LRM, RLM; komşu ayraçların görsel sırasını değiştirir). Yanlış ret riski küçük; kümenin dışında bırakılan başka bidi karakteri yoktur.

## Definition of Done
- [x] `scripts/check` green (CHECK GREEN (full, 8 steps, 206 s))
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [x] Spec moved to `specs/done/` (immutable there)
