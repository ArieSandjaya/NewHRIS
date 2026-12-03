#!/usr/bin/env python3
"""Replay OrangeHRM 3.3.3 -> 5.9.1 migrations for the AUTHORIZATION + WORKFLOW seed only.

Scope (deliberate): ohrm_user_role, ohrm_module, ohrm_screen, ohrm_user_role_screen, ohrm_data_group,
ohrm_user_role_data_group, ohrm_api_permission, ohrm_data_group_screen, ohrm_workflow_state_machine, hs_hr_config.
Not replayed: menus, home/default pages, report definitions, e-mail templates, i18n (see docs/seed-scope.md).

Each step below is a transcription of the corresponding Migration.php, in its execution order.
Usage: replay_authz.py <orangehrm-main>/installer/Migration <schema.json> <out_dir>
"""
import json
import os
import sys

import yaml

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from sqlreplay import Replayer, read_sql, split_statements  # noqa: E402
import re  # noqa: E402

MIG, SCHEMA, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
final = {e['table']: e for e in json.load(open(SCHEMA))}
R = Replayer()
db = R.db
warn = []


# ---------------------------------------------------------------- low-level helpers
def cols(table):
    return [r[1] for r in db.execute(f'PRAGMA table_info(`{table}`)')]


def ensure_table(table):
    if cols(table):
        return
    e = final[table]
    names = [c['name'] for c in e['columns']] + [r['column'] for r in e['relations'] if r['column'] not in {c['name'] for c in e['columns']}]
    pk = [c['name'] for c in e['columns'] if c['pk']]
    defs = [f'`{n}` INTEGER PRIMARY KEY AUTOINCREMENT' if (n in pk and len(pk) == 1 and n == 'id') else f'`{n}`' for n in names]
    db.execute(f'CREATE TABLE `{table}` (' + ', '.join(defs) + ')')
    warn.append(f'created {table} from final schema')


def ensure_cols(table, wanted):
    ensure_table(table)
    have = set(cols(table))
    for c in wanted:
        if c not in have:
            db.execute(f'ALTER TABLE `{table}` ADD COLUMN `{c}`')


def insert(table, **v):
    ensure_cols(table, v.keys())
    cur = db.execute(f'INSERT INTO `{table}` ({",".join(f"`{k}`" for k in v)}) VALUES ({",".join("?" * len(v))})', [int(x) if isinstance(x, bool) else x for x in v.values()])
    return cur.lastrowid


def update(table, sets, where):
    ensure_cols(table, sets.keys())
    w = ' AND '.join(f'`{k}`=?' for k in where)
    cur = db.execute(f'UPDATE `{table}` SET {",".join(f"`{k}`=?" for k in sets)} WHERE {w}', list(sets.values()) + list(where.values()))
    return cur.rowcount


def one(table, col, **where):
    w = ' AND '.join(f'`{k}`=?' for k in where)
    r = db.execute(f'SELECT `{col}` FROM `{table}` WHERE {w} ORDER BY 1 LIMIT 1' if col == 'id' else f'SELECT `{col}` FROM `{table}` WHERE {w} LIMIT 1', list(where.values())).fetchone()
    return r[0] if r else None


def module_id(n):
    v = one('ohrm_module', 'id', name=n)
    if v is None:
        raise KeyError(f'module {n}')
    return v


def role_id(n):
    v = one('ohrm_user_role', 'id', name=n)
    if v is None:
        raise KeyError(f'role {n}')
    return v


def dg_id(n):
    r = db.execute('SELECT id FROM ohrm_data_group WHERE name=? ORDER BY id LIMIT 1', [n]).fetchone()
    if not r:
        raise KeyError(f'data group {n}')
    return r[0]


def screen_id(mod, url):
    r = db.execute('SELECT id FROM ohrm_screen WHERE module_id=? AND action_url=? ORDER BY id LIMIT 1', [module_id(mod), url]).fetchone()
    if not r:
        raise KeyError(f'screen {mod}/{url}')
    return r[0]


# ---------------------------------------------------------------- DataGroupHelper / ConfigHelper semantics
def add_dg_perm(dg, role, r=False, c=False, u=False, d=False, self_=False):
    insert('ohrm_user_role_data_group', data_group_id=dg_id(dg), user_role_id=role_id(role), can_read=r, can_create=c, can_update=u, can_delete=d, self=self_)


