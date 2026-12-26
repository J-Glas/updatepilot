$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
& ./build.ps1 -Test
$files = 'out/preview3/Updatenheimer.exe','out/preview3/UpdatenheimerSetup.exe','out/preview3/SHA256SUMS.txt','README.md','PRIVACY.md','KNOWN_ISSUES.md','CHANGELOG.md','THIRD_PARTY_NOTICES.md'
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
$references=foreach($component in $components){$component.properties|ForEach-Object {$_.value}}
$references|Sort-Object -Unique|Set-Content out/preview3/dependencies.txt
$licenseFiles='LICENSE','THIRD_PARTY_NOTICES.md'
$licenseReport=foreach($file in $licenseFiles){
    $hash=(Get-FileHash $file -Algorithm SHA256).Hash
    "$file`t$hash"
}
$licenseReport|Set-Content out/preview3/license-report.txt
$files=$files+'out/preview3/sbom.json','out/preview3/dependencies.txt','out/preview3/license-report.txt'
$zip='out/preview3/Updatenheimer-0.1.0-preview.3-win-x64.zip'
Compress-Archive -LiteralPath $files -DestinationPath $zip -Force
$hash=(Get-FileHash $zip).Hash
"$hash  $([IO.Path]::GetFileName($zip))"|Set-Content "$zip.sha256"
$artifacts=Get-ChildItem out/preview3 -File|Where-Object {$_.Name -ne 'artifact-sha256.txt'}|Sort-Object Name
$artifacts|ForEach-Object {"$((Get-FileHash $_.FullName -Algorithm SHA256).Hash)  $($_.Name)"}|Set-Content out/preview3/artifact-sha256.txt
Write-Output $hash
