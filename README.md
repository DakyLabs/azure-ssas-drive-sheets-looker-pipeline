# SSAS to Google Drive Pipeline

Pipeline .NET que extrae datos desde **Azure Analysis Services** y los sube a **Google Drive** como CSVs.

> Repo: [github.com/DakyLabs/azure-ssas-drive-sheets-looker-pipeline](https://github.com/DakyLabs/azure-ssas-drive-sheets-looker-pipeline)

---

## Requisitos

- .NET 10
- Acceso a Azure AD (Client Secret)
- Archivo `credentials/oauth_client.json` en `ssas-oauth-drive/` (descargado de Google Cloud Console)

---

## Configuración inicial

Las credenciales viven en el archivo `.env` en la raíz del proyecto (no se sube a git).

Copiar el template y rellenar con los valores reales:

```bash
cp .env.example .env
# editar .env con tenant ID, client ID y client secret de Azure
```

Cargar antes de correr cualquier proyecto:

```bash
# desde la raíz
source .env

# si ya estás dentro de una subcarpeta
source ../.env
```

---

## Proyectos

| Carpeta | Qué hace | Cuándo usarla |
|---------|----------|---------------|
| `ssas-connector` | Conecta al cubo y cuenta filas | Verificar que las credenciales funcionan |
| `ssas-query` | Ejecuta una query DAX y muestra el resultado en consola | Probar queries nuevas |
| `ssas-exporter` | Exporta 5 reportes a CSV en `exports/` local | Generar CSVs sin subir a Drive |
| `ssas-full-exporter` | Exporta + sube a Drive con service account | Versión anterior, requiere `service_account.json` |
| `ssas-oauth-drive` ⭐ | **Pipeline completo** — exporta y sube a Drive con OAuth2 | **Uso en producción** |

---

## Correr el pipeline completo

```bash
source .env && cd ssas-oauth-drive && dotnet run
```

**Primera vez:** abre el navegador para autenticar con Google. Después guarda el token y no vuelve a pedir auth.

**Output esperado:**
```
Conectando al cubo SSAS...
Conectado al cubo!
Exportando ventas_por_categoria... 468 filas ✅
Exportando ventas_por_vendedor...  288 filas ✅
Exportando ventas_por_cliente...    60 filas ✅
Exportando ventas_por_canal...     144 filas ✅
Exportando resumen_general...       12 filas ✅

5 CSVs generados!

Autenticando con Google...
Autenticado con Google!
Creando estructura 20260506/1020 en Drive...
Subiendo ventas_por_categoria_*.csv... ✅
Subiendo ventas_por_vendedor_*.csv...  ✅
Subiendo ventas_por_cliente_*.csv...   ✅
Subiendo ventas_por_canal_*.csv...     ✅
Subiendo resumen_general_*.csv...      ✅

Todo completado!
Drive: https://drive.google.com/drive/folders/...
```

---

## Correr otros proyectos

```bash
source .env && cd ssas-connector && dotnet run
source .env && cd ssas-query && dotnet run
source .env && cd ssas-exporter && dotnet run
```

---

## Re-autenticación con Google

Si el token expira o da error `invalid_grant`:

```bash
rm -rf ssas-oauth-drive/credentials/token_store/
source .env && cd ssas-oauth-drive && dotnet run
# abre el navegador para autenticar de nuevo
```

---

## Seguridad

- `.env` — credenciales reales, **nunca en git** (está en `.gitignore`)
- `credentials/` — archivos OAuth de Google, **nunca en git**
- `.env.example` — template vacío, sí se sube como documentación
