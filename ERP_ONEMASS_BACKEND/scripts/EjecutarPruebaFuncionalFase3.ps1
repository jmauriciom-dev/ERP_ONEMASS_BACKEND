[CmdletBinding()]
param(
    [string]$BaseUrl = "http://localhost:5027",
    [int]$SucursalId = 2,
    [int]$SucursalDestinoId = 2,
    [int]$CuentaBancariaOrigenId = 1,
    [int]$CuentaBancariaDestinoId = 0,
    [string]$CorreoAdmin = "admin@tiendasmass.pe",
    [string]$CorreoContador = "contabilidad@tiendasmass.pe",
    [string]$CorreoTesoreria = "tesoreria@tiendasmass.pe",
    [string]$CorreoIngresos = "ingresos@tiendasmass.pe",
    [string]$CorreoEgresos = "egresos@tiendasmass.pe",
    [string]$CorreoAprobador = "aprobador@tiendasmass.pe",
    [string]$CorreoCajero = "cajero@tiendasmass.pe",
    [string]$CorreoFondoFijo = "fondofijo@tiendasmass.pe",
    [string]$CorreoProgramador = "programador@tiendasmass.pe",
    [string]$CorreoContadorGeneral = "contadorgeneral@tiendasmass.pe",
    [System.Security.SecureString]$PasswordAdmin = $null,
    [System.Security.SecureString]$PasswordOperativa = $null,
    [switch]$RestablecerUsuariosOperativosSi401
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
        $traceId = $null
        $uriLimpia = $Uri.Split('?')[0]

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
        if ([string]::IsNullOrWhiteSpace($cuerpo) -and $_.ErrorDetails -and $_.ErrorDetails.Message) {
            $cuerpo = $_.ErrorDetails.Message
        }

        if (-not [string]::IsNullOrWhiteSpace($cuerpo)) {
            try {
                $parsed = $cuerpo | ConvertFrom-Json
                if ($parsed.traceId) { $traceId = $parsed.traceId }
            } catch { }
        }

        Write-Host "`n[ERROR HTTP SEGURO] Etapa='$Etapa' | Metodo=$Method | Uri=$uriLimpia | HTTP=$status | TraceId=$traceId" -ForegroundColor Red
        if (-not [string]::IsNullOrWhiteSpace($cuerpo)) {
            Write-Host "[CUERPO ERROR] $cuerpo" -ForegroundColor Red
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
            throw "Error sin respuesta HTTP al validar '$Descripcion': $($_.Exception.Message)"
        }
    }
    if ($capturado -ne $CodigoEsperado) {
        throw "Se esperaba HTTP $CodigoEsperado en '$Descripcion', pero se obtuvo '$capturado'."
    }
    Write-Host "Validación negativa OK ($Descripcion -> HTTP $CodigoEsperado)."
}
function Invoke-LoginRaw {
    param([string]$Correo, [string]$PlainPassword)
    $body = @{ correo = $Correo; contrasena = $PlainPassword } | ConvertTo-Json -Compress
    try {
        $bytes = [System.Text.Encoding]::UTF8.GetBytes($body)
        return Invoke-RestMethod -Uri "$BaseUrl/api/seguridad/login" -Method Post -ContentType "application/json; charset=utf-8" -Body $bytes
    } finally {
        $body = $null
        $bytes = $null
    }
}

function Get-BearerHeader {
    param(
        [string]$Correo,
        [string]$PlainPassword = $null,
        [System.Security.SecureString]$SecurePassword = $null,
        [hashtable]$HdrAdminParaReset = $null,
        [int]$UsuarioIdParaReset = 0
    )
    $pwd = if (-not [string]::IsNullOrEmpty($PlainPassword)) {
        $PlainPassword
    } elseif ($null -ne $SecurePassword) {
        ConvertFrom-SecurePlain -Secure $SecurePassword
    } else {
        Read-PlainSecret -Prompt "Contraseña para $Correo"
    }

    try {
        try {
            $resp = Invoke-LoginRaw -Correo $Correo -PlainPassword $pwd
        } catch {
            $status = $null
            if ($_.Exception.Response) {
                $status = [int]$_.Exception.Response.StatusCode
            }
            if ($status -eq 401 -and $RestablecerUsuariosOperativosSi401 -and $null -ne $HdrAdminParaReset -and $UsuarioIdParaReset -gt 0 -and $Correo -ne $CorreoAdmin) {
                Write-Host "Usuario operativo $Correo devolvió HTTP 401; restableciendo contraseña vía endpoint administrativo oficial..." -ForegroundColor Yellow
                $sucInfo = Invoke-RestMethod -Uri "$BaseUrl/api/seguridad/usuarios/$UsuarioIdParaReset/sucursales" -Method Get -Headers $HdrAdminParaReset
                $resetBody = @{
                    nuevaContrasena     = $pwd
                    confirmarContrasena = $pwd
                    motivo              = "Sincronización administrativa de usuario de prueba para validación funcional Fase 3"
                    rowVersionUsuario   = $sucInfo.rowVersionUsuario
                } | ConvertTo-Json
                try {
                    $null = Invoke-RestMethod -Uri "$BaseUrl/api/seguridad/usuarios/$UsuarioIdParaReset/restablecer-password" -Method Post -Headers $HdrAdminParaReset -ContentType "application/json; charset=utf-8" -Body $resetBody
                } finally {
                    $resetBody = $null
                }
                $resp = Invoke-LoginRaw -Correo $Correo -PlainPassword $pwd
            } else {
                throw
            }
        }
    } finally {
        $pwd = $null
    }

    if ([string]::IsNullOrWhiteSpace($resp.token)) {
        throw "No se obtuvo token para $Correo."
    }
    return @{ Authorization = "Bearer $($resp.token)" }
}

