#!/bin/sh
set -eu

API_BASE="${AREATK_API_BASE_URL:-/}"
cat <<EOF > /usr/share/nginx/html/config.js
window.__AREATK_CONFIG__ = {
  apiBaseUrl: "${API_BASE}"
};
EOF
