#!/usr/bin/env bash
# Prints published=true|false to GITHUB_OUTPUT for $VERSION on $REGISTRY (maven|nuget|npm).
# A 404 means the package has no versions yet (false); any other non-200 answer fails the step.
set -euo pipefail

case "$REGISTRY" in
  maven) url="https://repo1.maven.org/maven2/com/optivem/optivem-testing/maven-metadata.xml"; name="Maven Central com.optivem:optivem-testing" ;;
  nuget) url="https://api.nuget.org/v3-flatcontainer/optivem.testing/index.json"; name="NuGet.org Optivem.Testing" ;;
  npm)   url="https://registry.npmjs.org/@optivem%2foptivem-testing"; name="npm @optivem/optivem-testing" ;;
  *) echo "::error::Unknown registry '$REGISTRY' (expected maven, nuget or npm)"; exit 1 ;;
esac

body="$(mktemp)"
code=""
for attempt in 1 2 3; do
  code="$(curl -sS -o "$body" -w '%{http_code}' --max-time 30 "$url" || echo "000")"
  [[ "$code" == 200 || "$code" == 404 ]] && break
  echo "Attempt $attempt: $name answered HTTP $code, retrying in 10 s..."
  sleep 10
done

case "$code" in
  404) published=false ;;
  200)
    case "$REGISTRY" in
      maven) grep -qF "<version>${VERSION}</version>" "$body" && published=true || published=false ;;
      nuget) jq -e --arg v "$VERSION" '.versions | index($v) != null' "$body" > /dev/null && published=true || published=false ;;
      npm)   jq -e --arg v "$VERSION" '.versions | has($v)' "$body" > /dev/null && published=true || published=false ;;
    esac ;;
  *) echo "::error::Could not tell whether $VERSION is on $name: HTTP $code from $url after 3 attempts. Check the registry's status page, then re-run."; exit 1 ;;
esac

if [[ "$published" == true ]]; then
  echo "✅ $VERSION is already on $name: its publish steps are skipped; availability and the release smoke tests still run."
else
  echo "📦 $VERSION is not on $name yet: it will be published."
fi
echo "published=$published" >> "$GITHUB_OUTPUT"
