# Spec 0058 — Borçlanma: basit ve bileşik faiz ayrı ayrı hesaplanır (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0058-plan.md`
- Self-critique: done
- Source: Kullanıcı isteği (Nilay Cezik, 2026-12-23): canlı ekranı gördükten sonra istenen düzeltme.
- Supersedes: yok
- Depends on: yok (`main`)
- Sensitive area: Finansal hesap (BR-1, BR-5, BR-17): her hesap örneği Python Decimal ile bağımsız doğrulanır.

## Intent
Borçlanma bugün tek tür faiz uyguluyor (aylık oran, kalan borç üzerinden). Kullanıcı basit faiz ve bileşik faizin ayrı ayrı hesaplanmasını istedi. Forma "Faiz türü" seçimi eklenir: **Bileşik** (bugünkü hesap, varsayılan, sonuçlar **birebir aynı**) ve **Basit** (düz faiz: faiz yalnızca ilk anaparaya işler, faize faiz yoktur).

## Changed behavior
- [ ] CB-1 — Domain terimi: `InterestKind { Compound, Simple }` (`LoanInput`'a **isteğe bağlı, varsayılan Compound** üye). BR-17 `docs/domain.md`'ye yazılır: Basit = aylık faiz payı her ay ilk anapara × aylık oran (yıllık oran nominal, ÷12, BR-11); toplam faiz = anapara × aylık oran × vade. Bileşik = mevcut hesap.
- [ ] CB-2 — Basit faizde yöntemler: **eşit taksit** ve **eşit anapara** düz faizle aynı planı verir (anapara = anapara/vade, faiz = anapara × aylık oran, taksit sabit); bu bilerek böyle ve arayüzde bir cümleyle söylenir. **Tek ödemeli**: plan, mevcut tek ödemeli davranışının basit faizdeki karşılığıyla (faiz ilk anaparaya) hesaplanır; mevcut bullet zaten ilk anaparaya işliyorsa iki tür aynı sonucu verir ve bu belgelenir (plan, motoru okuyup karar yazar; belirsizse kullanıcıya sorulur).
- [ ] CB-3 — Yalnız `decimal`; `double`/`Math.Pow` yok (BR-1); sistem saati yok (BR-5). Üçüncü ondalık değişmez kuralları (plan toplamları tutarlı) korunur.
- [ ] CB-4 — API: `POST /api/loan/schedule` isteğe bağlı `interestKind` (`compound`|`simple`; yoksa `compound`). Geçersiz değer `invalidInterestKind` hata kodu (alan: `interestKind`). `compound`/yok iken yanıt **bayt bayt aynı**; yanıt `interestKind` alanını yalnızca `simple` iken taşır.
- [ ] CB-5 — Arayüz: forma "Faiz türü" (Bileşik / Basit) seçimi ve her türün tek cümlelik açıklaması; seçim plana, karşılaştırma tablosuna (üç yöntem aynı türle), yıllık özete, yaşlandırmaya ve CSV'ye uygulanır. CSV başlığında tür yazar.
- [ ] CB-6 — Basit faizde **desteklenmeyenler**: erken ödeme (spec 0051) ve efektif yıllık faiz (spec 0053) için ekranda "Basit faizde uygulanmaz" notu çıkar, ilgili uçlar `unsupportedInterestKind` ile reddeder; **sessizce yanlış sayı gösterilmez**. Aynı ekranda iki türü yan yana kıyaslama bu spec'te yok (kullanıcı "tür seçilir" dedi).

## Preserved behavior
- [ ] PB-1 — `interestKind` verilmeyen/`compound` tüm isteklerin sonuçları değişmez; mevcut motor, API ve arayüz testleri aynen geçer.
- [ ] PB-2 — Tarafsızlık (spec 0002): "daha ucuz/kârlı" yok; "fark" dili. BR-7/8 etiketleri bu spec'te dokunulmaz.
- [ ] PB-3 — `scripts/check` yeşil.

## Out of scope
- Gün bazlı basit faiz, değişken oran, iki türü aynı ekranda yan yana gösterme, erken ödeme ve efektif oranın basit faiz karşılığı.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones proposed to the user (not written to `specs/backlog.md` unasked)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