function Ensure-UsuarioRolSucursal {
    param(
        [hashtable]$HdrAdmin,
        [array]$UsuariosExistentes,
        [string]$Correo,
        [string]$Nombre,
        [string]$Apellidos,
        [string]$Dni,
        [string]$Rol,
        [int[]]$SucursalesIds
    )

    $usr = $UsuariosExistentes | Where-Object { $_.correo -eq $Correo } | Select-Object -First 1
    $plainPwd = $null

    if (-not $usr) {
        Write-Host "Creando usuario $Correo ($Rol)..." -ForegroundColor Yellow
        $plainPwd = Read-PlainSecret -Prompt "Nueva contraseña (mín. 10 caracteres) para $Correo"
        $crearBody = @{
            correo          = $Correo
            contrasena      = $plainPwd
            nombre          = $Nombre
            apellidos       = $Apellidos
            tipoDocumento   = "DNI"
            numeroDocumento = $Dni
            roles           = @($Rol)
        } | ConvertTo-Json
        $usr = Invoke-RestMethod -Uri "$BaseUrl/api/seguridad/usuarios" -Method Post -Headers $HdrAdmin -ContentType "application/json; charset=utf-8" -Body $crearBody
        $crearBody = $null
    } else {
        Write-Host "Usuario existente $Correo (UsuarioId=$($usr.usuarioId))."
    }

    $sucActual = Invoke-RestMethod -Uri "$BaseUrl/api/seguridad/usuarios/$($usr.usuarioId)/sucursales" -Method Get -Headers $HdrAdmin
    $faltantes = @()
    foreach ($sid in $SucursalesIds) {
        $asig = $sucActual.asignaciones | Where-Object { $_.sucursalId -eq $sid -and $_.habilitado -and $_.puedeConsultar -and $_.puedeOperar } | Select-Object -First 1
        if (-not $asig) { $faltantes += $sid }
    }

    if ($faltantes.Count -gt 0) {
        $nuevas = @()
        $yaAgregadas = @{}
        foreach ($prev in $sucActual.asignaciones) {
            if ($prev.habilitado) {
                $yaAgregadas[[int]$prev.sucursalId] = $true
                $nuevas += @{
                    sucursalId     = [int]$prev.sucursalId
                    esPrincipal    = [bool]$prev.esPrincipal
                    puedeConsultar = $true
                    puedeOperar    = if ($SucursalesIds -contains [int]$prev.sucursalId) { $true } else { [bool]$prev.puedeOperar }
                    fechaInicio    = $prev.fechaInicio
                    fechaFin       = $prev.fechaFin
                    habilitado     = $true
                }
            }
        }
        foreach ($sid in ($SucursalesIds | Select-Object -Unique)) {
            if (-not $yaAgregadas.ContainsKey([int]$sid)) {
                $nuevas += @{
                    sucursalId     = $sid
                    esPrincipal    = ($sid -eq $SucursalId)
                    puedeConsultar = $true
                    puedeOperar    = $true
                    fechaInicio    = (Get-Date).ToString("yyyy-MM-dd")
                    fechaFin       = $null
                    habilitado     = $true
                }
            }
        }
        $putBody = @{
            rowVersionUsuario = $sucActual.rowVersionUsuario
            asignaciones      = $nuevas
        } | ConvertTo-Json -Depth 5
        $null = Invoke-RestMethod -Uri "$BaseUrl/api/seguridad/usuarios/$($usr.usuarioId)/sucursales" -Method Put -Headers $HdrAdmin -ContentType "application/json; charset=utf-8" -Body $putBody
        Write-Host "Alcance territorial actualizado para $Correo en Sucursales=$($SucursalesIds -join ',')."
    }

    return @{
        Usuario = $usr
        Header  = (Get-BearerHeader -Correo $Correo -PlainPassword $plainPwd -SecurePassword $PasswordOperativa -HdrAdminParaReset $HdrAdmin -UsuarioIdParaReset ([int]$usr.usuarioId))
    }
}

Write-Host "=== 1. VERIFICAR /api/salud ===" -ForegroundColor Cyan
$salud = Invoke-RestMethod -Uri "$BaseUrl/api/salud" -Method Get
if ($salud.estado -ne "ok" -or -not $salud.baseDeDatos) {
    throw "Endpoint /api/salud no respondió OK."
}
Write-Host "Salud OK (baseDeDatos=$($salud.baseDeDatos))."

Write-Host "`n=== 2. CREAR / VERIFICAR USUARIOS Y ROLES DE FASE 3 CON ALCANCE EN SUCURSAL ===" -ForegroundColor Cyan
$hdrAdmin = Get-BearerHeader -Correo $CorreoAdmin -SecurePassword $PasswordAdmin
$usuarios = Invoke-RestMethod -Uri "$BaseUrl/api/seguridad/usuarios" -Method Get -Headers $hdrAdmin
$sucsNecesarias = @($SucursalId, $SucursalDestinoId) | Select-Object -Unique

$ctxIngresos  = Ensure-UsuarioRolSucursal -HdrAdmin $hdrAdmin -UsuariosExistentes $usuarios -Correo $CorreoIngresos  -Nombre "Analista"    -Apellidos "Ingresos"    -Dni "71001101" -Rol "ANALISTA_INGRESOS"     -SucursalesIds $sucsNecesarias
$ctxEgresos   = Ensure-UsuarioRolSucursal -HdrAdmin $hdrAdmin -UsuariosExistentes $usuarios -Correo $CorreoEgresos   -Nombre "Analista"    -Apellidos "Egresos"     -Dni "71001102" -Rol "ANALISTA_EGRESOS"      -SucursalesIds $sucsNecesarias
$ctxAprobador = Ensure-UsuarioRolSucursal -HdrAdmin $hdrAdmin -UsuariosExistentes $usuarios -Correo $CorreoAprobador -Nombre "Aprobador"   -Apellidos "Egresos"     -Dni "71001103" -Rol "APROBADOR_EGRESOS"     -SucursalesIds $sucsNecesarias
$ctxCajero      = Ensure-UsuarioRolSucursal -HdrAdmin $hdrAdmin -UsuariosExistentes $usuarios -Correo $CorreoCajero      -Nombre "Cajero"      -Apellidos "Tesoreria"   -Dni "71001104" -Rol "CAJERO_TESORERIA"       -SucursalesIds $sucsNecesarias
$ctxFondoFijo      = Ensure-UsuarioRolSucursal -HdrAdmin $hdrAdmin -UsuariosExistentes $usuarios -Correo $CorreoFondoFijo      -Nombre "Responsable" -Apellidos "Fondo Fijo"  -Dni "71001105" -Rol "RESPONSABLE_FONDO_FIJO" -SucursalesIds $sucsNecesarias
$ctxProgramador    = Ensure-UsuarioRolSucursal -HdrAdmin $hdrAdmin -UsuariosExistentes $usuarios -Correo $CorreoProgramador    -Nombre "Programador" -Apellidos "Pagos"       -Dni "71001106" -Rol "PROGRAMADOR_PAGOS"      -SucursalesIds $sucsNecesarias
$ctxContadorGen    = Ensure-UsuarioRolSucursal -HdrAdmin $hdrAdmin -UsuariosExistentes $usuarios -Correo $CorreoContadorGeneral -Nombre "Contador"   -Apellidos "General"     -Dni "71001107" -Rol "CONTADOR_GENERAL"       -SucursalesIds $sucsNecesarias
$ctxTesoreria      = Ensure-UsuarioRolSucursal -HdrAdmin $hdrAdmin -UsuariosExistentes $usuarios -Correo $CorreoTesoreria      -Nombre "Ejecutor"    -Apellidos "Tesoreria"   -Dni "71001108" -Rol "EJECUTOR_TESORERIA"     -SucursalesIds $sucsNecesarias
$ctxContador       = Ensure-UsuarioRolSucursal -HdrAdmin $hdrAdmin -UsuariosExistentes $usuarios -Correo $CorreoContador       -Nombre "Contador"    -Apellidos "Principal"   -Dni "71001109" -Rol "CONTADOR"               -SucursalesIds $sucsNecesarias

$hdrIngresos        = $ctxIngresos.Header
$hdrEgresos         = $ctxEgresos.Header
$hdrAprobador       = $ctxAprobador.Header
$hdrCajero          = $ctxCajero.Header
$hdrFondoFijo       = $ctxFondoFijo.Header
$hdrProgramador     = $ctxProgramador.Header
$hdrContadorGeneral = $ctxContadorGen.Header
$hdrTesoreria       = $ctxTesoreria.Header
$hdrContador        = $ctxContador.Header

Write-Host "`n=== 3. VERIFICAR CUENTAS PCGE FASE 3 Y CARGAR VERSIONAMIENTO SI FALTA ===" -ForegroundColor Cyan
$cuentas = Invoke-RestMethod -Uri "$BaseUrl/api/cuentas-contables" -Method Get -Headers $hdrContador
if (-not ($cuentas | Where-Object { $_.codigo -eq "1021" }) -or -not ($cuentas | Where-Object { $_.codigo -eq "6391" })) {
    Write-Host "Actualizando catálogo PCGE_2026 con cuentas Fase 3..." -ForegroundColor Yellow
    $null = Invoke-RestMethod -Uri "$BaseUrl/api/cuentas-contables/cargar-pcge" -Method Post -Headers $hdrContador -ContentType "application/json; charset=utf-8" -Body (@{ versionPlanContable = "PCGE_2026" } | ConvertTo-Json)
    $cuentas = Invoke-RestMethod -Uri "$BaseUrl/api/cuentas-contables" -Method Get -Headers $hdrContador
}

