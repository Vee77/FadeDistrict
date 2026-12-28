# Builds the browser demo into Builds/Web and zips it, ready to upload (only the compiled game).
$p = $PSScriptRoot
$unity = "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe"
$a = "-batchmode -quit -buildTarget WebGL -projectPath `"$p\Unity`" -executeMethod FadeDistrict.EditorTools.Build.BuildWeb -logFile `"$p\unity-build.log`""
$b = Start-Process $unity -ArgumentList $a -PassThru -Wait
Select-String "$p\unity-build.log" -Pattern "error CS|Shader error|FDBUILD" | Select-Object -ExpandProperty Line -Unique
if ($b.ExitCode -ne 0) { exit 1 }
Remove-Item "$p\Builds\FadeDistrict-web.zip" -ErrorAction SilentlyContinue
& "$env:SystemRoot\System32\tar.exe" -a -cf "$p\Builds\FadeDistrict-web.zip" -C "$p\Builds\Web" .
"{0:N0} MB zipped" -f ((Get-Item "$p\Builds\FadeDistrict-web.zip").Length / 1MB)
