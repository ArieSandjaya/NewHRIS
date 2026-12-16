# Temuan dari analisis OrangeHRM 5.9.1 (untuk implementasi .NET)

## 1. Semantik otorisasi (dibaca dari kode, wajib ditiru)
Sumber: `ScreenPermissionService`, `ApiAuthorizationSubscriber`, `BasicUserRoleManager`.

**Halaman (screen)** - dikunci oleh dua segmen pertama path: `/{module}/{screen}`.
- Screen TIDAK terdaftar di `ohrm_screen` -> semua izin diberikan (terbuka untuk pengguna yang sudah login).
- Screen terdaftar tetapi tidak ada baris untuk satu pun role pengguna -> DITOLAK.
- Screen terdaftar -> izin = gabungan (OR) dari semua role pengguna.
- Pengecualian: controller `PublicControllerInterface` (login dsb.) dan `auth/logout`.

**API** - kunci = atribut route `_api` (nama kelas). Tanpa `_api` -> ditolak. Metode HTTP dipetakan ke
can_read/create/update/delete; tidak ada baris izin untuk role -> ditolak.

**Role dihitung, bukan satu nilai**: role dasar pengguna + `ESS` (bila punya employee, kecuali role dasar sudah ESS)
+ `ProjectAdmin` (bila admin proyek) + `Supervisor`/`HiringManager`/`Interviewer`/`Reviewer` (bila memenuhi syarat relasi).
Izin akhir adalah OR atas seluruh role tersebut.

**Flag `self`** pada `ohrm_user_role_data_group`: satu role bisa punya dua baris per data group, `self=1` (data milik sendiri)
dan `self=0` (data orang lain). Kunci unik yang benar: `(data_group_id, user_role_id, self)`.

**Observasi keamanan (tingkat rendah, dari pembacaan kode; belum dieksploitasi):** 8 route halaman admin/OAuth/help
tidak terdaftar sebagai screen, jadi cangkang halamannya terbuka bagi semua pengguna login. API di belakangnya tetap
dicek per-role, sehingga data tidak bocor, tetapi sebaiknya implementasi baru mendaftarkan screen-nya secara eksplisit.

## 2. Seed otorisasi: apa yang dicakup (db/seed/01_authorization.sql)
Hasil replay migrasi 3.3.3 -> 5.9.1 (17 langkah), 9 tabel:
user_role 7, module 18, data_group 280, screen 176, user_role_screen 262, user_role_data_group 717,
api_permission 199, workflow_state_machine 137, hs_hr_config 54.

Verifikasi independen (`tools/seed/check_authz.py`):
- 0 orphan referensi, 0 duplikat (kunci memakai `self`).
- 199 API di route aplikasi == 199 baris `ohrm_api_permission` (0 hilang, 0 usang).
- Kolom hasil replay == kolom entity final untuk semua 9 tabel.
- Roundtrip: muat ulang SQL hasil ekspor -> 9/9 tabel identik dengan hasil replay.

## 3. Skema: database sebagai sumber kebenaran (celah DEFAULT sudah ditutup)
Anotasi Doctrine ternyata tidak setia pada DB. `tools/schema/derive_schema.py` memutar ulang DDL 3.3.3 + semua panggilan skema
migrasi 4.x/5.x (0 item tak terselesaikan), lalu `merge_schema.py` menggabungkannya. Perbedaan yang ditemukan dan diterapkan
(rincian per kolom di `build/merge_report.json` setelah build):
- 83 kolom nullable di DB tetapi dianggap NOT NULL oleh entity; 96 kolom FK sebaliknya.
- 41 default hanya ada di DB. Sebelumnya hanya 72 dari 751 kolom punya default.
- 9 panjang string berbeda (mis. `ohrm_claim_request.description` 1000 vs 255: versi entity akan memotong data).
- 31 tipe berbeda (mis. `ohrm_i18n_translate.value` TEXT vs VARCHAR(255); `ohrm_claim_request.id` INT vs BIGINT).
- 9 kolom `UNSIGNED` (mis. `ohrm_leave_request.id`, `ohrm_leave_type.id`), yang menentukan tipe kolom FK.
Verifikasi akhir: skema gabungan == DDL turunan untuk 923 kolom, kecuali 1 yang disengaja
(`ohrm_claim_request.is_deleted`: DB tanpa default, entity mendeklarasikan 0; dipertahankan).
Dua jebakan yang sempat membuat turunan saya salah, untuk diingat: (1) `ALTER ... MODIFY` tanpa NOT NULL tetap NOT NULL pada kolom PK;
(2) auto-increment hanya sah untuk PK tunggal bertipe integer.

