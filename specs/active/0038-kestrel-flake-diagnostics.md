# Spec 0038 — Kestrel gövde sınırı testi CI'da düşüyor: teşhis ve kalıcı düzeltme (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0038-plan.md`
- Self-critique: done
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-18) — PR 0034 ve 0035 CI'ında `KestrelBodyLimitTests.A_Five_Megabyte_Chunked_Body_Is_Refused_And_The_Server_Reads_Hardly_More_Than_The_Limit` iki koşuda da `KeyNotFoundException` ile düştü; yerelde (Windows) 8/8 geçti
- Supersedes: yok

## Intent
Kestrel gövde sınırı testi Linux CI'da tekrar tekrar düşüyor: test sayaç kaydını bulamıyor, yani 413 uygulamanın sayacı hiçbir bayt okumadan verilmiş. Kanıtlanan kök neden: istemci sunucunun ilk okumasından önce 132 KB üstü ham veri bastığında Kestrel'in kendi ham bayt tavanı (8×sınır+1 KiB = 132096) uygulamanın sayacı tek bayt kaydetmeden `BadHttpRequestException`(413) fırlatır; ürün doğru 413 döner, yalnızca sayaç kaydı olmaz (test tek başına/soğuk sunucuda 5/5 kırmızı, sınıfla yeşil). Önce teşhis ekliyoruz (test aynı sıkılıkta kalır, yalnızca başarısızlık mesajı bilgi taşır); sebep CI'da görününce kalıcı düzeltme yapılır.

## Changed behavior
- [ ] CB-1 — Sayaç kaydı yokken test, `KeyNotFoundException` yerine anlamlı bir hata verir: yanıt durumu, uygulamanın sayaç kaydının olup olmadığı ve Kestrel gövde tavanı mesajda yer alır; 413 var ve sayaç yoksa bunun sunucunun kendi tavanından geldiği mesajda yazılır (doğrudan gözlem değil, bu üçlüden çıkarım). Kayıt varsa ve aralık dışıysa mevcut assert aynen çalışır.
- [ ] CB-2 — Teşhis çıktısının işaret ettiği sebep giderilir ve test kararlı geçer (soğuk sunucuda tek başına ve CI'da); düzeltme testin beklediği değerleri gevşetmez. Düzeltme: istemci ilk 64 KiB'tan sonra yanıtı bekler.

## Preserved behavior
- [ ] PB-1 — `KestrelBodyLimitTests` içindeki hiçbir assert silinmez, atlanmaz ya da gevşetilmez; aralık `[Limit, Limit+1]` ve `Ceiling` aynıdır.
- [ ] PB-2 — Üretim davranışı (413, `requestTooLarge`, sınır sayısı) değişmez; değişiklik testte ve (gerekirse, kanıtla) sayaç/tavan ayarında kalır.

## Out of scope
- Diğer aralıklı backend testleri (`ApiTests`, `AssistantApiTests`, `KestrelMalformedChunkTests`); aynı ailedeler, ama bu spec yalnızca bu testin kök nedenine bakar. Teşhis çıktısı ortak bir neden gösterirse ayrı spec önerilir.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md` (B-74..B-76 kullanılmadı)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
