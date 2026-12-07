#!/bin/sh
set -eu

envsubst '${OIDC_AUTHORITY} ${OIDC_CLIENT_ID}' < /etc/nginx/config.js.template > /tmp/config.js
