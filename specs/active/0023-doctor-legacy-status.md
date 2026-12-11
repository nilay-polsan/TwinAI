# Spec 0023 — Doctor: ship edilmiş eski spec'in Status satırı için uyarı vermesin (mini)

- Status: In progress
- Mode: lite
- Plan: `specs/plans/0023-plan.md`
- Self-critique: done
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-11) — `scripts/doctor` her koşuda `specs/done/0017-username-control-chars.md is not marked 'Status: Shipped'` uyarısı veriyor
- Supersedes: yok (`specs/done/` hiçbir zaman düzenlenmez; bu değişiklik yalnızca `scripts/doctor` ve `scripts/selftest` içindir)

## Intent
Spec 0017'nin ship commit'inde `Status` satırı `Approved` kalmış. Spec ship edilmiş ve değişmez olduğu için satır düzeltilemiyor (AGENTS.md kural 7), ama `scripts/doctor` aynı dosya için her koşuda "Shipped işaretli değil" uyarısı veriyor ve bu uyarı gürültü olarak kalıcı. Doctor'ın başka denetimleri zaten "daha önce ship edilmiş spec'ler bir daha yargılanmaz" ilkesine göre çalışıyor (yeni eklenen spec'ler dışında). "Status Shipped mi" denetimi de aynı ilkeye uysun: yalnızca bu dalda `specs/done/` altına yeni eklenen spec'leri yargılasın, eskilere dokunmasın.

## Changed behavior
- [ ] CB-1 — `specs/done/` altında, taban referansa göre yeni eklenmemiş (zaten ship edilmiş) bir spec'in `Status` satırı `Shipped` değilse `scripts/doctor` artık uyarı vermez; bu repoda 0017 için uyarı kaybolur.
- [ ] CB-2 — Doctor'ın "Shipped değil" uyarısının mesajı ve ciddiyeti (yerelde WARN, `--strict`'te aynı kapı kuralı) yeni eklenen spec'ler için aynen kalır.

## Preserved behavior
- [ ] PB-1 — Bu dalda `specs/done/` altına yeni eklenen (ship commit'i henüz taban referansta olmayan; taban HEAD ise izlenmeyen dosya dahil) ve `Status: Shipped` olmayan bir spec için doctor hâlâ `... is not marked 'Status: Shipped'` uyarısını verir.
- [ ] PB-2 — Ship edilmiş spec'lerin değişmezlik denetimi (düzenleme, silme, yeniden adlandırma → kapı) ve yeni ship'lerin kriter denetimi (işaretli ya da `→ moved to` ile taşınmış) bugünkü gibi çalışır; `scripts/selftest`'in mevcut senaryoları, güncellenen "unmarked shipped spec" senaryosu dışında, değişmeden geçer.
- [ ] PB-3 — Doctor'ın diğer denetimlerinin çıktısı (plan tutarlılığı, ikiz spec, numara çakışması, adaptör eşliği) ve çıkış kodu değişmez.

## Out of scope
- `specs/done/0017-username-control-chars.md` dosyasına dokunmak (değişmez).
- Doctor'ın başka denetimlerini ya da ANEW'in diğer araçlarını değiştirmek; `/upgrade` ile gelecek sürüm farkını çözmek (yukarı akışa gidecek bir öneri ayrı iştir).
- Başka ship edilmiş spec'lerin üstbilgisini taramak ya da geçmiş Status hatalarını raporlamak.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-* (UI: before/after screenshots, agent-captured, judged at SHIP)
- [ ] Spec moved to `specs/done/` (immutable there)
