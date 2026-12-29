# Spec 0078 — Kestrel "bağlantı kopar" testinde sabit bekleme yerine sınırlı bekleme (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0078-plan.md`
- Self-critique: done
- Source: CI kırılması 2026-12-29 (PR #78, `KestrelMalformedChunkTests.A_Client_That_Drops_The_Connection_In_The_Middle_Of_A_Chunk_…`, `Assert.Contains() Failure: Filter not matched in collection`, test satırı 298); kullanıcı onayı: bu korunan testin yalnızca bekleme mekanizmasının değişmesi (Nilay Cezik, 2026-12-29, "evet")
- Supersedes: yok
- Depends on: yok (`main`)
- Sensitive area: yok (yalnızca test zamanlaması)

## Intent
`A_Client_That_Drops_The_Connection_In_The_Middle_Of_A_Chunk_Gets_No_Error_Answer_And_The_Server_Stays_Up` testi bağlantıyı bir chunk'ın ortasında koparır, sabit 1,5 saniye bekler, sonra günlükte iptal edilen isteğin 499 ile bittiğini arar. Yüklü bir CI koşucusunda Kestrel iptal edilen isteği 1,5 saniyede henüz kapatmamış olabiliyor ve 499 satırı günlükte yoktu, test kırıldı. (Mekanizma kod okumasıyla çıkarıldı, kanıtlanmış değil.) Bu spec sabit beklemeyi, **499 satırı görünene kadar sınırlı bir beklemeyle** değiştirir. **Hiçbir assert değişmez**; **üretim kodu değişmez**.

## Changed behavior
- [ ] CB-1 — `tests/Twin.Web.IntegrationTests/KestrelMalformedChunkTests.cs`: sabit `Task.Delay(1500)` yerine, "Request finished … /api/_test/raw - 499 - - " günlük satırı görünene kadar 100 ms aralıkla yoklanır, en çok 15 saniye. Süre dolarsa bekleme sessizce biter ve var olan `Assert.Contains` kendi hata iletisiyle kırılır; yokluk hiçbir yerde kabul edilmez.

## Preserved behavior
- [ ] PB-1 — Testin tüm assert'leri aynen kalır, hiçbiri zayıflatılmaz, silinmez ya da atlanmaz: sonraki isteğin 200 dönmesi, günlükte `500` satırı olmaması, 499 satırının varlığı, `problem+json` olmaması. 499 koşulu yalnızca bir yardımcı yönteme (`IsDroppedRequestFinished`) çıkarılır, koşulun metni aynıdır.
- [ ] PB-2 — Üretim kodu ve sınıftaki başka testler (özellikle bir şeyin OLMADIĞINI doğrulayanlar) aynen kalır. `scripts/check` yeşil.

## Out of scope
- Başka testlerin zamanlaması; üretim davranışı; `scripts/selftest` kararsızlığı (spec 0073 kapatıldı).

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones proposed to the user
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
