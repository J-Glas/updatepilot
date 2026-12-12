$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
& ./build.ps1 -Test
$files = 'out/preview3/UpdatePilot.exe','out/preview3/UpdatePilotSetup.exe','out/preview3/SHA256SUMS.txt','README.md','PRIVACY.md','KNOWN_ISSUES.md','CHANGELOG.md','THIRD_PARTY_NOTICES.md'
$components=foreach($file in $files[0..1]){
    $assembly=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Resolve-Path $file)))
    [ordered]@{
        type='application'
        name=[IO.Path]::GetFileName($file)
        version='0.1.0-preview.3'
        hashes=@(@{alg='SHA-256';content=(Get-FileHash $file).Hash})
        properties=@($assembly.GetReferencedAssemblies()|ForEach-Object {@{name='assembly';value=$_.FullName}})
    }
}
@{bomFormat='CycloneDX';specVersion='1.5';version=1;components=@($components)}|ConvertTo-Json -Depth 9|Set-Content out/preview3/sbom.json
$zip='out/preview3/UpdatePilot-0.1.0-preview.3-win-x64.zip'
Compress-Archive -LiteralPath ($files+'out/preview3/sbom.json') -DestinationPath $zip -Force
$hash=(Get-FileHash $zip).Hash
"$hash  $([IO.Path]::GetFileName($zip))"|Set-Content "$zip.sha256"
Write-Output $hash
