# Spec 0026 — Development'ta çerçevenin bağlayıcı 400'ü istisna ayrıntısı taşımasın (mini)

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0026-plan.md`
- Self-critique: done
- Source: backlog B-27 (spec 0020, VERIFY round 1); onay: Nilay Cezik, 2026-12-14 (genel onay: PR aşamasına kadar)
- Supersedes: yok

## Intent
Development ortamında bozuk JSON ya da boş gövde (örn. `/api/auth/login`) çerçevenin kendi 400'üne yol açıyor ve yanıt geliştirici istisna sayfasının ProblemDetails biçimini alıyor: `title` istisna türü, `exception.details` yığın izi, istek başlıkları (CSRF belirteci ve çerezler dahil), yol ve uç nokta adı. Ölçüldü (spec 0026 planı, adım 0): Production aynı istekte ayrıntısız `{type, title:"Bad Request", status:400, traceId}` veriyor. Development yanıtı da aynı ayrıntısız biçimi versin; yığın izi ve başlık dökümü yalnızca beklenmeyen (sunucu) hatalarda görünsün, istemcinin yaptığı hatada değil. Başarı: bağlayıcı 400'ü iki ortamda aynı, ayrıntısız; Production değişmez.

## Changed behavior
- [x] CB-1 — Development'ta JSON bağlayan bir uçta (`/api/auth/login`) bozuk JSON ve boş gövde 400 `application/problem+json` verir; gövde yalnızca `type`, `title` ("Bad Request"), `status` ve `traceId` alanlarını taşır: istisna türü, yığın izi, başlıklar (CSRF belirteci, çerez), yol, uç nokta adı ve çerçevenin `detail` metni yoktur.
- [x] CB-2 — Aynı iki istekte Development yanıtının durum kodu, içerik türü ve alan adları Production yanıtıyla aynıdır (`traceId` değeri hariç).

## Preserved behavior
- [x] PB-1 — Production'da aynı iki istek bugünkü gibi 400 `{type, title:"Bad Request", status, traceId}` verir (bugüne kadar sınanmamıştı; yeni test bugünkü davranışı sabitler).
- [x] PB-2 — Development'ta çerçeveye ait olmayan beklenmeyen bir istisna (örn. `InvalidOperationException`) geliştirici istisna sayfasını/ayrıntısını bugünkü gibi gösterir (geliştirme aracı kalır) ve 500 verir.
- [x] PB-3 — Spec 0012/0018/0020 davranışı: sınır aşımı 413 `requestTooLarge`, bozuk parça çerçevesi 400 `requestBodyInvalid`, geçerli gövdeler 200; mevcut testler değişmeden yeşildir.
- [x] PB-4 — Geçerli girişler (giriş, kaydetme) bugünkü gibi çalışır.

## Out of scope
- Production'ın `UseExceptionHandler` davranışı (değişmez); beklenmeyen hataların Development'ta ayrıntı göstermesi (istenen geliştirme aracı).
- Günlük (log) satırlarındaki çerçeve ayrıntıları; B-33; arayüz.
- Önerilen tasarım (A-1): düzeltme yalnızca Development'ta devreye giren, `BadHttpRequestException` yakalayıp durum kodunu bırakan ve ayrıntısız gövdeyi mevcut `UseStatusCodePages`'e bırakan bir ara katmandır. Gerekçe: Production'a dokunmaz (PB-1), çerçevenin 4xx istisnasını (istemci hatası) beklenmeyen hatadan ayırır (PB-2). Seçenek B (her ortamda) reddedildi: Production'da değişiklik riski, kazanç yok.

## Definition of Done
- [x] `scripts/check` green (CHECK GREEN (full, 8 steps, 263 s))
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [x] Spec moved to `specs/done/` (immutable there)

## Self-critique
- Varsayım: `BadHttpRequestException` yalnızca istemci hatasını (4xx) taşır (`StatusCode` 400–499); sunucu hatası olarak atılan başka istisnalar bu ara katmana takılmaz. Ara katman yalnızca yanıt başlamamışsa ve istemci kopmamışsa devreye girer (spec 0020 R-5 ile aynı).
- Kırılma noktası: ara katmanın sırası. Gövde sınırı ara katmanından dışta olmalı (413 ve bozuk çerçeve 400'ü önce o yakalar, PB-3) ve Development istisna sayfasının içinde olmalı. Test PB-3 ile sınanır.
- Ölçüm dışı: çerçevenin 4xx istisnası olmayan, 400 veren yol yok; kapsam bu ikisiyle (bozuk JSON, boş gövde) sınanır.