**Kolom sensitif terenkripsi (migrasi 5.8.1, jadi STRING(512) nullable):** `hs_hr_emp_basicsalary.ebsal_basic_salary`,
`hs_hr_employee.emp_ssn_num`, `ohrm_email_configuration.smtp_password`, `ohrm_auth_provider_extra_details.client_secret`.
Aplikasi .NET harus mengenkripsi/mendekripsi kolom ini; jangan dibaca sebagai teks biasa.

## 4. Data referensi (db/seed/02_reference.sql) dan langkah setup
13 tabel dari `dbscript-2.sql`, tidak berubah sejak 3.3.3 (diverifikasi: tak ada migrasi yang memodifikasinya, kecuali
`hs_hr_unique_id` yang disaring ke baris `hs_hr_employee` oleh 5.0.0): negara 239, provinsi 65, mata uang 159, kebangsaan 193,
alasan terminasi 10, kategori pekerjaan 9, status cuti 7, tipe hak cuti 1, metode pelaporan 2, reviewer group 2, work week 1,
subunit akar 1, unique id 1. `ohrm_datapoint_type` dihapus di 5.7.0 sehingga tidak diekspor.

Data per-instans dibuat oleh wizard setup (bukan seed); `SetupService` di .NET harus melakukan urutan ini (dari `AppSetupUtility`):
1. `ohrm_organization_gen_info` (nama organisasi, kode negara); 2. nama simpul akar `ohrm_subunit` (level 0) = nama organisasi;
3. config `admin.localization.default_language` (bawaan `en_US`); 4. karyawan admin di `hs_hr_employee` (employee_id `0001`);
5. user admin di `ohrm_user` (role Admin, hash bcrypt, `date_entered`); 6. `hs_hr_unique_id.last_id` untuk `hs_hr_employee` = 1;
7. config identifier instans.

## 5. Yang BELUM dicakup (keputusan sadar)
- Menu (`ohrm_menu_item`), halaman beranda/default modul: UI baru merancang navigasinya sendiri.
- Definisi laporan, template email, i18n berbasis DB, tema branding (`ohrm_theme`), klien OAuth mobile (`ohrm_oauth2_client`): fase 6.
- `hs_hr_config` hanya berisi kunci yang ditranskripsi dari migrasi; sisanya dibuat setup.
- Kandidat dibuang: modul `marketPlace` (addon mati; tabelnya di-drop di 5.5.0).
- 36 screen tanpa route halaman (aksi legacy seperti `deleteJobTitle`): dipertahankan sampai dibuktikan tidak dipakai.
- Tiga kolom `array` (`ohrm_mail_queue`) berisi `serialize()` PHP; disimpan LONGTEXT.
- 19 tabel di migrasi tanpa entity: 17 sisa era 3.x, `ohrm_migration_log` (infrastruktur installer), dan satu join table yang dijadikan entity sintetis.

## 6. Perbandingan dengan OrangeHRM 5.9.1 (sisa Fase 2 dan Fase 3)
Sisa master data Admin dan PIM inti pertama kali ditulis tanpa sumber PHP, lalu dibandingkan dan diperbaiki terhadap kode OrangeHRM 5.9.1
(`src/plugins/orangehrmAdminPlugin` dan `orangehrmPimPlugin`). Yang sudah disamakan: rute, nama parameter, alias `sortField` (misalnya `n.name`,
`location.name`, `employee.lastName`), panjang maksimum, aturan validasi, bentuk JSON model, upsert mata uang pay grade, `hoursPerDay` dari klien,
Organization (GET kosong, PUT membuat baris, nama subunit akar ikut berubah), Location (nama tidak unik, regex telepon), pelingkupan akses karyawan
(`IN_ACCESSIBLE_EMP_NUMBERS`: diri sendiri, Admin semua, Supervisor bawahan LANGSUNG, selain itu tidak ada; kegagalan 422), gerbang workflow
`FLOW_EMPLOYEE` untuk buat/hapus karyawan, terminasi sebagai sumber daya `/terminations`, ReportTo hanya dengan pemeriksaan yang ada di PHP.

