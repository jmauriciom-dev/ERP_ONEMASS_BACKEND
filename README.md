# ERP OneMASS — Backend

Backend API REST del sistema **ERP OneMASS**, orientado a la gestión integral de operaciones retail, logística, finanzas y contabilidad bajo normativa peruana (PCGE, IGV, detracciones, libros electrónicos PLE/SIRE).

> **Aviso académico y de datos de demostración**
>
> Este es un **proyecto académico desarrollado en equipo por 6 integrantes** de la **Universidad Nacional José Faustino Sánchez Carrión (UNJFSC)**.  
> Esta publicación corresponde a una copia limpia preparada con fines de portafolio profesional: todos los RUCs, razones sociales, marcas comerciales, catálogos, cuentas, comprobantes y correos electrónicos incluidos en documentación, scripts y pruebas son **datos ficticios de demostración** sin afiliación ni relación con empresas reales.

---

## Stack tecnológico

- **Plataforma:** .NET 10 / ASP.NET Core (Web API + soporte MVC)
- **Persistencia:** Entity Framework Core 10 con SQL Server
- **Seguridad:** Autenticación por sesiones con tokens opacos aleatorios almacenados como hash SHA-256, `PasswordHasher<Usuario>` de ASP.NET Core Identity, autorización por roles y alcance territorial por sucursal
- **Pruebas:** xUnit + EF Core InMemory / SQLite
- **CI:** GitHub Actions (`.github/workflows/ci.yml`)

---

## Mi participación / Módulos desarrollados

> _Sección lista para completar con tu aporte individual antes de presentar el repositorio en tu portafolio:_

- **Rol en el equipo:** `[Completar: ej. Desarrollador Backend / Arquitecto de Finanzas y Seguridad]`
- **Módulos desarrollados / liderados:**
  - `[Completar: ej. Seguridad — Autenticación por sesiones, restablecimiento administrativo de contraseña y cambio obligatorio]`
  - `[Completar: ej. Cuentas por Pagar e Integraciones — Ingreso dual de facturas XML UBL y simulador]`
  - `[Completar: ej. Pagos, Tesorería y/o Contabilidad — especificar endpoints, servicios y reglas de negocio]`
- **Principales logros técnicos:**
  - `[Completar: ej. diseño de control de concurrencia optimista con RowVersion, pruebas automatizadas, resiliencia ante microcortes en SQL Server, etc.]`

---

## Arquitectura y módulos implementados

La API sigue una arquitectura modular por dominio con controladores delgados, capa de acceso a datos (`Data/AccesoDatos`), servicios de dominio (`Servicios`), DTOs desacoplados de las entidades EF Core (`Models/DTOs` vs. `Models/Entidades`) y configuración explícita de mapeos en `Data/Configuraciones`.

### Módulos API (`ERP_ONEMASS_BACKEND/Controllers/`)

| Área | Módulos |
| --- | --- |
| **Seguridad y gobierno** | `Seguridad` (usuarios, roles, sesiones, recuperación administrativa, asignación de sucursales) |
| **Maestros** | `Maestros` (productos, proveedores, almacenes, sucursales, monedas, bancos, cuentas contables, periodos, condiciones de pago) |
| **Cadena de suministro** | `Compras`, `Recepciones`, `Inventario`, `Distribucion`, `Transporte`, `Planeamiento` |
| **Comercial** | `Ventas`, `CuentasPorCobrar`, `Cobranzas` |
| **Finanzas y contabilidad** | `CuentasPorPagar`, `Pagos`, `Tesoreria`, `Contabilidad`, `ActivosFijos` |
| **Integraciones** | `Integraciones` (recepción y validación de facturas electrónicas de proveedor en XML) |

### Aspectos clave de seguridad y calidad

- **RBAC granular:** 32 roles definidos en `Models/Entidades/Seguridad/RolesErp.cs` con separación de funciones (por ejemplo, entre solicitud, aprobación, programación, autorización, ejecución de pagos y contabilización). El rol `ACCESO_GENERAL_PRUEBAS` queda restringido a entornos de desarrollo/pruebas (`Development` / `Testing`).
- **Alcance territorial por sucursal:** `SucursalScopeService` valida lectura y operación por sucursal y almacén asignados al usuario.
- **Sesiones revocables:** tokens aleatorios de 32 bytes (`RandomNumberGenerator`), almacenando únicamente su hash SHA-256 en base de datos.
- **Cambio obligatorio de contraseña y política robusta:** middleware dedicado que bloquea rutas operativas hasta completar el cambio tras un restablecimiento administrativo.
- **Protección de endpoints y XML:** limitación de tasa (`RateLimiter`) en acceso de seguridad, validación de tamaño y mitigación de ataques XXE/DTD al leer comprobantes XML.
- **Concurrencia e idempotencia:** control optimista mediante `RowVersion` (Base64) y claves de idempotencia en operaciones críticas.
- **Herramienta CLI administrativa:** `tools/ERP_ONEMASS_ADMIN_CLI` permite la recuperación local controlada de contraseñas sin aceptar secretos por argumentos de línea de comandos y exige autorización explícita en configuración/variables de entorno.

