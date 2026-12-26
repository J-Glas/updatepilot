param([switch]$Test)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
if ($env:UPDATENHEIMER_CSC) {
    $csc = $env:UPDATENHEIMER_CSC
} else {
    $vs = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.Component.MSBuild -property installationPath
    $csc = "$vs\MSBuild\Current\Bin\Roslyn\csc.exe"
}
$wpf = if ($env:UPDATENHEIMER_WPF) { $env:UPDATENHEIMER_WPF } else { "$env:windir\Microsoft.NET\Framework64\v4.0.30319\WPF" }
$frameworkReferences = if ($env:UPDATENHEIMER_CSC) { @('/r:mscorlib.dll','/r:System.dll','/r:System.Core.dll') } else { @() }
New-Item -ItemType Directory out/preview3 -Force | Out-Null
function Build-Binary($name,$type,$files,$flags) {
    & $csc /nologo /deterministic /optimize /platform:x64 /utf8output /codepage:65001 /warnaserror "/target:$type" "/out:out/preview3/$name.exe" "/lib:$wpf" $frameworkReferences /r:PresentationCore.dll,WindowsBase.dll,PresentationFramework.dll,System.Xaml.dll,System.Management.dll,System.ServiceProcess.dll,System.Windows.Forms.dll,Microsoft.CSharp.dll,System.Drawing.dll,System.Net.Http.dll,System.Web.Extensions.dll $flags $files
    if ($LASTEXITCODE) {throw "Build failed for $name"}
}
Build-Binary Updatenheimer winexe 'src/*.cs'
$payload='/resource:out/preview3/Updatenheimer.exe,Updatenheimer.exe'
Build-Binary UpdatenheimerSetup winexe packaging/Setup.cs $payload
if ($Test) {
    Build-Binary Tests exe @('src/*.cs','tests/*.cs') '/main:Pilot.Tests'
    Build-Binary SetupTest exe packaging/Setup.cs @($payload,'/define:SETUP_TEST')
    foreach ($testName in 'Tests','SetupTest') {
        $testPath = "./out/preview3/$testName.exe"
        if ($env:UPDATENHEIMER_TEST_RUNNER) { & $env:UPDATENHEIMER_TEST_RUNNER $testPath }
        else { & $testPath }
        if ($LASTEXITCODE) {throw "$testName failed"}
    }
}
Get-FileHash out/preview3/Updatenheimer*.exe | ForEach-Object {"$($_.Hash)  $([IO.Path]::GetFileName($_.Path))"} | Set-Content out/preview3/SHA256SUMS.txt
