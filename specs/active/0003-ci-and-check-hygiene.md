# Spec 0003 — CI tedarik zinciri denetimi ve check hijyeni

- Status: In progress
- Mode: lite
- Plan: `specs/plans/0003-plan.md`
- Self-critique: done

## Intent
Ekip, `scripts/check` sözleşmesine hem kendi makinesinde hem CI'da güvenmek istiyor. Bugün iki boşluk var. Birincisi, `docs/security.md` "`npm audit` ve `dotnet list package --vulnerable` CI'da çalışır" diyor ama CI'da böyle bir adım yok; bilinen güvenlik açığı olan bir bağımlılık fark edilmeden `main`'e girebilir (B-4'ün kalan kısmı; CI'nın .NET/Node kurulumu 0001 sırasında zaten eklendi). İkincisi, `check`'in biçim denetimi adımı arkasında build süreçleri bırakabiliyor; temiz bir makinede kaynak sızıntısı testi kırmızı çıkabilir (B-10). Başarı: CI, yüksek önem derecesindeki bağımlılık açıklarında kırmızı olur; `check` her profilde arkasında süreç bırakmaz ve bu CI'da taze bir makinede kanıtlanır. Yeni ürün özelliği, uygulama kodu değişikliği, otomatik bağımlılık güncelleme aracı ve zamanlanmış tarama bu dilimde yoktur.

## Requirements
- **R-1 Açık denetimi CI'da.** Her push ve pull request'te, frontend (npm) ve backend (.NET, geçişli paketler dahil) bağımlılıkları bilinen güvenlik açıkları için denetlenir.
- **R-2 Eşik.** Yüksek (High) ve kritik (Critical) önem derecesindeki açık CI'yı kırmızı yapar ve çıktı paketi, sürümü ve önem derecesini adıyla gösterir. Daha düşük dereceler CI'yı kırmaz; çıktıda raporlanır.
- **R-3 Sessiz geçiş yok.** Denetim yapılamazsa (kayıt defterine erişilemedi, araç hata verdi) CI kırmızı olur ve nedeni "denetim yapılamadı" olarak okunur; denetim atlanmış sayılıp yeşil geçilmez.
- **R-4 Yerel check değişmez.** Denetim `scripts/check`'in fast ve full profillerinin parçası değildir; aynı kodla yerel check ağ erişimine ve günün açık veritabanına bağlı sonuç vermez.
- **R-5 Biçim denetimi süreç bırakmaz.** `scripts/check`'in biçim denetimi adımı da diğer .NET adımları gibi build sunucusu veya yeniden kullanılan MSBuild süreci bırakmaz.
- **R-6 Sızıntı testi CI'da.** `scripts/check.conf` değişen bir değişiklikte CI, `./scripts/residue`'u hem fast hem full profilde taze bir makinede koşar ve temiz çıkmasını bekler; `scripts/check.conf` değişmeyen değişikliklerde bu koşu yapılmaz.
- **R-7 Belgeler gerçeği söyler.** `docs/security.md` CI'da çalışan şeyi doğru anlatır; `specs/backlog.md`'den B-4 ve B-10 girdileri bu işin commit'inde silinir (backlog kuralı).

## User experience
none — no user interface.

## Constraints & out of scope
- Sensitive area: yok (motor, veri ayrımı, KVKK veya dış servis gönderimi etkilenmez).
- Uygulama kodu (`src/`, `web/src/`) değişmez; testler zayıflatılmaz.
- Kapsam dışı: zamanlanmış (haftalık) tarama; bilinen açık için istisna/allowlist; otomatik bağımlılık güncelleme (Dependabot vb.); lisans denetimi; kapsayıcı (Docker imajı) taraması.
- `scripts/residue` ve `scripts/check` betiklerinin kendi mantığı değişmez; yalnızca `check.conf` ve CI iş akışı.
- Sızıntı testinin yerel koşusu (fast + full, `Residue: clean` satırı) BUILD'in Done'ının parçasıdır, kabul ölçütü değildir (`docs/testing.md`, Resource hygiene).
- Bölme: önerilmedi; tek spec (iki iş de check altyapısı, ~9 ölçüt) — Nilay Cezik, 2026-12-04.

## Acceptance criteria
- [ ] AC-1 — Bir push ve bir pull request'te CI, npm ve .NET (geçişli) bağımlılık açık denetimini koşar ve sonucu çıktıda gösterir.
- [ ] AC-2 — Yüksek veya kritik dereceli bilinen açığı olan bir npm paketi sürümüyle CI kırmızı olur; çıktı paket adını, sürümü ve derecesini gösterir.
- [ ] AC-3 — Yüksek veya kritik dereceli bilinen açığı olan bir .NET paketi (doğrudan veya geçişli) sürümüyle CI kırmızı olur; çıktı paket adını, sürümü ve derecesini gösterir.
- [ ] AC-4 — Yalnızca düşük veya orta dereceli açıklar varken CI bu adım yüzünden kırmızı olmaz; açıklar çıktıda listelenir.
- [ ] AC-5 — Denetim aracı kayıt defterine erişemediğinde veya hata verdiğinde CI kırmızı olur ve mesaj "denetim yapılamadı" der; yeşil geçilmez.
- [ ] AC-6 — `scripts/check` fast ve full profillerinde denetim adımı yoktur; bu işten önce yeşil olan yerel check aynı kodla yine yeşildir.
- [ ] AC-7 — `scripts/check.conf`'taki biçim denetimi adımı MSBuild yeniden kullanımı kapalı ve build sunucusuz koşar (diğer .NET adımlarıyla aynı hijyen).
- [ ] AC-8 — `scripts/check.conf` değiştiren bir pull request'te CI, residue testini fast ve full profilde koşar ve `Residue: clean` ile geçer; `scripts/check.conf`'u değiştirmeyen bir pull request'te bu koşu yapılmaz.
- [ ] AC-9 — `docs/security.md` CI'daki denetimi doğru anlatır ve backlog'ta B-4 ile B-10 girdileri yoktur.
- [ ] AC-10 — Bu işin dalında `scripts/check` (full) ve `./scripts/doctor --strict` yeşil, CI'daki tüm işler yeşildir.

## Definition of Done
- [ ] Every acceptance criterion mapped to proof (test or reproducible observation)
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Docs / ADRs updated if behavior or architecture changed
- [ ] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | |
| Fix rounds | |
| Review findings: real / noise / deferred | |
| Regressions introduced | |
| Bugs escaped to production | |
