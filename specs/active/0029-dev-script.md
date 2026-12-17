# Spec 0029 — Yerel çalıştırma betiği: tek komutla veritabanı ve uygulama (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0029-plan.md`
- Self-critique: done
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-17) — "adımları bir betiğe çevir (tek komutla DB ve backend), olur"
- Supersedes: yok

## Intent
Uygulamayı yerelde çalıştırmak şimdi altı elle adım (`docs/development.md`): `.env`, Docker veritabanı, ortam değişkenleri, backend, frontend build. Bir geliştiricinin tek komutla uygulamayı ayağa kaldırıp tarayıcıda açabilmesini istiyoruz. En sık düşülen tuzak da giderilir: Development ortamı verilmezse çerezler `Secure` olur ve http üzerinden giriş çalışmaz.

## Changed behavior
- [ ] CB-1 — `./scripts/dev` `.env` yoksa `.env.example`'dan oluşturur (git'e girmez), değerleri kabuğa aktarır (`;` içeren bağlantı dizesi dahil), veritabanını sağlıklı olana kadar başlatır, ön yüz paketi yoksa derler ve backend'i `http://localhost:5080` adresinde `ASPNETCORE_ENVIRONMENT=Development` ile çalıştırır.
- [ ] CB-2 — `./scripts/dev stop` veritabanı konteynerini durdurur ve kaldırır; veri hacmi silinmez.
- [ ] CB-3 — `./scripts/dev --rebuild` ön yüz paketini var olsa da yeniden derler. Bilinmeyen bir seçenek kullanımı yazar ve sıfırdan farklı kodla çıkar.

## Preserved behavior
- [ ] PB-1 — `scripts/check`, `doctor`, `selftest` ve diğer ANEW betikleri değişmez; `docs/development.md`'nin elle adımları geçerli kalır.
- [ ] PB-2 — `.env` içindeki gerçek değerler hiçbir yere yazılmaz ve yazdırılmaz; mevcut bir `.env` asla ezilmez.

## Out of scope
- Üretim dağıtımı, HTTPS, parola üretimi (`.env.example`'daki yer tutucular yalnızca yerel geliştirme içindir).
- Windows'ta saf PowerShell/cmd sürümü (betik POSIX `sh`; Git Bash ile çalışır, ANEW betikleriyle aynı).

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