Perbedaan yang sengaja dipertahankan atau belum selesai:
- Layanan fase sebelumnya (Subunit, JobTitle, EmploymentStatus, JobCategory, User) belum dibandingkan ulang dan masih memakai `sortField` nama pendek.
- `limit` dibatasi 1000 dan `limit=0` hanya untuk daftar referensi kecil (pengerasan lama); daftar karyawan tidak menerima `limit=0`.
- Pemeriksaan keberadaan id (job title, status, kategori, subunit, lokasi, kewarganegaraan, reporting method) mengembalikan 422; di PHP itu menjadi kesalahan FK.
- Hapus karyawan membersihkan ReportTo dan catatan terminasi sendiri karena `db/schema.sql` hanya punya 4 `ON DELETE`; database OrangeHRM asli memiliki lebih banyak CASCADE/SET NULL. Perlu dicek ulang pembangkit skema.
- Belum ada: field personal details yang bergantung konfigurasi (nickname, smoker, military service, SSN, SIN), foto karyawan, event (joined date changed, dll.), meta pada `/employees/count`,
  lampiran spesifikasi job title, endpoint PIM lainnya.
- Counter `hs_hr_unique_id` dinaikkan satu per karyawan baru (meniru `incrementId`); kolom `emp_number` diasumsikan AUTO_INCREMENT.
- Terjemahan LINQ Pomelo belum diuji (belum ada `dotnet build`/MySQL).

## 7. WorkflowStateMachine (Fase 4)
Port dari `AccessFlowStateMachineService`, `AccessFlowStateMachineDao` dan metode workflow `BasicUserRoleManager` (OrangeHRM 5.9.1).
- Koreksi Fase 3: workflow Leave adalah `4` (bukan `0`), sehingga ESS dipetakan ke "ESS User" di semua workflow kecuali Leave. Seed memang memakai `ESS` untuk workflow 4.
- Nama role dibandingkan oleh database (tidak peka huruf besar/kecil), seperti PHP; seed menyimpan `ADMIN`, `SUPERVISOR`, `ESS USER`, `HIRING MANAGER`.
- Penyaringan role per karyawan: Supervisor hanya bila karyawan itu bawahan LANGSUNG pengguna, ESS hanya untuk catatan sendiri (seperti `filterRoles`).
- Cache item workflow berlaku selama satu service (satu request), setara cache statis PHP; `ResetCache` dipanggil setelah menyimpan atau menghapus rekaman.
- Tidak dibawa: helper "allowed candidate/vacancy/project list" (ditandai TODO di PHP, milik modul Recruitment/Time).
- Belum diuji dengan database: kueri EF dan perbandingan role tanpa membedakan huruf besar/kecil bergantung pada collation tabel.

## 8. Leave 5A: konfigurasi (OrangeHRM 5.9.1)
LeaveType, Holiday, WorkWeek, LeavePeriod, LeaveConfigurationService dan MenuService.enableModuleMenuItems dibaca dari kode PHP lalu disamakan.
Catatan dan perbedaan:
- Parameter plain `ParamRule` diperlakukan wajib (konsisten dengan fase sebelumnya): `situational`, `date`, `recurring`, `length`, semua hari `workweek`, `startMonth`, `startDay`.
- `GET /holidays` tanpa `fromDate`/`toDate`: di PHP menjadi kesalahan tipe (500); di sini 422 "Required". Hasil tidak memakai cache seperti `HolidayService` (hasil sama).
- `GET /leave-periods` saat periode belum didefinisikan: di PHP `ServiceException`; di sini 400 dengan pesan yang sama.
- Tanggal akhir periode jam 00:00, sehingga pada hari terakhir periode setelah tengah malam "periode saat ini" tidak ditemukan; ini kebiasaan PHP yang ikut dibawa (ada tesnya). Waktu "sekarang" memakai UTC (PHP memakai zona waktu server).
- `PUT /leave-period` ketika periode sudah didefinisikan memanggil `ILeavePeriodChangeHandler` (strategi entitlement FIFO, `handleLeavePeriodChange`); sampai tahap 5B isinya kosong, sehingga mengubah awal periode belum menyesuaikan entitlement.
- `leave-types/eligible` (EligibleLeaveTypeAPI) menunggu entitlement; `WorkScheduleService` menunggu tahap 5C (dipakai saat menghitung hari cuti).
- Kueri EF dan aritmetika tanggal belum teruji dengan database/`dotnet test`.