def perm(p):
    q = p.get('permission', {})
    return dict(r=q.get('read', False), c=q.get('create', False), u=q.get('update', False), d=q.get('delete', False), self_=q.get('self', False))


def y_data_groups(path):
    for name, d in yaml.safe_load(open(path)).items():
        a = d['allowed']
        insert('ohrm_data_group', name=name, description=d['description'], can_read=a.get('read', False), can_create=a.get('create', False), can_update=a.get('update', False), can_delete=a.get('delete', False))
        for p in d['permissions']:
            add_dg_perm(name, p['role'], **perm(p))


def y_apis(path):
    for name, d in yaml.safe_load(open(path)).items():
        a = d['allowed']
        insert('ohrm_data_group', name=name, description=d['description'], can_read=a.get('read', False), can_create=a.get('create', False), can_update=a.get('update', False), can_delete=a.get('delete', False))
        insert('ohrm_api_permission', api_name=d['api'], module_id=module_id(d['module']), data_group_id=dg_id(name))
        for p in d['permissions']:
            add_dg_perm(name, p['role'], **perm(p))


def y_screens(path):
    for name, d in yaml.safe_load(open(path)).items():
        v = dict(name=name, module_id=module_id(d['module']), action_url=d['url'])
        if d.get('menuConfigurator') is not None:
            v['menu_configurator'] = d['menuConfigurator']
        insert('ohrm_screen', **v)
        sid = screen_id(d['module'], d['url'])
        for p in d['permissions']:
            q = p.get('permission', {})
            insert('ohrm_user_role_screen', screen_id=sid, user_role_id=role_id(p['role']), can_read=q.get('read', False), can_create=q.get('create', False), can_update=q.get('update', False), can_delete=q.get('delete', False))


def cfg_set(name, value):
    k = 'name' if 'name' in cols('hs_hr_config') else 'key'
    if one('hs_hr_config', 'value', **{k: name}) is None and not db.execute(f'SELECT 1 FROM hs_hr_config WHERE `{k}`=?', [name]).fetchone():
        insert('hs_hr_config', **{k: name, 'value': value})
    else:
        update('hs_hr_config', {'value': value}, {k: name})


def cfg_insert(name, value):  # plain insert (no upsert), as in the 4.x migrations
    k = 'name' if 'name' in cols('hs_hr_config') else 'key'
    insert('hs_hr_config', **{k: name, 'value': value})


def cfg_del(name):
    k = 'name' if 'name' in cols('hs_hr_config') else 'key'
    db.execute(f'DELETE FROM hs_hr_config WHERE `{k}`=?', [name])


def wf(workflow, state, role, action, result, notify=None, prio=None):
    v = dict(workflow=str(workflow), state=state, role=role, action=str(action), resulting_state=result)
    if notify is not None:
        v['roles_to_notify'] = notify
    if prio is not None:
        v['priority'] = prio
    insert('ohrm_workflow_state_machine', **v)


def mod(name, display=None):
    v = dict(name=name, status=1)
    if display:
        v['display_name'] = display
    insert('ohrm_module', **v)


# ---------------------------------------------------------------- baseline: 3.3.3
base = os.path.join(MIG, 'V3_3_3')
for i, s in enumerate(split_statements(read_sql(os.path.join(base, 'dbscript-1.sql')))):
    if re.match(r'create\s+table', s.lower()):
        R.run(s, f'db1#{i}')
R.run_file(os.path.join(base, 'dbscript-2.sql'))
errs = [m for l, m in R.log if l == 'error']
assert not errs, errs[:3]
Y = lambda v, f: os.path.join(MIG, v, 'permission', f)  # noqa: E731
steps = []


def step(v):
    def deco(fn):
        steps.append((v, fn))
        return fn
    return deco


@step('4.0')
def _():
    insert('ohrm_screen', name='Register OAuth Client', module_id=module_id('admin'), action_url='registerOAuthClient')


@step('4.1')
def _():
    cfg_set('open_source_integrations', '<xml><integrations></integrations></xml>')
    cfg_set('authentication.status', 'Enable')
    cfg_set('authentication.enforce_password_strength', 'on')
    cfg_set('authentication.default_required_password_strength', 'strong')


@step('4.2')
def _():
    mod('maintenance')
    y_data_groups(Y('V4_2', 'data_group.yaml'))
    y_screens(Y('V4_2', 'screen.yaml'))


