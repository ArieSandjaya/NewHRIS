#!/usr/bin/env python3
"""Structural checks on db/schema.sql + comparison of primary keys with the original 3.3.3 DDL.
Usage: verify_schema.py db/schema.sql <orangehrm-main>/installer/Migration/V3_3_3/dbscript-1.sql
"""
import re, sys
sql = open(sys.argv[1]).read()
tables = {}
for m in re.finditer(r'CREATE TABLE `(\w+)` \((.*?)\n\) ENGINE', sql, re.S):
    cols = {}
    for l in m.group(2).split('\n'):
        l = l.strip().rstrip(',')
        c = re.match(r'`(\w+)` (.+)', l)
        if c and not l.startswith(('PRIMARY', 'UNIQUE', 'KEY')):
            cols[c.group(1)] = c.group(2)
    pk = re.search(r'PRIMARY KEY \((.*?)\)', m.group(2))
    tables[m.group(1)] = (cols, re.findall(r'`(\w+)`', pk.group(1)) if pk else [])
errs = []
strip = lambda d: re.sub(r' (NOT NULL|NULL|DEFAULT.*|AUTO_INCREMENT)', '', d).strip()
for t, (cols, pk) in tables.items():
    if not pk: errs.append(f'{t}: no primary key')
    errs += [f'{t}: PK column {p} missing' for p in pk if p not in cols]
    ai = [c for c, d in cols.items() if 'AUTO_INCREMENT' in d]
    if ai and (len(pk) != 1 or pk[0] != ai[0]): errs.append(f'{t}: AUTO_INCREMENT must be the sole PK column')
n = 0
for m in re.finditer(r'ALTER TABLE `(\w+)` ADD CONSTRAINT `(\w+)` FOREIGN KEY \(`(\w+)`\) REFERENCES `(\w+)` \(`(\w+)`\)', sql):
    t, name, col, rt, rc = m.groups(); n += 1
    if t not in tables or col not in tables[t][0] or rt not in tables or rc not in tables[rt][0]:
        errs.append(f'FK {name}: unknown table/column'); continue
    if strip(tables[t][0][col]) != strip(tables[rt][0][rc]): errs.append(f'FK {name}: type mismatch')
    if len(name) > 64: errs.append(f'FK {name}: name > 64 chars')
print(f'{len(tables)} tables, {n} foreign keys, {len(errs)} structural errors')
for e in errs: print('  !', e)
orig = {}
t = open(sys.argv[2], errors='ignore').read().replace('\r', '')
for m in re.finditer(r'create table `?(\w+)`? \((.*?)\)\s*engine', t, re.S | re.I):
    pk = re.search(r'primary key\s*\(([^)]*)\)', m.group(2), re.I)
    if pk: orig[m.group(1)] = re.findall(r'\w+', pk.group(1))
same = [k for k, v in orig.items() if k in tables and tables[k][1] == v]
diff = [(k, tables[k][1], v) for k, v in orig.items() if k in tables and tables[k][1] != v]
print(f'PK vs original 3.3.3 DDL: {len(same)} identical, {len(diff)} different')
for k, a, b in diff: print(f'  {k}: generated={a} original={b}')
sys.exit(1 if errs else 0)
