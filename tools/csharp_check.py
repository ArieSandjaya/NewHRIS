#!/usr/bin/env python3
"""Offline static checks for the hand-written C# (there is no compiler in the environment that generated it).

Catches the mistakes most likely without a compiler: unbalanced brackets, `_db.<DbSet>` names that do not exist,
properties in `new Entity { ... }` initializers that the entity does not have, and `using Ohrm.*` namespaces that do not exist.
It is NOT a substitute for `dotnet build`.   Usage: csharp_check.py <repo root>
"""
import os
import re
import sys

ROOT = sys.argv[1]
SRC = os.path.join(ROOT, 'src')
HAND = ['Ohrm.Core', 'Ohrm.Api', 'Ohrm.Core.Tests']
problems = []


def strip_code(src, path):
    """Replace comments and string/char literal contents by spaces, keeping line structure. Handles @"", $"" (with nested expressions)."""
    out, i, n = [], 0, len(src)

    def blank(s):
        return re.sub(r'[^\n]', ' ', s)

    def skip_string(i, verbatim, interp):
        """i points just after the opening quote; return index after the closing quote."""
        while i < n:
            c = src[i]
            if verbatim:
                if c == '"':
                    if i + 1 < n and src[i + 1] == '"':
                        i += 2
                        continue
                    return i + 1
            else:
                if c == '\\':
                    i += 2
                    continue
                if c == '"':
                    return i + 1
            if interp and c == '{':
                if i + 1 < n and src[i + 1] == '{':
                    i += 2
                    continue
                i = skip_interpolation(i + 1)
                continue
            i += 1
        return i

    def skip_interpolation(i):
        depth = 1
        while i < n and depth:
            c = src[i]
            if c == '"':
                i = skip_string(i + 1, False, False)
                continue
            if c == '{':
                depth += 1
            elif c == '}':
                depth -= 1
            i += 1
        return i

    while i < n:
        c = src[i]
        if src.startswith('//', i):
            j = src.find('\n', i)
            j = n if j < 0 else j
            out.append(blank(src[i:j])); i = j
        elif src.startswith('/*', i):
            j = src.find('*/', i + 2)
            j = n if j < 0 else j + 2
            out.append(blank(src[i:j])); i = j
        elif src.startswith('$@"', i) or src.startswith('@$"', i):
            j = skip_string(i + 3, True, True); out.append(blank(src[i:j])); i = j
        elif src.startswith('@"', i):
            j = skip_string(i + 2, True, False); out.append(blank(src[i:j])); i = j
        elif src.startswith('$"', i):
            j = skip_string(i + 2, False, True); out.append(blank(src[i:j])); i = j
        elif c == '"':
            j = skip_string(i + 1, False, False); out.append(blank(src[i:j])); i = j
        elif c == "'" and re.match(r"'(\\.|[^\\'])'", src[i:i + 4]):
            m = re.match(r"'(\\.|[^\\'])'", src[i:i + 4]); out.append(' ' * len(m.group(0))); i += len(m.group(0))
        else:
            out.append(c); i += 1
    return ''.join(out)


def cs_files(project):
    base = os.path.join(SRC, project)
    for dp, _, fs in os.walk(base):
        if '/obj' in dp or '/bin' in dp:
            continue
        for f in fs:
            if f.endswith('.cs'):
                yield os.path.join(dp, f)


# ---- 1. bracket balance -----------------------------------------------------------------------------------------------
all_projects = HAND + ['Ohrm.Domain']
stripped = {}
for proj in all_projects:
    for f in cs_files(proj):
        s = strip_code(open(f, encoding='utf-8').read(), f)
        stripped[f] = s
        stack = []
        pairs = {')': '(', ']': '[', '}': '{'}
        line = 1
        for ch in s:
            if ch == '\n':
                line += 1
            elif ch in '([{':
                stack.append((ch, line))
            elif ch in ')]}':
                if not stack or stack[-1][0] != pairs[ch]:
                    problems.append(f'{os.path.relpath(f, ROOT)}:{line}: unbalanced {ch}')
                    break
                stack.pop()
        else:
            if stack:
                problems.append(f'{os.path.relpath(f, ROOT)}:{stack[-1][1]}: unclosed {stack[-1][0]}')

