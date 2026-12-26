$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot; $jogo = "$raiz\Builds\Jogo"; $pasta = "$raiz\Builds\Entrega\BrenEOJardimMolhado"; $zip = "$raiz\Builds\BrenEOJardimMolhado-windows.zip"
if (-not (Test-Path "$jogo\BrenEOJardimMolhado.exe")) { throw 'Gere a build antes: menu Bren > Gerar build jogável.' }
if (Test-Path "$raiz\Builds\Entrega") { Remove-Item "$raiz\Builds\Entrega" -Recurse -Force }
New-Item -ItemType Directory $pasta | Out-Null
Get-ChildItem $jogo | Where-Object Name -notlike '*DoNotShip*' | Copy-Item -Destination $pasta -Recurse
Copy-Item "$raiz\docs\LEIA-ME.txt" $pasta
Get-Content "$raiz\CREDITS.md" -Encoding UTF8 | Set-Content "$pasta\CREDITOS.txt" -Encoding UTF8
if (Test-Path $zip) { Move-Item $zip ($zip -replace '\.zip$', "-$((Get-Item $zip).LastWriteTime.ToString('yyyy-MM-dd-HHmm')).zip") -Force }   # Keeps the previous zip, in case the new build has a problem.
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($pasta, $zip, 'Optimal', $true)
Remove-Item "$raiz\Builds\Entrega" -Recurse -Force
"{0}: {1:N0} MB" -f $zip, ((Get-Item $zip).Length / 1MB)