@step('4.3')
def _():
    mod('marketPlace')
    y_screens(Y('V4_3', 'screen.yaml'))
    cfg_insert('base_url', 'https://marketplace.orangehrm.com')
    y_data_groups(Y('V4_3', 'data_group.yaml'))
    insert('ohrm_data_group_screen', data_group_id=dg_id('Marketplace'), screen_id=one('ohrm_screen', 'id', action_url='ohrmAddons'), permission=1)


@step('4.4')
def _():
    mod('buzz')
    y_data_groups(Y('V4_4_0', 'data_group.yaml'))
    cfg_insert('buzz_comment_text_lenth', '250')
    y_screens(Y('V4_4_0', 'screen.yaml'))
    for k, v in [('buzz_refresh_time', '60000'), ('buzz_share_count', '10'), ('buzz_initial_comments', '2'), ('buzz_viewmore_comment', '5'),
                 ('buzz_like_count', '5'), ('buzz_time_format', 'h:i a'), ('buzz_most_like_posts', '5'), ('buzz_post_text_lenth', '500'),
                 ('buzz_post_text_lines', '5'), ('buzz_cookie_valid_time', '5000'), ('buzz_most_like_shares', '5'), ('buzz_image_max_dimension', '1024')]:
        cfg_insert(k, v)
    cfg_insert('buzz_max_notification_period', '-1 week')


@step('4.6')
def _():
    y_screens(Y('V4_6_0', 'screen.yaml'))


@step('4.9')
def _():
    y_screens(Y('V4_9_0', 'screen.yaml'))


@step('5.0-beta')
def _():
    y_apis(Y('V5_0_0_beta', 'api.yaml'))
    y_data_groups(Y('V5_0_0_beta', 'data_group.yaml'))
    y_screens(Y('V5_0_0_beta', 'screen.yaml'))
    for m, url, name in [('pim', 'viewDefinedPredefinedReports', 'PIM Reports List'), ('pim', 'definePredefinedReport', 'Define PIM reports'),
                         ('pim', 'displayPredefinedReport', 'Display PIM reports'), ('pim', 'pimCsvImport', 'Data Import')]:
        update('ohrm_screen', {'module_id': module_id(m)}, {'action_url': url, 'name': name})


@step('5.0')
def _():
    y_apis(Y('V5_0_0', 'api.yaml'))
    y_data_groups(Y('V5_0_0', 'data_group.yaml'))
    y_screens(Y('V5_0_0', 'screen.yaml'))
    for url in ['viewCustomers', 'viewProjects', 'addCustomer', 'saveProject']:   # executed after the YAML inserts
        update('ohrm_screen', {'module_id': module_id('time')}, {'action_url': url})
    update('ohrm_user_role_data_group', {'can_update': 0}, {'data_group_id': dg_id('time_projects'), 'user_role_id': role_id('ProjectAdmin')})
    add_dg_perm('attendance_summary', 'Admin', True, False, False, False, True)
    add_dg_perm('time_employee_reports', 'Admin', True, False, False, False, True)
    add_dg_perm('time_employee_reports', 'Supervisor', False, False, False, False, True)
    insert('ohrm_user_role_screen', screen_id=one('ohrm_screen', 'id', name='Register OAuth Client'), user_role_id=role_id('Admin'), can_read=1, can_create=1, can_update=1, can_delete=1)
    ensure_cols('ohrm_module', ['display_name'])
    for m, d in {'core': 'Core', 'admin': 'Admin', 'pim': 'PIM', 'leave': 'Leave', 'time': 'Time', 'attendance': 'Attendance', 'recruitment': 'Recruitment',
                 'recruitmentApply': 'Recruitment Apply', 'communication': 'Communication', 'dashboard': 'Dashboard', 'performance': 'Performance',
                 'directory': 'Directory', 'maintenance': 'Maintenance', 'marketPlace': 'Market Place', 'buzz': 'Buzz'}.items():
        update('ohrm_module', {'display_name': d}, {'name': m})
    if 'key' in cols('hs_hr_config'):
        db.execute('ALTER TABLE hs_hr_config RENAME COLUMN `key` TO `name`')   # 5.0 renames the config key column


