# Builds TurboTrio.exe with the Unity editor pinned in ProjectSettings/ProjectVersion.txt and zips the player.
$root = (Get-Location).Path
$versionLine = Get-Content ProjectSettings/ProjectVersion.txt | Select-String '^m_EditorVersion: ' | Select-Object -First 1
$version = ($versionLine.Line -split ' ', 2)[1].Trim()
$editor = Join-Path $env:ProgramFiles "Unity\Hub\Editor\$version\Editor\Unity.exe"
if (!(Test-Path -LiteralPath $editor)) { throw "Install Unity $version with Windows Build Support in Unity Hub." }
$build = Join-Path $root 'Build'
$log = Join-Path $build 'Windows-export.log'
New-Item -ItemType Directory -Force -Path $build | Out-Null
Write-Host 'Building Turbo Trio. The first import can take several minutes. Close the project in the Unity editor first.'
$arguments = '-batchmode -buildTarget Win64 -projectPath "{0}" -executeMethod DriveGame.EditorTools.DGBuild.Batch -logFile "{1}"' -f $root,$log
$process = Start-Process -FilePath $editor -ArgumentList $arguments -Wait -PassThru
if ($process.ExitCode -ne 0) { Get-Content -LiteralPath $log -Tail 25; throw "Unity could not finish the build. See $log" }
Write-Host "Game: $build\Windows\TurboTrio.exe"
Write-Host "Share: $build\TurboTrio-Windows.zip  (extract everything, then double-click TurboTrio.exe)"
