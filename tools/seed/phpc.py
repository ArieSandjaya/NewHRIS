#!/usr/bin/env python3
"""Compact PHP migration code: one statement per line, comments/docblocks removed. Usage: phpc.py file [from to]"""
import re, sys
src = open(sys.argv[1], errors='ignore').read()
src = re.sub(r'/\*.*?\*/', '', src, flags=re.S)
src = re.sub(r'(?m)^\s*//.*$', '', src)
lo = int(sys.argv[2]) if len(sys.argv) > 2 else 0
hi = int(sys.argv[3]) if len(sys.argv) > 3 else 10**9
out, cur = [], ''
for n, l in enumerate(src.split('\n'), 1):
    s = l.strip()
    if not s or s.startswith(('use ', 'namespace ', '<?php')):
        continue
    cur = (cur + ' ' + s).strip() if cur else s
    if s.endswith((';', '{', '}')):
        cur = re.sub(r'\s+', ' ', cur)
        cur = re.sub(r'\( ', '(', cur); cur = re.sub(r' \)', ')', cur); cur = re.sub(r'\[ ', '[', cur); cur = re.sub(r' \]', ']', cur)
        cur = re.sub(r',\s*([)\]])', r'\1', cur)
        if lo <= n <= hi:
            out.append(f'{n}: {cur}')
        cur = ''
print('\n'.join(x[:700] for x in out))
