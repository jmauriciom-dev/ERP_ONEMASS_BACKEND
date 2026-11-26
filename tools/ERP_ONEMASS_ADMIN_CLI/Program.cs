using System.Text;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ERP_ONEMASS_ADMIN_CLI;

internal static class Program
{
    private static readonly string[] BanderasProhibidas =
    [
        "--password", "-p", "--contrasena", "--contraseña", "--pwd", "--pass", "--clave", "--secret"
    ];

    public static async Task<int> Main(string[] args)
    {
        Console.InputEncoding = Encoding.UTF8;
        Console.OutputEncoding = Encoding.UTF8;

        if (args.Length == 0 || !string.Equals(args[0], "reset-password", StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine("Uso: dotnet run --project tools/ERP_ONEMASS_ADMIN_CLI -- reset-password --usuario \"correo@dominio\"");
            return 1;
        }

        string? usuarioCorreo = null;
        string? ambienteArg = null;

        for (var i = 1; i < args.Length; i++)
        {
            var arg = args[i];
            if (BanderasProhibidas.Any(b => arg.StartsWith(b, StringComparison.OrdinalIgnoreCase)))
            {
                Console.Error.WriteLine("ERROR DE SEGURIDAD: La contraseña NO debe enviarse como argumento en línea de comandos.");
                return 2;
            }

            if (string.Equals(arg, "--usuario", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                usuarioCorreo = args[++i];
            }
            else if (string.Equals(arg, "--ambiente", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                ambienteArg = args[++i];
            }
            else
            {
                Console.Error.WriteLine($"Argumento desconocido o incompleto: '{arg}'.");
                return 1;
            }
        }

        if (string.IsNullOrWhiteSpace(usuarioCorreo))
        {
            Console.Error.WriteLine("Debe especificar --usuario \"correo@dominio\".");
            return 1;
        }

        var ambiente = ambienteArg
            ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
            ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
            ?? "Production";

        var backendDir = ResolverDirectorioBackend();
        var configBuilder = new ConfigurationBuilder();
        if (backendDir is not null)
        {
            configBuilder
                .SetBasePath(backendDir)
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
                .AddJsonFile($"appsettings.{ambiente}.json", optional: true, reloadOnChange: false);
        }

        configBuilder
            .AddUserSecrets(typeof(ApplicationDbContext).Assembly, optional: true)
            .AddEnvironmentVariables();

        var configuracion = configBuilder.Build();
        var autorizacionExplicita =
            string.Equals(configuracion["Seguridad:PermitirRecuperacionLocal"], "true", StringComparison.OrdinalIgnoreCase)
            || string.Equals(Environment.GetEnvironmentVariable("ERP_ALLOW_ADMIN_RECOVERY"), "true", StringComparison.OrdinalIgnoreCase);

        if (!string.Equals(ambiente, "Development", StringComparison.OrdinalIgnoreCase) && !autorizacionExplicita)
        {
            Console.Error.WriteLine($"BLOQUEADO: La recuperación administrativa local está prohibida en '{ambiente}' sin autorización explícita (Seguridad:PermitirRecuperacionLocal=true o ERP_ALLOW_ADMIN_RECOVERY=true).");
            return 3;
        }

        var conexion = configuracion.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(conexion))
        {
            Console.Error.WriteLine("No se encontró ConnectionStrings:DefaultConnection para ejecutar la recuperación.");
            return 4;
        }

        Console.WriteLine($"=== RECUPERACIÓN ADMINISTRATIVA LOCAL ({ambiente}) ===");
        Console.WriteLine($"Usuario objetivo: {usuarioCorreo.Trim()}");

        var nuevaContrasena = LeerSecretoOculto("Nueva contraseña (12-64 caracteres): ");
        var confirmarContrasena = LeerSecretoOculto("Confirmar nueva contraseña: ");
        Console.Write("Motivo de recuperación: ");
        var motivo = Console.ReadLine() ?? string.Empty;

        var dbOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(conexion, sql =>
            {
                sql.EnableRetryOnFailure(maxRetryCount: 6, maxRetryDelay: TimeSpan.FromSeconds(10), errorNumbersToAdd: null);
                sql.CommandTimeout(60);
            })
            .Options;
        conexion = null;

        using var loggerFactory = LoggerFactory.Create(builder =>
        {
            builder.AddSimpleConsole(o =>
            {
                o.SingleLine = true;
                o.TimestampFormat = "yyyy-MM-dd HH:mm:ss ";
            });
            builder.SetMinimumLevel(LogLevel.Information);
        });

        await using var db = new ApplicationDbContext(dbOptions);
        var hasher = new PasswordHasher<Usuario>();
        var auditoria = new AuditoriaSeguridadService(loggerFactory.CreateLogger<AuditoriaSeguridadService>(), configuracion);
        var seguridad = new SeguridadService(db, hasher, auditoria);

        var actorTecnico = $"{Environment.UserName}@{Environment.MachineName}";

        try
        {
            var res = await seguridad.RestablecerPasswordRecuperacionLocalAsync(
                usuarioCorreo,
                nuevaContrasena,
                confirmarContrasena,
                motivo,
                ambiente,
                autorizacionExplicita,
                actorTecnico,
                CancellationToken.None);

            nuevaContrasena = string.Empty;
            confirmarContrasena = string.Empty;

            Console.WriteLine($"EXITO: UsuarioId={res.UsuarioId}, Correo={res.Correo}, Ambiente={ambiente}, SesionesRevocadas={res.SesionesRevocadas}, FechaUtc={res.FechaRestablecimientoUtc:O}");
            return 0;
        }
        catch (SeguridadTerritorialException ex)
        {
            nuevaContrasena = string.Empty;
            confirmarContrasena = string.Empty;
            Console.Error.WriteLine($"ERROR ({ex.Tipo}): {ex.Message}");
            return 5;
        }
        catch (Exception ex)
        {
            nuevaContrasena = string.Empty;
            confirmarContrasena = string.Empty;
            Console.Error.WriteLine($"ERROR INESPERADO: {ex.GetType().Name}: {ex.Message}");
            return 6;
        }
    }

    private static string LeerSecretoOculto(string prompt)
    {
        Console.Write(prompt);
        if (Console.IsInputRedirected)
        {
            var linea = Console.ReadLine() ?? string.Empty;
            Console.WriteLine();
            return linea;
        }

        var sb = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                break;
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                if (sb.Length > 0)
                {
                    sb.Length--;
                    Console.Write("\b \b");
                }
            }
            else if (!char.IsControl(key.KeyChar))
            {
                sb.Append(key.KeyChar);
                Console.Write('*');
            }
        }

        return sb.ToString();
    }

    private static string? ResolverDirectorioBackend()
    {
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir is not null)
        {
            var candidato = Path.Combine(dir.FullName, "ERP_ONEMASS_BACKEND");
            if (File.Exists(Path.Combine(candidato, "ERP_ONEMASS_BACKEND.csproj")))
            {
                return candidato;
            }
            if (File.Exists(Path.Combine(dir.FullName, "ERP_ONEMASS_BACKEND.csproj")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        return null;
    }
}