## 9. Leave 5B-1: lapisan data entitlement dan saldo (OrangeHRM 5.9.1)
Port dari `LeaveEntitlementService`, `LeaveEntitlementDao`, `FIFOEntitlementConsumptionStrategy` (bagian periode dan batas tanggal), `FIFOEntitlementConsumptionStrategyDao`
dan `Entitlement/LeaveBalance`. Endpoint HTTP (entitlement, saldo) menyusul di 5B-2.
- `linkLeaveToUnusedLeaveEntitlement` di PHP MENGURANGI `days_used` sebesar hari yang ditautkan (`setDaysUsed(getDaysUsed() - daysToAssign)`), yang tampak seperti bug (nilai bisa negatif). Tes upstream untuknya dinonaktifkan (`xtest`, TODO).
  Port ini mengikuti kode apa adanya; perlu dikonfirmasi sebelum dipakai di produksi.
- Saldo: `taken` menjumlahkan `l.length_days` penuh untuk setiap baris `ohrm_leave_leave_entitlement` (jika satu hari cuti terbagi di dua entitlement, terhitung dua kali); itu ikut dibawa.
- `getValidLeaveEntitlements` di PHP menggabungkan tiga syarat tumpang tindih dengan OR dan syarat lain dengan AND (urutan `andWhere`/`orWhere` Doctrine); port memakai pengelompokan yang sama.
- Strategi konsumsi dibaca dari konfigurasi di PHP (`leave.entitlement_consumption_algorithm`); di sini hanya FIFO yang ada, jadi konfigurasi itu tidak dibaca.
- `handleLeaveCreate` dan `handleLeaveCancel` (pemakaian entitlement saat cuti dibuat atau dibatalkan) dipindah ke tahap 5C karena hanya dipanggil oleh permohonan cuti.
- `PUT /leave-period` kini memanggil `FifoLeavePeriodChangeHandler` (sebelumnya kosong).
- Belum teruji dengan database/`dotnet test`.

## 10. Leave 5B-2: endpoint entitlement (OrangeHRM 5.9.1)
`LeaveEntitlementAPI`, `EmployeeLeaveEntitlementAPI` dan `ValidationLeaveEntitlementValueAPI` dibaca dari PHP lalu diport.
- `GET /leave-entitlements`: parameter `leaveTypeDeleted` WAJIB, karena parameter tanpa `notRequiredParamRule` bersifat wajib pada validator asli (kunci `Key` Respect, mandatory); ini mengikuti kode walau tampak tidak disengaja.
  Validator asli juga menolak parameter yang tidak dikenal (`Unexpected Parameter`); itu belum ditiru di seluruh API.
- Entitlement milik karyawan yang tidak dapat dijangkau: 403 (`checkLeaveEntitlementAccessible`), sedangkan parameter `empNumber` yang tidak dapat dijangkau: 422 (`IN_ACCESSIBLE_EMP_NUMBERS`).
- Update entitlement tidak memeriksa `noOfDays >= daysUsed` (itu tugas endpoint validasi, dipanggil UI); menyimpan tetap menautkan cuti tanpa entitlement (lihat bagian 9).
- Daftar `employees/leave-entitlements`: bila satu karyawan punya dua entitlement dalam rentang, PHP melempar `LogicException` (500); port melempar `InvalidOperationException`.
- Bila periode cuti belum didefinisikan dan tanggal tidak diberikan: PHP error (objek null), di sini 400 "Leave Period Start Date Is Not Defined.".
- Angka (hari, saldo) dikirim sebagai `double` seperti float PHP.
- Belum ada (menunggu mesin permohonan cuti di 5C): `LeaveBalanceAPI` dan `EmployeeLeaveBalanceAPI` (memakai `LeaveApplicationService::createLeaveObjectListForAppliedRange`), `leave-types/eligible`,
  `handleLeaveCreate`/`handleLeaveCancel`. Layanan saldo (`GetLeaveBalanceAsync`) sudah ada dan dipakai model `summary`.
