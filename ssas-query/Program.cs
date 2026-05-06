using Microsoft.AnalysisServices.AdomdClient;
using Azure.Identity;
using Azure.Core;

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
Console.WriteLine("Conectado!");

var dax = @"
EVALUATE
SUMMARIZECOLUMNS(
    DimProducto[Categoria],
    DimTiempo[Año],
    ""Total Ventas"", [Total Ventas],
    ""Total Margen"", [Total Margen],
    ""Num Transacciones"", [Num Transacciones]
)
ORDER BY DimTiempo[Año], [Total Ventas] DESC";

var cmd    = new AdomdCommand(dax, conn);
var reader = cmd.ExecuteReader();

Console.WriteLine("\nCategoria       | Año  | Ventas      | Margen      | Trans");
Console.WriteLine(new string('-', 70));

while (reader.Read())
    Console.WriteLine($"{reader[0],15} | {reader[1],4} | {reader[2],11:N2} | {reader[3],11:N2} | {reader[4],5}");

conn.Close();