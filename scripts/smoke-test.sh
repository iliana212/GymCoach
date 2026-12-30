#!/usr/bin/env bash
# Smoke test of the Docker stack. It checks what only breaks when the pieces run together: the API and
# the MCP server are up, both reject anonymous calls, Keycloak issues a token, both ACCEPT it (issuer and
# keys validated across containers) and each person only sees their own data.
#
#   docker compose up -d --build --wait
#   bash scripts/smoke-test.sh
#
# Needs: bash, curl and jq. It never calls the language model.
set -euo pipefail

API="${API_URL:-http://localhost:8080}"
KEYCLOAK="${KEYCLOAK_URL:-http://localhost:8180}"
MCP="${MCP_URL:-http://localhost:8081}"

fail() {
  echo "FAIL: $*" >&2
  exit 1
}

status_of() {
  curl -s -o /dev/null -w '%{http_code}' "$@"
}

token_of() {
  curl -fsS -X POST "$KEYCLOAK/realms/gymcoach/protocol/openid-connect/token" \
    -d client_id=gymcoach-api -d grant_type=password -d "username=$1" -d 'password=Demo123!' \
    | jq -r '.access_token // empty'
}

echo "1/7 The API is ready (it reaches PostgreSQL)"
body="$(curl -fsS "$API/health/ready")" || fail "GET /health/ready did not answer"
[ "$body" = "Healthy" ] || fail "GET /health/ready answered '$body'"

echo "2/7 The MCP server is up"
body="$(curl -fsS "$MCP/health")" || fail "GET $MCP/health did not answer"
[ "$body" = "Healthy" ] || fail "GET $MCP/health answered '$body'"

echo "3/7 Anonymous requests are rejected"
code="$(status_of "$API/api/routines")"
[ "$code" = "401" ] || fail "GET /api/routines without a token answered $code (expected 401)"
code="$(status_of -X POST "$MCP/mcp" -H 'Content-Type: application/json' -d '{}')"
[ "$code" = "401" ] || fail "POST /mcp without a token answered $code (expected 401)"

echo "4/7 Keycloak issues a token for each demo user"
demo="$(token_of demo)"
demo2="$(token_of demo2)"
[ -n "$demo" ] && [ -n "$demo2" ] || fail "Keycloak did not return an access_token"

echo "5/7 The API accepts the token"
code="$(status_of -H "Authorization: Bearer $demo" "$API/api/routines")"
[ "$code" = "200" ] || fail "GET /api/routines with a valid token answered $code (expected 200)"

echo "6/7 Each person only sees their own data"
created="$(curl -fsS -X POST "$API/api/sessions" \
  -H "Authorization: Bearer $demo" -H 'Content-Type: application/json' \
  -d '{"sets":[{"exerciseSlug":"push-up","setNumber":1,"reps":10}]}')" || fail "POST /api/sessions failed"
id="$(echo "$created" | jq -r '.id // empty')"
[ -n "$id" ] || fail "the session was created without an id: $created"

code="$(status_of -H "Authorization: Bearer $demo" "$API/api/sessions/$id")"
[ "$code" = "200" ] || fail "the owner got $code for their own session (expected 200)"
code="$(status_of -H "Authorization: Bearer $demo2" "$API/api/sessions/$id")"
[ "$code" = "404" ] || fail "another user got $code for someone else's session (expected 404)"
leaked="$(curl -fsS -H "Authorization: Bearer $demo2" "$API/api/sessions" | jq --arg id "$id" '[.[] | select(.id == $id)] | length')"
[ "$leaked" = "0" ] || fail "someone else's session shows up in the list of another user"

echo "7/7 The MCP server accepts the token"
code="$(status_of -X POST "$MCP/mcp" \
  -H "Authorization: Bearer $demo" -H 'Content-Type: application/json' -H 'Accept: application/json, text/event-stream' \
  -d '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"smoke-test","version":"1.0"}}}')"
[ "$code" = "200" ] || fail "POST /mcp (initialize) with a valid token answered $code (expected 200)"

echo "OK: the stack works end to end"
