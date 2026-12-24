# Spec 0063 — Borçlanma girdileri oturum boyunca hatırlanır (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0063-plan.md`
- Self-critique: done
- Source: Kullanıcı onayı (Nilay Cezik, 2026-12-24): "başlat" — dört küçük spec önerisi (0060-0063).
- Supersedes: yok
- Depends on: yok (`main`)
- Sensitive area: yok

## Intent
Borçlanma ekranından başka bir ekrana gidip dönünce ya da sayfa yenilenince girilen değerler kayboluyor olmalı (kodda saklama izi yok; BUILD bunu önce teyit eder). Form alanları sekme açık kaldığı sürece hatırlanmalı.

## Changed behavior
- [ ] CB-1 — BUILD ilk adımda mevcut davranışı doğrular: değerler zaten korunuyorsa DURULUR ve raporlanır, spec kapatılmaz.
- [ ] CB-2 — Borçlanma formunun alanları (anapara, oran, dönem, vade, yöntem, faiz türü, başlangıç tarihi) `sessionStorage`'da tek anahtarla (sürümlü, örn. `twin.loan.form.v1`) saklanır ve ekran açılırken geri yüklenir. Hesap **sonucu** saklanmaz; yaşlandırma/erken ödeme alanları bu spec'te yok.
- [ ] CB-3 — Bozuk, eski sürümlü ya da beklenmeyen biçimdeki saklı veri sessizce yok sayılır (varsayılan değerler); depolama kullanılamıyorsa (özel mod, kota) ekran hatasız çalışır.
- [ ] CB-4 — Alan metinleri olduğu gibi saklanır (`normalizeMoney` vb. mevcut okuma kuralları yükleme sonrası da aynen çalışır; saklanan şey ham yazıdır). Sunucuya hiçbir şey gönderilmez; çıkışta (oturum kapatma) saklı form silinir.
- [ ] CB-5 — Testler arası sızıntıyı önlemek için test kurulumuna (setup) depolamayı her testten önce temizleyen satır eklenir; bu bir test altyapısı eklemesidir, hiçbir assert değişmez.

## Preserved behavior
- [ ] PB-1 — Mevcut testlerin assert'leri aynen geçer; hiçbiri değiştirilmez, silinmez ya da atlanmaz (değişmesi gereken bir test çıkarsa DURULUR, plana yazılır ve kullanıcıya sorulur).
- [ ] PB-2 — Arayüz finansal sayı üretmez (BR-1 yaklaşımı): CSV'ye yalnızca sunucudan gelen metin, mevcut biçimlendirme kurallarıyla yazılır; formül enjeksiyon koruması, BOM, noktalı virgül ve ondalık virgül kuralları (spec 0050) aynen geçerli.
- [ ] PB-3 — Tarafsızlık (spec 0002), "varsayıma dayalı" (BR-8) ibaresi ve API sözleşmesi değişmez; `scripts/check` yeşil.

## Out of scope
- Kalıcı (localStorage) saklama, Finansal Simülasyon formu, sonuç saklama, "sıfırla" düğmesi.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones proposed to the user (not written to `specs/backlog.md` unasked)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