- Belum teruji dengan database/`dotnet test`.

## 11. Leave 5C-1a: mesin hari cuti (OrangeHRM 5.9.1)
Port dari `AbstractLeaveAllocationService` (bagian hitung), `LeaveDuration`, `LeaveParameterObject`, `WorkScheduleService` dan `WorkSchedule/BasicWorkSchedule` sebagai fungsi murni yang diuji:
`LeaveAllocationRules` (durasi, setengah hari, jam spesifik, akhir pekan, hari libur, setengah hari libur, batas jam kerja, jendela waktu untuk cek tumpang tindih) dan `WorkScheduleService`
(shift karyawan atau shift default dari konfigurasi `admin.default_workshift_*`, minggu kerja, hari libur berulang berdasarkan bulan dan tanggal).
- Status hari kerja berbeda antara apply dan assign: apply membiarkan hari libur menimpa akhir pekan, assign membiarkan akhir pekan menang; karena itu pemanggil memberi fungsi status (isWeekend, isHoliday, tanggal).
- `HolidayService::isHalfDay` membandingkan panjang hari libur dengan panjang shift DEFAULT dari konfigurasi (bukan shift karyawan); ikut dibawa.
- Jam dihitung sebagai menit penuh (detik diabaikan) seperti `dateDiffInHours`; waktu memakai `TimeSpan` (bukan `DateTime` hari ini seperti di PHP), hasilnya sama.
- Belum ada: `LeaveRequestDao` (cek tumpang tindih, `saveLeaveRequest`), `handleLeaveCreate`/`handleLeaveCancel` FIFO, `LeaveApplicationService`/`LeaveAssignmentService`, endpoint permohonan cuti, komentar, laporan, saldo.

## 12. Verifikasi terhadap tes bawaan OrangeHRM
`dotnet build` penuh belum bisa dijalankan di lingkungan pembuatan (NuGet tidak terjangkau), tetapi kompiler C# dan runtime .NET 8 bisa dipasang dari apt.
`tools/offline_verify/run.sh` mengompilasi hanya kelas logika murni (tanpa EF) dengan xunit tiruan kecil dan menjalankan tesnya (99 tes lolos saat ditulis).
Dua berkas tes diturunkan dari tes PHP bawaan 5.9.1 sebagai uji pembanding:
- `UpstreamLeavePeriodTests`: data `getMaxAllowedLeavePeriodEndDateDataProvider` (6 kasus) dan `testGetListOfDates` dari `LeavePeriodServiceTest.php`.
- `UpstreamHolidayTests`: fixture dan hasil yang diharapkan dari `HolidayServiceTest.php` (RecurringOtherYear, RecurringMultiYear, RecurringPartYear, CheckUniqueness).
Yang belum terverifikasi dengan cara ini: semua kueri EF/MySQL, endpoint ASP.NET, dan tes PHP yang memakai database dan fixture (DAO, API).

## 13. Leave 5C-1b: konsumsi entitlement FIFO dan penyimpanan permohonan (OrangeHRM 5.9.1)
Port dari `FIFOEntitlementConsumptionStrategy::handleLeaveCreate/handleLeaveCancel` (satu loop yang sama), `LeaveRequestDao::saveLeaveRequest` dan `changeLeaveStatus`.
- Algoritma alokasi dibuat sebagai fungsi murni (`FifoConsumption.Allocate/ForCreate`) dan diuji dengan enam kasus aktif dari `FIFOEntitlementConsumptionStrategyTest.php` ditambah kasus hitungan tangan
  (109 tes lolos lewat `tools/offline_verify/run.sh`). Tes upstream yang diawali `xtest` (dinonaktifkan di PHP) tidak dipakai.