# ---- 2. DbSet names ----------------------------------------------------------------------------------------------------
ctx = open(os.path.join(SRC, 'Ohrm.Domain', 'OhrmDbContext.cs'), encoding='utf-8').read()
dbsets = set(re.findall(r'DbSet<\w+>\s+(\w+)\s*=>', ctx))
db_members = {'Database', 'SaveChangesAsync', 'SaveChanges', 'Set', 'ChangeTracker', 'Entry', 'Model'}
for proj in HAND:
    for f in cs_files(proj):
        for m in re.finditer(r'\b_db\.(\w+)', stripped[f]):
            name = m.group(1)
            if name not in dbsets and name not in db_members:
                ln = stripped[f][:m.start()].count('\n') + 1
                problems.append(f'{os.path.relpath(f, ROOT)}:{ln}: _db.{name} is not a DbSet of OhrmDbContext')

# ---- 3. entity properties in object initializers -----------------------------------------------------------------------
ent_dir = os.path.join(SRC, 'Ohrm.Domain', 'Entities')
entities = {}
for f in os.listdir(ent_dir):
    t = open(os.path.join(ent_dir, f), encoding='utf-8').read()
    entities[f[:-3]] = set(re.findall(r'public\s+[\w<>\[\]\?]+\s+(\w+)\s*\{ get; set; \}', t))
for proj in HAND:
    for f in cs_files(proj):
        s = stripped[f]
        for m in re.finditer(r'\bnew\s+(\w+)\s*(?:\(\s*\))?\s*\{', s):
            tname = m.group(1)
            if tname not in entities:
                continue
            depth, i = 1, m.end()
            body_start = i
            while i < len(s) and depth:
                depth += (s[i] == '{') - (s[i] == '}')
                i += 1
            body = s[body_start:i - 1]
            # only top-level `Name =` assignments
            d, cur, parts = 0, '', []
            for ch in body:
                if ch in '({[':
                    d += 1
                elif ch in ')}]':
                    d -= 1
                if ch == ',' and d == 0:
                    parts.append(cur); cur = ''
                else:
                    cur += ch
            parts.append(cur)
            for p in parts:
                pm = re.match(r'\s*(\w+)\s*=', p)
                if pm and pm.group(1) not in entities[tname]:
                    ln = s[:m.start()].count('\n') + 1
                    problems.append(f'{os.path.relpath(f, ROOT)}:{ln}: new {tname} {{ {pm.group(1)} = ... }} but {tname} has no such property')

# ---- 4. `using Ohrm.*` must name a real namespace ----------------------------------------------------------------------------
namespaces = set()
for proj in all_projects:
    for f in cs_files(proj):
        for m in re.finditer(r'^\s*namespace\s+([\w.]+)', stripped[f], re.M):
            namespaces.add(m.group(1))
for proj in HAND:
    for f in cs_files(proj):
        for m in re.finditer(r'^\s*using\s+(Ohrm[\w.]*)\s*;', stripped[f], re.M):
            if m.group(1) not in namespaces:
                problems.append(f'{os.path.relpath(f, ROOT)}: using {m.group(1)} - no such namespace in the repo')

# ---- 5. duplicate top-level types per namespace ----------------------------------------------------------------------------
seen = {}
for proj in HAND:
    for f in cs_files(proj):
        s = stripped[f]
        ns = re.search(r'^\s*namespace\s+([\w.]+)', s, re.M)
        for m in re.finditer(r'^\s*(?:public|internal)\s+(?:sealed\s+|static\s+|abstract\s+|readonly\s+|partial\s+)*(?:class|record struct|record|struct|interface|enum)\s+(\w+)', s, re.M):
            key = ((ns.group(1) if ns else ''), m.group(1))
            if key in seen and seen[key] != f:
                problems.append(f'duplicate type {key[0]}.{key[1]} in {os.path.relpath(f, ROOT)} and {os.path.relpath(seen[key], ROOT)}')
            seen[key] = f

