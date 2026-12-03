#!/usr/bin/env python3
"""Derive the REAL column definitions (nullability, default, length) by replaying schema changes:
3.3.3 CREATE TABLEs (dbscript-1.sql) + every SchemaHelper call in the 4.x/5.x migrations, in version order.

Usage: derive_schema.py <orangehrm-main/installer/Migration> <out.json>
Anything it cannot evaluate is recorded under "unresolved" - never guessed.
"""
import json
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'seed'))
from phpsrc import Unknown, find_calls, parse_value, strip_comments, split_top, balanced  # noqa: E402
from sqlreplay import read_sql, split_statements  # noqa: E402

MIG, OUT = sys.argv[1], sys.argv[2]
tables = {}       # table -> {col: def}
PKS = {}          # table -> [pk columns]   (PK columns are always NOT NULL in MySQL, even after MODIFY without NOT NULL)
unresolved = []
dropped_tables = set()

FAMILY = {'INTEGER': 'integer', 'SMALLINT': 'smallint', 'BIGINT': 'bigint', 'STRING': 'string', 'TEXT': 'text', 'BOOLEAN': 'boolean',
          'DATETIME_MUTABLE': 'datetime', 'DATETIME_IMMUTABLE': 'datetime', 'DATETIMETZ_MUTABLE': 'datetime', 'DATE_MUTABLE': 'date',
          'DATE_IMMUTABLE': 'date', 'TIME_MUTABLE': 'time', 'DECIMAL': 'decimal', 'FLOAT': 'float', 'BLOB': 'blob', 'JSON': 'json',
          'ARRAY': 'array', 'SIMPLE_ARRAY': 'array', 'OBJECT': 'array', 'GUID': 'string', 'BINARY': 'blob'}


def new_col(family, **kw):
    d = dict(type=family, length=None, precision=None, scale=None, notnull=True, default=None, autoinc=False, unsigned=False)
    d.update(kw)
    return d


# ------------------------------------------------------------------ 3.3.3 baseline (MySQL DDL text)
def mysql_family(t, args):
    t = t.lower()
    if t in ('int', 'integer', 'mediumint'):
        return 'integer'
    if t == 'tinyint':
        return 'boolean' if args.strip() == '1' else 'smallint'
    if t == 'smallint':
        return 'smallint'
    if t == 'bigint':
        return 'bigint'
    if t in ('varchar', 'char', 'enum', 'set'):
        return 'string'
    if t in ('text', 'tinytext', 'mediumtext', 'longtext'):
        return 'text'
    if t == 'boolean':
        return 'boolean'
    if t in ('datetime', 'timestamp'):
        return 'datetime'
    if t == 'date':
        return 'date'
    if t == 'time':
        return 'time'
    if t in ('decimal', 'numeric'):
        return 'decimal'
    if t in ('float', 'double', 'real'):
        return 'float'
    if t.endswith('blob'):
        return 'blob'
    unresolved.append(f'unknown MySQL type {t}')
    return t


def parse_mysql_default(rest):
    m = re.search(r"(?i)\bdefault\s+('(?:[^']|'')*'|[-\w.()]+)", rest)
    if not m:
        return None, False
    v = m.group(1)
    if v.lower() == 'null':
        return None, True
    if v.startswith("'"):
        return v[1:-1].replace("''", "'"), True
    if v.lower() in ('current_timestamp', 'now()', 'current_timestamp()'):
        return 'CURRENT_TIMESTAMP', True
    return v, True


