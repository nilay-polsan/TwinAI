# Spec 0028 — selftest: residue senaryosunun sahte işlem numaraları gerçek PID ile çakışmasın (mini)

- Status: In progress
- Mode: lite
- Plan: `specs/plans/0028-plan.md`
- Self-critique: done
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-14) — PR #32 (spec 0027) CI'ında `scripts/selftest` "residue: a child of a live baseline process is not check's" senaryosu 4 satır kırmızı; yerelde ve diğer CI koşularında yeşil
- Supersedes: yok

## Intent
`scripts/selftest`'in residue senaryosu sahte bir `ps` çıktısı kullanır (işlem numaraları 4242–4247 ve 9999). `scripts/residue` kendi kabuğunun PID'ini ve atalarını "check'in kendisi" sayar; gerçek kabuk PID'i sahte numaralardan biriyle (örn. 4244) çakışırsa sahte işlem kendi atası sayılır ve senaryo yanlış kırmızı verir. Çakışma runner'ın PID sırasına bağlı olduğundan test aralıklı kırılır (Docker'da `ns_last_pid=4241` ile üretildi). Sahte numaraları gerçek bir PID'in ulaşamayacağı aralığa taşıyarak testi kararlı yapmak istiyoruz.

## Changed behavior
- [ ] CB-1 — `scripts/selftest`'in residue senaryosundaki sahte işlem numaraları Linux'ta bir gerçek PID'in alabileceği en büyük değerin (`pid_max` ≤ 4 194 304) üstündedir; senaryo, `residue` kabuğunun PID'i ne olursa olsun aynı sonucu verir.

## Preserved behavior
- [ ] PB-1 — Senaryonun assert'leri (`exits`, `has`, `hasnt` ve mesajları) anlamca aynıdır: yalnızca sahte numaralar değişir; hiçbir assert silinmez, atlanmaz ya da gevşetilmez.
- [ ] PB-2 — `scripts/residue` ve diğer ANEW araçları değişmez; `scripts/selftest`'in diğer senaryoları aynen geçer (589 geçti, 0 başarısız).

## Out of scope
- `scripts/residue`'in ata hesabını değiştirmek (davranışı doğru; yalnızca test verisi çakışıyor).
- `/upgrade` ile gelecek yukarı akış farkı: `scripts/selftest` ANEW'in yukarı akış dosyasıdır, bir sonraki yükseltme bunu ezebilir; yukarı akışa öneri ayrı iştir.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
