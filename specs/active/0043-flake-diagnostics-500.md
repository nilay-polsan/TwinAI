# Spec 0043 — Aralıklı 500: entegrasyon testi 500 aldığında sebebini söylesin (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0043-plan.md`
- Self-critique: done
- Source: kullanıcı onayı (Nilay Cezik, 2026-12-18, "onaylıyorum devam et") — entegrasyon testleri aralıklı olarak 500 alıyor (0025 `ApiTests`, 0032 `AssistantApiTests`, 0041 `ApiTests.Api_After_Logout_Protected_Content_Is_Unreachable_Until_Signing_In_Again` 15 sn sürüp 500); sebep hiç görülmedi, çünkü başarısızlık mesajı yalnızca "Expected: OK, Actual: InternalServerError" diyor
- Supersedes: yok

## Intent
Aralıklı 500'lerin kök nedeni bilinmiyor; her seferinde yeniden koşunca geçtiği için aranmadı. Test istemcisi 500 yanıtı aldığında başarısızlık mesajı sebebi taşımalı: istek, geçen süre, yanıt gövdesi ve sunucunun o sırada günlüğe yazdığı istisna. Bu spec yalnızca teşhisi ekler; sebep görününce düzeltme ayrı spec olur. Hiçbir assert değişmez.

## Changed behavior
- [ ] CB-1 — Testlerin `ApiClient` üzerinden gönderdiği her istek, 500 ile dönerse testi hemen bir hata ile durdurur; hata istek yöntemini ve yolunu, geçen süreyi, yanıt gövdesini ve sunucunun yakaladığı son istisna metinlerini içerir. 500 dışındaki yanıtlar dokunulmadan testin eline geçer.

## Preserved behavior
- [ ] PB-1 — Mevcut hiçbir testin assert'i değişmez, silinmez, atlanmaz ya da gevşetilmez; hiçbir test bir 500'ü beklemediği için (kod taramasıyla doğrulandı) tam `scripts/check` yeşil kalır.
- [ ] PB-2 — Üretim kodu (`src/`) değişmez; yalnızca `tests/Twin.Web.IntegrationTests` altındaki ortak yardımcı değişir. Ham TCP istekleri ve doğrudan `factory.CreateClient()` ya da ham `HttpClient` kullanan testler etkilenmez.

## Out of scope
- Doğrudan `factory.CreateClient()` kullanan testlerin kapsanması (`CreateDefaultClient` sanal değil; kapsam `ApiClient` ile sınırlı). Sebebin düzeltilmesi (teşhis sonucuna göre ayrı spec). `KestrelMalformedChunkTests` ve diğer Kestrel testlerinin yarışı (0038'de ayrı ele alındı).

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md` (B-89..B-91 kullanılmadı)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
