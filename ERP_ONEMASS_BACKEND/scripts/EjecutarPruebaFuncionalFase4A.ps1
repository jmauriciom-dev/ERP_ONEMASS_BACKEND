[CmdletBinding()]
param(
    [string]$BaseUrl = "http://localhost:5027",
    [int]$SucursalId = 2,
    [int]$CuentaBancariaId = 0,
    [int]$Anio = 2026,
    [int]$Mes = 12,
    [string]$CorreoContador = "contabilidad@tiendasmass.pe",
    [string]$CorreoEjecutor = "tesoreria@tiendasmass.pe",
    [string]$CorreoAuditor = "auditor@tiendasmass.pe",
    [string]$CorreoAdmin = "admin@tiendasmass.pe",
    [string]$CorreoGestorMaestros = "maestros@tiendasmass.pe",
    [System.Security.SecureString]$PasswordAdmin = $null,
    [System.Security.SecureString]$PasswordOperativa = $null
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

function Read-PlainSecret {
    param([string]$Prompt)
    $sec = Read-Host $Prompt -AsSecureString
    return ConvertFrom-SecurePlain -Secure $sec
}

function Invoke-ApiJson {
    param(
        [string]$Etapa,
        [string]$Method,
        [string]$Uri,
        [hashtable]$Headers,
        [object]$BodyObject = $null,
        [int]$Depth = 6
    )

    $params = @{
        Uri     = $Uri
        Method  = $Method
        Headers = $Headers
    }

    if ($null -ne $BodyObject) {
        $json = if ($BodyObject -is [string]) { $BodyObject } else { $BodyObject | ConvertTo-Json -Depth $Depth -Compress }
        $params.ContentType = "application/json; charset=utf-8"
        $params.Body = [System.Text.Encoding]::UTF8.GetBytes($json)
    }

    try {
        return Invoke-RestMethod @params
    } catch {
        $status = "SIN_RESPUESTA"
        $cuerpo = ""
        if ($_.Exception.Response) {
            try { $status = [int]$_.Exception.Response.StatusCode } catch { }
            try {
                $stream = $_.Exception.Response.GetResponseStream()
                if ($stream) {
                    $reader = New-Object System.IO.StreamReader($stream, [System.Text.Encoding]::UTF8)
                    $cuerpo = $reader.ReadToEnd()
                    $reader.Close()
                }
            } catch { }
        }
        Write-Host "[ERROR HTTP] Etapa='$Etapa' | Metodo=$Method | Uri=$($Uri.Split('?')[0]) | HTTP=$status" -ForegroundColor Red
        if (-not [string]::IsNullOrWhiteSpace($cuerpo)) {
            Write-Host "[CUERPO] $cuerpo" -ForegroundColor Red
        }
        throw
    }
}

function Assert-HttpErrorStatus {
    param(
        [scriptblock]$Accion,
        [int]$CodigoEsperado,
        [string]$Descripcion
    )
    $capturado = $null
    try {
        & $Accion | Out-Null
    } catch {
        if ($_.Exception.Response) {
            $capturado = [int]$_.Exception.Response.StatusCode
        } else {
            throw "Error sin respuesta HTTP en '$Descripcion': $($_.Exception.Message)"
        }
    }
    if ($capturado -ne $CodigoEsperado) {
        throw "Se esperaba HTTP $CodigoEsperado en '$Descripcion', pero se obtuvo '$capturado'."
    }
    Write-Host "Validacion negativa OK ($Descripcion -> HTTP $CodigoEsperado)."
}

function Get-BearerHeader {
    param(
        [string]$Correo,
        [System.Security.SecureString]$SecurePassword = $null
    )
    $pwd = if ($null -ne $SecurePassword) { ConvertFrom-SecurePlain -Secure $SecurePassword } else { Read-PlainSecret -Prompt "Contrasena para $Correo" }
    $bodyBytes = [System.Text.Encoding]::UTF8.GetBytes((@{ correo = $Correo; contrasena = $pwd } | ConvertTo-Json -Compress))
    try {
        $resp = Invoke-RestMethod -Uri "$BaseUrl/api/seguridad/login" -Method Post -ContentType "application/json; charset=utf-8" -Body $bodyBytes
        $token = if ($resp.token) { $resp.token } elseif ($resp.accessToken) { $resp.accessToken } else { throw "No se encontro token en respuesta login para $Correo." }
        return @{ Authorization = "Bearer $token" }
    } finally {
        $pwd = $null
        $bodyBytes = $null
    }
}

Write-Host "=== VALIDACION FUNCIONAL HTTP FASE 4A: CONCILIACION BANCARIA ==="

$hdrContador = Get-BearerHeader -Correo $CorreoContador -SecurePassword $PasswordOperativa
$hdrEjecutor = Get-BearerHeader -Correo $CorreoEjecutor -SecurePassword $PasswordOperativa
$hdrAdmin = Get-BearerHeader -Correo $CorreoAdmin -SecurePassword $PasswordAdmin
$hdrAuditor = Get-BearerHeader -Correo $CorreoAuditor -SecurePassword $PasswordOperativa

# 1. RBAC: ADMIN_ERP bloqueado (403) en GET y POST; AUDITOR solo lectura (GET 200, POST 403)
Assert-HttpErrorStatus -CodigoEsperado 403 -Descripcion "ADMIN_ERP bloqueado en GET conciliaciones" -Accion {
    Invoke-RestMethod -Uri "$BaseUrl/api/conciliaciones-bancarias" -Method Get -Headers $hdrAdmin
}
Assert-HttpErrorStatus -CodigoEsperado 403 -Descripcion "ADMIN_ERP bloqueado en POST conciliaciones" -Accion {
    $b = [System.Text.Encoding]::UTF8.GetBytes('{"cuentaBancariaId":1,"anio":2026,"mes":12,"saldoInicialBanco":0,"saldoFinalExtracto":0}')
    Invoke-RestMethod -Uri "$BaseUrl/api/conciliaciones-bancarias" -Method Post -Headers $hdrAdmin -ContentType "application/json; charset=utf-8" -Body $b
}
$null = Invoke-ApiJson -Etapa "Auditor GET" -Method Get -Uri "$BaseUrl/api/conciliaciones-bancarias" -Headers $hdrAuditor
Assert-HttpErrorStatus -CodigoEsperado 403 -Descripcion "AUDITOR bloqueado en POST conciliaciones" -Accion {
    $b = [System.Text.Encoding]::UTF8.GetBytes('{"cuentaBancariaId":1,"anio":2026,"mes":12,"saldoInicialBanco":0,"saldoFinalExtracto":0}')
    Invoke-RestMethod -Uri "$BaseUrl/api/conciliaciones-bancarias" -Method Post -Headers $hdrAuditor -ContentType "application/json; charset=utf-8" -Body $b
}

# 2. Crear cuenta bancaria controlada de prueba si no se paso CuentaBancariaId
if ($CuentaBancariaId -le 0) {
    $hdrMaestros = Get-BearerHeader -Correo $CorreoGestorMaestros -SecurePassword $PasswordOperativa
    $sufijo = Get-Random -Minimum 1000 -Maximum 9999
    $ctaCreada = Invoke-ApiJson -Etapa "CrearCuentaControlada" -Method Post -Uri "$BaseUrl/api/cuentas-bancarias" -Headers $hdrMaestros -BodyObject @{
        entidadBancariaId = 1
        monedaCodigo      = "PEN"
        numeroCuenta      = "191-99004400-$sufijo"
        titular           = "CUENTA CONTROLADA HTTP FASE 4A"
        tipoCuentaCodigo  = "CORRIENTE"
        limiteOperacion   = 50000
        permitePagos      = $true
        cuentaContableId  = 2
    }
    $CuentaBancariaId = [int]$ctaCreada.cuentaBancariaId
    Write-Host "Cuenta bancaria controlada creada: Id=$CuentaBancariaId, Enmascarado=$($ctaCreada.numeroCuentaEnmascarado)"
}

# 3. Crear conciliacion mensual
$conc = Invoke-ApiJson -Etapa "CrearConciliacion" -Method Post -Uri "$BaseUrl/api/conciliaciones-bancarias" -Headers $hdrContador -BodyObject @{
    cuentaBancariaId   = $CuentaBancariaId
    anio               = $Anio
    mes                = $Mes
    saldoInicialBanco  = 0.00
    saldoFinalExtracto = 635.00
    observacion        = "Validacion HTTP Fase 4A"
}
$concId = [long]$conc.conciliacionBancariaId
if (-not ($conc.numeroCuentaEnmascarado -like "****????")) {
    throw "Numero de cuenta no cumple mascara ****XXXX: $($conc.numeroCuentaEnmascarado)"
}

# 4. Rechazo de duplicado (409)
Assert-HttpErrorStatus -CodigoEsperado 409 -Descripcion "Duplicado cuenta/anio/mes" -Accion {
    $b = [System.Text.Encoding]::UTF8.GetBytes((@{
        cuentaBancariaId   = $CuentaBancariaId
        anio               = $Anio
        mes                = $Mes
        saldoInicialBanco  = 0.00
        saldoFinalExtracto = 635.00
    } | ConvertTo-Json -Compress))
    Invoke-RestMethod -Uri "$BaseUrl/api/conciliaciones-bancarias" -Method Post -Headers $hdrContador -ContentType "application/json; charset=utf-8" -Body $b
}

# 5. Registro JSON + Importacion CSV
$rvInicial = $conc.rowVersion
$concJson = Invoke-ApiJson -Etapa "RegistrarLineasJSON" -Method Post -Uri "$BaseUrl/api/conciliaciones-bancarias/$concId/lineas" -Headers $hdrEjecutor -BodyObject @{
    lineas = @(
        @{
            fecha       = "$Anio-$($Mes.ToString('00'))-07"
            referencia  = "OP-4001"
            descripcion = "Abono JSON cliente controlado"
            cargo       = 0.00
            abono       = 800.00
        }
    )
}

$csvContenido = "Fecha;Referencia;Descripcion;Cargo;Abono`n18/12/$Anio;BCO-DEB-7788;Cargo pago servicio;150.00;0.00`n31/12/$Anio;ITF-MANT-1226;Comision mantenimiento;15.00;0.00"
$concCsv = Invoke-ApiJson -Etapa "ImportarCSV" -Method Post -Uri "$BaseUrl/api/conciliaciones-bancarias/$concId/importar-csv" -Headers $hdrContador -BodyObject @{
    contenidoCsv    = $csvContenido
    tieneEncabezado = $true
}

# 6. Emparejamiento automatico y partidas pendientes
$auto = Invoke-ApiJson -Etapa "EmparejarAutomatico" -Method Post -Uri "$BaseUrl/api/conciliaciones-bancarias/$concId/emparejar-automatico" -Headers $hdrEjecutor -BodyObject @{ toleranciaDias = 3 }
$pend = Invoke-ApiJson -Etapa "PartidasPendientes" -Method Get -Uri "$BaseUrl/api/conciliaciones-bancarias/$concId/partidas-pendientes" -Headers $hdrAuditor
Write-Host "Partidas pendientes extracto: $($pend.lineasExtractoPendientes.Count) | En transito libros: $($pend.movimientosLibrosEnTransito.Count)"

# 7. Rechazo cierre con RowVersion obsoleto (409) y cierre valido
Assert-HttpErrorStatus -CodigoEsperado 409 -Descripcion "Cierre con RowVersion obsoleto" -Accion {
    $b = [System.Text.Encoding]::UTF8.GetBytes((@{ rowVersion = $rvInicial; observacion = "Obsoleto" } | ConvertTo-Json -Compress))
    Invoke-RestMethod -Uri "$BaseUrl/api/conciliaciones-bancarias/$concId/cerrar" -Method Post -Headers $hdrContador -ContentType "application/json; charset=utf-8" -Body $b
}

$cerrada = Invoke-ApiJson -Etapa "CerrarConciliacion" -Method Post -Uri "$BaseUrl/api/conciliaciones-bancarias/$concId/cerrar" -Headers $hdrContador -BodyObject @{
    rowVersion  = $auto.conciliacion.rowVersion
    observacion = "Cierre validado HTTP Fase 4A"
}
if ($cerrada.estado -ne "Cerrada") { throw "Estado esperado Cerrada, obtenido: $($cerrada.estado)" }

# 8. Bloqueo post-cierre (409)
Assert-HttpErrorStatus -CodigoEsperado 409 -Descripcion "Bloqueo modificacion post-cierre" -Accion {
    $b = [System.Text.Encoding]::UTF8.GetBytes((@{ toleranciaDias = 3 } | ConvertTo-Json -Compress))
    Invoke-RestMethod -Uri "$BaseUrl/api/conciliaciones-bancarias/$concId/emparejar-automatico" -Method Post -Headers $hdrContador -ContentType "application/json; charset=utf-8" -Body $b
}

Write-Host "VALIDACION HTTP FASE 4A COMPLETADA CON EXITO (ConciliacionId=$concId, Codigo=$($cerrada.codigo))." -ForegroundColor Green
