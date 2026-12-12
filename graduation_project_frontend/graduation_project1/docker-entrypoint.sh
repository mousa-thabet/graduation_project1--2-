#!/bin/sh
set -eu

API_BASE="${AREATK_API_BASE_URL:-/}"
ESCAPED_API_BASE=$(printf '%s' "$API_BASE" | sed 's/\\/\\\\/g; s/"/\\"/g')
cat <<EOF > /usr/share/nginx/html/config.js
window.__AREATK_CONFIG__ = {
  apiBaseUrl: "${ESCAPED_API_BASE}"
};
EOF
