#!/usr/bin/env bash
# Clean-install check: installs the latest published Attest the way a stranger would, builds a tiny app against it and runs it.
# Needs curl and the .NET SDK on PATH. Nothing from a repo checkout is used. GH_TOKEN, when set, only lifts the API rate limit.
set -euo pipefail

repo="Egoushka/attest"
packages=("Attest" "Attest.DataAnnotations")
main_package="Attest"

fail() { echo "OUTSIDER-FAIL: $*" >&2; exit 1; }
need() { command -v "$1" >/dev/null 2>&1 || fail "'$1' is not on PATH; a stranger needs it to use Attest"; }

need curl
need dotnet
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1

work="$(mktemp -d)"
server_pid=""
cleanup() {
  if [ -n "$server_pid" ]; then kill "$server_pid" 2>/dev/null || true; fi
  rm -rf "$work"
}
trap cleanup EXIT

# The releases feed, not the REST API: a stranger with no token shares the API's anonymous rate limit. The feed lists prereleases too.
feed="$(curl -fsSL "https://github.com/${repo}/releases.atom")" || fail "cannot reach the releases feed of ${repo}"
tag="$(grep -o "/${repo}/releases/tag/[^\"]*" <<<"$feed" | head -n 1 | sed 's|.*/releases/tag/||' || true)"
[ -n "$tag" ] || fail "no published release for ${repo}; nothing to install"
version="${tag#v}"
echo "latest release: ${tag}"

framework="net$(dotnet --version | cut -d. -f1).0"
app="$work/app"
mkdir -p "$app"

# 1. packages from nuget.org at the release's version; 2. else the .nupkg files attached to the release
write_nuget_config() {
  {
    echo '<configuration><packageSources><clear />'
    if [ -d "$work/feed" ]; then echo "<add key=\"release\" value=\"$work/feed\" />"; fi
    echo '<add key="nuget.org" value="https://api.nuget.org/v3/index.json" />'
    echo '</packageSources></configuration>'
  } >"$app/nuget.config"
}

fetch_release_assets() {
  # Only here is the API needed (asset names); GH_TOKEN, when set, lifts its rate limit.
  release_json="$work/release.json"
  auth=(); if [ -n "${GH_TOKEN:-}" ]; then auth=(-H "Authorization: Bearer ${GH_TOKEN}"); fi
  curl -fsSL ${auth[@]+"${auth[@]}"} -o "$release_json" "https://api.github.com/repos/${repo}/releases/tags/${tag}" || fail "the GitHub releases API did not answer for ${tag}"
  mkdir -p "$work/feed"
  local url count=0
  while IFS= read -r url; do
    curl -fsSL -o "$work/feed/$(basename "$url")" "$url" || fail "cannot download ${url}"
    count=$((count + 1))
  done < <(grep -o '"browser_download_url"[[:space:]]*:[[:space:]]*"[^"]*\.nupkg"' "$release_json" | sed -E 's/.*"(https:[^"]*)"/\1/')
  [ "$count" -gt 0 ] || fail "${main_package} ${version} is not on nuget.org and release ${tag} has no .nupkg asset"
}

add_packages() {
  local id
  for id in "${packages[@]}"; do
    (cd "$app" && dotnet add package "$id" --version "$version") >"$work/add.log" 2>&1 || return 1
  done
}

cat >"$app/app.csproj" <<CS
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>${framework}</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
CS
cat >"$app/Program.cs" <<'CS'
using Attest;

var validator = new CountryValidator();

var bad = validator.ValidateVAT("BE0428759496", Country.BE);
Console.WriteLine($"BE0428759496: {(bad.IsValid ? "ok" : bad.ErrorMessage)}");

var good = validator.ValidateVAT("BE0428759497", Country.BE);
Console.WriteLine($"BE0428759497: {(good.IsValid ? "ok" : good.ErrorMessage)}");

return !bad.IsValid && good.IsValid ? 0 : 1;
CS

write_nuget_config
if add_packages; then
  echo "installed ${main_package} ${version} from nuget.org"
else
  echo "${main_package} ${version} not on nuget.org; using the release assets"
  fetch_release_assets
  write_nuget_config
  add_packages || { cat "$work/add.log" >&2; fail "cannot install ${main_package} ${version}"; }
fi

(cd "$app" && dotnet build -c Release) >"$work/build.log" 2>&1 || { cat "$work/build.log" >&2; fail "the example app does not build against ${version}"; }
(cd "$app" && dotnet list package) | grep -F "${main_package}" || fail "${main_package} is not in the restored project"

# first run: one malformed and one well-formed VAT number
dotnet "$app/bin/Release/${framework}/app.dll" >"$work/run.log" 2>&1 || { cat "$work/run.log" >&2; fail "the example app failed"; }
cat "$work/run.log"
grep -q 'BE0428759497: ok' "$work/run.log" || fail "Attest did not accept the well-formed VAT number"

echo "OUTSIDER-OK: ${main_package} ${version}"