function Get-CuentaId([string]$codigo) {
    $c = $cuentas | Where-Object { $_.codigo -eq $codigo -and $_.habilitado -and $_.permiteMovimiento } | Select-Object -First 1
    if (-not $c) { throw "Falta cuenta contable activa de movimiento '$codigo'." }
    return [int]$c.cuentaContableId
}

$id1011 = Get-CuentaId "1011"
$id1021 = Get-CuentaId "1021"
$id1041 = Get-CuentaId "1041"
$id1042 = Get-CuentaId "1042"
$id636  = Get-CuentaId "636"
$id6391 = Get-CuentaId "6391"
$id6591 = Get-CuentaId "6591"
$id759  = Get-CuentaId "759"
$id7591 = Get-CuentaId "7591"
$id772  = Get-CuentaId "772"
Write-Host "Cuentas PCGE confirmadas: 1011=$id1011, 1021=$id1021, 1041=$id1041, 1042=$id1042, 636=$id636, 6391=$id6391, 6591=$id6591, 759=$id759, 7591=$id7591, 772=$id772"

Write-Host "`n=== 4. CONFIGURAR PARAMETRIZACIONES CONTABLES FASE 3 ===" -ForegroundColor Cyan
$paramsExistentes = Invoke-RestMethod -Uri "$BaseUrl/api/parametrizaciones-contables" -Method Get -Headers $hdrContador
function Ensure-ParamFase3 {
    param([string]$TipoOp, [string]$TipoMov, [int]$CtaDebe, [int]$CtaHaber, [array]$Detalles)
    $match = $paramsExistentes | Where-Object {
        $_.tipoOperacionCodigo -eq $TipoOp -and
        $_.monedaCodigo -eq "PEN" -and
        $_.habilitado -and
        ([string]$_.tipoMovimientoCodigo -eq [string]$TipoMov)
    } | Select-Object -First 1
    if ($match) {
        Write-Host "Parametrización $TipoOp ($TipoMov) reutilizada: Id=$($match.parametrizacionContableId)"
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
    Write-Host "Parametrización $TipoOp ($TipoMov) creada: Id=$($creada.parametrizacionContableId)"
}

Ensure-ParamFase3 "INGRESO_TESORERIA" $null $id1041 $id772 @(
    @{ orden = 1; tipoLinea = "DEBE";  concepto = "CAJA";    cuentaContableId = $id1041; requiereCentroCosto = $false; requiereTercero = $false },
    @{ orden = 2; tipoLinea = "HABER"; concepto = "INGRESO"; cuentaContableId = $id772;  requiereCentroCosto = $false; requiereTercero = $false }
)
Ensure-ParamFase3 "EGRESO_TESORERIA" $null $id636 $id1041 @(
    @{ orden = 1; tipoLinea = "DEBE";  concepto = "EGRESO"; cuentaContableId = $id636;  requiereCentroCosto = $true;  requiereTercero = $false },
    @{ orden = 2; tipoLinea = "HABER"; concepto = "CAJA";   cuentaContableId = $id1041; requiereCentroCosto = $false; requiereTercero = $false }
)
Ensure-ParamFase3 "CIERRE_CAJA_DIFERENCIA" "FALTANTE" $id6591 $id1011 @(
    @{ orden = 1; tipoLinea = "DEBE";  concepto = "DIFERENCIA_CAJA"; cuentaContableId = $id6591; requiereCentroCosto = $false; requiereTercero = $false },
    @{ orden = 2; tipoLinea = "HABER"; concepto = "CAJA";            cuentaContableId = $id1011; requiereCentroCosto = $false; requiereTercero = $false }
)
Ensure-ParamFase3 "CIERRE_CAJA_DIFERENCIA" "SOBRANTE" $id1011 $id7591 @(
    @{ orden = 1; tipoLinea = "DEBE";  concepto = "CAJA";            cuentaContableId = $id1011; requiereCentroCosto = $false; requiereTercero = $false },
    @{ orden = 2; tipoLinea = "HABER"; concepto = "DIFERENCIA_CAJA"; cuentaContableId = $id7591; requiereCentroCosto = $false; requiereTercero = $false }
)
Ensure-ParamFase3 "RENDICION_FONDO_FIJO" $null $id636 $id1021 @(
    @{ orden = 1; tipoLinea = "DEBE";  concepto = "EGRESO";     cuentaContableId = $id636;  requiereCentroCosto = $true;  requiereTercero = $false },
    @{ orden = 2; tipoLinea = "HABER"; concepto = "FONDO_FIJO"; cuentaContableId = $id1021; requiereCentroCosto = $false; requiereTercero = $false }
)
Ensure-ParamFase3 "REPOSICION_FONDO_FIJO" $null $id1021 $id1041 @(
    @{ orden = 1; tipoLinea = "DEBE";  concepto = "FONDO_FIJO"; cuentaContableId = $id1021; requiereCentroCosto = $false; requiereTercero = $false },
    @{ orden = 2; tipoLinea = "HABER"; concepto = "REPOSICION"; cuentaContableId = $id1041; requiereCentroCosto = $false; requiereTercero = $false }
)
Ensure-ParamFase3 "TRANSFERENCIA_BANCARIA" $null $id1042 $id1041 @(
    @{ orden = 1; tipoLinea = "DEBE";  concepto = "BANCO_DESTINO"; cuentaContableId = $id1042; requiereCentroCosto = $false; requiereTercero = $false },
    @{ orden = 2; tipoLinea = "HABER"; concepto = "BANCO_ORIGEN";  cuentaContableId = $id1041; requiereCentroCosto = $false; requiereTercero = $false }
)
Ensure-ParamFase3 "DEPOSITO_CAJA_BANCO" $null $id1041 $id1011 @(
    @{ orden = 1; tipoLinea = "DEBE";  concepto = "BANCO_DESTINO"; cuentaContableId = $id1041; requiereCentroCosto = $false; requiereTercero = $false },
    @{ orden = 2; tipoLinea = "HABER"; concepto = "CAJA";          cuentaContableId = $id1011; requiereCentroCosto = $false; requiereTercero = $false }
)
Ensure-ParamFase3 "RETIRO_BANCO_CAJA" $null $id1011 $id1041 @(
    @{ orden = 1; tipoLinea = "DEBE";  concepto = "CAJA";         cuentaContableId = $id1011; requiereCentroCosto = $false; requiereTercero = $false },
    @{ orden = 2; tipoLinea = "HABER"; concepto = "BANCO_ORIGEN"; cuentaContableId = $id1041; requiereCentroCosto = $false; requiereTercero = $false }
)
Ensure-ParamFase3 "COMISION_BANCARIA" $null $id6391 $id1041 @(
    @{ orden = 1; tipoLinea = "DEBE";  concepto = "COMISION";     cuentaContableId = $id6391; requiereCentroCosto = $false; requiereTercero = $false },
    @{ orden = 2; tipoLinea = "HABER"; concepto = "BANCO_ORIGEN"; cuentaContableId = $id1041; requiereCentroCosto = $false; requiereTercero = $false }
)

function Contabilizar-Asiento {
    param([long]$AsientoId, [hashtable]$Hdr = $null)
    $h = if ($null -ne $Hdr) { $Hdr } else { $hdrContador }
    $a = Invoke-ApiJson -Etapa "Contabilizar.Obtener" -Method Get -Uri "$BaseUrl/api/asientos-contables/$AsientoId" -Headers $h
    if ($a.estado -eq "Propuesto") {
        return Invoke-ApiJson -Etapa "Contabilizar.Ejecutar" -Method Post -Uri "$BaseUrl/api/asientos-contables/$AsientoId/contabilizar" -Headers $h -BodyObject @{ rowVersion = $a.rowVersion }
    }
    return $a
}

Write-Host "`n=== 5. CREAR CATEGORÍAS DE INGRESO Y EGRESO Y VERIFICAR CENTRO DE COSTO ===" -ForegroundColor Cyan
$centrosCosto = Invoke-RestMethod -Uri "$BaseUrl/api/centros-costo" -Method Get -Headers $hdrContador
$cc = $centrosCosto | Select-Object -First 1
if (-not $cc) {
    $cc = Invoke-RestMethod -Uri "$BaseUrl/api/centros-costo" -Method Post -Headers $hdrContador -ContentType "application/json; charset=utf-8" -Body (@{
        codigo = "CC-TIENDA"; nombre = "Operaciones Tienda"
    } | ConvertTo-Json)
}
$centroCostoId = [int]$cc.centroCostoId

$catsIng = Invoke-RestMethod -Uri "$BaseUrl/api/categorias-ingreso" -Method Get -Headers $hdrContador
$catIng = $catsIng | Where-Object { $_.codigo -eq "ING_INTERES" } | Select-Object -First 1
if (-not $catIng) {
    $catIng = Invoke-RestMethod -Uri "$BaseUrl/api/categorias-ingreso" -Method Post -Headers $hdrContador -ContentType "application/json; charset=utf-8" -Body (@{
        codigo = "ING_INTERES"; nombre = "Intereses bancarios"; cuentaContableId = $id772; esAnticipo = $false
    } | ConvertTo-Json)
}
$catsEgr = Invoke-RestMethod -Uri "$BaseUrl/api/categorias-egreso" -Method Get -Headers $hdrContador
$catEgr = $catsEgr | Where-Object { $_.codigo -eq "EGR_SERV" } | Select-Object -First 1
if (-not $catEgr) {
    $catEgr = Invoke-RestMethod -Uri "$BaseUrl/api/categorias-egreso" -Method Post -Headers $hdrContador -ContentType "application/json; charset=utf-8" -Body (@{
        codigo = "EGR_SERV"; nombre = "Servicios básicos operativos"; cuentaContableId = $id636; requiereCentroCosto = $false; esAnticipo = $false
    } | ConvertTo-Json)
}

if ($CuentaBancariaDestinoId -le 0) {
    $cuentasBanco = Invoke-RestMethod -Uri "$BaseUrl/api/cuentas-bancarias" -Method Get -Headers $hdrContador
    $dest = $cuentasBanco | Where-Object { $_.cuentaBancariaId -ne $CuentaBancariaOrigenId -and $_.habilitado } | Select-Object -First 1
    if ($dest) {
        $CuentaBancariaDestinoId = [int]$dest.cuentaBancariaId
    } else {
        $entidades = Invoke-RestMethod -Uri "$BaseUrl/api/entidades-bancarias" -Method Get -Headers $hdrContador
        $ent = $entidades | Where-Object { $_.habilitado } | Select-Object -First 1
        if (-not $ent) { throw "No existe entidad bancaria habilitada para crear cuenta destino." }
        $numNueva = "191-0002-$(Get-Date -Format 'mmss')"
        $creadaCta = Invoke-RestMethod -Uri "$BaseUrl/api/cuentas-bancarias" -Method Post -Headers $hdrContador -ContentType "application/json; charset=utf-8" -Body (@{
            entidadBancariaId = [int]$ent.entidadBancariaId
            monedaCodigo      = "PEN"
            numeroCuenta      = $numNueva
            titular           = "OneMASS Destino F3"
            tipoCuentaCodigo  = "CORRIENTE"
            limiteOperacion   = 100000.00
            permitePagos      = $true
            cuentaContableId  = $id1042
        } | ConvertTo-Json)
        $CuentaBancariaDestinoId = [int]$creadaCta.cuentaBancariaId
        Write-Host "Cuenta bancaria destino creada (CuentaBancariaId=$CuentaBancariaDestinoId, $($creadaCta.numeroCuentaEnmascarado), cuenta 1042)."
    }
}

$sufijo = Get-Date -Format "yyyyMMddHHmmss"

Write-Host "`n=== 6-9. FLUJO INGRESO DE TESORERÍA NO COMERCIAL + MOVIMIENTO + ASIENTO ===" -ForegroundColor Cyan
$ingresosExist = @(Invoke-ApiJson -Etapa "6.ListarIngresos" -Method Get -Uri "$BaseUrl/api/ingresos-tesoreria?sucursalId=$SucursalId" -Headers $hdrIngresos)
$ingFinal = $ingresosExist | Where-Object { $_.estado -eq "Contabilizado" } | Sort-Object ingresoTesoreriaId | Select-Object -First 1
if ($ingFinal) {
    $asIng2 = Invoke-ApiJson -Etapa "9.IdempotenciaIngreso" -Method Post -Uri "$BaseUrl/api/asientos-contables/ingreso-tesoreria/$($ingFinal.ingresoTesoreriaId)" -Headers $hdrContador
    if ($asIng2.tipoResultado -ne "EXISTENTE" -or $asIng2.asientoContableId -ne $ingFinal.asientoContableId) { throw "Falla idempotencia ingreso reutilizado." }
    Write-Host "Ingreso existente reutilizado: $($ingFinal.codigo) (Id=$($ingFinal.ingresoTesoreriaId), MovBanco=$($ingFinal.movimientoBancarioId), Asiento=$($asIng2.numeroAsiento), AsientoId=$($asIng2.asientoContableId), Idempotencia=EXISTENTE)."
} else {
    $ing = Invoke-ApiJson -Etapa "6.RegistrarIngreso" -Method Post -Uri "$BaseUrl/api/ingresos-tesoreria" -Headers $hdrIngresos -BodyObject @{
        categoriaIngresoId = $catIng.categoriaIngresoId
        terceroTipo        = "BANCO"
        terceroNombre      = "Entidad Bancaria Origen"
        sucursalId         = $SucursalId
        monedaCodigo       = "PEN"
        importe            = 250.00
        medioPagoCodigo    = "TRANSFERENCIA"
        cuentaBancariaId   = $CuentaBancariaOrigenId
        referencia         = "F3-ING-$sufijo"
        documentoTipo      = "NOTA_ABONO"
        documentoNumero    = "NA-$sufijo"
        concepto           = "Intereses y rendimientos bancarios Fase 3"
    }
    $ingConf = Invoke-ApiJson -Etapa "7.ConfirmarIngreso" -Method Post -Uri "$BaseUrl/api/ingresos-tesoreria/$($ing.ingresoTesoreriaId)/confirmar" -Headers $hdrIngresos -BodyObject @{ rowVersion = $ing.rowVersion }
    if (-not $ingConf.movimientoBancarioId) { throw "El ingreso confirmado no generó MovimientoBancarioId." }
    $asIng1 = Invoke-ApiJson -Etapa "8.AsientoIngreso" -Method Post -Uri "$BaseUrl/api/asientos-contables/ingreso-tesoreria/$($ingConf.ingresoTesoreriaId)" -Headers $hdrContador
    $asIng2 = Invoke-ApiJson -Etapa "9.IdempotenciaIngreso" -Method Post -Uri "$BaseUrl/api/asientos-contables/ingreso-tesoreria/$($ingConf.ingresoTesoreriaId)" -Headers $hdrContador
    if ($asIng2.tipoResultado -ne "EXISTENTE" -or $asIng2.asientoContableId -ne $asIng1.asientoContableId) { throw "Falla idempotencia ingreso." }
    $null = Contabilizar-Asiento $asIng1.asientoContableId
    $ingFinal = Invoke-ApiJson -Etapa "9.VerificarIngresoContabilizado" -Method Get -Uri "$BaseUrl/api/ingresos-tesoreria/$($ingConf.ingresoTesoreriaId)" -Headers $hdrIngresos
    if ($ingFinal.estado -ne "Contabilizado") { throw "El ingreso $($ingFinal.codigo) no quedó Contabilizado (estado=$($ingFinal.estado))." }
    Write-Host "Ingreso $($ingFinal.codigo) (Id=$($ingFinal.ingresoTesoreriaId), MovBanco=$($ingFinal.movimientoBancarioId)) contabilizado en $($asIng1.numeroAsiento) (AsientoId=$($asIng1.asientoContableId))."
}

Write-Host "`n=== 10-13. SOLICITUD, APROBACIÓN, EJECUCIÓN Y ASIENTO DE EGRESO ===" -ForegroundColor Cyan
$egresosExist = @(Invoke-ApiJson -Etapa "10.ListarEgresos" -Method Get -Uri "$BaseUrl/api/egresos-tesoreria?sucursalId=$SucursalId" -Headers $hdrTesoreria)
$egrEj = $egresosExist | Where-Object { $_.estado -eq "Contabilizado" } | Sort-Object egresoTesoreriaId | Select-Object -First 1
if ($egrEj) {
    $asEgr = Invoke-ApiJson -Etapa "13.IdempotenciaEgreso" -Method Post -Uri "$BaseUrl/api/asientos-contables/egreso-tesoreria/$($egrEj.egresoTesoreriaId)" -Headers $hdrContador
    if ($asEgr.tipoResultado -ne "EXISTENTE" -or $asEgr.asientoContableId -ne $egrEj.asientoContableId) { throw "Falla idempotencia egreso reutilizado." }
    $lin636Egr = $asEgr.detalles | Where-Object { $_.codigoCuenta -eq "636" -and [decimal]$_.debe -eq 180.00 } | Select-Object -First 1
    if (-not $lin636Egr -or $lin636Egr.centroCostoId -ne $centroCostoId) { throw "Falta CentroCostoId=$centroCostoId en cuenta 636 del asiento de egreso." }
    Write-Host "Egreso existente reutilizado: $($egrEj.codigo) (Id=$($egrEj.egresoTesoreriaId), SolId=$($egrEj.solicitudEgresoId), Asiento=$($asEgr.numeroAsiento), AsientoId=$($asEgr.asientoContableId), Idempotencia=EXISTENTE)."
} else {
    $sol = Invoke-ApiJson -Etapa "10.CrearSolicitudEgreso" -Method Post -Uri "$BaseUrl/api/solicitudes-egreso" -Headers $hdrEgresos -BodyObject @{
        sucursalId         = $SucursalId
        centroCostoId      = $centroCostoId
        categoriaEgresoId  = $catEgr.categoriaEgresoId
        beneficiarioTipo   = "PROVEEDOR"
        beneficiarioNombre = "Servicios Luz Eléctrica S.A."
        monedaCodigo       = "PEN"
        importeSolicitado  = 180.00
        concepto           = "Consumo energía tienda Fase 3"
        documentoSustento  = "REC-EL-$sufijo"
    }
    $solEnv = Invoke-ApiJson -Etapa "11.EnviarAprobacionEgreso" -Method Post -Uri "$BaseUrl/api/solicitudes-egreso/$($sol.solicitudEgresoId)/enviar-aprobacion" -Headers $hdrEgresos -BodyObject @{ rowVersion = $sol.rowVersion }
    $solApr = Invoke-ApiJson -Etapa "11.AprobarSolicitudEgreso" -Method Post -Uri "$BaseUrl/api/solicitudes-egreso/$($solEnv.solicitudEgresoId)/decidir" -Headers $hdrAprobador -BodyObject @{ rowVersion = $solEnv.rowVersion; decision = "APROBAR"; comentario = "Aprobado Gerencia Operativa" }
    $egr = Invoke-ApiJson -Etapa "12.RegistrarEgreso" -Method Post -Uri "$BaseUrl/api/egresos-tesoreria" -Headers $hdrTesoreria -BodyObject @{
        solicitudEgresoId = $solApr.solicitudEgresoId; medioPagoCodigo = "TRANSFERENCIA"; cuentaBancariaId = $CuentaBancariaOrigenId; referencia = "F3-EGR-$sufijo"
    }
    $egrEj = Invoke-ApiJson -Etapa "12.EjecutarEgreso" -Method Post -Uri "$BaseUrl/api/egresos-tesoreria/$($egr.egresoTesoreriaId)/ejecutar" -Headers $hdrTesoreria -BodyObject @{ rowVersion = $egr.rowVersion }
    $asEgr = Invoke-ApiJson -Etapa "13.AsientoEgreso" -Method Post -Uri "$BaseUrl/api/asientos-contables/egreso-tesoreria/$($egrEj.egresoTesoreriaId)" -Headers $hdrContador
    $asEgr2 = Invoke-ApiJson -Etapa "13.IdempotenciaEgreso" -Method Post -Uri "$BaseUrl/api/asientos-contables/egreso-tesoreria/$($egrEj.egresoTesoreriaId)" -Headers $hdrContador
    if ($asEgr2.tipoResultado -ne "EXISTENTE" -or $asEgr2.asientoContableId -ne $asEgr.asientoContableId) { throw "Falla idempotencia egreso." }
    $lin636Egr = $asEgr.detalles | Where-Object { $_.codigoCuenta -eq "636" -and [decimal]$_.debe -eq 180.00 } | Select-Object -First 1
    if (-not $lin636Egr -or $lin636Egr.centroCostoId -ne $centroCostoId) { throw "Falta CentroCostoId=$centroCostoId en cuenta 636 del asiento de egreso." }
    $null = Contabilizar-Asiento $asEgr.asientoContableId
    Write-Host "Egreso $($egrEj.codigo) (Id=$($egrEj.egresoTesoreriaId), SolId=$($solApr.solicitudEgresoId)) contabilizado en $($asEgr.numeroAsiento) (AsientoId=$($asEgr.asientoContableId))."
}

Write-Host "`n=== 14-18. CAJA, APERTURA, MOVIMIENTOS, DEPÓSITO A BANCO, ARQUEO Y CIERRE ===" -ForegroundColor Cyan
$cajasExist = @(Invoke-ApiJson -Etapa "14.ListarCajas" -Method Get -Uri "$BaseUrl/api/cajas?sucursalId=$SucursalId" -Headers $hdrCajero)
$caja = $cajasExist | Where-Object { $_.estado -eq "Activa" -and $_.sesionAbiertaId -gt 0 } | Sort-Object cajaId | Select-Object -First 1
if ($caja) {
    $sesiones = @(Invoke-ApiJson -Etapa "14.ListarSesionesCaja" -Method Get -Uri "$BaseUrl/api/cajas/$($caja.cajaId)/sesiones" -Headers $hdrCajero)
    $sesion = $sesiones | Where-Object { $_.cajaSesionId -eq $caja.sesionAbiertaId } | Select-Object -First 1
    Write-Host "Reutilizando Caja existente $($caja.codigo) (CajaId=$($caja.cajaId), SesionId=$($sesion.cajaSesionId), SaldoTeorico=$($sesion.saldoTeorico))."
} else {
    $caja = Invoke-ApiJson -Etapa "14.CrearCaja" -Method Post -Uri "$BaseUrl/api/cajas" -Headers $hdrContador -BodyObject @{
        codigo = "CAJ-F3-$($sufijo.Substring(8))"; nombre = "Caja Sucursal $SucursalId"; sucursalId = $SucursalId; monedaCodigo = "PEN"; cuentaContableId = $id1011; responsableUsuarioId = $ctxCajero.Usuario.usuarioId; toleranciaDiferencia = 5.00
    }
    $sesion = Invoke-ApiJson -Etapa "14.AbrirCaja" -Method Post -Uri "$BaseUrl/api/cajas/$($caja.cajaId)/abrir" -Headers $hdrCajero -BodyObject @{ saldoInicial = 500.00; observacion = "Apertura turno F3" }
}

Assert-HttpErrorStatus -CodigoEsperado 409 -Descripcion "Segunda sesión abierta en misma caja" -Accion {
    $b = [System.Text.Encoding]::UTF8.GetBytes((@{ saldoInicial = 100.00; observacion = "Duplicada" } | ConvertTo-Json -Compress))
    Invoke-RestMethod -Uri "$BaseUrl/api/cajas/$($caja.cajaId)/abrir" -Method Post -Headers $hdrCajero -ContentType "application/json; charset=utf-8" -Body $b
}

$movIngresoExist = $sesion.movimientos | Where-Object { $_.tipoMovimiento -eq "Ingreso" -and $_.esIngreso -and $_.documentoOrigenTipo -eq "MOVIMIENTO_MANUAL" } | Select-Object -First 1
if ($movIngresoExist) {
    if ([decimal]$movIngresoExist.saldoAnterior -ne 500.00 -or [decimal]$movIngresoExist.saldoPosterior -ne 620.00) { throw "SaldoAnterior/Posterior de caja existente inesperado." }
    Write-Host "Reutilizando MovimientoCaja $($movIngresoExist.codigo) (SaldoAnterior=$($movIngresoExist.saldoAnterior), SaldoPosterior=$($movIngresoExist.saldoPosterior))."
} else {
    $movCaja = Invoke-ApiJson -Etapa "15.MovimientoIngresoCaja" -Method Post -Uri "$BaseUrl/api/cajas/$($caja.cajaId)/movimientos" -Headers $hdrCajero -BodyObject @{ tipoMovimiento = "INGRESO"; importe = 120.00; esIngreso = $true; referencia = "MC-ING-$sufijo"; concepto = "Ingreso caja menor operativo" }
    if ([decimal]$movCaja.saldoAnterior -ne 500.00 -or [decimal]$movCaja.saldoPosterior -ne 620.00) { throw "SaldoAnterior/Posterior de caja inesperado." }
}

$movDepExist = $sesion.movimientos | Where-Object { $_.documentoOrigenTipo -eq "DEPOSITO_CAJA_BANCO" } | Select-Object -First 1
if (-not $movDepExist) {
    $depBanco = Invoke-ApiJson -Etapa "16.DepositoCajaBanco" -Method Post -Uri "$BaseUrl/api/movimientos-bancarios/deposito-caja-banco" -Headers $hdrCajero -BodyObject @{ cajaId = $caja.cajaId; cuentaBancariaId = $CuentaBancariaOrigenId; importe = 300.00; referencia = "DEP-$sufijo"; concepto = "Depósito recaudación caja a banco" }
    $null = Contabilizar-Asiento $depBanco.asientoContableId
    $depAsientoNum = $depBanco.numeroAsiento
    Write-Host "Depósito caja->banco registrado: Importe=$($depBanco.importe), SaldoCajaPosterior=$($depBanco.saldoCajaPosterior), Asiento=$($depBanco.numeroAsiento) (AsientoId=$($depBanco.asientoContableId))."
} else {
    $depAsientoNum = "EXISTENTE"
    Write-Host "Reutilizando Depósito caja->banco previo ($($movDepExist.codigo))."
}

$movRetExist = $sesion.movimientos | Where-Object { $_.documentoOrigenTipo -eq "RETIRO_BANCO_CAJA" } | Select-Object -First 1
if (-not $movRetExist) {
    $retBanco = Invoke-ApiJson -Etapa "16.RetiroBancoCaja" -Method Post -Uri "$BaseUrl/api/movimientos-bancarios/retiro-banco-caja" -Headers $hdrCajero -BodyObject @{ cajaId = $caja.cajaId; cuentaBancariaId = $CuentaBancariaOrigenId; importe = 40.00; referencia = "RET-$sufijo"; concepto = "Retiro banco para sencillo de caja" }
    $null = Contabilizar-Asiento $retBanco.asientoContableId
    $retAsientoNum = $retBanco.numeroAsiento
    Write-Host "Retiro banco->caja registrado: Importe=$($retBanco.importe), SaldoCajaPosterior=$($retBanco.saldoCajaPosterior), Asiento=$($retBanco.numeroAsiento) (AsientoId=$($retBanco.asientoContableId))."
} else {
    $retAsientoNum = "EXISTENTE"
    Write-Host "Reutilizando Retiro banco->caja previo ($($movRetExist.codigo))."
}

if (-not $sesion.arqueos -or $sesion.arqueos.Count -eq 0) {
    $arq = Invoke-ApiJson -Etapa "17.RegistrarArqueo" -Method Post -Uri "$BaseUrl/api/cajas/$($caja.cajaId)/arqueos" -Headers $hdrCajero -BodyObject @{
        efectivoContado = 358.00
        otrosMedios     = 0.00
        observacion     = "Faltante menor S/ 2.00 dentro de tolerancia"
        detalles        = @(
            @{ denominacion = 100.00; cantidad = 3 },
            @{ denominacion = 50.00;  cantidad = 1 },
            @{ denominacion = 2.00;   cantidad = 4 }
        )
    }
    if ([decimal]$arq.diferencia -ne -2.00) { throw "Diferencia de arqueo esperada -2.00, obtenida $($arq.diferencia)." }
    Write-Host "Arqueo registrado: TotalContado=$($arq.totalContado), SaldoTeorico=$($arq.saldoTeorico), Diferencia=$($arq.diferencia), Estado=$($arq.estado)."
}

$sesiones = @(Invoke-ApiJson -Etapa "18.ObtenerRowVersionCierre" -Method Get -Uri "$BaseUrl/api/cajas/$($caja.cajaId)/sesiones" -Headers $hdrCajero)
$sesionActual = $sesiones | Where-Object { $_.cajaSesionId -eq $sesion.cajaSesionId } | Select-Object -First 1
$cierre = Invoke-ApiJson -Etapa "18.CerrarCaja" -Method Post -Uri "$BaseUrl/api/cajas/$($caja.cajaId)/cerrar" -Headers $hdrCajero -BodyObject @{ rowVersion = $sesionActual.rowVersion; saldoContado = 358.00; motivoDiferencia = "Diferencia redondeo en sencillo" }
Assert-HttpErrorStatus -CodigoEsperado 422 -Descripcion "Movimiento después de cierre de caja" -Accion {
    $b = [System.Text.Encoding]::UTF8.GetBytes((@{ tipoMovimiento = "INGRESO"; importe = 10.00; esIngreso = $true; referencia = "MC-POST-$sufijo"; concepto = "Debe rechazarse" } | ConvertTo-Json -Compress))
    Invoke-RestMethod -Uri "$BaseUrl/api/cajas/$($caja.cajaId)/movimientos" -Method Post -Headers $hdrCajero -ContentType "application/json; charset=utf-8" -Body $b
}
$asDif = Invoke-ApiJson -Etapa "18.AsientoDiferenciaCaja" -Method Post -Uri "$BaseUrl/api/asientos-contables/cierre-caja-diferencia/$($cierre.cajaSesionId)" -Headers $hdrContador
$asDif2 = Invoke-ApiJson -Etapa "18.IdempotenciaDiferenciaCaja" -Method Post -Uri "$BaseUrl/api/asientos-contables/cierre-caja-diferencia/$($cierre.cajaSesionId)" -Headers $hdrContador
if ($asDif2.tipoResultado -ne "EXISTENTE" -or $asDif2.asientoContableId -ne $asDif.asientoContableId) { throw "Falla idempotencia diferencia de cierre de caja." }
$null = Contabilizar-Asiento $asDif.asientoContableId
Write-Host "Caja $($caja.codigo) (CajaId=$($caja.cajaId), SesionId=$($cierre.cajaSesionId)) cerrada con diferencia=$($cierre.diferencia), DepósitoAsiento=$depAsientoNum, RetiroAsiento=$retAsientoNum, DifAsiento=$($asDif.numeroAsiento) (AsientoId=$($asDif.asientoContableId))."

Write-Host "`n=== 19-21. FONDO FIJO, ENTREGA, RENDICIÓN, APROBACIÓN, ASIENTO Y REPOSICIÓN ===" -ForegroundColor Cyan
$ff = Invoke-ApiJson -Etapa "19.CrearFondoFijo" -Method Post -Uri "$BaseUrl/api/fondos-fijos" -Headers $hdrContador -BodyObject @{
    codigo = "FF-F3-$($sufijo.Substring(8))"; nombre = "Caja Chica Tienda"; sucursalId = $SucursalId; responsableUsuarioId = $ctxFondoFijo.Usuario.usuarioId; monedaCodigo = "PEN"; importeAutorizado = 600.00; cuentaContableId = $id1021
}
$ent = Invoke-ApiJson -Etapa "19.EntregarFondoFijo" -Method Post -Uri "$BaseUrl/api/fondos-fijos/$($ff.fondoFijoId)/entregar" -Headers $hdrTesoreria -BodyObject @{ importeEntregado = 500.00; medioPagoCodigo = "TRANSFERENCIA"; cuentaBancariaId = $CuentaBancariaOrigenId; referencia = "FF-ENT-$sufijo" }
$ren = Invoke-ApiJson -Etapa "20.RegistrarRendicion" -Method Post -Uri "$BaseUrl/api/rendiciones-fondo" -Headers $hdrFondoFijo -BodyObject @{
    fondoFijoId = $ff.fondoFijoId; entregaFondoFijoId = $ent.entregaFondoFijoId; importeDevuelto = 0.00; observacion = "Gastos tienda"
    detalles = @(
        @{ fechaGasto = (Get-Date).ToString("yyyy-MM-dd"); categoriaEgresoId = $catEgr.categoriaEgresoId; centroCostoId = $centroCostoId; tipoDocumento = "BOLETA"; serieDocumento = "B001"; numeroDocumento = $sufijo.Substring(6); rucProveedor = "20100047218"; nombreProveedor = "Proveedor Servicios"; concepto = "Útiles y suministro"; importe = 220.00 }
    )
}
$renApr = Invoke-ApiJson -Etapa "20.AprobarRendicion" -Method Post -Uri "$BaseUrl/api/rendiciones-fondo/$($ren.rendicionFondoFijoId)/decidir" -Headers $hdrAprobador -BodyObject @{ rowVersion = $ren.rowVersion; decision = "APROBAR"; comentario = "Sustento conforme" }
$asRen = Invoke-ApiJson -Etapa "20.AsientoRendicion" -Method Post -Uri "$BaseUrl/api/asientos-contables/rendicion-fondo/$($renApr.rendicionFondoFijoId)" -Headers $hdrContador
$asRen2 = Invoke-ApiJson -Etapa "20.IdempotenciaRendicion" -Method Post -Uri "$BaseUrl/api/asientos-contables/rendicion-fondo/$($renApr.rendicionFondoFijoId)" -Headers $hdrContador
if ($asRen2.tipoResultado -ne "EXISTENTE" -or $asRen2.asientoContableId -ne $asRen.asientoContableId) { throw "Falla idempotencia rendición de fondo fijo." }
$lin636Ren = $asRen.detalles | Where-Object { $_.codigoCuenta -eq "636" -and [decimal]$_.debe -eq 220.00 } | Select-Object -First 1
if (-not $lin636Ren -or $lin636Ren.centroCostoId -ne $centroCostoId) { throw "Falta CentroCostoId=$centroCostoId en cuenta 636 de la rendición de fondo fijo." }
$null = Contabilizar-Asiento $asRen.asientoContableId
$renRef = Invoke-ApiJson -Etapa "21.RefrescarRendicion" -Method Get -Uri "$BaseUrl/api/rendiciones-fondo/$($renApr.rendicionFondoFijoId)" -Headers $hdrTesoreria
$rep = Invoke-ApiJson -Etapa "21.ReponerFondoFijo" -Method Post -Uri "$BaseUrl/api/rendiciones-fondo/$($renRef.rendicionFondoFijoId)/reponer" -Headers $hdrTesoreria -BodyObject @{ rowVersionRendicion = $renRef.rowVersion; importeRepuesto = 220.00; medioPagoCodigo = "TRANSFERENCIA"; cuentaBancariaId = $CuentaBancariaOrigenId; referencia = "FF-REP-$sufijo" }
$asRep = Invoke-ApiJson -Etapa "21.AsientoReposicion" -Method Post -Uri "$BaseUrl/api/asientos-contables/reposicion-fondo/$($rep.reposicionFondoFijoId)" -Headers $hdrContador
$asRep2 = Invoke-ApiJson -Etapa "21.IdempotenciaReposicion" -Method Post -Uri "$BaseUrl/api/asientos-contables/reposicion-fondo/$($rep.reposicionFondoFijoId)" -Headers $hdrContador
if ($asRep2.tipoResultado -ne "EXISTENTE" -or $asRep2.asientoContableId -ne $asRep.asientoContableId) { throw "Falla idempotencia reposición de fondo fijo." }
$null = Contabilizar-Asiento $asRep.asientoContableId
$ffFinal = Invoke-ApiJson -Etapa "21.VerificarFondoFijo" -Method Get -Uri "$BaseUrl/api/fondos-fijos/$($ff.fondoFijoId)" -Headers $hdrContador
if ([decimal]$ffFinal.saldoDisponible -ne 500.00) { throw "SaldoDisponible final de fondo fijo esperado 500.00, obtenido $($ffFinal.saldoDisponible)." }
Write-Host "Fondo Fijo $($ffFinal.codigo) (Id=$($ffFinal.fondoFijoId), EntregaId=$($ent.entregaFondoFijoId), RendicionId=$($renApr.rendicionFondoFijoId), ReposicionId=$($rep.reposicionFondoFijoId), Saldo=$($ffFinal.saldoDisponible)) rendido ($($asRen.numeroAsiento)) y repuesto ($($asRep.numeroAsiento))."

Write-Host "`n=== 22-24. TRANSFERENCIA BANCARIA, COMISIÓN Y VERIFICACIÓN DE LIBROS ===" -ForegroundColor Cyan
$trf = Invoke-ApiJson -Etapa "22.CrearTransferencia" -Method Post -Uri "$BaseUrl/api/transferencias-bancarias" -Headers $hdrProgramador -BodyObject @{
    cuentaOrigenId = $CuentaBancariaOrigenId; cuentaDestinoId = $CuentaBancariaDestinoId; sucursalOrigenId = $SucursalId; sucursalDestinoId = $SucursalDestinoId; importeOrigen = 100.00; referencia = "TRF-$sufijo"; concepto = "Traslado entre bancos propios"
}
$trfAut = Invoke-ApiJson -Etapa "22.AutorizarTransferencia" -Method Post -Uri "$BaseUrl/api/transferencias-bancarias/$($trf.transferenciaBancariaId)/autorizar" -Headers $hdrAprobador -BodyObject @{ rowVersion = $trf.rowVersion }
$trfEj = Invoke-ApiJson -Etapa "22.EjecutarTransferencia" -Method Post -Uri "$BaseUrl/api/transferencias-bancarias/$($trfAut.transferenciaBancariaId)/ejecutar" -Headers $hdrTesoreria -BodyObject @{ rowVersion = $trfAut.rowVersion }
if (-not $trfEj.movimientoSalidaId -or -not $trfEj.movimientoEntradaId) { throw "Transferencia ejecutada no generó cargo/abono atómicos." }
$asTrf = Invoke-ApiJson -Etapa "22.AsientoTransferencia" -Method Post -Uri "$BaseUrl/api/asientos-contables/transferencia-bancaria/$($trfEj.transferenciaBancariaId)" -Headers $hdrContadorGeneral
$asTrfIdem = Invoke-ApiJson -Etapa "22.IdempotenciaTransferencia" -Method Post -Uri "$BaseUrl/api/asientos-contables/transferencia-bancaria/$($trfEj.transferenciaBancariaId)" -Headers $hdrContadorGeneral
if ($asTrfIdem.tipoResultado -ne "EXISTENTE" -or $asTrfIdem.asientoContableId -ne $asTrf.asientoContableId) { throw "Falla idempotencia transferencia." }
$null = Contabilizar-Asiento -AsientoId $asTrf.asientoContableId -Hdr $hdrContadorGeneral
Write-Host "Transferencia $($trfEj.codigo) (Id=$($trfEj.transferenciaBancariaId), MovSalida=$($trfEj.movimientoSalidaId), MovEntrada=$($trfEj.movimientoEntradaId)) contabilizada en $($asTrf.numeroAsiento) (AsientoId=$($asTrf.asientoContableId))."

$com = Invoke-ApiJson -Etapa "23.RegistrarComision" -Method Post -Uri "$BaseUrl/api/comisiones-bancarias" -Headers $hdrTesoreria -BodyObject @{
    cuentaBancariaId = $CuentaBancariaOrigenId; sucursalId = $SucursalId; importe = 15.00; referencia = "COMI-$sufijo"; concepto = "Comisión mantenimiento mensual"
}
$asCom = Invoke-ApiJson -Etapa "23.AsientoComision" -Method Post -Uri "$BaseUrl/api/asientos-contables/comision-bancaria/$($com.comisionBancariaId)" -Headers $hdrContadorGeneral
$asComIdem = Invoke-ApiJson -Etapa "23.IdempotenciaComision" -Method Post -Uri "$BaseUrl/api/asientos-contables/comision-bancaria/$($com.comisionBancariaId)" -Headers $hdrContadorGeneral
if ($asComIdem.tipoResultado -ne "EXISTENTE" -or $asComIdem.asientoContableId -ne $asCom.asientoContableId) { throw "Falla idempotencia comisión." }
$lin6391 = $asCom.detalles | Where-Object { $_.codigoCuenta -eq "6391" -and [decimal]$_.debe -eq 15.00 } | Select-Object -First 1
$lin1041 = $asCom.detalles | Where-Object { $_.codigoCuenta -eq "1041" -and [decimal]$_.haber -eq 15.00 } | Select-Object -First 1
if (-not $lin6391 -or -not $lin1041) { throw "Comisión bancaria no usó 6391/1041." }
$null = Contabilizar-Asiento -AsientoId $asCom.asientoContableId -Hdr $hdrContadorGeneral
Write-Host "Comisión $($com.codigo) (Id=$($com.comisionBancariaId)) contabilizada en $($asCom.numeroAsiento) (AsientoId=$($asCom.asientoContableId))."

$anio = (Get-Date).Year
$mes  = (Get-Date).Month
$diario = Invoke-ApiJson -Etapa "24.LibroDiario" -Method Get -Uri "$BaseUrl/api/contabilidad/libro-diario?ejercicio=$anio&periodo=$mes&sucursalId=$SucursalId&pagina=1&tamanoPagina=100" -Headers $hdrContadorGeneral
foreach ($cta in @("1011", "1021", "1041", "1042", "636", "6391", "6591", "772")) {
    $m = Invoke-ApiJson -Etapa "24.LibroMayor.$cta" -Method Get -Uri "$BaseUrl/api/contabilidad/libro-mayor?ejercicio=$anio&periodo=$mes&sucursalId=$SucursalId&cuentaCodigo=$cta" -Headers $hdrContadorGeneral
    Write-Host "Mayor $cta -> Debe=$($m.resumen.totalMovimientoDebe), Haber=$($m.resumen.totalMovimientoHaber), SaldoDeudor=$($m.resumen.saldoFinalDeudor), SaldoAcreedor=$($m.resumen.saldoFinalAcreedor)"
}
$balance = Invoke-ApiJson -Etapa "24.BalanceComprobacion" -Method Get -Uri "$BaseUrl/api/contabilidad/balance-comprobacion?ejercicio=$anio&periodo=$mes&sucursalId=$SucursalId" -Headers $hdrContadorGeneral
if (-not $balance.cuadraMovimientos -or -not $balance.cuadraSaldos) { throw "Balance de comprobación no cuadra." }
Write-Host "Diario: Total=$($diario.totalRegistros), Debe=$($diario.totalDebeConsulta), Haber=$($diario.totalHaberConsulta)"
Write-Host "Balance: CuadraMovimientos=$($balance.cuadraMovimientos), CuadraSaldos=$($balance.cuadraSaldos), MovDebe=$($balance.totales.movimientoDebe), MovHaber=$($balance.totales.movimientoHaber), SaldoDebe=$($balance.totales.saldoFinalDeudor), SaldoHaber=$($balance.totales.saldoFinalAcreedor)"

Write-Host "`n=== 25. EXPORTACIONES CSV EN TEMP ===" -ForegroundColor Cyan
$csvDiario = Join-Path $env:TEMP "libro-diario-fase3-$sufijo.csv"
$csvBalance = Join-Path $env:TEMP "balance-comprobacion-fase3-$sufijo.csv"
Invoke-WebRequest -Uri "$BaseUrl/api/contabilidad/libro-diario/exportar?ejercicio=$anio&periodo=$mes&sucursalId=$SucursalId" -Headers $hdrContador -OutFile $csvDiario
Invoke-WebRequest -Uri "$BaseUrl/api/contabilidad/balance-comprobacion/exportar?ejercicio=$anio&periodo=$mes&sucursalId=$SucursalId" -Headers $hdrContador -OutFile $csvBalance

Write-Host "`nVALIDACIÓN FUNCIONAL FASE 3 COMPLETADA CON ÉXITO." -ForegroundColor Green
Write-Host "CSV Diario:  $csvDiario ($((Get-Item $csvDiario).Length) bytes)"
Write-Host "CSV Balance: $csvBalance ($((Get-Item $csvBalance).Length) bytes)"
