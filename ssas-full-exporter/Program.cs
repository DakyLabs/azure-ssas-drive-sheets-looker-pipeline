using Microsoft.AnalysisServices.AdomdClient;
using Azure.Identity;
using Azure.Core;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using System.Text;

var tenantId      = Environment.GetEnvironmentVariable("AZURE_TENANT_ID");
var clientId      = Environment.GetEnvironmentVariable("AZURE_CLIENT_ID");
var clientSecret  = Environment.GetEnvironmentVariable("AZURE_CLIENT_SECRET");
var credPath      = Environment.GetEnvironmentVariable("GOOGLE_CREDENTIALS")
                    ?? "credentials/service_account.json";
var driveFolderId = Environment.GetEnvironmentVariable("DRIVE_FOLDER_ID")
                    ?? "1SmU3RUaKVdNlN4P0WRNs_Yfh-qlf-GMm";

Console.WriteLine("Conectando al cubo SSAS...");
var credential   = new ClientSecretCredential(tenantId, clientId, clientSecret);
var tokenRequest = new TokenRequestContext(
    new[] { "https://eastus.asazure.windows.net/.default" }
);
var token   = await credential.GetTokenAsync(tokenRequest);
var connStr = $"Data Source=asazure://eastus.asazure.windows.net/dakylabssas;" +
              $"Initial Catalog=DakyLabCubo;" +
              $"Password={token.Token}";

using var conn = new AdomdConnection(connStr);
conn.Open();
Console.WriteLine("Conectado al cubo!");

var queries = new Dictionary<string, string>
{
    ["ventas_por_categoria"] = @"
        EVALUATE
        SUMMARIZECOLUMNS(
            DimProducto[Categoria],
            DimProducto[SubCategoria],
            DimTiempo[Año],
            DimTiempo[NombreMes],
            DimTiempo[Mes],
            ""Total Ventas"", [Total Ventas],
            ""Total Costo"", [Total Costo],
            ""Total Margen"", [Total Margen],
            ""Total Unidades"", [Total Unidades],
            ""Num Transacciones"", [Num Transacciones]
        )
        ORDER BY DimTiempo[Año], DimTiempo[Mes], [Total Ventas] DESC",

    ["ventas_por_vendedor"] = @"
        EVALUATE
        SUMMARIZECOLUMNS(
            DimVendedor[Nombre],
            DimVendedor[Region],
            DimVendedor[Territorio],
            DimTiempo[Año],
            DimTiempo[NombreMes],
            DimTiempo[Mes],
            ""Total Ventas"", [Total Ventas],
            ""Total Margen"", [Total Margen],
            ""Num Transacciones"", [Num Transacciones],
            ""Ticket Promedio"", [Ticket Promedio]
        )
        ORDER BY DimTiempo[Año], DimTiempo[Mes], [Total Ventas] DESC",

    ["ventas_por_cliente"] = @"
        EVALUATE
        SUMMARIZECOLUMNS(
            DimCliente[Nombre],
            DimCliente[Pais],
            DimCliente[Region],
            DimCliente[Segmento],
            DimTiempo[Año],
            ""Total Ventas"", [Total Ventas],
            ""Total Margen"", [Total Margen],
            ""Num Transacciones"", [Num Transacciones]
        )
        ORDER BY DimTiempo[Año], [Total Ventas] DESC",

    ["ventas_por_canal"] = @"
        EVALUATE
        SUMMARIZECOLUMNS(
            DimCanal[Nombre],
            DimCanal[Tipo],
            DimTiempo[Año],
            DimTiempo[NombreMes],
            DimTiempo[Mes],
            ""Total Ventas"", [Total Ventas],
            ""Total Margen"", [Total Margen],
            ""Num Transacciones"", [Num Transacciones]
        )
        ORDER BY DimTiempo[Año], DimTiempo[Mes], [Total Ventas] DESC",

    ["resumen_general"] = @"
        EVALUATE
        SUMMARIZECOLUMNS(
            DimTiempo[Año],
            DimTiempo[NombreTrimestre],
            DimTiempo[Trimestre],
            ""Total Ventas"", [Total Ventas],
            ""Total Costo"", [Total Costo],
            ""Total Margen"", [Total Margen],
            ""Total Unidades"", [Total Unidades],
            ""Num Transacciones"", [Num Transacciones],
            ""Ticket Promedio"", [Ticket Promedio]
        )
        ORDER BY DimTiempo[Año], DimTiempo[Trimestre]"
};