- `handleLeaveCancel` memakai panjang PENUH hari cuti lain tanpa entitlement (bukan sisa), seperti di PHP.
- `saveLeaveRequest` menolak dengan "Leave Quota will Exceed" bila `days_used` baru melebihi `no_of_days` lebih dari 0,0001; PHP juga mengunci baris entitlement (`PESSIMISTIC_WRITE`), di sini hanya transaksi (kunci baris belum ditiru).
- Bagian "TODO: Need to update days_used here" di PHP (perubahan untuk hari cuti yang sudah ada saat menyimpan) ikut dibawa: tautan diganti tanpa mengubah `days_used`.
- Temuan penting: tipe entitas `Leave` bertabrakan dengan namespace `Ohrm.Core.Leave` (kesalahan kompilasi CS0118, tidak terdeteksi `csharp_check.py`); dipecahkan dengan alias `LeaveRow`.
  Ini contoh mengapa `dotnet build` penuh tetap wajib; bagian berbasis EF belum pernah dikompilasi.
- Belum ada: `LeaveApplicationService`/`LeaveAssignmentService`, `LeaveRequestDao` sisanya (tumpang tindih, durasi total, pencarian), endpoint, komentar, laporan, saldo.

## 14. Leave 5C-1c: tumpang tindih, apply dan assign (OrangeHRM 5.9.1)
Port dari `LeaveRequestDao` (getOverlappingLeave, getTotalLeaveDuration, markApprovedLeaveAsTaken, getLeavesByEmpNumberAndDates), `LeaveRequestService::getLeaveStatusByName`,
`LeaveApplicationService` dan `LeaveAssignmentService` (`LeaveAllocationService.ApplyAsync/AssignAsync`).
- Aturan tumpang tindih (`LeaveOverlapRules.Overlaps`) diuji dengan 38 kasus dari `LeaveRequestDaoTest.php` (fixture `LeaveRequestDao.yml`): semua hasil cocok (`UpstreamOverlapTests`, dibangkitkan dari tes PHP).
  Kueri SQL asli membandingkan string tanggal+waktu; versi ini memuat kandidat dari database (karyawan, status, rentang tanggal) lalu menerapkan aturan yang sama di memori.
- Apply memakai nomor karyawan PENGGUNA yang login untuk entitlement (`getAuthUser()->getEmpNumber()`), assign memakai karyawan sasaran; `LeaveRequest.dateApplied` diisi tanggal AWAL cuti (bukan hari ini), seperti di PHP.
- Status hari kerja: item workflow `APPLY`/`ASSIGN` (workflow Leave '4', state INITIAL, entitas karyawan sasaran) lalu nama status resulting_state ke angka; bawaan 1 (apply) dan 2 (assign). Apply: hari libur menimpa akhir pekan, assign sebaliknya.
- Pemeriksaan "melewati tanggal akhir periode maksimum" dilewati bila periode cuti belum didefinisikan (di PHP pembandingan dengan null bernilai salah).
- Event `LeaveApply`/`LeaveAssign` (email dan notifikasi) belum dikirim. Setiap kegagalan saat menyimpan menjadi "Leave Quota will Exceed", seperti di PHP.
- Belum ada: endpoint `leave-requests` dan lainnya (daftar, aksi setuju/tolak/batal, komentar, laporan, saldo).

## 15. Leave 5C-2a: endpoint permohonan cuti (OrangeHRM 5.9.1)
Port dari `MyLeaveRequestAPI`, `EmployeeLeaveRequestAPI` (induknya), `LeaveRequestParamHelperTrait`, `LeaveRequestService`, `DetailedLeaveRequest` dan model `LeaveRequestModel`/`LeaveRequestDetailedModel`.
Rute: `/api/v2/leave/leave-requests` (milik sendiri: ajukan, daftar, satu, aksi) dan `/api/v2/leave/employees/leave-requests` (karyawan yang dapat dijangkau, assign).
- Daftar: hari cuti disaring dulu (tanggal, status), dikelompokkan per permohonan, diurutkan menurut tanggal cuti pertama yang cocok (bawaan terbaru dulu), lalu nama belakang dan depan.
  Bawaan "milik saya": karyawan yang sudah keluar ikut dan semua lima status; bawaan "karyawan": hanya karyawan aktif dan status Pending Approval. `statuses` adalah angka (-1,0,1,2,3).
