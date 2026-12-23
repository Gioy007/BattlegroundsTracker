#!/usr/bin/env bash
# Repo checks over what is staged for commit; run by the pre-commit hook and by CI.
fail=0

# Real logs carry BattleTags and the repo is public: fixtures and docs use placeholders such as Me#1234.
# A name#digits token counts unless it is a placeholder or a GitHub reference (after a slash or before a closing bracket).
# cinder's own tests use five placeholders of their own, let through only in the vendored code.
tags=$(git grep --cached -I -n -o -E '(^|[^/A-Za-z0-9])[A-Za-z][A-Za-z0-9]{2,11}#[0-9]{4,6}([^]0-9]|$)' -- . ':!src/UnitySpy' \
  | grep -v -E ':[^A-Za-z0-9]?(Me|BattleTag)#1234[^0-9]?$' \
  | grep -v -E '^native/cinder-hs/[^:]*:[0-9]+:[^A-Za-z0-9]?(Hero[#]1234|Local[#]1111|Local[#]1234|Opp[#]2222|Bartender[#]0001)[^0-9]?$')
if [ -n "$tags" ]; then
  echo "Possible real BattleTags (replace them with a placeholder such as Me#1234):"; echo "$tags"; fail=1
fi

# House form for known limits: // shortcut: <the limit>, <when to upgrade>
shortcuts=$(git grep --cached -n -E 'shortcut:' -- '*.cs' | grep -v -E 'shortcut: [^,]+,')
if [ -n "$shortcuts" ]; then
  echo "shortcut comments must read 'shortcut: <the limit>, <when to upgrade>':"; echo "$shortcuts"; fail=1
fi

exit $fail