def load_baseline():
    for s in split_statements(read_sql(os.path.join(MIG, 'V3_3_3', 'dbscript-1.sql'))):
        m = re.match(r'create\s+table\s+(?:if\s+not\s+exists\s+)?`?(\w+)`?\s*\((.*)\)\s*(?:engine|type|default|charset|collate|auto_increment|comment|row_format|$)', s, re.S | re.I)
        if not m:
            continue
        name, body = m.group(1), m.group(2)
        cols = {}
        for part in split_top(body):
            p = part.strip()
            if re.match(r'(?i)(primary key|key|unique|index|constraint|foreign|fulltext)\b', p):
                continue
            cm = re.match(r'`?(\w+)`?\s*(\w+)\s*(?:\(([^)]*)\))?(.*)', p, re.S)
            if not cm:
                continue
            cname, ctype, args, rest = cm.groups()
            args = args or ''
            fam = mysql_family(ctype, args)
            d = new_col(fam)
            if fam == 'string' and args.strip().isdigit():
                d['length'] = int(args)
            if fam == 'decimal' and ',' in args:
                d['precision'], d['scale'] = [int(x) for x in args.split(',')]
            d['unsigned'] = bool(re.search(r'(?i)\bunsigned\b', rest))
            d['autoinc'] = bool(re.search(r'(?i)auto_increment', rest))
            nn = re.search(r'(?i)\bnot\s+null\b', rest) is not None
            d['notnull'] = nn
            if re.search(r'(?i)primary key', rest):
                d['notnull'] = True
            dv, _ = parse_mysql_default(rest)
            d['default'] = dv
            cols[cname] = d
        # PRIMARY KEY (...) => NOT NULL
        pk = re.search(r'(?i)primary\s+key\s*\(([^)]*)\)', body)
        inline = [c for c, d in cols.items() if re.search(r'(?i)\bprimary key\b', next((x for x in split_top(body) if re.match(r'\s*`?' + c + r'`?\s', x)), ''))]
        PKS[name] = [c for c in re.findall(r'\w+', pk.group(1)) if c in cols] if pk else inline
        for c in PKS[name]:
            cols[c]['notnull'] = True
        tables[name] = cols


# ------------------------------------------------------------------ Doctrine option application
def apply_opts(d, opts, where):
    for k, v in opts.items():
        if isinstance(v, Unknown):
            unresolved.append(f'{where}: option {k} = {v.text}')
            if k in ('Default', 'Length', 'Notnull'):
                d['_unknown_' + k.lower()] = v.text
            continue
        if k == 'Length':
            d['length'] = v
        elif k == 'Notnull':
            d['notnull'] = bool(v)
        elif k == 'Default':
            d['default'] = v
            d.pop('_unknown_default', None)
        elif k == 'Autoincrement':
            d['autoinc'] = bool(v)
        elif k == 'Precision':
            d['precision'] = v
        elif k == 'Scale':
            d['scale'] = v
        elif k == 'Unsigned':
            d['unsigned'] = bool(v)
        elif k == 'Type':
            if isinstance(v, tuple):
                d['type'] = FAMILY.get(v[1], v[1].lower())
        # Comment / CustomSchemaOptions / Fixed / Platform options do not affect nullability/default/length semantics


def col_from_add(typ, opts, where):
    t = typ[1] if isinstance(typ, tuple) else None
    if t is None:
        unresolved.append(f'{where}: type expr {typ}')
        t = 'UNKNOWN'
    d = new_col(FAMILY.get(t, t.lower()))
    apply_opts(d, opts or {}, where)
    return d


def norm_table(a):
    v = parse_value(a)
    return v.strip(' `') if isinstance(v, str) else None


# ------------------------------------------------------------------ migrations
def version_key(v):
    # 5.0-beta runs before 5.0 (see Migration::getVersion)
    parts = v[1:].split('_')
    nums = [int(x) for x in parts if x.isdigit()]
    return (nums[:2], 0 if 'beta' in v else 1, nums[2:])


VARS = {}


def pv(a):
    """parse_value that also resolves `$var` bound to a literal array earlier in the same migration."""
    a = a.strip()
    if a.startswith('$') and a[1:] in VARS:
        return VARS[a[1:]]
    return parse_value(a)


