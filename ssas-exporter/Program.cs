using Microsoft.AnalysisServices.AdomdClient;
using Azure.Identity;
using Azure.Core;
using System.Text;

var tenantId     = Environment.GetEnvironmentVariable("AZURE_TENANT_ID");
var clientId     = Environment.GetEnvironmentVariable("AZURE_CLIENT_ID");
var clientSecret = Environment.GetEnvironmentVariable("AZURE_CLIENT_SECRET");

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
            ""Margen Pct"", [Margen %],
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
            ""Margen Pct"", [Margen %],
            ""Total Unidades"", [Total Unidades],
            ""Num Transacciones"", [Num Transacciones],
            ""Ticket Promedio"", [Ticket Promedio]
        )
        ORDER BY DimTiempo[Año], DimTiempo[Trimestre]"
};

var timestamp = DateTime.Now.ToString("yyyy_MM_dd_HHmm");
var outputDir = Path.Combine(Directory.GetCurrentDirectory(), "exports");
Directory.CreateDirectory(outputDir);

foreach (var (nombre, dax) in queries)
{
    Console.Write($"Exportando {nombre}...");

    var cmd    = new AdomdCommand(dax, conn);
    var reader = cmd.ExecuteReader();

    var cols = new List<string>();
    for (int i = 0; i < reader.FieldCount; i++)
    {
        var col = reader.GetName(i);
        col = col.Replace("[", "").Replace("]", "");
        cols.Add(col);
    }

    var filePath = Path.Combine(outputDir, $"{nombre}_{timestamp}.csv");
    var sb       = new StringBuilder();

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
            if (val.Contains(","))
                val = $"\"{val}\"";
            valores.Add(val);
        }
        sb.AppendLine(string.Join(",", valores));
        filas++;
    }

    reader.Close();
    File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
    Console.WriteLine($" {filas} filas → {Path.GetFileName(filePath)}");
}

conn.Close();
Console.WriteLine("\nExportacion completada!");
Console.WriteLine($"Archivos en: {outputDir}");