@step('5.1')
def _():
    perf = module_id('performance')
    update('ohrm_screen', {'action_url': 'viewPerformanceTracker'}, {'module_id': perf, 'name': 'Manage_Trackers'})
    update('ohrm_screen', {'action_url': 'searchEvaluatePerformanceReview'}, {'module_id': perf, 'name': 'Search Evaluate Performance'})
    y_apis(Y('V5_1_0', 'api.yaml'))
    y_data_groups(Y('V5_1_0', 'data_group.yaml'))
    y_screens(Y('V5_1_0', 'screen.yaml'))
    update('ohrm_screen', {'action_url': 'searchPerformanceReview'}, {'name': 'Search Performance Review'})
    add_dg_perm('apiv2_admin_job_title', 'Interviewer', True)
    add_dg_perm('apiv2_admin_job_title', 'HiringManager', True)
    rl = screen_id('performance', 'searchEvaluatePerformanceReview')
    update('ohrm_user_role_screen', {'user_role_id': role_id('Supervisor')}, {'screen_id': rl})
    for st, ro, ac, res in [('INITIAL', 'ADMIN', 1, 'SAVED'), ('INITIAL', 'ADMIN', 2, 'ACTIVATED'), ('SAVED', 'ADMIN', 1, 'SAVED'), ('SAVED', 'ADMIN', 2, 'ACTIVATED'),
                            ('ACTIVATED', 'ADMIN', 3, 'IN PROGRESS'), ('ACTIVATED', 'ADMIN', 4, 'COMPLETED'), ('IN PROGRESS', 'ADMIN', 3, 'IN PROGRESS'),
                            ('IN PROGRESS', 'ADMIN', 4, 'COMPLETED'), ('ACTIVATED', 'SUPERVISOR', 3, 'IN PROGRESS'), ('ACTIVATED', 'SUPERVISOR', 4, 'COMPLETED'),
                            ('IN PROGRESS', 'SUPERVISOR', 3, 'IN PROGRESS'), ('IN PROGRESS', 'SUPERVISOR', 4, 'COMPLETED')]:
        wf(5, st, ro, ac, res)                       # FLOW_REVIEW
    for st, ro, ac, res in [('SELF COMPLETED', 'ADMIN', 3, 'SUPERVISOR UPDATED'), ('SUPERVISOR UPDATED', 'ADMIN', 3, 'SUPERVISOR UPDATED'),
                            ('SELF COMPLETED', 'SUPERVISOR', 3, 'SUPERVISOR UPDATED'), ('SUPERVISOR UPDATED', 'SUPERVISOR', 3, 'SUPERVISOR UPDATED'),
                            ('INITIAL', 'ESS USER', 1, 'SELF IN PROGRESS'), ('INITIAL', 'ESS USER', 2, 'SELF COMPLETED'),
                            ('SELF IN PROGRESS', 'ESS USER', 1, 'SELF IN PROGRESS'), ('SELF IN PROGRESS', 'ESS USER', 2, 'SELF COMPLETED')]:
        wf(6, st, ro, ac, res)                       # FLOW_SELF_REVIEW
    insert('ohrm_user_role_screen', screen_id=rl, user_role_id=role_id('Admin'), can_read=1, can_create=0, can_update=1, can_delete=0)
    et = screen_id('performance', 'viewEmployeePerformanceTrackerList')
    update('ohrm_user_role_screen', {'user_role_id': role_id('Reviewer')}, {'screen_id': et, 'user_role_id': role_id('ESS')})


@step('5.2')
def _():
    y_apis(Y('V5_2_0', 'api.yaml'))
    y_screens(Y('V5_2_0', 'screen.yaml'))
    y_data_groups(Y('V5_2_0', 'data_group.yaml'))
    db.execute("DELETE FROM ohrm_data_group WHERE name='ldap_configuration'")
    db.execute("DELETE FROM ohrm_screen WHERE name='LDAP Configuration'")
    db.execute("DELETE FROM ohrm_module WHERE name='ldapAuthentication'")
    for k in ['ldap_domain_name', 'ldap_port', 'ldap_server', 'ldap_status', 'beacon.activation_acceptance_status', 'beacon.activiation_status', 'beacon.company_name',
              'beacon.flash_period', 'beacon.lock', 'beacon.next_flash_time', 'beacon.uuid', 'showSIN', 'showSSN', 'showTaxExemptions']:
        cfg_del(k)
    cfg_set('help.url', 'https://starterhelp.orangehrm.com')
    cfg_set('help.processorClass', 'ZendeskHelpProcessor')


