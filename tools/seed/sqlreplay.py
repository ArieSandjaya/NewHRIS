"""Helpers to replay OrangeHRM's MySQL install scripts on SQLite.

Only what the install scripts actually use is supported: CREATE TABLE, INSERT (multi-row, INSERT..SELECT),
UPDATE, SET @var := (SELECT ...). Anything else is reported, never silently skipped.
"""
import re
import sqlite3


def read_sql(path):
    t = open(path, errors='ignore').read().replace('\r', '')
    t = re.sub(r'(?m)^\s*--[^\n]*', '', t)
    t = re.sub(r'/\*.*?\*/', '', t, flags=re.S)
    return t


def split_statements(t):
    """Split on ';' outside quotes."""
    out, cur, q, i = [], [], None, 0
    while i < len(t):
        c = t[i]
        if q:
            cur.append(c)
            if c == '\\' and q != '`':
                cur.append(t[i + 1]); i += 1
            elif c == q:
                if i + 1 < len(t) and t[i + 1] == q:
                    cur.append(q); i += 1
                else:
                    q = None
        elif c in "'\"`":
            q = c; cur.append(c)
        elif c == ';':
            out.append(''.join(cur).strip()); cur = []
        else:
            cur.append(c)
        i += 1
    if ''.join(cur).strip():
        out.append(''.join(cur).strip())
    return [s for s in out if s]


def mysql_literals_to_sqlite(sql):
    """Convert MySQL backslash escapes inside single-quoted strings to SQLite's doubled-quote style."""
    out, i, q = [], 0, False
    while i < len(sql):
        c = sql[i]
        if q:
            if c == '\\' and i + 1 < len(sql):
                n = sql[i + 1]
                out.append({"'": "''", '"': '"', '\\': '\\', 'n': '\n', 'r': '\r', 't': '\t', '0': '\0', '%': '\\%', '_': '\\_'}.get(n, n))
                i += 2
                continue
            if c == "'":
                if i + 1 < len(sql) and sql[i + 1] == "'":
                    out.append("''"); i += 2; continue
                q = False
            out.append(c)
        else:
            if c == "'":
                q = True
            out.append(c)
        i += 1
    return ''.join(out)


def create_table_to_sqlite(stmt):
    """MySQL CREATE TABLE -> SQLite. Drops keys/FKs/engine; single integer PK becomes AUTOINCREMENT when auto_increment."""
    m = re.match(r'create\s+table\s+(?:if\s+not\s+exists\s+)?`?(\w+)`?\s*\((.*)\)\s*(?:engine|type|default|charset|collate|auto_increment|comment|row_format|$)', stmt, re.S | re.I)
    if not m:
        return None, None
    name, body = m.group(1), m.group(2)
    # split top-level commas
    parts, depth, cur, q = [], 0, '', None
    for ch in body:
        if q:
            if ch == q: q = None
        elif ch in "'\"`":
            q = ch
        elif ch == '(':
            depth += 1
        elif ch == ')':
            depth -= 1
        if ch == ',' and depth == 0 and not q:
            parts.append(cur.strip()); cur = ''
        else:
            cur += ch
    parts.append(cur.strip())
    cols, pk = [], []
    for p in parts:
        pl = p.lower()
        if pl.startswith(('primary key',)):
            pk = re.findall(r'`?(\w+)`?', re.search(r'\((.*)\)', p, re.S).group(1))
        elif pl.startswith(('key', 'unique', 'index', 'constraint', 'foreign', 'fulltext')):
            continue
        else:
            cm = re.match(r'`?(\w+)`?\s+(\w+)\s*(\((?:[^()\']|\'[^\']*\')*\))?(.*)', p, re.S)
            if not cm:
                continue
            cname, ctype, _args, rest = cm.groups()
            if ctype.lower() in ('enum', 'set'):
                ctype = 'TEXT'
            rest = re.sub(r"(?i)\bcomment\s+'(?:[^']|'')*'", '', rest)
            rest = re.sub(r'(?i)\b(unsigned|zerofill|on update current_timestamp)\b', '', rest)
            rest = re.sub(r'(?i)default\s+now\(\)', 'DEFAULT CURRENT_TIMESTAMP', rest)
            rest = re.sub(r'(?i)\b(character set|charset|collate)\s+\w+', '', rest)
            auto = bool(re.search(r'(?i)auto_increment', rest))
            rest = re.sub(r'(?i)auto_increment', '', rest)
            if re.search(r'(?i)primary key', rest):
                pk = [cname]
                rest = re.sub(r'(?i)primary key', '', rest)
            cols.append([cname, ctype.upper(), rest.strip(), auto])
    lines = []
    single_auto = len(pk) == 1 and any(c[0] == pk[0] and c[3] for c in cols)
    for cname, ctype, rest, auto in cols:
        if single_auto and cname == pk[0]:
            lines.append(f'`{cname}` INTEGER PRIMARY KEY AUTOINCREMENT')
        else:
            lines.append(f'`{cname}` {ctype} {rest}'.strip())
    if pk and not single_auto:
        lines.append('PRIMARY KEY (' + ', '.join(f'`{p}`' for p in pk) + ')')
    return name, f'CREATE TABLE `{name}` (\n  ' + ',\n  '.join(lines) + '\n)'


