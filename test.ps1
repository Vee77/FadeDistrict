# Builds the Windows test app, runs the automated fade test and prints the report.
#   powershell -ExecutionPolicy Bypass -File test.ps1          (add -NoBuild to re-run only)
#   -Check builds a second copy, so it works while the game is open
param([switch]$NoBuild, [switch]$Check)
$p = $PSScriptRoot
$method, $dir = if ($Check) { "BuildCheck", "Check" } else { "BuildWindows", "Windows" }
$unity = "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe"
if (-not $NoBuild) {
    $a = "-batchmode -quit -buildTarget StandaloneWindows64 -projectPath `"$p\Unity`" -executeMethod FadeDistrict.EditorTools.Build.$method -logFile `"$p\unity-build.log`""
    $b = Start-Process $unity -ArgumentList $a -PassThru -Wait
    Select-String "$p\unity-build.log" -Pattern "error CS|Shader error|FDBUILD" | Select-Object -ExpandProperty Line -Unique
    if ($b.ExitCode -ne 0) { exit 1 }
}
Remove-Item "$p\TestOutput" -Recurse -Force -ErrorAction SilentlyContinue
$g = Start-Process "$p\Builds\$dir\FadeDistrict.exe" -ArgumentList "-autotest `"$p\TestOutput`" -screen-width 1688 -screen-height 780 -screen-fullscreen 0 -logFile `"$p\player.log`"" -PassThru
if (-not $g.WaitForExit(120000)) { "test still running, stopping it"; $g.Kill() }
Get-Content "$p\TestOutput\report.txt" -ErrorAction SilentlyContinue
Select-String "$p\player.log" -Pattern "Exception|FDFIELD|FDHAIR" | Select-Object -First 8 -ExpandProperty Line