@step('5.3')
def _():
    y_apis(Y('V5_3_0', 'api.yaml'))
    y_data_groups(Y('V5_3_0', 'data_group.yaml'))


@step('5.4')
def _():
    mod('auth', 'Auth')
    mod('mobile', 'Mobile')
    for k, v in [('min_password_length', '8'), ('min_uppercase_letters', '1'), ('min_lowercase_letters', '1'), ('min_numbers_in_password', '1'),
                 ('min_special_characters', '1'), ('default_required_password_strength', 'strong'), ('is_spaces_allowed', 'false')]:
        cfg_set('auth.password_policy.' + k, v)
    y_apis(Y('V5_4_0', 'api.yaml'))
    for dg in ['apiv2_attendance_configuration', 'apiv2_time_time_sheet_config', 'apiv2_pim_employee_work_shift']:
        add_dg_perm(dg, 'ESS', True)


@step('5.5')
def _():
    mod('claim', 'Claim')
    y_apis(Y('V5_5_0', 'api.yaml'))
    # cleanClaimScreens(): deletes pre-existing addon screens by name - no rows exist on a fresh install
    n = db.execute("DELETE FROM ohrm_screen WHERE name IN ('Events','Expense Types','Employee Claim List','Assign Claim','Submit Claim','My Claims List','View Claim Module','View Create Event','View Create Expense')").rowcount
    if n:
        warn.append(f'5.5.0 cleanClaimScreens deleted {n} rows on a fresh install (unexpected)')
    y_screens(Y('V5_5_0', 'screens.yaml'))
    claim = [('INITIATED', 'ESS USER', 1, 'SUBMITTED', 10), ('INITIATED', 'ESS USER', 4, 'CANCELLED', 10), ('SUBMITTED', 'ESS USER', 4, 'CANCELLED', 10),
             ('REJECTED', 'ESS USER', 1, 'SUBMITTED', 10), ('INITIATED', 'ADMIN', 1, 'PAID', 0), ('APPROVED', 'ADMIN', 5, 'REJECTED', 0),
             ('SUBMITTED', 'ADMIN', 2, 'PAID', 10), ('SUBMITTED', 'ADMIN', 5, 'REJECTED', 0), ('APPROVED', 'ADMIN', 3, 'PAID', 0),
             ('INITIATED', 'SUPERVISOR', 1, 'APPROVED', 0), ('SUBMITTED', 'SUPERVISOR', 2, 'APPROVED', 0), ('SUBMITTED', 'SUPERVISOR', 5, 'REJECTED', 0)]
    for st, ro, ac, res, pr in claim:
        wf(7, st, ro, ac, res, '', pr)               # FLOW_CLAIM


@step('5.6')
def _():
    y_apis(Y('V5_6_0', 'api.yaml'))


@step('5.7')
def _():
    y_apis(Y('V5_7_0', 'api.yaml'))
    y_data_groups(Y('V5_7_0', 'data_group.yaml'))
    g = dg_id('apiv2_admin_localization_languages')
    update('ohrm_data_group', {'can_delete': 1}, {'id': g})
    update('ohrm_user_role_data_group', {'can_delete': 1}, {'data_group_id': g, 'user_role_id': role_id('Admin')})
    y_screens(Y('V5_7_0', 'screen.yaml'))


@step('5.9')
def _():
    y_screens(Y('V5_9_0', 'screen.yaml'))
    y_apis(Y('V5_9_0', 'api.yaml'))
    cfg_set('workspace.notifications.enabled', '0')   # CONFIG_KEY_WORKSPACE_ENABLED


for v, fn in steps:
    try:
        fn()
    except Exception as ex:
        print(f'FAILED at {v}: {type(ex).__name__}: {ex}')
        raise
    print(f'ok {v}')

# ---------------------------------------------------------------- persist the in-memory result for the checker/exporter
os.makedirs(OUT, exist_ok=True)
disk = os.path.join(OUT, 'authz_replay.sqlite')
if os.path.exists(disk):
    os.remove(disk)
db.commit()
db.execute(f"VACUUM INTO '{disk}'")
open(os.path.join(OUT, 'replay_warnings.txt'), 'w').write('\n'.join(warn) + '\n')
print('warnings:', len(warn))
