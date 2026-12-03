#!/bin/sh
# Usage: tools/build_all.sh <path-to-orangehrm-main>
set -e
OHRM="${1:?path ke orangehrm-main}"
MIG="$OHRM/installer/Migration"
cd "$(dirname "$0")/.."
mkdir -p build db/seed
echo "== 1. entity (Doctrine) -> schema.json";            python3 tools/parse_entities.py "$OHRM/src/plugins" schema.json
echo "== 2. DDL asli dari migrasi (3.3.3 -> 5.9.1)";      python3 tools/schema/derive_schema.py "$MIG" build/derived.json
echo "== 3. gabung: DB sebagai sumber kebenaran";         python3 tools/schema/merge_schema.py schema.json build/derived.json schema.merged.json build/merge_report.json
echo "== 4. verifikasi gabungan vs DDL turunan";          python3 tools/schema/compare_schema.py schema.merged.json build/derived.json
echo "== 5. MySQL DDL + EF Core";                         python3 tools/gen_mysql.py schema.merged.json db/schema.sql
                                                          python3 tools/gen_efcore.py schema.merged.json src/Ohrm.Domain
echo "== 6. verifikasi struktural + PK vs 3.3.3";         python3 tools/verify_schema.py db/schema.sql "$MIG/V3_3_3/dbscript-1.sql"
echo "== 7. seed otorisasi (replay migrasi)";              python3 tools/seed/replay_authz.py "$MIG" schema.merged.json build
echo "== 8. lintas-cek seed vs route aplikasi";            python3 tools/seed/check_authz.py build/authz_replay.sqlite "$OHRM/src/plugins"
echo "== 9. ekspor seed";                                  python3 tools/seed/export_seed.py build/authz_replay.sqlite schema.merged.json db/seed/01_authorization.sql
                                                          python3 tools/seed/export_reference.py "$MIG" schema.merged.json db/seed/02_reference.sql
echo "== 9b. bukti SQL nested set (36.000 operasi acak)"
python3 tools/verify/nested_set_sim.py
echo "== 10. fixture emas untuk tes C# (implementasi Python independen)"
python3 tools/seed/make_golden.py build/authz_replay.sqlite src/Ohrm.Core.Tests/Fixtures
echo "== 11. pemeriksaan statis C# (bukan pengganti dotnet build)"
python3 tools/csharp_check.py .