def apply_migration(ver, src):
    src = strip_comments(src)
    VARS.clear()
    for m in re.finditer(r'\$(\w+)\s*=\s*\[', src):
        op = m.end() - 1
        cl = balanced(src, op)
        if cl > 0:
            v = parse_value(src[op:cl + 1])
            if isinstance(v, dict):
                VARS[m.group(1)] = v
    events = []   # (position, kind, payload)
    FOREACH = {}
    for m in re.finditer(r'foreach\s*\(\s*(\[[^\]]*\])\s*as\s*\$(\w+)\s*\)', src):
        lst = parse_value(m.group(1))
        if isinstance(lst, list) and all(isinstance(x, str) for x in lst):
            FOREACH[m.group(2)] = lst

    # createTable chains: from createTable('x'...) to the following ->create()
    for pos, args in find_calls(src, 'createTable'):
        tname = norm_table(args[0]) if args else None
        end = src.find('->create()', pos)
        nxt = [p for p, _ in find_calls(src, 'createTable') if p > pos]
        if tname is None:
            unresolved.append(f'{ver}: createTable with non-literal name {args[:1]}')
            continue
        limit = min([x for x in [end] + nxt if x > 0] or [len(src)])
        events.append((pos, 'create', (tname, pos, limit)))
    for pos, args in find_calls(src, 'addColumn'):
        if len(args) >= 3:   # SchemaHelper::addColumn(table, col, type, opts) - not Table::addColumn(col, type, opts)
            t = norm_table(args[0])
            a1 = args[1].strip()
            names = FOREACH[a1[1:]] if (a1.startswith('$') and a1[1:] in FOREACH) else [norm_table(a1)]
            for c in names:
                if t and c:
                    events.append((pos, 'add', (t, c, parse_value(args[2]), pv(args[3]) if len(args) > 3 else {})))
    for pos, args in find_calls(src, 'changeColumn'):
        t, c = norm_table(args[0]), norm_table(args[1])
        events.append((pos, 'change', (t, c, pv(args[2]) if len(args) > 2 else {})))
    for pos, args in find_calls(src, 'addOrChangeColumns'):
        events.append((pos, 'addchg', (norm_table(args[0]), pv(args[1]))))
    for pos, args in find_calls(src, 'dropColumn'):
        events.append((pos, 'dropcol', (norm_table(args[0]), norm_table(args[1]))))
    for pos, args in find_calls(src, 'dropColumns'):
        events.append((pos, 'dropcols', (norm_table(args[0]), parse_value(args[1]))))
    for pos, args in find_calls(src, 'renameColumn'):
        events.append((pos, 'rename', (norm_table(args[0]), (norm_table(args[1]) or '').strip('`'), norm_table(args[2]))))
    for pos, args in find_calls(src, 'dropPrimaryKey'):
        events.append((pos, 'droppk', norm_table(args[0])))
    for pos, args in find_calls(src, 'dropTable'):
        events.append((pos, 'droptable', norm_table(args[0])))
    for pos, args in find_calls(src, 'executeStatement'):
        v = parse_value(args[0]) if args else None
        if isinstance(v, str) and re.match(r'(?i)\s*(alter|drop|rename|create)\b', v):
            events.append((pos, 'sql', v))
    events.sort(key=lambda e: e[0])
    for pos, kind, p in events:
        where = f'{ver}@{pos}'
        try:
            if kind == 'create':
                tname, start, limit = p
                cols = {}
                for _, a in find_calls(src, 'addColumn', start, limit):
                    if len(a) >= 2:
                        c = norm_table(a[0])
                        cols[c] = col_from_add(parse_value(a[1]), pv(a[2]) if len(a) > 2 else {}, f'{where} {tname}.{c}')
                PKS[tname] = []
                for _, a in find_calls(src, 'setPrimaryKey', start, limit):
                    for c in (parse_value(a[0]) or []):
                        if c in cols:
                            cols[c]['notnull'] = True
                            PKS[tname].append(c)
                tables[tname] = cols
            elif kind == 'add':
                t, c, typ, opts = p
                tables.setdefault(t, {})[c] = col_from_add(typ, opts if isinstance(opts, dict) else {}, f'{where} {t}.{c}')
            elif kind == 'change':
                t, c, opts = p
                if t in tables and c in tables[t] and isinstance(opts, dict):
                    apply_opts(tables[t][c], opts, f'{where} {t}.{c}')
                elif t in tables and c in tables[t]:
                    unresolved.append(f'{where}: changeColumn {t}.{c} options not literal: {opts}')
                else:
                    unresolved.append(f'{where}: changeColumn on unknown {t}.{c}')
            elif kind == 'addchg':
                t, m = p
                if not isinstance(m, dict):
                    unresolved.append(f'{where}: addOrChangeColumns non-literal for {t}')
                    continue
                for c, opts in m.items():
                    if t in tables and c in tables[t]:
                        apply_opts(tables[t][c], opts, f'{where} {t}.{c}')
                    else:
                        tables.setdefault(t, {})[c] = col_from_add(opts.get('Type'), opts, f'{where} {t}.{c}')
            elif kind == 'dropcol':
                tables.get(p[0], {}).pop(p[1], None)
            elif kind == 'dropcols':
                for c in (p[1] or []):
                    tables.get(p[0], {}).pop(c, None)
            elif kind == 'rename':
                t, a, b = p
                if t in tables and a in tables[t]:
                    tables[t] = {(b if k == a else k): v for k, v in tables[t].items()}
                    PKS[t] = [(b if k == a else k) for k in PKS.get(t, [])]
                else:
                    unresolved.append(f'{where}: renameColumn on unknown {t}.{a}')
            elif kind == 'droppk':
                PKS[p] = []
            elif kind == 'droptable':
                tables.pop(p, None)
                dropped_tables.add(p)
            elif kind == 'sql':
                m = re.match(r'(?i)\s*alter\s+table\s+`?(\w+)`?\s+(change|modify)\s+(?:column\s+)?`?(\w+)`?\s+(?:`?(\w+)`?\s+)?(\w+)\s*(?:\(([^)]*)\))?(.*)$', p, re.S)
                if m:
                    t, op, c1, c2, ty, args, rest = m.groups()
                    new = c2 if (op.lower() == 'change' and c2) else c1
                    if op.lower() == 'modify':
                        ty, args, rest = (c2 or ty), args, rest
                    d = tables.get(t, {}).pop(c1, None)
                    if d is not None:
                        d['notnull'] = bool(re.search(r'(?i)not\s+null', rest or ''))
                        if args and str(args).isdigit() and d['type'] == 'string':
                            d['length'] = int(args)
                        dv, has = parse_mysql_default(rest or '')
                        d['default'] = dv
                        tables[t][new] = d
                elif re.match(r'(?i)\s*alter\s+table\s+\w+\s+convert\s+to\s+character\s+set', p):
                    pass
                else:
                    unresolved.append(f'{where}: unhandled SQL {p[:90]}')
        except Exception as ex:  # report, never swallow
            unresolved.append(f'{where}: {kind} failed: {type(ex).__name__}: {ex}')
    for t, pk in PKS.items():
        for c in pk:
            if t in tables and c in tables[t]:
                tables[t][c]['notnull'] = True


load_baseline()
versions = sorted([d for d in os.listdir(MIG) if d.startswith('V') and d != 'V3_3_3'], key=version_key)
for v in versions:
    f = os.path.join(MIG, v, 'Migration.php')
    if os.path.exists(f):
        apply_migration(v, open(f, errors='ignore').read())

json.dump({'tables': tables, 'unresolved': unresolved, 'dropped_tables': sorted(dropped_tables), 'versions': versions}, open(OUT, 'w'), indent=1, default=str)
print(f'{len(tables)} tables, {sum(len(c) for c in tables.values())} columns, {len(unresolved)} unresolved items, versions={len(versions)}')
