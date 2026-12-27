# Serah-terima pekerjaan (untuk melanjutkan di percakapan baru)

Pembangunan ulang OrangeHRM 5.9.1 dengan ASP.NET Core 8 dan MySQL (EF Core Pomelo). Aturan utama pemilik repo: **semua perilaku harus sama dengan kode PHP OrangeHRM 5.9.1; jangan berinisiatif membuat aturan sendiri.**
Perbedaan yang sengaja diambil dicatat di `docs/findings.md` (bagian bernomor).

## Menyiapkan lingkungan kerja (lingkungan sandbox bisa ter-reset)
1. `git clone https://github.com/ArieSandjaya/NewHRIS.git` (push butuh token dari pemilik; jangan simpan token di konfigurasi git).
2. Sumber acuan: `git clone --depth 1 --branch 5.9.1 https://github.com/orangehrm/orangehrm.git ohrm591` (plugin ada di `ohrm591/src/plugins`, migrasi/seed dasar di `ohrm591/installer/Migration`).
3. .NET: `apt-get update && apt-get install -y dotnet-sdk-8.0`. NuGet tidak terjangkau dari sandbox, jadi `dotnet build` penuh tidak bisa; pemilik repo yang membangun dan mengirim error.
4. Verifikasi logika murni tanpa NuGet: `bash tools/offline_verify/run.sh` (kompilasi kelas murni dengan kompiler C# langsung + xunit tiruan; saat ini 192 tes lolos). `python3 tools/csharp_check.py .` hanya pemeriksa statis ringan.
5. Setiap pekerjaan selesai: commit dan push ke `main` (instruksi pemilik). Pekerjaan yang belum dibuild sebaiknya ke branch `wip/...`.

## Cara bekerja yang hemat dan benar
- Baca PHP secara terarah (`sed -n '/function X/,/^    }/p'`), jangan cetak berkas utuh; tulis kode segera setelah membaca (hasil bacaan lama terhapus dari konteks).
- Setiap bagian: port dari PHP, uji logika murni, jika ada tes PHP bawaan (`ohrm591/src/plugins/*/test`) turunkan kasusnya menjadi tes pembanding (contoh: `UpstreamOverlapTests`, `UpstreamHolidayTests`).
- Cocokkan nama API dengan seed (`db/seed/01_authorization.sql`, atribut `[LegacyApi(@"OrangeHRM\\...API")]`).
- Parameter "plain ParamRule" di PHP bersifat WAJIB; yang opsional memakai `notRequiredParamRule`.

## Konvensi kode
- `Ohrm.Core` (layanan, tanpa ASP.NET), `Ohrm.Api` (controller, `CurrentUser.GetActorAsync`), `Ohrm.Domain` (entity dan konfigurasi EF dibangkitkan dari skema), `Ohrm.Core.Tests`.
- Nama entity yang bentrok dengan namespace memakai alias: `using LeaveRow = Ohrm.Domain.Entities.Leave;`, `MailRow` untuk entity `Mail`; namespace email adalah `Ohrm.Core.Mailing`, bukan `Ohrm.Core.Mail`. (Masalah ini tidak terdeteksi `csharp_check.py`.)
- Daftar: `ListQuery.Parse(limit, offset, sortField, sortOrder, allowedAliases, defaultAlias, allowUnlimited, defaultDescending)`; sort field memakai alias PHP (`n.name`, `employee.lastName`).
- Respons: `ApiResponse.Ok(data)`, `ApiResponse.List(items,total)`, `new ApiEnvelope<T>(data, meta, new List<object>())`.
- Akses karyawan: `EmployeeAccessService` (diri sendiri selalu boleh, Admin semua, Supervisor bawahan langsung; ditolak = 422 untuk parameter, 403 untuk entitas Leave).
- Workflow: `WorkflowStateMachineService` + `UserWorkflowService` (Fase 4). Id workflow: 0 timesheet, 1 attendance, 2 recruitment, 3 employee, 4 leave, 5 review, 6 self review, 7 claim.

## Status fase
- Fase 0-2 (fondasi, Core, Admin): selesai. Subunit/JobTitle/EmploymentStatus/JobCategory/User dari sesi awal masih memakai `sortField` nama pendek dan belum dibandingkan ulang dengan PHP.
- Fase 3 (PIM inti): selesai, sudah dibandingkan dengan PHP.
- Fase 4 (workflow): selesai.
- Fase 5 (Leave): 5A-5C selesai (konfigurasi, entitlement, saldo, permohonan, aksi massal, komentar, laporan, `employees/leaves`). **Belum: email notifikasi.**
- Fase 5 sisanya: Time/Attendance, Recruitment, Performance, Claim. Fase 6: lihat rencana di `/mnt/project/Planning`.
- Belum ada frontend. Kode EF/ASP.NET belum diverifikasi penuh; pemilik repo membangun dan memperbaiki error (lihat commit "Fix bug").

## Email notifikasi Leave (sedang dikerjakan, branch `wip/leave-email`)
Sudah di branch: `Ohrm.Core/Mailing/TemplateRenderer.cs` (subset Twig: `{{ }}`, `['key']`, `for`, `if`; escape HTML; satu newline setelah tag blok dibuang), `PhpSerializer` (format array Doctrine), `MailService.cs` (antrian, template terbaik, kirim), tes `MailTemplateTests`.
Fakta dari PHP yang sudah dipelajari:
- Alur: event (LeaveApply/LeaveAssign/LeaveStatusChange) -> `EmailService::queueEmailNotifications(emailName, recipientRoles, performerRole, event)` -> per peran penerima: ambil `ohrm_email` menurut nama, template terbaik (locale default lalu `en_US`; bobot performer 1 dan penerima 2), prosesor dari `ohrm_email_processor`, penerima unik per alamat, render subjek dan isi, simpan ke `ohrm_mail_queue` (status `pending`, `to_list` berformat serialize PHP). Tidak ada tindakan bila konfigurasi email (`ohrm_email_configuration.mail_type`) bukan sendmail/smtp/smtps. Pengiriman: setiap mail pending -> `started` -> `sent`; kegagalan (konfigurasi, alamat tidak valid, atau pengecualian transport) kembali ke `pending`. Pengirim nama "OrangeHRM", alamat `sent_as`.
- Event dikirim dari: apply (`LeaveApplicationService`), assign (`LeaveAssignmentService`), dan perubahan status (`LeaveRequestService::changeLeaveRequestStatus`, hanya aksi APPROVE/CANCEL/REJECT). Pengiriman berada DI DALAM `try` yang mengubah semua pengecualian menjadi "Leave Quota will Exceed". `roles_to_notify` dibaca dari item workflow (`ess,supervisor,subscriber`), peran performer = peran item workflow huruf kecil.
- Prosesor Leave (`LeaveAllocateEmailProcessor` untuk `leave.apply`/`leave.assign`, `LeaveStatusChangeEmailProcessor` untuk `leave.approve`/`leave.cancel`/`leave.reject`) dan basis `AbstractLeaveEmailProcessor`: penerima `ess` = karyawan pemilik cuti, `supervisor` = atasan langsung, `subscriber` = `ohrm_email_subscriber` yang aktif untuk notifikasi terkait; peran lain lewat pengguna dengan role itu (`getEmployeesByUserRole`, bukan terhapus, bukan terminasi). Rincian cuti melewati hari akhir pekan dan libur.
- Template ada di `ohrm591/src/plugins/orangehrmLeavePlugin/Mail/templates/en_US` (salin ke `Ohrm.Core/MailTemplates/...` dengan path sama seperti di DB, mis. `/orangehrmLeavePlugin/Mail/templates/en_US/apply/leaveApplicationBody.html.twig`).
- Data seed email BELUM ada di `db/seed`: ada di `ohrm591/installer/Migration/V3_3_3/dbscript-2.sql` (~baris 2025-2135: `ohrm_email`, `ohrm_email_processor`, `ohrm_email_template`, `ohrm_email_notification`) lalu diubah (kelas prosesor dan path template) oleh `installer/Migration/V5_0_0_beta/Migration.php` (cari `Mail/templates` dan `updateEmailProcessorClassByEmailName`). Perlu dibuat `db/seed/03_email.sql` dengan keadaan akhir.
- Langkah tersisa: salin template, seed 03, prosesor Leave dan pemanggilan di apply/assign/ubah status, `IMailSender` berbasis MailKit di `Ohrm.Api` (+ PackageReference) dan `BackgroundService` pengirim antrian, pendaftaran DI, tes, dokumentasi, lalu merge `wip/leave-email` ke `main`.

## Berikutnya setelah email: Time dan Attendance
Mulai dengan membaca struktur `orangehrmTimePlugin` dan `orangehrmAttendancePlugin` (ukuran, rute, entity), pecah menjadi tahap kecil (konfigurasi/proyek dan pelanggan, timesheet, attendance, laporan), dan push per tahap.
