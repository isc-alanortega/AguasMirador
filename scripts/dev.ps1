# Arranca API (5320) y PWA (5321) a la vez.
# Compila una sola vez para no bloquear AguasMirador.Share.dll.
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

Write-Host "Compilando solucion..."
dotnet build "AguasMirador\AguasMirador.sln" -v q
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

foreach ($port in 5320, 5321) {
    $conns = Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue
    foreach ($c in $conns) {
        if ($c.OwningProcess -gt 0) {
            Write-Host "Liberando puerto $port (PID $($c.OwningProcess))"
            Stop-Process -Id $c.OwningProcess -Force -ErrorAction SilentlyContinue
        }
    }
}

$api = Start-Process -FilePath "dotnet" -ArgumentList @(
    "run", "--project", "AguasMirador\AguasMirador.API\AguasMirador.API.csproj",
    "--launch-profile", "AguasMirador.API", "--no-build"
) -WorkingDirectory $root -PassThru -WindowStyle Normal

$pwa = Start-Process -FilePath "dotnet" -ArgumentList @(
    "run", "--project", "AguasMirador\AguasMirador.PWA\AguasMirador.PWA.csproj",
    "--launch-profile", "AguasMirador.PWA", "--no-build"
) -WorkingDirectory $root -PassThru -WindowStyle Normal

Write-Host "API  http://localhost:5320/swagger  (PID $($api.Id))"
Write-Host "PWA  http://localhost:5321          (PID $($pwa.Id))"
