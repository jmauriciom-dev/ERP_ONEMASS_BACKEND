[CmdletBinding()]
param(
    [string]$BaseUrl = "http://localhost:5027",
    [switch]$SoloReanudarFase3
)

$ErrorActionPreference = "Stop"

function ConvertFrom-SecurePlain {
    param([System.Security.SecureString]$Secure)
    if ($null -eq $Secure) { return $null }
    $bstr = [System.Runtime.InteropServices.Marshal]::SecureStringToBSTR($Secure)
    try {
        return [System.Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr)
    } finally {
        [System.Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
    }
}

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$cliDll   = Join-Path $repoRoot "tools\ERP_ONEMASS_ADMIN_CLI\bin\Release\net10.0\ERP_ONEMASS_ADMIN_CLI.dll"
$scriptF3 = Join-Path $PSScriptRoot "EjecutarPruebaFuncionalFase3.ps1"
$logPath  = Join-Path $env:TEMP "fase3-validacion-resultado.log"

if (-not $SoloReanudarFase3 -and -not (Test-Path $cliDll)) {
    throw "No se encontró el binario compilado de ERP_ONEMASS_ADMIN_CLI en '$cliDll'."
}

Write-Host "=== 0. VERIFICAR /api/salud ===" -ForegroundColor Cyan
$salud = Invoke-RestMethod -Uri "$BaseUrl/api/salud" -Method Get
if ($salud.estado -ne "ok" -or -not $salud.baseDeDatos) {
    throw "Endpoint /api/salud no respondió OK."
}
Write-Host "Salud OK: estado=$($salud.estado), baseDeDatos=$($salud.baseDeDatos)"

if ($SoloReanudarFase3) {
    $secAdmin1 = Read-Host "Contraseña actual de admin@tiendasmass.pe" -AsSecureString
    $secAdmin2 = $null
    $secOp     = Read-Host "Contraseña de usuarios operativos de Fase 3" -AsSecureString
    $motivo    = $null
} else {
    $secAdmin1 = Read-Host "Nueva contraseña para admin@tiendasmass.pe (12-64 caracteres)" -AsSecureString
    $secAdmin2 = Read-Host "Confirmar nueva contraseña para admin@tiendasmass.pe" -AsSecureString
    $secOp     = Read-Host "Contraseña para usuarios operativos de Fase 3 (12-64 caracteres)" -AsSecureString
    $motivo    = Read-Host "Motivo de recuperación [Enter = Recuperación administrativa para continuar validación Fase 3]"
    if ([string]::IsNullOrWhiteSpace($motivo)) {
        $motivo = "Recuperación administrativa para continuar validación Fase 3"
    }
}

$p1  = $null
$p2  = $null
$pOp = $null

try {
    $p1  = ConvertFrom-SecurePlain -Secure $secAdmin1
    $pOp = ConvertFrom-SecurePlain -Secure $secOp

    if ([string]::IsNullOrWhiteSpace($p1) -or $p1.Length -lt 12 -or $p1.Length -gt 64) {
        throw "La contraseña de admin@tiendasmass.pe debe tener entre 12 y 64 caracteres."
    }
    if (-not $SoloReanudarFase3) {
        $p2 = ConvertFrom-SecurePlain -Secure $secAdmin2
        if ($p1 -cne $p2) {
            throw "La nueva contraseña de admin@tiendasmass.pe y su confirmación no coinciden."
        }
    }
    if ([string]::IsNullOrWhiteSpace($pOp) -or $pOp.Length -lt 12 -or $pOp.Length -gt 64) {
        throw "La contraseña de los usuarios operativos debe tener entre 12 y 64 caracteres."
    }
    $pOp = $null

    Start-Transcript -Path $logPath -Force | Out-Null
    try {
        if (-not $SoloReanudarFase3) {
            Write-Host "`n=== 1. RESTABLECIMIENTO LOCAL SEGURO DE admin@tiendasmass.pe ===" -ForegroundColor Cyan
            $env:ASPNETCORE_ENVIRONMENT = "Development"
            $psi = New-Object System.Diagnostics.ProcessStartInfo
            $psi.FileName = "dotnet"
            $psi.Arguments = "exec `"$cliDll`" reset-password --usuario `"admin@tiendasmass.pe`""
            $psi.WorkingDirectory = $repoRoot
            $psi.UseShellExecute = $false
            $psi.RedirectStandardInput = $true
            $psi.RedirectStandardOutput = $true
            $psi.RedirectStandardError = $true

            $proc = [System.Diagnostics.Process]::Start($psi)
            $sw = New-Object System.IO.StreamWriter($proc.StandardInput.BaseStream, (New-Object System.Text.UTF8Encoding($false)))
            $sw.AutoFlush = $true
            $sw.WriteLine($p1)
            $sw.WriteLine($p2)
            $sw.WriteLine($motivo)
            $sw.Close()

            $p2 = $null
            $stdout = $proc.StandardOutput.ReadToEnd()
            $stderr = $proc.StandardError.ReadToEnd()
            $proc.WaitForExit()
            if ($stdout) { Write-Host $stdout }
            if ($stderr) { Write-Host $stderr }
            if ($proc.ExitCode -ne 0) {
                throw "ERP_ONEMASS_ADMIN_CLI falló con código $($proc.ExitCode)."
            }

            Write-Host "=== 2. COMPROBACIÓN DE LOGIN (SIN MOSTRAR JWT) ===" -ForegroundColor Cyan
            $badStatus = $null
            try {
                $badBody = @{ correo = "admin@tiendasmass.pe"; contrasena = "ClaveAnteriorInvalida#2026" } | ConvertTo-Json
                $null = Invoke-RestMethod -Uri "$BaseUrl/api/seguridad/login" -Method Post -ContentType "application/json; charset=utf-8" -Body $badBody
            } catch {
                if ($_.Exception.Response) { $badStatus = [int]$_.Exception.Response.StatusCode }
            }
            if ($badStatus -ne 401) {
                throw "Se esperaba HTTP 401 para contraseña anterior/inválida, obtenido '$badStatus'."
            }
            Write-Host "Contraseña anterior/inválida rechazada: HTTP 401."

            $okBody = @{ correo = "admin@tiendasmass.pe"; contrasena = $p1 } | ConvertTo-Json
            $p1 = $null
            $loginResp = Invoke-RestMethod -Uri "$BaseUrl/api/seguridad/login" -Method Post -ContentType "application/json; charset=utf-8" -Body $okBody
            $okBody = $null
            if ([string]::IsNullOrWhiteSpace($loginResp.token)) {
                throw "Login con nueva contraseña no devolvió token."
            }
            Write-Host "Login exitoso para admin@tiendasmass.pe (UsuarioId=$($loginResp.usuario.usuarioId), Roles=$($loginResp.usuario.roles -join ','))."
            $loginResp = $null
        } else {
            $p1 = $null
            Write-Host "`n=== MODO REANUDACIÓN FASE 3 (OMITIENDO RESTABLECIMIENTO DE ADMIN) ===" -ForegroundColor Cyan
        }

        Write-Host "`n=== 3. VALIDACIÓN FUNCIONAL COMPLETA FASE 3 ===" -ForegroundColor Cyan
        & $scriptF3 -BaseUrl $BaseUrl -PasswordAdmin $secAdmin1 -PasswordOperativa $secOp -RestablecerUsuariosOperativosSi401
        Write-Host "`nBitácora de ejecución guardada (sin secretos) en: $logPath" -ForegroundColor Green
    } finally {
        try { Stop-Transcript | Out-Null } catch { }
    }
} finally {
    $p1 = $null; $p2 = $null; $pOp = $null
    if ($secAdmin1) { $secAdmin1.Dispose() }
    if ($secAdmin2) { $secAdmin2.Dispose() }
    if ($secOp)     { $secOp.Dispose() }
}