- Aksi (PUT): permohonan harus dapat dijangkau (403 bagi "milik saya" bila bukan milik sendiri), hanya satu status (400 "Leave request has multiple statuses" menurut kode saya, pesan PHP persisnya belum dicocokkan),
  aksi harus termasuk item workflow yang diizinkan untuk status tunggal (400 "Performed action not allowed"). Pada permohonan sendiri hanya role ESS yang dihitung. Status "LEAVE TYPE DELETED " memberi awalan pada state.
- Pemeriksaan parameter durasi mengikuti trait (full_day tidak boleh dengan opsi parsial, specify_time perlu jam mulai < jam selesai, endDuration hanya untuk start_end). Waktu `H:i[:s]` diparsing sendiri.
- `ListQuery.Parse` mendapat opsi `defaultDescending` (daftar cuti bawaan terbaru dulu).
- `DELETE` mengembalikan 501 seperti di PHP. Event email belum dikirim. 168 tes logika murni lolos lewat `tools/offline_verify/run.sh`.
- Belum ada: aksi massal (`EmployeeBulkLeaveRequestAPI`, `BulkLeaveAPI`), `LeaveAPI`/`EmployeeLeaveAPI` (per hari cuti), komentar, `LeaveOverlapAPI`, laporan, endpoint saldo, `leave-types/eligible`.

## 16. Leave 5C-2b: aksi massal, hari cuti, komentar (OrangeHRM 5.9.1)
Port dari `LeaveAPI`, `BulkLeaveAPI`, `EmployeeBulkLeaveRequestAPI`, `LeaveRequestCommentAPI`, `LeaveCommentAPI` (dan model terkait).
Rute: `GET /leave-requests/{id}/leaves`, `PUT /leaves/{leaveId}`, `PUT /leaves/bulk`, `PUT /employees/leave-requests/bulk`, `GET|POST /leave-requests/{id}/leave-comments`, `GET|POST /leaves/{id}/leave-comments`.
- Koreksi bagian 15: pesan aksi pada satu permohonan memang "Leave request has multiple statuses" (EmployeeLeaveRequestAPI), tetapi aksi massal memakai "Leave request have multiple status" (EmployeeBulkLeaveRequestAPI); keduanya kini sesuai.
- Aksi massal memeriksa semuanya dahulu (404 bila ada id yang tidak ada, 403, 400 "Performed action not allowed", 400 "Multiple actions defined for the ... id: N") lalu menjalankannya dalam satu transaksi.
  `LeaveConsumptionService` ikut transaksi yang sedang berjalan (tidak membuat transaksi bersarang).
- Aksi massal per hari cuti: item workflow dari hari cuti pertama pada tiap kelompok aksi dipakai untuk seluruh kelompok, seperti di PHP.
- Model `LeaveModel` hanya mengisi `startTime`/`endTime` untuk durasi `specify_time`, sedangkan `LeaveDetailedModel` mengisinya untuk semua durasi selain hari penuh (mengikuti masing-masing kode PHP).
  Saldo pada hari cuti dihitung dari tanggal cuti pertama PERMOHONAN sebagai "as at".
- Komentar: wajib, maksimal 255 karakter, urut `createdAt` naik; komentar membawa karyawan pembuat (empNumber, nama, id, terminationId).
- Belum ada: `GET /employees/leaves` (EmployeeLeaveAPI), `LeaveOverlapAPI`, laporan, endpoint saldo, `leave-types/eligible`, email.