# ---- 6. member paths used inside LINQ lambdas, resolved through navigation property types ---------------------------------
prop_types = {}
for f in os.listdir(ent_dir):
    t = open(os.path.join(ent_dir, f), encoding='utf-8').read()
    prop_types[f[:-3]] = {m.group(2): m.group(1).rstrip('?') for m in re.finditer(r'public\s+([\w<>\[\]\?]+)\s+(\w+)\s*\{ get; set; \}', t)}
PATHS = [
    ('ScreenPermission', ['UserRole.Name', 'Screen.ActionUrl', 'Screen.Module.Name', 'CanRead', 'CanCreate', 'CanUpdate', 'CanDelete']),
    ('DataGroupPermission', ['UserRole.Name', 'DataGroup.Name', 'Self', 'DataGroupId', 'CanRead', 'CanCreate', 'CanUpdate', 'CanDelete']),
    ('ApiPermission', ['ApiName', 'DataGroupId']),
    ('Screen', ['ActionUrl', 'Module.Name']),
    ('ProjectAdmin', ['EmpNumber', 'Project.Deleted']),
    ('Vacancy', ['HiringManagerId']),
    ('InterviewInterviewer', ['InterviewerId', 'Interview.CandidateVacancyId']),
    ('ReportTo', ['ErepSupEmpNumber']),
    ('PerformanceTrackerReviewer', ['ReviewerId', 'PerformanceTracker.Status']),
    ('User', ['Id', 'UserName', 'UserPassword', 'Deleted', 'Status', 'DateEntered', 'DateModified', 'EmpNumber', 'UserRoleId', 'UserRole.Name',
              'UserRole.IsPredefined', 'Employee.TerminationId', 'CreatedBy', 'ModifiedUserId', 'UserRole.DisplayName', 'UserRole.Id',
              'Employee.EmpNumber', 'Employee.EmployeeId', 'Employee.FirstName', 'Employee.MiddleName', 'Employee.LastName']),
    ('UserRole', ['Id', 'Name', 'DisplayName', 'IsAssignable']),
    ('Nationality', ['Id', 'Name']),
    ('Country', ['CountryCode']),
    ('Subunit', ['Id', 'Level', 'Name', 'UnitId', 'Description', 'Lft', 'Rgt']),
    ('JobTitle', ['Id', 'JobTitleName', 'JobDescription', 'Note', 'IsDeleted']),
    ('EmploymentStatus', ['Id', 'Name']),
    ('JobCategory', ['Id', 'Name']),
    ('UniqueId', ['TableName', 'LastId']),
    ('Config', ['Name', 'Value']),
    ('Organization', ['Name', 'Country']),
    ('Employee', ['EmpNumber', 'EmployeeId', 'FirstName', 'LastName', 'MiddleName', 'WorkEmail', 'WorkTelephone', 'TerminationId']),
    ('LoginLog', ['UserId', 'UserName', 'UserRoleName', 'UserRolePredefined', 'LoginTime']),
]
for start, paths in PATHS:
    if start not in prop_types:
        problems.append(f'entity {start} does not exist')
        continue
    for path in paths:
        cur = start
        for seg in path.split('.'):
            if cur not in prop_types or seg not in prop_types[cur]:
                problems.append(f'{start}.{path}: {cur} has no property {seg}')
                break
            cur = prop_types[cur][seg]

n_files = sum(1 for p in all_projects for _ in cs_files(p))
print(f'checked {n_files} C# files ({len(dbsets)} DbSets, {len(entities)} entities, {len(namespaces)} namespaces)')
for p in problems:
    print('  !', p)
print('OK' if not problems else f'{len(problems)} problem(s)')
sys.exit(1 if problems else 0)
