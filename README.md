# OrangeHRM -> .NET 8 + MySQL

Pembangunan ulang OrangeHRM 5.9.1 dengan ASP.NET Core dan MySQL. Urutan kerja mengikuti ketergantungan modul pada aplikasi asli:
fondasi data -> platform Core -> master data/user -> PIM -> workflow -> modul bisnis. Status: **fondasi data, platform Core, dan master data Admin (Fase 2) selesai kecuali lampiran job specification, PIM inti (Fase 3), dan WorkflowStateMachine (Fase 4) sudah ditulis**,
dengan satu catatan: kode C# sudah dibangun oleh pemilik repo (perbaikan kompilasi pertama sudah masuk), tetapi `dotnet test` penuh dan kueri terhadap MySQL belum diverifikasi.

## Struktur
| Path | Isi |
|---|---|
| `tools/` | Generator & verifikator (Python): skema, seed, fixture tes, pemeriksa C# |
| `db/schema.sql` | 153 tabel, 176 FK. Nullability/default/panjang/tipe = DDL asli dari migrasi 3.3.3->5.9.1 |
| `db/seed/01_authorization.sql` | role, modul, screen, izin, workflow, konfigurasi |
| `db/seed/02_reference.sql` | negara, provinsi, mata uang, kebangsaan, status cuti, dll. |
| `src/Ohrm.Domain` | 153 entity + konfigurasi + `OhrmDbContext` (dihasilkan, jangan diedit) |
| `src/Ohrm.Core` | Otorisasi, login/password, infrastruktur API, setup instans |
| `src/Ohrm.Api` | ASP.NET Core Web API: sesi cookie, gerbang otorisasi, controller contoh |
| `src/Ohrm.Core.Tests` | xUnit, termasuk paritas dengan fixture emas |
| `docs/findings.md` | Temuan analisis dan semantik yang harus ditiru |

## Menjalankan (di komputer Anda)
    docker compose up -d                                   # MySQL 8.4; memuat schema.sql + kedua seed otomatis saat volume baru (ulang: docker compose down -v)
    dotnet build Ohrm.sln && dotnet test Ohrm.sln          # LANGKAH PERTAMA: kirim error build ke saya bila ada
    OHRM_ADMIN_PASSWORD='Str0ng!Passw0rd' dotnet run --project src/Ohrm.Api -- setup --org "Acme" --country ID --first Ada --last Admin --user admin
    dotnet run --project src/Ohrm.Api                      # lalu: POST /api/v2/auth/login, GET /api/v2/admin/nationalities
Untuk HTTP lokal tanpa TLS set `Session:SecureCookie` ke `false` (cookie `Secure` tidak dikirim lewat HTTP).

## Platform Core yang sudah ada
- **Otorisasi** meniru PHP persis: role terhitung (base + ESS + ProjectAdmin + HiringManager + Interviewer + Supervisor + Reviewer), izin = OR atas semua role;
  screen tak terdaftar terbuka, screen terdaftar tanpa baris role ditolak; gerbang API mengabaikan `self`. Endpoint tanpa atribut = ditolak.
- **Login**: bcrypt biaya 12, MD5 3.x di-upgrade saat login pertama, urutan cek PHP (kredensial, aktif, punya karyawan, tidak terminasi), catatan `ohrm_login`.
- **Sesi**: cookie HttpOnly, idle 30 menit, divalidasi tiap request terhadap perubahan user.
- **API**: amplop `{data, meta, rels}`, error `{error:{status,message,data}}`, `limit/offset/sortField/sortOrder`.
- **Setup**: `SetupService` membuat organisasi, admin `0001`, user admin (perintah CLI di atas).
- **Fase 2 (Admin)**: pohon organisasi `Subunit` (nested set; SQL-nya dibuktikan dengan 36.000 operasi acak di `tools/verify/nested_set_sim.py`),
  `JobTitle` (hapus lunak, nama bisa dipakai ulang setelah dihapus), `EmploymentStatus`, `JobCategory`, dan `User` (kebijakan password, role harus assignable,
  hapus lunak, tidak bisa menghapus diri sendiri atau Admin aktif terakhir). Endpoint: `/api/v2/admin/{subunits,job-titles,employment-statuses,job-categories,users}`.
- **Fase 2 (sisa master data)**: `nationalities`, `education`, `licenses`, `languages`, `memberships` (CRUD nama unik, `NamedService<T>`), `skills`, `locations` (filter name/city/countryCode, jumlah karyawan),
  `pay-grades` (+ `/{id}/currencies`, `/{id}/allowed-currencies`), `work-shifts` (jam/hari dihitung server, penugasan karyawan), `organization` (GET/PUT).

## Pengerasan dibanding aplikasi PHP
Perbandingan MD5 lama konstan-waktu dan eksak (PHP memakai `==` longgar); waktu login user tak dikenal disamakan; `sortField` whitelist dan `limit` dibatasi;
pemeriksaan `Origin`/`Sec-Fetch-Site` + SameSite untuk CSRF; pembatasan laju login (10/menit/IP); password setup tidak lewat argumen CLI.
Di balik reverse proxy, atur `ForwardedHeaders` agar pembatas laju melihat IP klien asli (belum dikonfigurasi).