---

## Estructura del repositorio

```text
.
├── .github/workflows/ci.yml              # Integración continua (restore, build, test)
├── ERP_ONEMASS_BACKEND/                  # Proyecto principal ASP.NET Core (.NET 10)
│   ├── Controllers/                      # 17 módulos API + HomeController y SaludController
│   ├── Data/                             # ApplicationDbContext, configuraciones EF y acceso a datos
│   ├── Migrations/                       # Migraciones de Entity Framework Core
│   ├── Models/                           # Configuración, DTOs y entidades de dominio
│   ├── Servicios/                        # Lógica de negocio (seguridad, contabilidad, XML, etc.)
│   ├── scripts/                          # Scripts PowerShell de apoyo para pruebas locales
│   └── appsettings.example.json          # Plantilla de configuración sin secretos
├── Pruebas/PermisosCompras/              # Verificador rápido de matriz de permisos de Compras
├── docs/                                 # Contratos de API, guías y scripts SQL de demostración
├── tests/ERP_ONEMASS_BACKEND.Tests/      # Suite de pruebas automatizadas (xUnit)
├── tools/ERP_ONEMASS_ADMIN_CLI/          # CLI local para recuperación administrativa
└── ERP_ONEMASS_BACKEND.slnx              # Solución principal
```

---

## Requisitos previos

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- SQL Server / SQL Server LocalDB (para ejecución en vivo; las pruebas automatizadas usan InMemory y SQLite)
- `dotnet-ef` (opcional, para aplicar migraciones): `dotnet tool install --global dotnet-ef`

---

## Configuración local segura

Nunca guardes contraseñas ni cadenas de conexión reales en `appsettings*.json` versionados. Usa `dotnet user-secrets` o variables de entorno.

1. Copia la plantilla de configuración como referencia local (el archivo resultante está ignorado por `.gitignore`):

   ```powershell
   Copy-Item ERP_ONEMASS_BACKEND/appsettings.example.json ERP_ONEMASS_BACKEND/appsettings.Development.json
   ```

2. Configura la cadena de conexión con **User Secrets**:

   ```powershell
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\mssqllocaldb;Database=ERP_OneMASS_Demo;Trusted_Connection=True;TrustServerCertificate=True;" --project ERP_ONEMASS_BACKEND/ERP_ONEMASS_BACKEND.csproj
   ```

3. Configura los orígenes CORS permitidos en `Cors:AllowedOrigins` (por defecto `http://localhost:4200` y `https://localhost:7119`).

4. Aplica las migraciones de base de datos:

   ```powershell
   dotnet ef database update --project ERP_ONEMASS_BACKEND/ERP_ONEMASS_BACKEND.csproj
   ```

5. Para crear el primer usuario `ADMIN_ERP`, define temporalmente la variable de entorno `ERP_BOOTSTRAP_KEY` (mínimo 32 caracteres aleatorios), invoca `POST /api/seguridad/bootstrap` enviando el encabezado `X-Bootstrap-Key`, y retira la variable al terminar. Consulta [docs/SEGURIDAD_BLOQUE_1.md](docs/SEGURIDAD_BLOQUE_1.md) para más detalles.

6. Ejecuta la API:

   ```powershell
   dotnet run --project ERP_ONEMASS_BACKEND/ERP_ONEMASS_BACKEND.csproj
   ```

---

## Compilación y pruebas

```powershell
# Compilar solución principal y CLI
dotnet build ERP_ONEMASS_BACKEND.slnx --configuration Release

# Ejecutar verificador de matriz de permisos de Compras
dotnet run --project Pruebas/PermisosCompras/PermisosCompras.csproj

# Ejecutar suite completa de pruebas automatizadas (xUnit)
dotnet test tests/ERP_ONEMASS_BACKEND.Tests/ERP_ONEMASS_BACKEND.Tests.csproj --configuration Release
```

---

## Documentación adicional

- [docs/SEGURIDAD_BLOQUE_1.md](docs/SEGURIDAD_BLOQUE_1.md) — Modelo de roles, sesiones y arranque inicial (`bootstrap`).
- [docs/frontend-finanzas-api-contract.md](docs/frontend-finanzas-api-contract.md) — Contrato base de APIs de Finanzas.
- [docs/frontend-contabilidad-finanzas-api-contract.md](docs/frontend-contabilidad-finanzas-api-contract.md) — Contrato completo de Contabilidad, Tesorería, Activos, Tributación, PLE/SIRE e ingreso XML.
- [docs/CATALOGO_COMPRAS_ONEMASS.md](docs/CATALOGO_COMPRAS_ONEMASS.md) — Guía de catálogo de demostración.
