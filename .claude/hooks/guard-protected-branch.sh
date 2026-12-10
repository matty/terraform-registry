#!/usr/bin/env bash
# PreToolUse(Bash): refuse git commit/push on develop or main.
# develop is PR-only and main is a stale release branch; work belongs on a feature branch.
set -euo pipefail

cmd=$(jq -r '.tool_input.command // empty')
[[ -n "$cmd" ]] || exit 0

deny() {
  jq -n --arg r "$1" '{hookSpecificOutput: {hookEventName: "PreToolUse", permissionDecision: "deny", permissionDecisionReason: $r}}'
  exit 0
}

# Only care about git commit / git push invocations.
grep -Eq '(^|[;&|[:space:]])git([[:space:]]+-C[[:space:]]+[^[:space:]]+)?[[:space:]]+(commit|push)([[:space:]]|$)' <<<"$cmd" || exit 0

branch=$(git -C "${CLAUDE_PROJECT_DIR:-.}" symbolic-ref --short -q HEAD 2>/dev/null || true)

# Explicit push to a protected branch, e.g. `git push origin develop` or `HEAD:main`.
if grep -Eq 'git([[:space:]]+-C[[:space:]]+[^[:space:]]+)?[[:space:]]+push([[:space:]]+[^;&|]*)?[[:space:]:](develop|main)([[:space:]]|$)' <<<"$cmd"; then
  deny "Pushing to develop/main is not allowed: develop is PR-only and main is a stale release branch. Push a feature branch and open a PR against develop."
fi

if [[ "$branch" == "develop" || "$branch" == "main" ]]; then
  deny "Current branch is '$branch'. Create a feature branch off origin/develop first (git switch -c <type>/<name> origin/develop), then commit/push there."
fi
exit 0