## 17. Leave 5C-3a: saldo, jenis cuti yang memenuhi syarat, cuti tumpang tindih (OrangeHRM 5.9.1)
Port dari `LeaveBalanceAPI`, `EmployeeLeaveBalanceAPI`, `EligibleLeaveTypeAPI` dan `LeaveOverlapAPI`.
Rute: `GET /leave-balance/leave-type/{leaveTypeId}`, `GET /employees/leave-balances`, `GET /leave-types/eligible` (POST/DELETE 501), `GET /overlap-leaves`.
- `includeAllocated` pada `leave-types/eligible` WAJIB (parameter tanpa `notRequiredParamRule`), seperti catatan bagian 10.
- Saldo satu jenis cuti tanpa tanggal: `{ balance }`; dengan `fromDate` dan `toDate` (dan durasi/opsi parsial lewat query, bentuk `duration[type]`): rincian per periode cuti dengan saldo berjalan per hari.
  Hari akhir pekan dan libur panjangnya 0 dan membawa status; periode tanpa data (tanggal sebelum periode pertama) membuat `negative = true`.
  Batas tanggal saldo periode: hari pertama dan terakhir permohonan di periode itu; untuk periode dengan SATU hari, tanggal akhirnya tetap akhir periode (kebiasaan PHP `array_pop` setelah `array_shift`). Ada tesnya.
- Saldo semua jenis cuti per karyawan: jenis cuti yang tidak terhapus, diurutkan nama, hanya jenis yang punya cuti atau entitlement dalam rentang yang dihitung (entitlement diseleksi menurut `fromDate >= dari` dan `toDate <= sampai`, tanpa memfilter entitlement terhapus, seperti di PHP);
  `fromDate` tanpa `toDate` (atau sebaliknya) adalah kesalahan; tanpa keduanya dipakai periode cuti saat ini.
- Cuti tumpang tindih: bila ada yang tumpang tindih, itu yang ditampilkan; bila tidak, dicek jam kerja terlampaui dan hari-hari itu yang ditampilkan (`isWorkShiftLengthExceeded` di meta). Komentar terakhir permohonan dipakai bila hari cuti tak punya komentar sendiri.
- Belum ada: `GET /employees/leaves` (`EmployeeLeaveAPI`, dipakai dashboard), laporan, email. 173 tes logika murni lolos.

## 18. Leave 5C-3b: cuti karyawan dan laporan Leave (OrangeHRM 5.9.1)
Port dari `EmployeeLeaveAPI` dan laporan Leave (`LeaveReportAPI`, `LeaveReportDataAPI`, `EmployeeLeaveEntitlementUsageReport`, `MyLeaveEntitlementUsageReport`, `LeaveTypeLeaveEntitlementUsageReport` dan data-datanya).
Rute: `GET /employees/leaves`, `GET /reports?name=` (definisi kolom), `GET /reports/data?name=` dengan nama `employee_leave_entitlements_and_usage`, `my_leave_entitlements_and_usage`, `leave_type_leave_entitlements_and_usage`.
- `GET /employees/leaves`: hari cuti satu karyawan (default milik sendiri; karyawan lain harus dapat dijangkau, 422), `statuses` bawaan [1] dan karyawan aktif; urut `leave.date` naik; model tanpa komentar terakhir.
- Laporan: izin dibaca dari data group laporan (403), laporan karyawan dan "my" memerlukan periode cuti terdefinisi (400 "Leave period is not defined"); laporan "my" selalu milik karyawan yang login.
  Angka diformat dua desimal dengan pemisah ribuan `,` (setara `number_format`, pembulatan setengah ke atas). Jenis cuti situasional hanya muncul bila karyawan punya entitlement yang beririsan dengan rentang; jenis cuti terhapus diberi akhiran " (Deleted)".
  Laporan per jenis cuti memakai karyawan yang dapat dijangkau (tanpa catatan sendiri), filter subunit (termasuk anak), lokasi, job title dan `includeEmployees`; karyawan yang sudah keluar diberi " (Past Employee)".
- Kerangka laporan generik inti (`ReportAPI` untuk laporan PIM dinamis dan filter lainnya) belum dibangun; yang ada hanya yang dibutuhkan tiga laporan Leave. Daftar filter di definisi laporan dikembalikan kosong, seperti pada ketiga laporan itu di PHP.
- Belum ada: email notifikasi Leave; 183 tes logika murni lolos lewat `tools/offline_verify/run.sh`.