## Status verifikasi (jujur)
- **Terverifikasi di lingkungan pembuat (Python):** skema (0 error struktural; 923 kolom == DDL migrasi), seed (0 orphan; 199/199 API == route PHP; 0 NULL pada kolom NOT NULL;
  roundtrip SQL 9/9), fixture emas, dan pemeriksa statis C# (kurung seimbang, DbSet, properti entity, namespace, jalur properti LINQ; teruji lewat mutasi).
- **Belum terverifikasi:** `dotnet build`, `dotnet test`, MySQL asli. Risiko yang saya ketahui: terjemahan LINQ Pomelo pada beberapa kueri, perilaku `$2y$` di BCrypt.Net,
  dan kecocokan nama API paket NuGet. `EfPermissionStore`, `EfRoleFacts`, `LoginService`, `SetupService` tidak punya tes (butuh MySQL; rencana: Testcontainers).
- Tes paritas membandingkan C# dengan implementasi Python yang saya tulis dari pembacaan PHP yang sama, jadi menangkap kesalahan implementasi, bukan salah baca.

- **Fase 3 (PIM inti)**: `/api/v2/pim/employees` (daftar terfilter role, detail, buat, hapus), `/{empNumber}/personal-details`, `/{empNumber}/job-details`,
  `/{empNumber}/terminations` (POST terminasi, DELETE aktifkan kembali, GET/PUT `/{id}`), `/{empNumber}/supervisors` dan `/subordinates` (CRUD), `/{empNumber}/report-to/allowed`, `/employees/count`,
  `reporting-methods`, `termination-reasons`. Pelingkupan data: diri sendiri selalu boleh, Admin semua karyawan, Supervisor bawahan langsung, ESS tidak ada (422 bila ditolak). Sudah dibandingkan dengan OrangeHRM 5.9.1, lihat `docs/findings.md` bagian 6.
- **Irisan vertikal pertama** (login -> daftar karyawan terfilter role): `POST /api/v2/auth/login` lalu `GET /api/v2/pim/employees`. Sudah tersambung di kode, belum pernah dijalankan.
- **Fase 4 (WorkflowStateMachine)**: `Ohrm.Core/Workflow`. `WorkflowStateMachineService` (port `AccessFlowStateMachineService`/`Dao` OrangeHRM 5.9.1: aksi yang diizinkan, `IsActionAllowed`, `GetNextState`, state yang dapat ditindak,
  simpan/hapus rekaman, ganti nama role) dan `UserWorkflowService` (port bagian workflow `BasicUserRoleManager`: gabungan semua role pengguna, penyaringan role per karyawan, prioritas aksi).
  Konstanta workflow dan aksi dicocokkan dengan entity PHP. Tidak ada endpoint HTTP (aslinya juga tidak ada); modul email notifikasi Leave, Time/Attendance/Recruitment/Claim memakainya nanti.
- **Fase 5A (konfigurasi Leave)**: `/api/v2/leave/leave-types` (hapus lunak, nama unik termasuk yang terhapus), `/holidays` (ekspansi hari libur berulang per tahun), `/workweek` (model default/indexed),
  `/leave-period` dan `/leave-periods` (riwayat periode, perhitungan periode dengan aritmetika tanggal PHP, aktivasi menu Leave saat pertama didefinisikan). Dicocokkan dengan OrangeHRM 5.9.1.
- **Fase 5B (entitlement)**: `/api/v2/leave/leave-entitlements` (daftar dengan meta `sum`, `model=default|summary`, buat satu karyawan atau massal, ubah, hapus, `{id}/validation/entitlements`),
  `/employees/{empNumber}/leave-entitlements` dan `/employees/leave-entitlements`; layanan saldo dan penyesuaian entitlement saat periode berubah (FIFO). Dari OrangeHRM 5.9.1.
- **Fase 5 (Leave)**: konfigurasi (jenis cuti, hari libur, minggu kerja, periode cuti), entitlement dan saldo, permohonan cuti (ajukan, assign, daftar, aksi, massal, komentar, per hari cuti, tumpang tindih), jenis cuti yang memenuhi syarat, laporan, dan `employees/leaves`.
  Semua dari OrangeHRM 5.9.1; yang belum: email notifikasi.

## Belum dikerjakan
Lampiran spesifikasi job title (`JobSpecificationAPI`, butuh penyimpanan file), sisa PIM (kontak, kontak darurat, tanggungan, imigrasi, pendidikan, skill, dll.),
Country/Province (tidak ada API-nya di seed), daftar "allowed supervisors/subordinates", pelingkupan role selain Admin/Supervisor/ESS,
Leave/Time/Attendance/Recruitment/Performance/Claim, Buzz/Dashboard/Directory, LDAP/OIDC/OAuth, frontend React. Lihat `docs/findings.md` bagian 5 untuk yang sengaja ditunda.
