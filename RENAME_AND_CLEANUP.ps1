# RENAME_AND_CLEANUP.ps1
# Run from the REPO ROOT (the folder that contains Assets\ and Tools\), in PowerShell.
# Read each step. Press Ctrl+C at any time. Nothing here deletes your node_modules or dist from disk.
$ErrorActionPreference = 'Continue'
if (-not (Test-Path '.git') -or -not (Test-Path 'Assets')) { Write-Host 'Run this from the repo root.' -ForegroundColor Red; return }

function Tracked($p) { git ls-files --error-unmatch -- $p *> $null; return ($LASTEXITCODE -eq 0) }

function Rename-Safe($old, $new) {
  if (-not (Test-Path $old)) { Write-Host "  skip (not found): $old"; return }
  if (Test-Path $new) { Write-Host "  skip (target exists): $new"; return }
  if (Tracked $old) { git mv -- $old $new } else { Move-Item -LiteralPath $old -Destination $new }
  if (Test-Path "$old.meta") { Move-Item -LiteralPath "$old.meta" -Destination "$new.meta" }
  Write-Host "  renamed: $old -> $new"
}

Write-Host 'STEP 1: stop tracking node_modules and dist (files stay on your disk)'
foreach ($p in 'node_modules','dist') { if (Tracked $p) { git rm -r --cached -q -- $p; Write-Host "  untracked: $p" } else { Write-Host "  already untracked: $p" } }

Write-Host 'STEP 2: stop tracking generated Visual Studio files'
foreach ($p in 'FPS Game.slnx','fps-levels.slnx') { if (Tracked $p) { git rm --cached -q -- $p; Write-Host "  untracked: $p" } }

Write-Host 'STEP 3: remove the duplicate Thumper image (byte-identical to thumper-gl.png)'
$dup = 'Assets\Art\Weapons\thumper-gl-duplicate.png'
if (Test-Path $dup) {
  $a = (Get-FileHash 'Assets\Art\Weapons\thumper-gl.png').Hash; $b = (Get-FileHash $dup).Hash
  if ($a -eq $b) { if (Tracked $dup) { git rm -q -f -- $dup } else { Remove-Item -LiteralPath $dup }; if (Test-Path "$dup.meta") { Remove-Item -LiteralPath "$dup.meta" }; Write-Host '  removed duplicate' }
  else { Write-Host '  files differ, kept both' -ForegroundColor Yellow }
}

Write-Host 'STEP 4: fix file names (typo and spaces)'
Rename-Safe 'Assets\Art\Weapons\sentintel-shock-baton.png'            'Assets\Art\Weapons\sentinel-shock-baton.png'
Rename-Safe 'Assets\Art\Weapons\Hunter-Killer Micro-Swarm drone.png'  'Assets\Art\Weapons\enm_swarm_drone.png'
Rename-Safe 'Assets\Art\Weapons\Quadruped Breacher Hound.png'         'Assets\Art\Weapons\enm_hound.png'
Rename-Safe 'Assets\Art\Weapons\Tactical Overwatch Node.png'          'Assets\Art\Weapons\enm_overwatch_node.png'

Write-Host 'STEP 5: stray nested Unity template folder "fps levels"'
if (Test-Path 'fps levels') {
  $ans = Read-Host 'Delete the folder "fps levels" (an untouched Unity template, not your game)? Type YES to delete'
  if ($ans -eq 'YES') { if (Tracked 'fps levels') { git rm -r -q -f -- 'fps levels' }; if (Test-Path 'fps levels') { Remove-Item -Recurse -Force 'fps levels' }; Write-Host '  deleted' } else { Write-Host '  kept' }
}

Write-Host ''
Write-Host 'DONE. Now replace .gitignore with gitignore_NEW.txt (rename it to .gitignore), then:'
Write-Host '  git status      (check the list looks right)'
Write-Host '  git add -A; git commit -m "Repo cleanup: untrack node_modules/dist, fix asset names, update docs"; git push'
