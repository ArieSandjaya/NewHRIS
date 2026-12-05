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

## 6. Master data Admin sisa Fase 2: yang belum diverifikasi terhadap PHP
Service Subunit/JobTitle/User ditulis dari pembacaan kode PHP. Service di bagian ini (Nationality, Education, License, Language, Membership, Skill, Location, PayGrade, WorkShift, Organization)
ditulis tanpa sumber PHP di tangan, dari panjang kolom skema dan pengetahuan perilaku OrangeHRM; nama API dicocokkan dengan seed. Asumsi yang perlu dicek terhadap PHP:
- Panjang maks: nama WorkShift 50 (kolom 250), deskripsi Skill 400 (kolom longtext), nama PayGrade 60.
- WorkShift: `hoursPerDay` dihitung server dari jam mulai/akhir (PHP menerima nilai dari klien); shift lintas tengah malam ditolak; apakah satu karyawan boleh di lebih dari satu shift belum dipastikan.
- PayGrade currency: batas gaji 0..1.000.000.000, max >= min; rute `/pay-grades/{id}/currencies` dan `/allowed-currencies` adalah rancangan saya.
- Location: nama unik dan tidak bisa dihapus bila punya karyawan. Organization: mengganti nama organisasi TIDAK ikut mengganti nama subunit akar.
- Tidak ada API Admin untuk UserRole di seed; role dipilih lewat endpoint User.
- Query generik `NamedService<T>` memakai `EF.Property`; terjemahan Pomelo belum diuji (belum ada `dotnet build`/MySQL).

## 7. PIM inti (Fase 3): yang belum diverifikasi terhadap PHP
Ditulis tanpa sumber PHP di tangan; nama API dan data group dicocokkan dengan seed (EmployeeAPI/96, EmployeePersonalDetailAPI/105, EmployeeJobDetailAPI/102,
EmployeeTerminationAPI/109, EmployeeSupervisorAPI/117, EmployeeSubordinateAPI/118). Asumsi yang perlu dicek:
- Pelingkupan data: izin semua role di-OR; baris `self=0` selalu berlaku, baris `self=1` ditambahkan bila target adalah karyawan si pemanggil. Supervisor melihat rantai bawahan LANGSUNG DAN TIDAK LANGSUNG.
  Role ProjectAdmin/Interviewer/HiringManager/Reviewer belum punya cakupan karyawan sendiri (belum ada modulnya).
- Karyawan di luar cakupan -> 403 (juga bila tidak ada, kecuali cakupan "semua": 404).
- ID karyawan otomatis: angka tertinggi + 1, 4 digit; panjang maks ID 10 dan nama 30 (kolom lebih panjang).
- Hapus karyawan: hard delete beserta relasi ReportTo dan catatan terminasi; tidak boleh menghapus diri sendiri; gagal 400 bila FK (misalnya user) masih menunjuk.
- Terminasi: tidak boleh menghentikan diri sendiri; catatan maks 250; login karyawan terminasi sudah ditolak oleh LoginService.
- ReportTo: satu relasi per pasangan (metode ikut kunci utama, jadi ganti metode = ganti baris); loop dicek pada seluruh rantai; pihak lawan harus karyawan aktif.
- Nama parameter filter list (`empStatusId`, `supervisorEmpNumber`, ...) dan bentuk JSON respons adalah rancangan saya, belum dibandingkan dengan PHP.
- Update personal details hanya memuat sebagian field (nama, ID, otherId, SIM, gender, status pernikahan, kewarganegaraan, tanggal lahir).
- Belum diuji: terjemahan LINQ Pomelo (Include + ThenBy, subquery Contains, nested set), karena belum ada `dotnet build`/MySQL.
