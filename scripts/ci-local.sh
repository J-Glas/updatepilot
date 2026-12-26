#!/usr/bin/env bash
set -euo pipefail

root=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
ci=${UPDATENHEIMER_CI_ROOT:-"$HOME/.local/share/updatenheimer-ci"}
evidence=${UPDATENHEIMER_CI_EVIDENCE:-"$ci/evidence/local-$(git -C "$root" rev-parse --short HEAD)"}
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
mkdir -p "$evidence"
csc=$(find "$ci/dotnet/sdk" -path '*/Roslyn/bincore/csc.dll' -print | sort -V | tail -1)
test -n "$csc"
test -x "$ci/gitleaks/gitleaks"
test -x "$ci/actionlint"

cat >"$tmp/csc" <<EOF
#!/usr/bin/env bash
exec "$ci/dotnet/dotnet" "$csc" "\$@"
EOF
cat >"$tmp/wine-run" <<EOF
#!/usr/bin/env bash
set -euo pipefail
export DISPLAY="\${DISPLAY:-:99}"
export WINEPREFIX="$ci/wineprefix10"
export WINEARCH=win64
export WINEDEBUG=-all
path=\$1
shift
exec /opt/wine-cachyos/bin/wine "\$(/opt/wine-cachyos/bin/winepath -w "\$path")" "\$@"
EOF
chmod +x "$tmp/csc" "$tmp/wine-run"

export UPDATENHEIMER_CSC="$tmp/csc"
export UPDATENHEIMER_WPF="$ci/nuget/net48/build/.NETFramework/v4.8"
export UPDATENHEIMER_TEST_RUNNER="$tmp/wine-run"

"$ci/powershell/pwsh" -NoProfile -File "$root/build.ps1" -Test 2>&1 | tee "$evidence/windows-tests.log"
"$ci/powershell/pwsh" -NoProfile -File "$root/package.ps1" 2>&1 | tee "$evidence/windows-package.log"
"$ci/gitleaks/gitleaks" git --log-opts='--all' --redact --report-format json --report-path "$evidence/gitleaks-git.json" "$root" >"$evidence/gitleaks-git.log" 2>&1
"$ci/gitleaks/gitleaks" dir --redact --report-format json --report-path "$evidence/gitleaks-dir.json" "$root" >"$evidence/gitleaks-dir.log" 2>&1
"$ci/actionlint" "$root/.github/workflows/ci.yml" >"$evidence/actionlint.log" 2>&1
(
  cd "$root/out/preview3"
  sha256sum -c SHA256SUMS.txt
  sha256sum -c artifact-sha256.txt
  sha256sum -c Updatenheimer-0.1.0-preview.3-win-x64.zip.sha256
) >"$evidence/checksums.log" 2>&1
printf 'build_tests=PASS\npackage=PASS\ngitleaks_git=PASS\ngitleaks_dir=PASS\nactionlint=PASS\nchecksums=PASS\n' | tee "$evidence/RESULT.txt"