var timestamp = DateTime.Now.ToString("yyyy_MM_dd_HHmm");
var outputDir = Path.Combine(Directory.GetCurrentDirectory(), "exports");
Directory.CreateDirectory(outputDir);
var archivosGenerados = new List<string>();

foreach (var (nombre, dax) in queries)
{
    Console.Write($"Exportando {nombre}...");
    var cmd    = new AdomdCommand(dax, conn);
    var reader = cmd.ExecuteReader();

    var cols = new List<string>();
    for (int i = 0; i < reader.FieldCount; i++)
        cols.Add(reader.GetName(i).Replace("[", "").Replace("]", ""));

    var sb = new StringBuilder();
    sb.AppendLine($"# Reporte: {nombre}");
    sb.AppendLine($"# Generado: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
    sb.AppendLine($"# Fuente: Azure Analysis Services - DakyLabCubo");
    sb.AppendLine(string.Join(",", cols.Select(c => $"\"{c}\"")));

    int filas = 0;
    while (reader.Read())
    {
        var valores = new List<string>();
        for (int i = 0; i < reader.FieldCount; i++)
        {
            var val = reader[i]?.ToString() ?? "";
            if (val.Contains(",")) val = $"\"{val}\"";
            valores.Add(val);
        }
        sb.AppendLine(string.Join(",", valores));
        filas++;
    }
    reader.Close();

    var filePath = Path.Combine(outputDir, $"{nombre}_{timestamp}.csv");
    File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
    archivosGenerados.Add(filePath);
    Console.WriteLine($" {filas} filas ✅");
}

conn.Close();
Console.WriteLine($"\n{archivosGenerados.Count} CSVs generados!");

Console.WriteLine("\nConectando a Google Drive...");

var googleCredential = GoogleCredential
    .FromFile(credPath)
    .CreateScoped(DriveService.Scope.DriveFile);

var driveService = new DriveService(new BaseClientService.Initializer
{
    HttpClientInitializer = googleCredential,
    ApplicationName       = "SSAS Exporter"
});

Console.WriteLine("Conectado a Drive!");

var fechaHoy   = DateTime.Now.ToString("yyyy-MM-dd");
var folderMeta = new Google.Apis.Drive.v3.Data.File
{
    Name     = fechaHoy,
    MimeType = "application/vnd.google-apps.folder",
    Parents  = new[] { driveFolderId }
};
var subFolder = await driveService.Files.Create(folderMeta).ExecuteAsync();
Console.WriteLine($"Carpeta creada: {fechaHoy} (ID: {subFolder.Id})");

foreach (var filePath in archivosGenerados)
{
    var fileName = Path.GetFileName(filePath);
    Console.Write($"Subiendo {fileName}...");

    var fileMeta = new Google.Apis.Drive.v3.Data.File
    {
        Name    = fileName,
        Parents = new[] { subFolder.Id }
    };

    using var stream     = File.OpenRead(filePath);
    var uploadRequest    = driveService.Files.Create(fileMeta, stream, "text/csv");
    uploadRequest.Fields = "id, name";
    var result           = await uploadRequest.UploadAsync();

    if (result.Status == Google.Apis.Upload.UploadStatus.Completed)
    {
        var uploaded = uploadRequest.ResponseBody;
        Console.WriteLine($" ✅ ID: {uploaded?.Id ?? "ok"}");
        File.Delete(filePath);
    }
    else
    {
        Console.WriteLine($" ❌ Error: {result.Exception?.Message}");
    }
}

Console.WriteLine("\nTodo completado!");
Console.WriteLine($"Drive: https://drive.google.com/drive/folders/{driveFolderId}");