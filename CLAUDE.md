# CLAUDE.md — SSAS Pipeline

Proyecto .NET que extrae datos de Azure Analysis Services y los sube a Google Drive.
**El proyecto principal y en producción es `ssas-oauth-drive`.**

## Comandos clave

### Cargar variables de entorno (hacer esto primero)
```bash
source .env
```

### Ejecutar el pipeline completo (ssas-oauth-drive)
```bash
source .env && cd ssas-oauth-drive && dotnet run
```

### Ejecutar cualquier otro subproyecto
```bash
source .env && cd ssas-connector && dotnet run      # prueba conexión básica
source .env && cd ssas-query && dotnet run          # query DAX en consola
source .env && cd ssas-exporter && dotnet run       # exporta CSVs local
source .env && cd ssas-full-exporter && dotnet run  # exporta + sube con service account
```

### Build
```bash
dotnet build
```

## Variables de entorno

Están en el archivo `.env` en la raíz del proyecto (no está en git).
Editar ese archivo con los valores reales antes de correr.

Verificar que están cargadas:
```bash
echo $AZURE_TENANT_ID
echo $AZURE_CLIENT_ID
```

## Re-autenticación con Google OAuth2 (ssas-oauth-drive)

Si el token de Google expira o da error:
```bash
rm -rf ssas-oauth-drive/credentials/token_store/
cd ssas-oauth-drive && dotnet run
# Abrirá el navegador para re-autenticar
```

El token se guarda automáticamente en `credentials/token_store/` tras autenticar.

## Credenciales necesarias

| Archivo | Para qué |
|---------|----------|
| `ssas-oauth-drive/credentials/oauth_client.json` | OAuth2 Google (se descarga de Google Cloud Console) |
| `ssas-full-exporter/credentials/service_account.json` | Service account Google (versión anterior) |

## Notas importantes

- `ssas-oauth-drive` abre el navegador **solo la primera vez** o después de borrar el token_store
- Los CSVs exportados se **eliminan automáticamente** del local después de subirse a Drive
- Los archivos en `credentials/` NO deben subirse a git
