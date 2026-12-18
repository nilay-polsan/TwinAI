# Spec 0038 — Kestrel gövde sınırı testi CI'da düşüyor: teşhis ve kalıcı düzeltme (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0038-plan.md`
- Self-critique: pending (kök neden bu spec'in 1. adımında kanıtlanacak; düzeltme kanıta göre yazılır)
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-18) — PR 0034 ve 0035 CI'ında `KestrelBodyLimitTests.A_Five_Megabyte_Chunked_Body_Is_Refused_And_The_Server_Reads_Hardly_More_Than_The_Limit` iki koşuda da `KeyNotFoundException` ile düştü; yerelde (Windows) 8/8 geçti
- Supersedes: yok

## Intent
Kestrel gövde sınırı testi Linux CI'da tekrar tekrar düşüyor: test sayaç kaydını bulamıyor, yani 413 uygulamanın sayacı hiçbir bayt okumadan verilmiş. Hipotez (kanıtlanmadı): çok hızlı bir bağlantıda Kestrel kendi ham bayt tavanını (8×sınır+1 KiB) uygulamanın sayacından önce aşıyor. Önce teşhis ekliyoruz (test aynı sıkılıkta kalır, yalnızca başarısızlık mesajı bilgi taşır); sebep CI'da görününce kalıcı düzeltme yapılır.

## Changed behavior
- [ ] CB-1 — Sayaç kaydı yokken test, `KeyNotFoundException` yerine anlamlı bir hata verir: yanıt durumu, 413'ün kim tarafından verildiği, uygulamanın sayaç kaydının olup olmadığı ve Kestrel gövde tavanı mesajda yer alır. Kayıt varsa ve aralık dışıysa mevcut assert aynen çalışır.
- [ ] CB-2 — Teşhis çıktısının işaret ettiği sebep giderilir ve test CI'da (Linux) kararlı geçer; düzeltme testin bekledi­ği değerleri gevşetmez.

## Preserved behavior
- [ ] PB-1 — `KestrelBodyLimitTests` içindeki hiçbir assert silinmez, atlanmaz ya da gevşetilmez; aralık `[Limit, Limit+1]` ve `Ceiling` aynıdır.
- [ ] PB-2 — Üretim davranışı (413, `requestTooLarge`, sınır sayısı) değişmez; değişiklik testte ve (gerekirse, kanıtla) sayaç/tavan ayarında kalır.

## Out of scope
- Diğer aralıklı backend testleri (`ApiTests`, `AssistantApiTests`, `KestrelMalformedChunkTests`); aynı ailedeler, ama bu spec yalnızca bu testin kök nedenine bakar. Teşhis çıktısı ortak bir neden gösterirse ayrı spec önerilir.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md` (rezerve B-74..B-76)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
