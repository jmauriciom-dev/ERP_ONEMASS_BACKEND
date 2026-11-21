[CmdletBinding()]
param(
    [string]$BaseUrl = "http://localhost:5027"
)

$ErrorActionPreference = "Stop"

function Get-BearerHeader {
    param([string]$Correo)
    $sec = Read-Host "Contraseña para $Correo" -AsSecureString
    $bstr = [System.Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec)
    try {
        $plain = [System.Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr)
    } finally {
        [System.Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
    }

    $body = @{ correo = $Correo; contrasena = $plain } | ConvertTo-Json
    $plain = $null
    $resp = Invoke-RestMethod -Uri "$BaseUrl/api/seguridad/login" -Method Post -ContentType "application/json; charset=utf-8" -Body $body
    $body = $null
    if ([string]::IsNullOrWhiteSpace($resp.token)) {
        throw "No se obtuvo token para $Correo."
    }
    return @{ Authorization = "Bearer $($resp.token)" }
}

Write-Host "=== 0. SALUD ===" -ForegroundColor Cyan
$salud = Invoke-RestMethod -Uri "$BaseUrl/api/salud" -Method Get
$salud | ConvertTo-Json
if ($salud.estado -ne "ok" -or -not $salud.baseDeDatos) {
    throw "Endpoint /api/salud no respondió OK. Deteniendo."
}

Write-Host "`n=== 1. SESIÓN ANALISTA CXP (sin imprimir token) ===" -ForegroundColor Cyan
$hdrCxp = Get-BearerHeader -Correo "cxp@tiendasmass.pe"

Write-Host "`n=== 2. SESIÓN CONTADOR (sin imprimir token) ===" -ForegroundColor Cyan
$hdrContador = Get-BearerHeader -Correo "contabilidad@tiendasmass.pe"

Write-Host "`n=== 3. CONFIRMAR CUENTAS 6011, 40111, 4212 Y PARAMETRIZACIÓN 2 (sin recargar PCGE ni recrear) ===" -ForegroundColor Cyan
$cuentas = Invoke-RestMethod -Uri "$BaseUrl/api/cuentas-contables" -Method Get -Headers $hdrContador
$cta6011  = $cuentas | Where-Object { $_.codigo -eq "6011"  -and $_.habilitado -and $_.permiteMovimiento } | Select-Object -First 1
$cta40111 = $cuentas | Where-Object { $_.codigo -eq "40111" -and $_.habilitado -and $_.permiteMovimiento } | Select-Object -First 1
$cta4212  = $cuentas | Where-Object { $_.codigo -eq "4212"  -and $_.habilitado -and $_.permiteMovimiento } | Select-Object -First 1
if (-not $cta6011 -or -not $cta40111 -or -not $cta4212) {
    throw "Faltan cuentas habilitadas 6011, 40111 o 4212. Deteniendo."
}
Write-Host "Cuentas confirmadas: 6011=$($cta6011.cuentaContableId), 40111=$($cta40111.cuentaContableId), 4212=$($cta4212.cuentaContableId)"

$param2 = Invoke-RestMethod -Uri "$BaseUrl/api/parametrizaciones-contables/2" -Method Get -Headers $hdrContador
if (-not $param2 -or -not $param2.habilitado -or $param2.tipoOperacionCodigo -ne "RECONOCIMIENTO_FACTURA_PROVEEDOR" -or $param2.detalles.Count -ne 3) {
    throw "ParametrizacionContableId = 2 ausente o incompatible. Deteniendo."
}
Write-Host "ParametrizacionContableId = 2 confirmada ($($param2.tipoOperacionCodigo) / $($param2.tipoMovimientoCodigo) / $($param2.monedaCodigo), 3 líneas)."

Write-Host "`n=== 4. CONSULTAR O GENERAR CUENTA POR PAGAR PARA COMPROBANTE 2 ===" -ForegroundColor Cyan
$cxps = Invoke-RestMethod -Uri "$BaseUrl/api/cuentas-por-pagar" -Method Get -Headers $hdrCxp
$cxpExistente = $cxps | Where-Object { $_.comprobanteProveedorId -eq 2 } | Select-Object -First 1
if ($cxpExistente) {
    if ([decimal]$cxpExistente.importeOriginal -ne 9.09) {
        throw "CxP existente para comprobante 2 tiene importe incompatible ($($cxpExistente.importeOriginal)). Deteniendo."
    }
    Write-Host "Reutilizando CxP existente Id=$($cxpExistente.cuentaPorPagarId), Codigo=$($cxpExistente.codigo), Importe=$($cxpExistente.importeOriginal)."
} else {
    $cxpResp = Invoke-RestMethod -Uri "$BaseUrl/api/comprobantes-proveedor/2/generar-cuenta-por-pagar" -Method Post -Headers $hdrCxp
    $cxpResp | ConvertTo-Json -Depth 5
    if ([decimal]$cxpResp.importeOriginal -ne 9.09) {
        throw "CxP generada tiene importe inesperado ($($cxpResp.importeOriginal)). Deteniendo."
    }
}

Write-Host "`n=== 5. GENERAR O REUTILIZAR ASIENTO DE RECONOCIMIENTO (Comprobante 2) ===" -ForegroundColor Cyan
$recResp = Invoke-RestMethod -Uri "$BaseUrl/api/asientos-contables/reconocimiento-compra/2" -Method Post -Headers $hdrContador
$recResp | ConvertTo-Json -Depth 5

# Validar las 3 líneas exactas y cuadratura antes de contabilizar
$lin6011  = $recResp.detalles | Where-Object { $_.codigoCuenta -eq "6011"  -and [decimal]$_.debe -eq 7.70 -and [decimal]$_.haber -eq 0.00 }
$lin40111 = $recResp.detalles | Where-Object { $_.codigoCuenta -eq "40111" -and [decimal]$_.debe -eq 1.39 -and [decimal]$_.haber -eq 0.00 }
$lin4212  = $recResp.detalles | Where-Object { $_.codigoCuenta -eq "4212"  -and [decimal]$_.debe -eq 0.00 -and [decimal]$_.haber -eq 9.09 }

if ([decimal]$recResp.totalDebe -ne 9.09 -or [decimal]$recResp.totalHaber -ne 9.09 -or $recResp.detalles.Count -ne 3 -or -not $lin6011 -or -not $lin40111 -or -not $lin4212) {
    throw "Las líneas o totales del asiento de reconocimiento no coinciden con 6011(7.70) / 40111(1.39) / 4212(9.09). Deteniendo SIN contabilizar."
}

$asientoId = $recResp.asientoContableId

Write-Host "`n=== 6. CONTABILIZAR ASIENTO (solo si está Propuesto) ===" -ForegroundColor Cyan
$asientoConsulta = Invoke-RestMethod -Uri "$BaseUrl/api/asientos-contables/$asientoId" -Method Get -Headers $hdrContador
if ($asientoConsulta.estado -eq "Propuesto") {
    $contabResp = Invoke-RestMethod -Uri "$BaseUrl/api/asientos-contables/$asientoId/contabilizar" -Method Post -Headers $hdrContador -ContentType "application/json" -Body (@{ rowVersion = $asientoConsulta.rowVersion } | ConvertTo-Json)
    $contabResp | ConvertTo-Json -Depth 5
    if ($contabResp.estado -ne "Contabilizado") {
        throw "El asiento no quedó en estado Contabilizado."
    }
} elseif ($asientoConsulta.estado -eq "Contabilizado") {
    Write-Host "El asiento $asientoId ya estaba Contabilizado; no se contabiliza nuevamente."
} else {
    throw "Estado inesperado del asiento ${asientoId}: $($asientoConsulta.estado). Deteniendo."
}

Write-Host "`n=== 7. COMPROBAR IDEMPOTENCIA (reintento reconocimiento-compra/2) ===" -ForegroundColor Cyan
$idempResp = Invoke-RestMethod -Uri "$BaseUrl/api/asientos-contables/reconocimiento-compra/2" -Method Post -Headers $hdrContador
$idempResp | ConvertTo-Json -Depth 5
if ($idempResp.tipoResultado -ne "EXISTENTE" -or $idempResp.asientoContableId -ne $asientoId) {
    throw "Fallo en idempotencia: se esperaba EXISTENTE con AsientoContableId=$asientoId."
}

Write-Host "`n=== 8. LIBRO DIARIO Y EXPORTACIÓN CSV ($env:TEMP) ===" -ForegroundColor Cyan
$diario = Invoke-RestMethod -Uri "$BaseUrl/api/contabilidad/libro-diario?ejercicio=2026&periodo=11&sucursalId=2&pagina=1&tamanoPagina=50" -Method Get -Headers $hdrContador
$diario | ConvertTo-Json -Depth 5
$csvDiarioPath = Join-Path $env:TEMP "libro-diario-2026-11-fase1.csv"
Invoke-WebRequest -Uri "$BaseUrl/api/contabilidad/libro-diario/exportar?ejercicio=2026&periodo=11&sucursalId=2" -Headers $hdrContador -OutFile $csvDiarioPath
Write-Host "CSV Diario exportado en: $csvDiarioPath (bytes=$((Get-Item $csvDiarioPath).Length))"

Write-Host "`n=== 9. LIBRO MAYOR (6011, 40111, 4212) ===" -ForegroundColor Cyan
foreach ($cta in @("6011", "40111", "4212")) {
    Write-Host "--- MAYOR $cta ---"
    Invoke-RestMethod -Uri "$BaseUrl/api/contabilidad/libro-mayor?ejercicio=2026&periodo=11&sucursalId=2&cuentaCodigo=$cta" -Method Get -Headers $hdrContador | ConvertTo-Json -Depth 5
}

Write-Host "`n=== 10. BALANCE DE COMPROBACIÓN Y EXPORTACIÓN CSV ($env:TEMP) ===" -ForegroundColor Cyan
$balance = Invoke-RestMethod -Uri "$BaseUrl/api/contabilidad/balance-comprobacion?ejercicio=2026&periodo=11&sucursalId=2" -Method Get -Headers $hdrContador
$balance | ConvertTo-Json -Depth 5
$csvBalancePath = Join-Path $env:TEMP "balance-comprobacion-2026-11-fase1.csv"
Invoke-WebRequest -Uri "$BaseUrl/api/contabilidad/balance-comprobacion/exportar?ejercicio=2026&periodo=11&sucursalId=2" -Headers $hdrContador -OutFile $csvBalancePath
Write-Host "CSV Balance exportado en: $csvBalancePath (bytes=$((Get-Item $csvBalancePath).Length))"

if (-not $balance.cuadraMovimientos -or -not $balance.cuadraSaldos) {
    throw "Balance de comprobación no cuadra. Deteniendo."
}

Write-Host "`n=== PRUEBA FUNCIONAL FASE 1 COMPLETADA EXITOSAMENTE ===" -ForegroundColor Green
