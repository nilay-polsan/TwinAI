# Spec 0027 — Çerçevenin istek satırı senaryo kimliğini Console'a yazmasın (mini)

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0027-plan.md`
- Self-critique: done
- Source: backlog B-33 (spec 0022 review round 1; `tests/Twin.Web.IntegrationTests/AssistantConsoleOutputTests.cs`); onay: Nilay Cezik, genel onay PR aşamasına kadar, 2026-12-14
- Supersedes: 0022/R-6 ve A-3'ün "çerçevenin istek satırı bilinen sınırdır" kısmı (`specs/done/` düzenlenmez; yeni davranış bu spec'te)

## Intent
ASP.NET Core'un `Microsoft.AspNetCore.Hosting.Diagnostics` kategorisi her istek için `Request starting … /api/scenarios/<kimlik>/assistant` ve `Request finished …` satırlarını bilgi düzeyinde `Console`a yazıyor; senaryo kimliği böylece uygulamanın kendi kodu yazmadığı halde çıktıya düşüyor ve test bu biçimi bilerek yok sayıyor (spec 0022, A-3). Kimlik, günlük ve konsol çıktılarına girmemeli (docs/security.md). Bu satırlar kapatılır; uyarı ve üstü (hata, yavaş istek) yazılmaya devam eder.

**Karar ve öneri (self-critique):** seçenekler (a) bu kategoriyi `Warning`e çekmek, (b) satırı olduğu gibi bırakıp belgelemek, (c) yola göre süzen özel ara katman. Öneri (a): tek satırlık, testlenebilir, kimliği her yerden (Console, `ILogger` sağlayıcıları) kapatır. Bedeli: istek başı/sonu bilgi satırları kalmaz (erişim günlüğü). Bu bedel kabul: erişim günlüğü gerekirse kimliksiz, ayrı bir spec'le (yol şablonu `{id}` ile) eklenir. (b) açığı sürdürür; (c) kırılgan ve gereksiz karmaşıktır. Hassas alan 3 (AI asistan çıktısı): üretim kodu tek satır; yine de bağımsız review yapılır.

## Changed behavior
- [x] CB-1 — Asistan isteği sırasında (tek senaryo ve karşılaştırma) ne `Console` çıktısında ne uygulamanın `ILogger` kayıtlarında senaryo kimliği geçer; `Request starting/finished` yol satırı da yoktur. `AssistantConsoleOutputTests` kimlik için artık yol istisnası tanımaz.
- [x] CB-2 — `Microsoft.AspNetCore.Hosting.Diagnostics` kategorisinde `Information` ve altı yazılmaz; `Warning` ve üstü yazılmaya devam eder (kanıt: kategori adıyla yazılan bilgi kaydı düşer, uyarı kaydı kalır).

## Preserved behavior
- [x] PB-1 — `AssistantConsoleOutputTests` içindeki diğer tüm assert'ler aynen kalır (senaryo adı, soru, sağlayıcı metni yok; iki yoklama satırı yakalanır, test boş geçemez).
- [x] PB-2 — Uygulamanın kendi günlük kayıtları (başka kategoriler) ve hata yanıtları değişmez; `scripts/check` içindeki mevcut entegrasyon testleri değişmeden geçer.

## Out of scope
- Kimliksiz erişim günlüğü eklemek (ayrı spec, gerekirse).
- Başka kategorilerin (Routing, Kestrel, EF Core) seviyelerini değiştirmek; `Console` dışındaki dağıtım günlüğü altyapısı.
- Gerçek sağlayıcı (B-1).

## Definition of Done
- [x] `scripts/check` green (CHECK GREEN (full, 8 steps, 172 s))
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Criterion ↔ evidence table complete for CB-* **and** PB-* (UI: before/after screenshots, agent-captured, judged at SHIP)
- [x] Spec moved to `specs/done/` (immutable there)
