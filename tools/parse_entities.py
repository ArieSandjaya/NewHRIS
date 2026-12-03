#!/usr/bin/env python3
"""Parse OrangeHRM Doctrine annotation entities into a neutral schema model (schema.json).

Usage: parse_entities.py <orangehrm-src/plugins> <out.json>
"""
import json
import os
import re
import sys
from collections import OrderedDict


def balanced(text, start):
    """Return the substring inside the parentheses that open at text[start] == '('."""
    depth, i, in_str = 0, start, False
    while i < len(text):
        c = text[i]
        if c == '"' and text[i - 1] != '\\':
            in_str = not in_str
        elif not in_str:
            if c == '(':
                depth += 1
            elif c == ')':
                depth -= 1
                if depth == 0:
                    return text[start + 1:i]
        i += 1
    return ''


def annotations(doc, name):
    """All argument strings of @ORM\\<name>(...) occurrences (empty string if no parens)."""
    out = []
    for m in re.finditer(r'@ORM\\' + name + r'\b', doc):
        j = m.end()
        if j < len(doc) and doc[j] == '(':
            out.append(balanced(doc, j))
        else:
            out.append('')
    return out


def has(doc, name):
    return re.search(r'@ORM\\' + name + r'\b', doc) is not None


def arg(s, key, kind='str'):
    # top-level key="value" / key=123 / key=true (not inside nested braces)
    m = re.search(r'(?<![\w])' + key + r'\s*=\s*("([^"]*)"|true|false|-?\d+)', s)
    if not m:
        return None
    raw = m.group(1)
    if raw.startswith('"'):
        return m.group(2)
    if raw in ('true', 'false'):
        return raw == 'true'
    return int(raw)


def options(s):
    m = re.search(r'options\s*=\s*\{(.*?)\}', s, re.S)
    res = {}
    if not m:
        return res
    for k, v in re.findall(r'"(\w+)"\s*:\s*("[^"]*"|[-\w.]+)', m.group(1)):
        v = v.strip('"')
        res[k] = v
    return res


def clean_doc(doc):
    return '\n'.join(re.sub(r'^\s*/?\*+/?\s?', '', l) for l in doc.splitlines())


def parse_class(path):
    src = open(path, encoding='utf-8', errors='ignore').read()
    cm = re.search(r'/\*\*(.*?)\*/\s*class\s+(\w+)', src, re.S)
    if not cm:
        return None
    cdoc = clean_doc(cm.group(1))
    tbl = annotations(cdoc, 'Table')
    if not tbl:
        return None
    ent = OrderedDict()
    ent['class'] = cm.group(2)
    ent['table'] = arg(tbl[0], 'name') or (re.match(r'\s*"([^"]+)"', tbl[0]) or [None, None])[1]
    ent['unique'] = []
    ent['indexes'] = []
    for u in annotations(tbl[0], 'UniqueConstraint'):
        cols = re.search(r'columns\s*=\s*\{([^}]*)\}', u)
        ent['unique'].append({'name': arg(u, 'name'), 'columns': re.findall(r'"([^"]+)"', cols.group(1)) if cols else []})
    for u in annotations(tbl[0], 'Index'):
        cols = re.search(r'columns\s*=\s*\{([^}]*)\}', u)
        ent['indexes'].append({'name': arg(u, 'name'), 'columns': re.findall(r'"([^"]+)"', cols.group(1)) if cols else []})
    ent['columns'] = []
    ent['relations'] = []
    ent['joinTables'] = []

    for pm in re.finditer(r'/\*\*(.*?)\*/\s*(?:private|protected)\s+(?:\??[\w\\|]+\s+)?\$(\w+)', src[cm.end():], re.S):
        doc, prop = clean_doc(pm.group(1)), pm.group(2)
        is_id = has(doc, 'Id')
        gen = has(doc, 'GeneratedValue')
        col = annotations(doc, 'Column')
        if col:
            c = col[0]
            ent['columns'].append(OrderedDict(
                prop=prop, name=arg(c, 'name') or prop, type=arg(c, 'type') or 'string',
                length=arg(c, 'length'), precision=arg(c, 'precision'), scale=arg(c, 'scale'),
                nullable=bool(arg(c, 'nullable')), unique=bool(arg(c, 'unique')),
                pk=is_id, autoinc=gen, options=options(c),
                columnDefinition=arg(c, 'columnDefinition')))
            continue
        for kind in ('ManyToOne', 'OneToOne'):
            rel = annotations(doc, kind)
            if not rel:
                continue
            r = rel[0]
            target = (arg(r, 'targetEntity') or '').split('\\')[-1]
            inverse = arg(r, 'mappedBy') is not None
            jcs = annotations(doc, 'JoinColumn')
            if inverse or not jcs:
                continue  # inverse side / no physical column here
            for j in jcs:
                ent['relations'].append(OrderedDict(
                    prop=prop, kind=kind, target=target,
                    column=arg(j, 'name'), ref=arg(j, 'referencedColumnName') or 'id',
                    nullable=arg(j, 'nullable') if arg(j, 'nullable') is not None else True,
                    onDelete=arg(j, 'onDelete'), pk=is_id))
        mm = annotations(doc, 'ManyToMany')
        if mm:
            jt = annotations(doc, 'JoinTable')
            if jt:
                j = jt[0]
                jc = re.search(r'joinColumns\s*=\s*\{(.*?)\}\s*,\s*inverseJoinColumns', j, re.S)
                ic = re.search(r'inverseJoinColumns\s*=\s*\{(.*)\}\s*$', j.strip(), re.S)
                def parse_jcs(m):
                    return [(arg(x, 'name'), arg(x, 'referencedColumnName') or 'id') for x in annotations(m.group(1), 'JoinColumn')] if m else []
                ent['joinTables'].append(OrderedDict(
                    name=arg(j, 'name'), owner=cm.group(2),
                    target=(arg(mm[0], 'targetEntity') or '').split('\\')[-1],
                    joinColumns=parse_jcs(jc), inverseJoinColumns=parse_jcs(ic)))
    return ent


def main():
    root, out = sys.argv[1], sys.argv[2]
    entities = []
    for dp, _, fs in os.walk(root):
        if '/entity' not in dp.replace('\\', '/') + '/' or '/test' in dp:
            continue
        if dp.endswith('Decorator') or dp.endswith('Listener'):
            continue
        for f in sorted(fs):
            if f.endswith('.php'):
                e = parse_class(os.path.join(dp, f))
                if e:
                    mm = re.search(r'orangehrm(\w+?)Plugin', dp)
                    e['plugin'] = mm.group(1) if mm else ''
                    entities.append(e)
    ov = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'overrides.json')))['primaryKeys']
    for e in entities:
        if e['table'] in ov:
            e['pkOrder'] = ov[e['table']]
            for c in e['columns']:
                c['pk'] = c['name'] in ov[e['table']]
            for r in e['relations']:
                r['pk'] = r['column'] in ov[e['table']]
    entities.sort(key=lambda e: (e['plugin'], e['table']))
    json.dump(entities, open(out, 'w'), indent=1)
    print(f'{len(entities)} entities, {sum(len(e["columns"]) for e in entities)} columns, '
          f'{sum(len(e["relations"]) for e in entities)} FK columns, {sum(len(e["joinTables"]) for e in entities)} join tables')


if __name__ == '__main__':
    main()
