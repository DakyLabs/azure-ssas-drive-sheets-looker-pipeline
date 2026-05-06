using Microsoft.AnalysisServices.AdomdClient;
using Azure.Identity;
using Azure.Core;

var tenantId     = Environment.GetEnvironmentVariable("AZURE_TENANT_ID");
var clientId     = Environment.GetEnvironmentVariable("AZURE_CLIENT_ID");
var clientSecret = Environment.GetEnvironmentVariable("AZURE_CLIENT_SECRET");

// Obtener token
var credential = new ClientSecretCredential(tenantId, clientId, clientSecret);
var tokenRequest = new TokenRequestContext(
    new[] { "https://eastus.asazure.windows.net/.default" }
);
var token = await credential.GetTokenAsync(tokenRequest);
Console.WriteLine("Token obtenido!");

// Conectar al cubo
var connStr = $"Data Source=asazure://eastus.asazure.windows.net/dakylabssas;" +
              $"Initial Catalog=DakyLabCubo;" +
              $"Password={token.Token}";

using var conn = new AdomdConnection(connStr);
conn.Open();
Console.WriteLine("Conexion exitosa al cubo!");

// Query DAX
var cmd    = new AdomdCommand("EVALUATE ROW(\"Total\", COUNTROWS(FactVentas))", conn);
var reader = cmd.ExecuteReader();
while (reader.Read())
{
    Console.WriteLine($"Total filas en el cubo: {reader[0]}");
}
conn.Close();