#!/usr/bin/env bash
# Inject Cross.EventBus* sibling dependency corridors into config.nuspec (CI pack only).
# Run after update-nuspec — that step rewrites deps from csproj and drops ProjectReference siblings.
# Usage: inject-sibling-nuspec-deps.sh '<corridor>'
# Example: inject-sibling-nuspec-deps.sh '[0.0.0,1.0.0)'
set -euo pipefail

CORRIDOR="${1:?corridor required, e.g. [0.0.0,1.0.0)}"
ROOT="$(cd "$(dirname "$0")/../../.." && pwd)"
cd "$ROOT"

TFMS=(net7.0 net8.0 net9.0 net10.0 net11.0)

# Escape for sed replacement (& and \).
sed_escape_repl() {
  printf '%s' "$1" | sed -e 's/[\&]/\\&/g'
}

# Write file via temp (portable; no sed -i).
rewrite_file() {
  local file="$1"
  local tmp
  tmp="$(mktemp)"
  cat >"$tmp"
  mv "$tmp" "$file"
}

# Ensure <dependencies> has at least one <group>; if none, create TFM groups.
ensure_groups() {
  local file="$1"
  if grep -q '<group[ />]' "$file"; then
    return 0
  fi

  local groups_tmp
  groups_tmp="$(mktemp)"
  {
    echo '    <dependencies>'
    local tfm
    for tfm in "${TFMS[@]}"; do
      echo "      <group targetFramework=\"${tfm}\">"
      echo '      </group>'
    done
    echo '    </dependencies>'
  } >"$groups_tmp"

  awk '
    /<dependencies>/ {
      while ((getline line < groupsfile) > 0) print line
      close(groupsfile)
      skip=1
      next
    }
    skip && /<\/dependencies>/ { skip=0; next }
    skip { next }
    { print }
  ' groupsfile="$groups_tmp" "$file" | rewrite_file "$file"
  rm -f "$groups_tmp"
}

# Upsert dependency id=… version=CORRIDOR in every <group>.
upsert_sibling() {
  local file="$1"
  local package_id="$2"
  local ver_esc
  ver_esc="$(sed_escape_repl "$CORRIDOR")"

  if grep -q "id=\"${package_id}\"" "$file"; then
    # Update version on every matching dependency line.
    sed -E "s/(id=\"${package_id}\"[[:space:]]+version=\")[^\"]*\"/\1${ver_esc}\"/" "$file" \
      | rewrite_file "$file"
    return 0
  fi

  # Insert before each </group>.
  local line="        <dependency id=\"${package_id}\" version=\"${CORRIDOR}\" />"
  awk -v line="$line" '
    /<\/group>/ { print line }
    { print }
  ' "$file" | rewrite_file "$file"
}

inject_nuspec() {
  local folder="$1"
  shift
  local -a ids=("$@")
  local nuspec="${folder}/config.nuspec"
  if [[ ! -f "$nuspec" ]]; then
    echo "missing ${nuspec}" >&2
    exit 1
  fi
  ensure_groups "$nuspec"
  local id
  for id in "${ids[@]}"; do
    upsert_sibling "$nuspec" "$id"
  done
  echo "updated ${nuspec} siblings=${ids[*]} version=${CORRIDOR}"
}

inject_nuspec Cross.EventBus Cross.EventBus.Contract
inject_nuspec Cross.EventBus.Providers.RabbitMQ Cross.EventBus.Contract Cross.EventBus
inject_nuspec Cross.EventBus.Providers.AzureServiceBus Cross.EventBus.Contract Cross.EventBus
inject_nuspec Cross.EventBus.IntegrationEventLog Cross.EventBus.Contract Cross.EventBus
