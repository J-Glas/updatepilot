param([switch]$Test)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$vs = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.Component.MSBuild -property installationPath
$csc = "$vs\MSBuild\Current\Bin\Roslyn\csc.exe"
$wpf = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\WPF"
$output = if ($env:UPDATEPILOT_ISOLATED_BUILD -eq '1') { 'out/validation' } else { 'out/preview3' }
New-Item -ItemType Directory $output -Force | Out-Null
function Build-Binary($name,$type,$files,$flags) {
    & $csc /nologo /deterministic /optimize /platform:x64 /utf8output /codepage:65001 /warnaserror "/target:$type" "/out:$output/$name.exe" "/lib:$wpf" /r:PresentationCore.dll,WindowsBase.dll,PresentationFramework.dll,System.Xaml.dll,System.Management.dll,System.ServiceProcess.dll,System.Windows.Forms.dll,Microsoft.CSharp.dll,System.Drawing.dll,System.Net.Http.dll,System.Web.Extensions.dll $flags $files
    if ($LASTEXITCODE) {throw "Build failed for $name"}
}
Build-Binary UpdatePilot winexe 'src/*.cs'
$payload="/resource:$output/UpdatePilot.exe,UpdatePilot.exe"
Build-Binary UpdatePilotSetup winexe packaging/Setup.cs $payload
if ($Test) {
    Build-Binary Tests exe @('src/*.cs','tests/*.cs') '/main:Pilot.Tests'
    Build-Binary SetupTest exe packaging/Setup.cs @($payload,'/define:SETUP_TEST')
    foreach ($testName in 'Tests','SetupTest') {
        & "./$output/$testName.exe"
        if ($LASTEXITCODE) {throw "$testName failed"}
    }
}
Get-FileHash $output/UpdatePilot*.exe | ForEach-Object {"$($_.Hash)  $([IO.Path]::GetFileName($_.Path))"} | Set-Content $output/SHA256SUMS.txt
