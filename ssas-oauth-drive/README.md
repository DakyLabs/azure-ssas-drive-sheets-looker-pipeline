# ssas-oauth-drive — Pipeline SSAS → Google Drive (OAuth2)

Este es el **pipeline completo en producción**. Extrae datos del cubo Azure Analysis Services y los sube a Google Drive con autenticación OAuth2.

## Flujo completo

```
Azure AD (Client Secret)
       ↓
  Cubo SSAS (ADOMD)
       ↓
  5 queries DAX → CSVs locales (exports/)
       ↓
Google Drive OAuth2 (browser la primera vez)
       ↓
  Drive: carpeta dia/hora → sube CSVs → elimina locales
```

## Requisitos previos

### 1. Variables de entorno Azure
```bash
export AZURE_TENANT_ID="tu-tenant-id"
export AZURE_CLIENT_ID="tu-client-id"
export AZURE_CLIENT_SECRET="tu-client-secret"
```

### 2. Credenciales OAuth2 de Google
El archivo `credentials/oauth_client.json` debe existir. Se descarga desde la consola de Google Cloud:
- Google Cloud Console → APIs & Services → Credentials → OAuth 2.0 Client IDs → Download JSON
- Guardarlo como `credentials/oauth_client.json`

## Cómo ejecutar

```bash
cd ssas-oauth-drive
dotnet run
```

**Primera vez:** abre el navegador automáticamente para autenticar con Google. Después de aceptar, el token se guarda en `credentials/token_store/` y no vuelve a pedir auth.

**Siguientes ejecuciones:** no requiere interacción, usa el token guardado.

## Re-autenticación con Google

El token de Google dura mientras no se revoque. Si expira o da error de auth:

```bash
# Borrar el token guardado para forzar re-autenticación
rm -rf credentials/token_store/

# Volver a ejecutar — abrirá el navegador de nuevo
dotnet run
```

## Archivos de credenciales

```
credentials/
├── oauth_client.json          # Secret de la app OAuth (no commitear)
└── token_store/
    └── Google.Apis.Auth...    # Token guardado automáticamente (no commitear)
```

> Estos archivos NO deben subirse a git. Deben estar en `.gitignore`.

## Destino en Drive

- **Carpeta raíz:** ID `1SmU3RUaKVdNxxxxxxxxxxxxxxxxxxxxxxx`
- **Estructura creada:** `20260408/1045/ventas_por_categoria_20260408_104500.csv`

## Reportes generados

| Archivo | Contenido |
|---------|-----------|
| `ventas_por_categoria_*.csv` | Ventas por categoría, subcategoría y mes |
| `ventas_por_vendedor_*.csv`  | Ventas por vendedor, región y territorio |
| `ventas_por_cliente_*.csv`   | Ventas por cliente y segmento |
| `ventas_por_canal_*.csv`     | Ventas por canal y tipo |
| `resumen_general_*.csv`      | Resumen trimestral consolidado |
