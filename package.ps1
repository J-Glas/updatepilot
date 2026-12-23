$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
& ./build.ps1 -Test
$output = if ($env:UPDATEPILOT_ISOLATED_BUILD -eq '1') { 'out/validation' } else { 'out/preview3' }
$files = "$output/UpdatePilot.exe","$output/UpdatePilotSetup.exe","$output/SHA256SUMS.txt",'README.md','PRIVACY.md','KNOWN_ISSUES.md','CHANGELOG.md','THIRD_PARTY_NOTICES.md'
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
@{bomFormat='CycloneDX';specVersion='1.5';version=1;components=@($components)}|ConvertTo-Json -Depth 9|Set-Content "$output/sbom.json"
@('UpdatePilot private preview. All rights reserved.',
  'Windows and .NET Framework references use Microsoft platform terms.',
  'See THIRD_PARTY_NOTICES.md. No third-party package restore.',
  ($components.properties.value | Sort-Object -Unique)) | Set-Content "$output/dependencies.txt"
$zip="$output/UpdatePilot-0.1.0-preview.3-win-x64.zip"
Compress-Archive -LiteralPath ($files+@("$output/sbom.json","$output/dependencies.txt")) -DestinationPath $zip -Force
$hash=(Get-FileHash $zip).Hash
"$hash  $([IO.Path]::GetFileName($zip))"|Set-Content "$zip.sha256"
$archive=[IO.Compression.ZipFile]::OpenRead((Resolve-Path $zip))
try {
    foreach($name in 'UpdatePilot.exe','UpdatePilotSetup.exe','sbom.json','dependencies.txt','SHA256SUMS.txt'){
        $entry=$archive.GetEntry($name)
        if(!$entry -or !$entry.Length){throw "Missing $name"}
        $stream=$entry.Open()
        try {
            if((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash "$output/$name").Hash){throw "Mismatch $name"}
        } finally {$stream.Dispose()}
    }
} finally {$archive.Dispose()}
Write-Output $hash
