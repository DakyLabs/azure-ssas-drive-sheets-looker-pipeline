# SSAS to Google Drive Pipeline

Pipeline en .NET que extrae datos desde **Azure Analysis Services (SSAS)** y los exporta a **Google Drive** como archivos CSV.

## Estructura del proyecto

```
prueba-conexion-dotnet/
├── ssas-connector/       # Prueba de conectividad básica al cubo
├── ssas-query/           # Query DAX con output en consola
├── ssas-exporter/        # Exporta múltiples reportes a CSV local
├── ssas-full-exporter/   # Exporta CSVs y los sube a Drive (service account)
└── ssas-oauth-drive/     # ⭐ PIPELINE COMPLETO — exporta a Drive con OAuth2
```

---

## Carpetas

### `ssas-connector`
Prueba de conexión básica. Obtiene un token Azure, conecta al cubo ADOMD y ejecuta `COUNTROWS(FactVentas)`. Sirve para validar que las credenciales y la red funcionan.

### `ssas-query`
Ejecuta una query DAX de `SUMMARIZECOLUMNS` (ventas por categoría y año) y muestra el resultado en consola. Útil para probar queries nuevas antes de exportarlas.

### `ssas-exporter`
Exporta 5 reportes DAX a archivos CSV en la carpeta local `exports/`. Los archivos quedan con timestamp en el nombre.

Reportes: ventas por categoría, vendedor, cliente, canal y resumen general.

### `ssas-full-exporter`
Igual que `ssas-exporter` pero sube los CSVs a Google Drive usando una **service account** (JSON key). Los CSVs locales se eliminan tras subirse.

Requiere: `credentials/service_account.json`

### `ssas-oauth-drive` ⭐
**El pipeline completo y en producción.** Hace todo el flujo:
1. Autentica con Azure usando Client Secret
2. Conecta al cubo SSAS y ejecuta 5 queries DAX
3. Genera los CSVs localmente
4. Autentica con Google via **OAuth2** (abre navegador la primera vez, luego usa el token guardado)
5. Crea estructura de carpetas `dia/hora` en Google Drive
6. Sube los CSVs y elimina los locales

Ver [ssas-oauth-drive/README.md](ssas-oauth-drive/README.md) para instrucciones detalladas de autenticación.

---

## Variables de entorno requeridas

Todos los proyectos usan estas 3 variables de entorno de Azure:

```bash
export AZURE_TENANT_ID="tu-tenant-id"
export AZURE_CLIENT_ID="tu-client-id"
export AZURE_CLIENT_SECRET="tu-client-secret"
```

---

## Cubo SSAS

- **Servidor:** `asazure://eastus.asazure.windows.net/dakylabssas`
- **Base de datos:** `DakyLabCubo`
- **Autenticación:** Azure AD Client Secret → token Bearer