class Replayer:
    def __init__(self):
        self.db = sqlite3.connect(':memory:')
        self.db.row_factory = sqlite3.Row
        self.last_id = 0
        self.db.create_function('LAST_INSERT_ID', 0, lambda: self.last_id)
        self.vars = {}
        self.log = []      # (level, message)

    def note(self, level, msg):
        self.log.append((level, msg))

    def _subst_vars(self, sql):
        parts = re.split(r"('(?:[^']|'')*')", sql)   # odd indexes are string literals: leave untouched
        return ''.join(p if i % 2 else self._subst_plain(p) for i, p in enumerate(parts))

    def _subst_plain(self, sql):
        def rep(m):
            n = m.group(1)
            if n not in self.vars:
                self.note('error', f'undefined variable @{n}')
                return 'NULL'
            v = self.vars[n]
            if v is None:
                return 'NULL'
            return str(v) if isinstance(v, (int, float)) else "'" + str(v).replace("'", "''") + "'"
        return re.sub(r'@(\w+)', rep, sql)

    def run(self, stmt, origin=''):
        s = stmt.strip()
        low = s.lower()
        try:
            m = re.match(r'set\s+@(\w+)\s*:?=\s*(.*)$', s, re.S | re.I)
            if m:
                expr = self._subst_vars(mysql_literals_to_sqlite(m.group(2).strip()))
                row = self.db.execute('SELECT ' + expr).fetchone()
                self.vars[m.group(1)] = row[0]
                return
            if low.startswith('set '):
                return  # session settings (names, foreign_key_checks...)
            if re.match(r'create\s+table', low):
                name, ddl = create_table_to_sqlite(s)
                if ddl is None:
                    self.note('error', f'{origin}: cannot parse CREATE TABLE')
                    return
                self.db.execute(ddl)
                return
            if low.startswith(('insert', 'update', 'delete', 'replace')):
                sql = self._subst_vars(mysql_literals_to_sqlite(s))
                sql = re.sub(r'(?i)^insert\s+ignore', 'INSERT OR IGNORE', sql)
                sql = re.sub(r'(?i)^insert\s+into', 'INSERT INTO', sql)
                cur = self.db.execute(sql)
                if low.startswith('insert') and cur.rowcount > 0 and cur.lastrowid:
                    # MySQL: id of the FIRST row generated by the statement
                    self.last_id = cur.lastrowid - cur.rowcount + 1
                return
            if low.startswith(('alter', 'drop', 'lock', 'unlock', 'use', 'start', 'commit', 'truncate')):
                self.note('info', f'{origin}: skipped {low.split()[0].upper()} {low.split()[1] if len(low.split()) > 1 else ""} {low.split()[2] if len(low.split()) > 2 else ""}')
                return
            self.note('error', f'{origin}: unsupported statement: {re.sub(chr(10), " ", s)[:80]}')
        except Exception as ex:  # report, never swallow
            self.note('error', f'{origin}: {type(ex).__name__}: {ex} :: {re.sub(chr(10), " ", s)[:110]}')

    def run_file(self, path):
        for i, st in enumerate(split_statements(read_sql(path))):
            self.run(st, f'{path.split("/")[-1]}#{i}')

    def count(self, table):
        return self.db.execute(f'SELECT COUNT(*) FROM `{table}`').fetchone()[0]
