# Spec 0070 — Bozuk chunk, JSON bağlayan uç noktada ayrıntısız 400 (B-44, mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0070-plan.md`
- Self-critique: done
- Source: `specs/backlog.md` B-44 (spec 0026 review round 1 L-1); kullanıcı onayı: altı spec'e başla (Nilay Cezik, 2026-12-28)
- Supersedes: yok
- Depends on: yok (`main`)
- Sensitive area: yok (yalnızca test; hata yanıtının sızıntı vermediğini sabitler)

## Intent
Development ortamında gerçek Kestrel dinleyicisine bozuk chunk'lı bir gövde, JSON bağlayan bir uç noktaya (`POST /api/auth/login`) gelirse çerçevenin `BadHttpRequestException`'ı ayrıntısız bir 400'e dönmelidir (spec 0026). Bugün bu yol yalnızca `Status == 400` ve `"status":400` ile sınanıyor (`KestrelMalformedChunkTests`, AC-4); yanıtın istisna türü, yığın, yol, başlık ya da çerez sızdırmadığı ve günlüğe bozuk-chunk ayrıntısı yazmadığı sınanmıyor. Bu spec o boşluğu bir testle kapatır; **üretim kodu değişmez**.

## Changed behavior
- [x] CB-1 — `tests/Twin.Web.IntegrationTests/KestrelMalformedChunkTests.cs`: gerçek Kestrel'de (Development), `POST /api/auth/login`'e iki bozuk çerçeveleme (31 bitten büyük chunk boyutu, onaltılık olmayan boyut) gönderildiğinde yanıt: durum 400, `application/problem+json`, gövde alanları tam olarak `status`, `title`, `traceId`, `type`; istisna türü, yığın, yol, başlık/çerez/CSRF adı içermez; günlükte `Bad chunk`, `OverflowException`, `BadHttpRequestException` yoktur. (Test eklenir; var olan hiçbir assert değişmez.)

## Preserved behavior
- [x] PB-1 — Üretim kodu, mevcut testler ve bunların assert'leri aynen kalır.
- [x] PB-2 — `scripts/check` yeşil.

## Out of scope
- Üretim davranışını değiştirmek; yeni uç nokta; Production ortamı (spec 0026 zaten sınıyor).

## Definition of Done
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones proposed to the user
- [x] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [x] Spec moved to `specs/done/` (immutable there)
