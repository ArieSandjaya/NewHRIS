"""Tiny PHP source helpers for reading OrangeHRM migrations (not a PHP parser; only what the schema calls use)."""
import re


class Unknown:
    """A PHP expression we could not evaluate (variable, constant, concatenation...)."""
    def __init__(self, text):
        self.text = text

    def __repr__(self):
        return f'Unknown({self.text!r})'


def strip_comments(src):
    """Remove //, # and /* */ comments while leaving string literals untouched."""
    out, i, n = [], 0, len(src)
    while i < n:
        c = src[i]
        if c in '\'"':
            j = i + 1
            while j < n:
                if src[j] == '\\':
                    j += 2
                    continue
                if src[j] == c:
                    break
                j += 1
            out.append(src[i:j + 1]); i = j + 1
        elif src.startswith('//', i) or (c == '#' and not src.startswith('#[', i)):
            while i < n and src[i] != '\n':
                i += 1
        elif src.startswith('/*', i):
            j = src.find('*/', i + 2)
            i = n if j < 0 else j + 2
        else:
            out.append(c); i += 1
    return ''.join(out)


def balanced(text, open_idx):
    """text[open_idx] is '(' or '['; return index of the matching closer."""
    pairs = {'(': ')', '[': ']'}
    stack, i, n = [], open_idx, len(text)
    while i < n:
        c = text[i]
        if c in '\'"':
            j = i + 1
            while j < n:
                if text[j] == '\\':
                    j += 2
                    continue
                if text[j] == c:
                    break
                j += 1
            i = j + 1
            continue
        if c in pairs:
            stack.append(pairs[c])
        elif c in ')]':
            if not stack or stack.pop() != c:
                return -1
            if not stack:
                return i
        i += 1
    return -1


def split_top(text, sep=','):
    """Split on `sep` at nesting depth 0, respecting strings."""
    parts, depth, cur, i, n = [], 0, [], 0, len(text)
    while i < n:
        c = text[i]
        if c in '\'"':
            j = i + 1
            while j < n:
                if text[j] == '\\':
                    j += 2
                    continue
                if text[j] == c:
                    break
                j += 1
            cur.append(text[i:j + 1]); i = j + 1
            continue
        if c in '([':
            depth += 1
        elif c in ')]':
            depth -= 1
        if c == sep and depth == 0:
            parts.append(''.join(cur)); cur = []
        else:
            cur.append(c)
        i += 1
    tail = ''.join(cur)
    if tail.strip():
        parts.append(tail)
    return parts


def parse_value(s):
    s = s.strip()
    if not s:
        return None
    if s[0] == '[' and s[-1] == ']':
        items = split_top(s[1:-1])
        if any('=>' in ''.join(split_top(it, '>')[:1]) or re.match(r"\s*('[^']*'|\"[^\"]*\"|[\w:]+)\s*=>", it) for it in items):
            d = {}
            for it in items:
                m = re.match(r"\s*('[^']*'|\"[^\"]*\"|[\w:]+)\s*=>\s*(.*)$", it, re.S)
                if not m:
                    return Unknown(s)
                k = m.group(1).strip('\'"')
                d[k] = parse_value(m.group(2))
            return d
        return [parse_value(it) for it in items]
    low = s.lower()
    if low == 'true':
        return True
    if low == 'false':
        return False
    if low == 'null':
        return None
    if re.fullmatch(r'-?[\d_]+', s):
        return int(s.replace('_', ''))
    if re.fullmatch(r'-?[\d_]*\.\d+', s):
        return float(s.replace('_', ''))
    if (s[0] == s[-1]) and s[0] in '\'"' and len(s) >= 2:
        return s[1:-1].replace("\\'", "'")
    m = re.fullmatch(r'(?:\\?Doctrine\\DBAL\\Types\\)?Type::getType\(\s*Types::(\w+)\s*\)', s)
    if m:
        return ('TYPE', m.group(1))
    m = re.fullmatch(r'(?:\\?Doctrine\\DBAL\\Types\\)?Types::(\w+)', s)
    if m:
        return ('TYPE', m.group(1))
    return Unknown(s)


def find_calls(src, name, start=0, end=None):
    """Yield (position, [arg strings]) for every `->name(` or `name(` occurrence."""
    end = end if end is not None else len(src)
    for m in re.finditer(r'(?:->|::)' + re.escape(name) + r'\s*\(', src[start:end]):
        op = start + m.end() - 1
        cl = balanced(src, op)
        if cl < 0:
            continue
        yield start + m.start(), split_top(src[op + 1:cl])
