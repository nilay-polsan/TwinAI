# Spec 0067 — Kayıtlı borç formu oturum bitince ve yeni girişte silinir (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0067-plan.md`
- Self-critique: done
- Source: Kullanıcı onayı (Nilay Cezik, 2026-12-28): "altı spec'e de başla"; 0063 review L-1 ("401'de form silinmiyor") önerisi.
- Supersedes: yok
- Depends on: yok (`main`, spec 0063 merge edildi)
- Sensitive area: yok

## Intent
Spec 0063 yalnızca "Çıkış" düğmesinde kayıtlı borç formunu siler. Oturum sunucu tarafından düşerse (401) ya da aynı sekmede başka biri giriş yaparsa önceki girdiler görünür kalır. Form, oturumla birlikte gitmeli.

## Changed behavior
- [ ] CB-1 — Sunucu 401 döndürüp oturum düştüğünde (giriş uç noktası dışındaki herhangi bir isteğin 401'i) kayıtlı form (`twin.loan.form.v1`) silinir. Sonuç: oturum çerezi olmadan açılan sekmede açılış denetimi (`/api/auth/me`) 401 aldığı için kayıtlı form orada da silinir (oturum yok = form yok).
- [ ] CB-2 — Başarılı her girişte (`login`) kayıtlı form silinir; böylece aynı sekmede giriş yapan başka kullanıcı öncekinin girdilerini görmez. Sayfa yenileyince mevcut oturum çerezi ile açılış (`/api/auth/me`) giriş sayılmaz: form korunur (spec 0063 davranışı).
- [ ] CB-3 — Hatalı girişte (giriş uç noktası 401 döner) form silinmez; yanlış parola kayıtlı formu yok etmez.

## Preserved behavior
- [ ] PB-1 — Mevcut testlerin assert'leri aynen geçer; hiçbiri değiştirilmez, silinmez ya da atlanmaz (değişmesi gereken çıkarsa DURULUR ve kullanıcıya sorulur).
- [ ] PB-2 — "Çıkış"ta silme, depolama hatasının yutulması, form alanlarının dışında hiçbir şeyin saklanmaması (spec 0063) aynen kalır. API ve sunucu kodu değişmez.
- [ ] PB-3 — Tarafsızlık (spec 0002), "varsayıma dayalı" (BR-8) ibaresi ve API sözleşmesi değişmez; `scripts/check` yeşil.

## Out of scope
- Formda kullanıcı adı saklayıp "aynı kullanıcı dönerse koru" mantığı; Finansal Simülasyon formu; "sıfırla" düğmesi.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones proposed to the user (not written to `specs/backlog.md` unasked)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
