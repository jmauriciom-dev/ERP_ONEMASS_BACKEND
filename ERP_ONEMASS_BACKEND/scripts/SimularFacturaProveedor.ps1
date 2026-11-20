[CmdletBinding()]
param(
    [string]$BaseUrl = "http://localhost:5027",
    [long]$RecepcionId = 9,
    [string]$TipoComprobante = "FACTURA",
    [string]$Serie = "E004",
    [string]$Numero = "00000001",
    [string]$FechaEmision = (Get-Date -Format "yyyy-MM-dd")
)

# 1. Solicitar correo con Read-Host
$correo = Read-Host "Correo del operador"
if ([string]::IsNullOrWhiteSpace($correo)) {
    Write-Error "El correo no puede estar vacío."
    return
}

# 2. Solicitar contraseña con Read-Host -AsSecureString
$securePassword = Read-Host "Contraseña" -AsSecureString
if ($null -eq $securePassword -or $securePassword.Length -eq 0) {
    Write-Error "La contraseña no puede estar vacía."
    return
}

$bstr = [System.Runtime.InteropServices.Marshal]::SecureStringToBSTR($securePassword)
try {
    $plainPassword = [System.Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr)
}
finally {
    [System.Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
}

# 3. Obtener token contra /api/seguridad/login
$loginPayload = @{
    correo = $correo
    contrasena = $plainPassword
} | ConvertTo-Json

$token = $null
try {
    $loginResp = Invoke-RestMethod -Uri "$BaseUrl/api/seguridad/login" `
        -Method Post `
        -Body $loginPayload `
        -ContentType "application/json; charset=utf-8"

    $token = $loginResp.token
    if ([string]::IsNullOrWhiteSpace($token)) {
        Write-Error "No se recibió un token válido en la respuesta de autenticación."
        return
    }
}
catch {
    $code = $_.Exception.Response.StatusCode.value__
    Write-Host "Error de autenticación (HTTP $code): $($_.Exception.Message)" -ForegroundColor Red
    if ($_.Exception.Response) {
        $reader = [System.IO.StreamReader]::new($_.Exception.Response.GetResponseStream())
        Write-Host $reader.ReadToEnd() -ForegroundColor Red
    }
    return
}
finally {
    # Eliminar datos en memoria de credenciales
    $plainPassword = $null
    $loginPayload = $null
}

# 4. Invocar POST /api/recepciones/{recepcionId}/simular-factura-proveedor
$simulacionPayload = @{
    tipoComprobanteCodigo = $TipoComprobante
    serie = $Serie
    numero = $Numero
    fechaEmision = $FechaEmision
} | ConvertTo-Json

$headers = @{
    "Authorization" = "Bearer $token"
}

try {
    $resp = Invoke-RestMethod -Uri "$BaseUrl/api/recepciones/$RecepcionId/simular-factura-proveedor" `
        -Method Post `
        -Body $simulacionPayload `
        -ContentType "application/json; charset=utf-8" `
        -Headers $headers

    # 5. Mostrar JSON formateado de respuesta
    # 6. Nunca imprimir la contraseña ni el token en pantalla
    Write-Host "Respuesta de simulación exitosa:" -ForegroundColor Green
    $resp | ConvertTo-Json -Depth 5
}
catch {
    # 7. Manejar errores HTTP mostrando el código y el mensaje retornado
    $statusCode = $_.Exception.Response.StatusCode.value__
    Write-Host "Error al simular factura (HTTP $statusCode):" -ForegroundColor Red
    if ($_.Exception.Response) {
        $reader = [System.IO.StreamReader]::new($_.Exception.Response.GetResponseStream())
        $body = $reader.ReadToEnd()
        Write-Host $body -ForegroundColor Red
    }
    else {
        Write-Host $_.Exception.Message -ForegroundColor Red
    }
}
finally {
    $token = $null
}
