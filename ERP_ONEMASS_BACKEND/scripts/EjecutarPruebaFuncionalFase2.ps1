[CmdletBinding()]
param(
    [string]$BaseUrl = "http://localhost:5027",
    [int]$SucursalId = 2,
    [int]$AlmacenId = 1,
    [int]$ProductoId = 24,
    [int]$CuentaBancariaId = 1,
    [long]$ComprobanteProveedorDestinoId = 2,
    [decimal]$PrecioUnitario = 50.00,
    [decimal]$Cantidad = 2,
    [string]$CorreoAdmin = "admin@tiendasmass.pe",
    [string]$CorreoCxc = "cxc@tiendasmass.pe",
    [string]$CorreoTesoreria = "tesoreria@tiendasmass.pe",
    [string]$CorreoContador = "contabilidad@tiendasmass.pe"
)

$ErrorActionPreference = "Stop"

function Read-PlainSecret {
    param([string]$Prompt)
    $sec = Read-Host $Prompt -AsSecureString
    $bstr = [System.Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec)
    try {
        return [System.Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr)
    } finally {
        [System.Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
    }
}

function Get-BearerHeader {
    param([string]$Correo, [string]$PlainPassword = $null)
    $pwd = if ([string]::IsNullOrEmpty($PlainPassword)) { Read-PlainSecret -Prompt "Contraseña para $Correo" } else { $PlainPassword }
    $body = @{ correo = $Correo; contrasena = $pwd } | ConvertTo-Json
    $pwd = $null
    $resp = Invoke-RestMethod -Uri "$BaseUrl/api/seguridad/login" -Method Post -ContentType "application/json; charset=utf-8" -Body $body
    $body = $null
    if ([string]::IsNullOrWhiteSpace($resp.token)) {
        throw "No se obtuvo token para $Correo."
    }
    return @{ Authorization = "Bearer $($resp.token)" }
}

Write-Host "=== 0. SALUD ===" -ForegroundColor Cyan
$salud = Invoke-RestMethod -Uri "$BaseUrl/api/salud" -Method Get
if ($salud.estado -ne "ok" -or -not $salud.baseDeDatos) {
    throw "Endpoint /api/salud no respondió OK."
}
Write-Host "Salud OK (baseDeDatos=$($salud.baseDeDatos))."

Write-Host "`n=== 1. VERIFICAR O CREAR USUARIO ANALISTA_CXC ($CorreoCxc) EN SUCURSAL $SucursalId ===" -ForegroundColor Cyan
$hdrAdmin = Get-BearerHeader -Correo $CorreoAdmin
$usuarios = Invoke-RestMethod -Uri "$BaseUrl/api/seguridad/usuarios" -Method Get -Headers $hdrAdmin
$usrCxc = $usuarios | Where-Object { $_.correo -eq $CorreoCxc } | Select-Object -First 1
$pwdCxc = $null

if (-not $usrCxc) {
    Write-Host "Usuario $CorreoCxc no existe; creando vía POST /api/seguridad/usuarios..." -ForegroundColor Yellow
    $pwdCxc = Read-PlainSecret -Prompt "Nueva contraseña (mín. 10 caracteres) para $CorreoCxc"
    $crearUsrBody = @{
        correo          = $CorreoCxc
        contrasena      = $pwdCxc
        nombre          = "Analista"
        apellidos       = "Cuentas por Cobrar"
        tipoDocumento   = "DNI"
        numeroDocumento = "70991122"
        roles           = @("ANALISTA_CXC")
    } | ConvertTo-Json
    $usrCxc = Invoke-RestMethod -Uri "$BaseUrl/api/seguridad/usuarios" -Method Post -Headers $hdrAdmin -ContentType "application/json; charset=utf-8" -Body $crearUsrBody
    $crearUsrBody = $null
    Write-Host "Usuario creado: UsuarioId=$($usrCxc.usuarioId), Correo=$($usrCxc.correo), Roles=$($usrCxc.roles -join ',')"
} else {
    Write-Host "Usuario $CorreoCxc encontrado: UsuarioId=$($usrCxc.usuarioId)."
}

# Confirmar asignación territorial en SucursalId con PuedeConsultar=true y PuedeOperar=true
$sucAdmin = Invoke-RestMethod -Uri "$BaseUrl/api/seguridad/usuarios/$($usrCxc.usuarioId)/sucursales" -Method Get -Headers $hdrAdmin
$asigSuc = $sucAdmin.asignaciones | Where-Object { $_.sucursalId -eq $SucursalId -and $_.habilitado -and $_.puedeConsultar -and $_.puedeOperar } | Select-Object -First 1
if (-not $asigSuc) {
    $putSucBody = @{
        rowVersionUsuario = $sucAdmin.rowVersionUsuario
        asignaciones      = @(
            @{
                sucursalId     = $SucursalId
                esPrincipal    = $true
                puedeConsultar = $true
                puedeOperar    = $true
                fechaInicio    = (Get-Date).ToString("yyyy-MM-dd")
                fechaFin       = $null
                habilitado     = $true
            }
        )
    } | ConvertTo-Json -Depth 5
    $null = Invoke-RestMethod -Uri "$BaseUrl/api/seguridad/usuarios/$($usrCxc.usuarioId)/sucursales" -Method Put -Headers $hdrAdmin -ContentType "application/json; charset=utf-8" -Body $putSucBody
    Write-Host "SucursalId=$SucursalId asignada (PuedeConsultar=true, PuedeOperar=true) a $CorreoCxc."
} else {
    Write-Host "Asignación territorial en SucursalId=$SucursalId confirmada para $CorreoCxc."
}

Write-Host "`n=== 2. AUTENTICACIÓN POR ROL (sin imprimir tokens) ===" -ForegroundColor Cyan
$hdrCxc       = Get-BearerHeader -Correo $CorreoCxc -PlainPassword $pwdCxc
$pwdCxc       = $null
$hdrTesoreria = Get-BearerHeader -Correo $CorreoTesoreria
$hdrContador  = Get-BearerHeader -Correo $CorreoContador

Write-Host "`n=== 3. VERIFICAR O CREAR CONDICIÓN DE PAGO AL CRÉDITO (CRED30) ===" -ForegroundColor Cyan
$condiciones = Invoke-RestMethod -Uri "$BaseUrl/api/condiciones-pago" -Method Get -Headers $hdrContador
$condCredito = $condiciones | Where-Object { -not $_.esContado -and $_.diasCredito -gt 0 -and $_.habilitado } | Select-Object -First 1
if (-not $condCredito) {
    $condBody = @{
        codigo         = "CRED30"
        nombre         = "Crédito 30 días"
        diasCredito    = 30
        esContado      = $false
        permiteCuotas  = $false
        cantidadCuotas = $null
    } | ConvertTo-Json
    $condCredito = Invoke-RestMethod -Uri "$BaseUrl/api/condiciones-pago" -Method Post -Headers $hdrContador -ContentType "application/json; charset=utf-8" -Body $condBody
    Write-Host "Condición creada: Id=$($condCredito.condicionPagoId), Codigo=$($condCredito.codigo), Dias=$($condCredito.diasCredito)"
} else {
    Write-Host "Condición crédito reutilizada: Id=$($condCredito.condicionPagoId), Codigo=$($condCredito.codigo), Dias=$($condCredito.diasCredito)"
}

Write-Host "`n=== 4. VERIFICAR CUENTAS PCGE Y CREAR PARAMETRIZACIONES FASE 2 FALTANTES ===" -ForegroundColor Cyan
$cuentas = Invoke-RestMethod -Uri "$BaseUrl/api/cuentas-contables" -Method Get -Headers $hdrContador
function Get-CuentaId([string]$codigo) {
    $c = $cuentas | Where-Object { $_.codigo -eq $codigo -and $_.habilitado -and $_.permiteMovimiento } | Select-Object -First 1
    if (-not $c) { throw "No existe cuenta contable habilitada y de movimiento para código $codigo." }
    return [int]$c.cuentaContableId
}
$id1041  = Get-CuentaId "1041"
$id1212  = Get-CuentaId "1212"
$id2011  = Get-CuentaId "2011"
$id40111 = Get-CuentaId "40111"
$id611   = Get-CuentaId "611"
$id6911  = Get-CuentaId "6911"
$id7011  = Get-CuentaId "7011"
Write-Host "Cuentas PCGE confirmadas: 1041=$id1041, 1212=$id1212, 2011=$id2011, 40111=$id40111, 611=$id611, 6911=$id6911, 7011=$id7011"

$paramsExistentes = Invoke-RestMethod -Uri "$BaseUrl/api/parametrizaciones-contables" -Method Get -Headers $hdrContador
function Ensure-Param {
    param([string]$TipoOp, [string]$TipoMov, [int]$CtaDebe, [int]$CtaHaber, [array]$Detalles)
    $match = $paramsExistentes | Where-Object { $_.tipoOperacionCodigo -eq $TipoOp -and $_.monedaCodigo -eq "PEN" -and $_.habilitado } | Select-Object -First 1
    if ($match) {
        Write-Host "Parametrización $TipoOp reutilizada: Id=$($match.parametrizacionContableId)"
        return
    }
    $payload = @{
        tipoOperacionCodigo  = $TipoOp
        tipoMovimientoCodigo = $TipoMov
        cuentaDebeId         = $CtaDebe
        cuentaHaberId        = $CtaHaber
        monedaCodigo         = "PEN"
        fechaInicio          = "2026-01-01"
        fechaFin             = $null
        sucursalId           = $null
        tipoDocumento        = $null
        detalles             = $Detalles
    } | ConvertTo-Json -Depth 6
    $creada = Invoke-RestMethod -Uri "$BaseUrl/api/parametrizaciones-contables" -Method Post -Headers $hdrContador -ContentType "application/json; charset=utf-8" -Body $payload
    Write-Host "Parametrización $TipoOp creada: Id=$($creada.parametrizacionContableId)"
}

Ensure-Param -TipoOp "VENTA_MERCADERIA" -TipoMov $null -CtaDebe $id1212 -CtaHaber $id7011 -Detalles @(
    @{ orden = 1; tipoLinea = "DEBE";  concepto = "TOTAL";    cuentaContableId = $id1212;  requiereCentroCosto = $false; requiereTercero = $true },
    @{ orden = 2; tipoLinea = "HABER"; concepto = "BASE";     cuentaContableId = $id7011;  requiereCentroCosto = $false; requiereTercero = $false },
    @{ orden = 3; tipoLinea = "HABER"; concepto = "IMPUESTO"; cuentaContableId = $id40111; requiereCentroCosto = $false; requiereTercero = $false }
)
Ensure-Param -TipoOp "COSTO_VENTA" -TipoMov $null -CtaDebe $id6911 -CtaHaber $id2011 -Detalles @(
    @{ orden = 1; tipoLinea = "DEBE";  concepto = "COSTO_VENTA"; cuentaContableId = $id6911; requiereCentroCosto = $false; requiereTercero = $false },
    @{ orden = 2; tipoLinea = "HABER"; concepto = "INVENTARIO";  cuentaContableId = $id2011; requiereCentroCosto = $false; requiereTercero = $false }
)
Ensure-Param -TipoOp "DESTINO_COMPRA_MERCADERIA" -TipoMov "MATERIAL" -CtaDebe $id2011 -CtaHaber $id611 -Detalles @(
    @{ orden = 1; tipoLinea = "DEBE";  concepto = "INVENTARIO"; cuentaContableId = $id2011; requiereCentroCosto = $false; requiereTercero = $false },
    @{ orden = 2; tipoLinea = "HABER"; concepto = "BASE";       cuentaContableId = $id611;  requiereCentroCosto = $false; requiereTercero = $false }
)
Ensure-Param -TipoOp "COBRANZA_CLIENTE" -TipoMov $null -CtaDebe $id1041 -CtaHaber $id1212 -Detalles @(
    @{ orden = 1; tipoLinea = "DEBE";  concepto = "COBRANZA"; cuentaContableId = $id1041; requiereCentroCosto = $false; requiereTercero = $false },
    @{ orden = 2; tipoLinea = "HABER"; concepto = "TOTAL";    cuentaContableId = $id1212; requiereCentroCosto = $false; requiereTercero = $true }
)

function Post-AsientoSiPropuesto([long]$asientoId) {
    $a = Invoke-RestMethod -Uri "$BaseUrl/api/asientos-contables/$asientoId" -Method Get -Headers $hdrContador
    if ($a.estado -eq "Propuesto") {
        $p = Invoke-RestMethod -Uri "$BaseUrl/api/asientos-contables/$asientoId/contabilizar" -Method Post -Headers $hdrContador -ContentType "application/json" -Body (@{ rowVersion = $a.rowVersion } | ConvertTo-Json)
        return $p
    }
    return $a
}

Write-Host "`n=== 5. DESTINO DE COMPRA (ComprobanteProveedorId=$ComprobanteProveedorDestinoId) ===" -ForegroundColor Cyan
$asientoDestino = Invoke-RestMethod -Uri "$BaseUrl/api/asientos-contables/destino-compra/$ComprobanteProveedorDestinoId" -Method Post -Headers $hdrContador
$asientoDestinoPost = Post-AsientoSiPropuesto -asientoId $asientoDestino.asientoContableId
$idempDestino = Invoke-RestMethod -Uri "$BaseUrl/api/asientos-contables/destino-compra/$ComprobanteProveedorDestinoId" -Method Post -Headers $hdrContador
if ($idempDestino.tipoResultado -ne "EXISTENTE" -or $idempDestino.asientoContableId -ne $asientoDestino.asientoContableId) {
    throw "Fallo idempotencia en DESTINO_COMPRA_MERCADERIA."
}
Write-Host "Destino Compra: Id=$($asientoDestino.asientoContableId), Num=$($asientoDestino.numeroAsiento), Base=$($asientoDestino.importeBase), Estado=$($asientoDestinoPost.estado), Idemp=$($idempDestino.tipoResultado)"

$stamp = (Get-Date).ToString("yyyyMMddHHmmss")
$rucCliente = "20990000001"
$numFactura = $stamp.Substring($stamp.Length - 8)

Write-Host "`n=== 6. CLIENTE (CONSULTAR O CREAR) Y VENTA AL CRÉDITO + COMPROBANTE ===" -ForegroundColor Cyan
$clientes = Invoke-RestMethod -Uri "$BaseUrl/api/clientes" -Method Get -Headers $hdrCxc
$cliente = $clientes | Where-Object { $_.numeroDocumento -eq $rucCliente -and $_.habilitado } | Select-Object -First 1
if (-not $cliente) {
    $clienteBody = @{
        tipoDocumento   = "RUC"
        numeroDocumento = $rucCliente
        razonSocial     = "CLIENTE PRUEBA FASE 2 S.A.C."
        monedaCodigo    = "PEN"
        condicionPagoId = $condCredito.condicionPagoId
        limiteCredito   = 50000.00
    } | ConvertTo-Json
    $cliente = Invoke-RestMethod -Uri "$BaseUrl/api/clientes" -Method Post -Headers $hdrCxc -ContentType "application/json; charset=utf-8" -Body $clienteBody
    Write-Host "Cliente creado: ClienteId=$($cliente.clienteId), RUC=$($cliente.numeroDocumento)"
} else {
    Write-Host "Cliente reutilizado: ClienteId=$($cliente.clienteId), RUC=$($cliente.numeroDocumento)"
}

$ventaBody = @{
    clienteId             = $cliente.clienteId
    almacenId             = $AlmacenId
    condicionPagoId       = $condCredito.condicionPagoId
    tipoComprobanteCodigo = "FACTURA"
    serie                 = "F002"
    numero                = $numFactura
    monedaCodigo          = "PEN"
    esAnticipo            = $false
    observacion           = "Expediente controlado Fase 2 ($stamp)"
    lineas                = @(
        @{
            productoId     = $ProductoId
            cantidad       = $Cantidad
            precioUnitario = $PrecioUnitario
            descuento      = 0.00
            afectoIgv      = $true
        }
    )
} | ConvertTo-Json -Depth 5
$venta = Invoke-RestMethod -Uri "$BaseUrl/api/ventas" -Method Post -Headers $hdrCxc -ContentType "application/json; charset=utf-8" -Body $ventaBody
$compId = $venta.comprobante.comprobanteVentaId
Write-Host "Venta=$($venta.codigo) (Id=$($venta.ventaId)), ComprobanteId=$compId (F002-$numFactura), Base=$($venta.subtotal), IGV=$($venta.impuesto), Total=$($venta.importeTotal)"

Write-Host "`n=== 7. GENERAR CUENTA POR COBRAR, CUOTA Y MOVIMIENTO INICIAL ===" -ForegroundColor Cyan
$cxc = Invoke-RestMethod -Uri "$BaseUrl/api/comprobantes-venta/$compId/generar-cuenta-por-cobrar" -Method Post -Headers $hdrCxc
$cuotaId = $cxc.cuotas[0].cuotaCuentaPorCobrarId
$movsIni = Invoke-RestMethod -Uri "$BaseUrl/api/cuentas-por-cobrar/$($cxc.cuentaPorCobrarId)/movimientos" -Method Get -Headers $hdrCxc
Write-Host "CxC=$($cxc.codigo) (Id=$($cxc.cuentaPorCobrarId)), Saldo=$($cxc.saldoPendiente), CuotaId=$cuotaId, MovsIniciales=$($movsIni.Count)"

Write-Host "`n=== 8. RECONOCIMIENTO DE VENTA Y COSTO DE VENTA + CONTABILIZACIÓN ===" -ForegroundColor Cyan
$asientoVenta = Invoke-RestMethod -Uri "$BaseUrl/api/asientos-contables/reconocimiento-venta/$compId" -Method Post -Headers $hdrContador
$asientoCosto = Invoke-RestMethod -Uri "$BaseUrl/api/asientos-contables/costo-venta/$($venta.ventaId)" -Method Post -Headers $hdrContador
$aVentaPost = Post-AsientoSiPropuesto -asientoId $asientoVenta.asientoContableId
$aCostoPost = Post-AsientoSiPropuesto -asientoId $asientoCosto.asientoContableId
Write-Host "Asiento Venta: Id=$($asientoVenta.asientoContableId), Num=$($asientoVenta.numeroAsiento), Total=$($asientoVenta.totalDebe), Estado=$($aVentaPost.estado)"
Write-Host "Asiento Costo: Id=$($asientoCosto.asientoContableId), Num=$($asientoCosto.numeroAsiento), Costo=$($asientoCosto.costoValorizadoTotal), Estado=$($aCostoPost.estado)"

$montoParcial  = 50.00
$montoRestante = [math]::Round([decimal]$cxc.importeOriginal - $montoParcial, 2)

Write-Host "`n=== 9. COBRANZA PARCIAL ($montoParcial) -> CONFIRMAR -> APLICAR ===" -ForegroundColor Cyan
$cob1Body = @{
    clienteId          = $cliente.clienteId
    sucursalId         = $SucursalId
    sucursalContableId = $SucursalId
    monedaCodigo       = "PEN"
    importeRecibido    = $montoParcial
    medioPagoCodigo    = "TRANSFERENCIA"
    cuentaBancariaId   = $CuentaBancariaId
    referencia         = "F2-PARCIAL-$stamp"
    observacion        = "Cobranza parcial Fase 2"
} | ConvertTo-Json
$cob1 = Invoke-RestMethod -Uri "$BaseUrl/api/cobranzas" -Method Post -Headers $hdrCxc -ContentType "application/json; charset=utf-8" -Body $cob1Body
$cob1Conf = Invoke-RestMethod -Uri "$BaseUrl/api/cobranzas/$($cob1.cobranzaClienteId)/confirmar" -Method Post -Headers $hdrTesoreria -ContentType "application/json" -Body (@{ rowVersion = $cob1.rowVersion } | ConvertTo-Json)
$cxcActual = Invoke-RestMethod -Uri "$BaseUrl/api/cuentas-por-cobrar/$($cxc.cuentaPorCobrarId)" -Method Get -Headers $hdrTesoreria
$ap1Body = @{
    rowVersionCobranza = $cob1Conf.rowVersion
    aplicaciones       = @(
        @{
            cuentaPorCobrarId         = $cxc.cuentaPorCobrarId
            cuotaCuentaPorCobrarId    = $cuotaId
            importeAplicado           = $montoParcial
            rowVersionCuentaPorCobrar = $cxcActual.rowVersion
        }
    )
} | ConvertTo-Json -Depth 5
$cob1Ap = Invoke-RestMethod -Uri "$BaseUrl/api/cobranzas/$($cob1.cobranzaClienteId)/aplicar" -Method Post -Headers $hdrTesoreria -ContentType "application/json" -Body $ap1Body
$cxcPostParcial = Invoke-RestMethod -Uri "$BaseUrl/api/cuentas-por-cobrar/$($cxc.cuentaPorCobrarId)" -Method Get -Headers $hdrCxc
Write-Host "Cobranza 1: Id=$($cob1Ap.cobranzaClienteId), Estado=$($cob1Ap.estado) | CxC Estado=$($cxcPostParcial.estado), Saldo=$($cxcPostParcial.saldoPendiente)"

Write-Host "`n=== 10. SEGUNDA COBRANZA ($montoRestante) -> CONFIRMAR -> APLICACIÓN TOTAL ===" -ForegroundColor Cyan
$cob2Body = @{
    clienteId          = $cliente.clienteId
    sucursalId         = $SucursalId
    sucursalContableId = $SucursalId
    monedaCodigo       = "PEN"
    importeRecibido    = $montoRestante
    medioPagoCodigo    = "TRANSFERENCIA"
    cuentaBancariaId   = $CuentaBancariaId
    referencia         = "F2-TOTAL-$stamp"
    observacion        = "Cobranza saldo final Fase 2"
} | ConvertTo-Json
$cob2 = Invoke-RestMethod -Uri "$BaseUrl/api/cobranzas" -Method Post -Headers $hdrCxc -ContentType "application/json; charset=utf-8" -Body $cob2Body
$cob2Conf = Invoke-RestMethod -Uri "$BaseUrl/api/cobranzas/$($cob2.cobranzaClienteId)/confirmar" -Method Post -Headers $hdrTesoreria -ContentType "application/json" -Body (@{ rowVersion = $cob2.rowVersion } | ConvertTo-Json)
$ap2Body = @{
    rowVersionCobranza = $cob2Conf.rowVersion
    aplicaciones       = @(
        @{
            cuentaPorCobrarId         = $cxc.cuentaPorCobrarId
            cuotaCuentaPorCobrarId    = $cuotaId
            importeAplicado           = $montoRestante
            rowVersionCuentaPorCobrar = $cxcPostParcial.rowVersion
        }
    )
} | ConvertTo-Json -Depth 5
$cob2Ap = Invoke-RestMethod -Uri "$BaseUrl/api/cobranzas/$($cob2.cobranzaClienteId)/aplicar" -Method Post -Headers $hdrTesoreria -ContentType "application/json" -Body $ap2Body
$cxcPostTotal = Invoke-RestMethod -Uri "$BaseUrl/api/cuentas-por-cobrar/$($cxc.cuentaPorCobrarId)" -Method Get -Headers $hdrCxc
Write-Host "Cobranza 2: Id=$($cob2Ap.cobranzaClienteId), Estado=$($cob2Ap.estado) | CxC Estado=$($cxcPostTotal.estado), Saldo=$($cxcPostTotal.saldoPendiente)"

Write-Host "`n=== 11. ASIENTOS DE COBRANZA Y CONTABILIZACIÓN ===" -ForegroundColor Cyan
$aCob1 = Invoke-RestMethod -Uri "$BaseUrl/api/asientos-contables/cobranza/$($cob1Ap.cobranzaClienteId)" -Method Post -Headers $hdrContador
$aCob1Post = Post-AsientoSiPropuesto -asientoId $aCob1.asientoContableId
Write-Host "Asiento Cobranza 1: Id=$($aCob1.asientoContableId), Num=$($aCob1.numeroAsiento), Total=$($aCob1.totalDebe), Estado=$($aCob1Post.estado)"

$aCob2 = Invoke-RestMethod -Uri "$BaseUrl/api/asientos-contables/cobranza/$($cob2Ap.cobranzaClienteId)" -Method Post -Headers $hdrContador
$aCob2Post = Post-AsientoSiPropuesto -asientoId $aCob2.asientoContableId
Write-Host "Asiento Cobranza 2: Id=$($aCob2.asientoContableId), Num=$($aCob2.numeroAsiento), Total=$($aCob2.totalDebe), Estado=$($aCob2Post.estado)"

Write-Host "`n=== 12. IDEMPOTENCIA ===" -ForegroundColor Cyan
$idempVenta = Invoke-RestMethod -Uri "$BaseUrl/api/asientos-contables/reconocimiento-venta/$compId" -Method Post -Headers $hdrContador
$idempCosto = Invoke-RestMethod -Uri "$BaseUrl/api/asientos-contables/costo-venta/$($venta.ventaId)" -Method Post -Headers $hdrContador
$idempCob1  = Invoke-RestMethod -Uri "$BaseUrl/api/asientos-contables/cobranza/$($cob1Ap.cobranzaClienteId)" -Method Post -Headers $hdrContador
if ($idempVenta.tipoResultado -ne "EXISTENTE" -or $idempCosto.tipoResultado -ne "EXISTENTE" -or $idempCob1.tipoResultado -ne "EXISTENTE") {
    throw "Fallo de idempotencia en uno de los asientos de Fase 2."
}
Write-Host "Idempotencia confirmada: EXISTENTE en venta, costo, destino compra y cobranza."

Write-Host "`n=== 13. LIBRO DIARIO, MAYOR, BALANCE Y EXPORTACIONES CSV ($env:TEMP) ===" -ForegroundColor Cyan
$anio = (Get-Date).Year
$mes  = (Get-Date).Month
$diario = Invoke-RestMethod -Uri "$BaseUrl/api/contabilidad/libro-diario?ejercicio=$anio&periodo=$mes&sucursalId=$SucursalId&pagina=1&tamanoPagina=100" -Method Get -Headers $hdrContador
Write-Host "Libro Diario: TotalRegistros=$($diario.totalRegistros), Debe=$($diario.totalDebeConsulta), Haber=$($diario.totalHaberConsulta)"

$csvDiarioPath = Join-Path $env:TEMP "libro-diario-$anio-$mes-fase2.csv"
Invoke-WebRequest -Uri "$BaseUrl/api/contabilidad/libro-diario/exportar?ejercicio=$anio&periodo=$mes&sucursalId=$SucursalId" -Headers $hdrContador -OutFile $csvDiarioPath
Write-Host "CSV Diario exportado en: $csvDiarioPath (bytes=$((Get-Item $csvDiarioPath).Length))"

foreach ($cta in @("1041", "1212", "2011", "40111", "611", "6911", "7011")) {
    $mayor = Invoke-RestMethod -Uri "$BaseUrl/api/contabilidad/libro-mayor?ejercicio=$anio&periodo=$mes&sucursalId=$SucursalId&cuentaCodigo=$cta" -Method Get -Headers $hdrContador
    $saldo = if ($mayor.cuentas.Count -gt 0) { $mayor.cuentas[0].saldoFinal } else { 0 }
    Write-Host "Mayor $cta -> Debe=$($mayor.resumen.totalMovimientoDebe), Haber=$($mayor.resumen.totalMovimientoHaber), SaldoFinal=$saldo"
}

$balance = Invoke-RestMethod -Uri "$BaseUrl/api/contabilidad/balance-comprobacion?ejercicio=$anio&periodo=$mes&sucursalId=$SucursalId" -Method Get -Headers $hdrContador
Write-Host "Balance: CuadraMovimientos=$($balance.cuadraMovimientos), CuadraSaldos=$($balance.cuadraSaldos), MovDebe=$($balance.totalMovimientoDebe), MovHaber=$($balance.totalMovimientoHaber)"

$csvBalancePath = Join-Path $env:TEMP "balance-comprobacion-$anio-$mes-fase2.csv"
Invoke-WebRequest -Uri "$BaseUrl/api/contabilidad/balance-comprobacion/exportar?ejercicio=$anio&periodo=$mes&sucursalId=$SucursalId" -Headers $hdrContador -OutFile $csvBalancePath
Write-Host "CSV Balance exportado en: $csvBalancePath (bytes=$((Get-Item $csvBalancePath).Length))"

if (-not $balance.cuadraMovimientos -or -not $balance.cuadraSaldos) {
    throw "El Balance de Comprobación no cuadra."
}

Write-Host "`n=== PRUEBA FUNCIONAL FASE 2 COMPLETADA EXITOSAMENTE ===" -ForegroundColor Green
