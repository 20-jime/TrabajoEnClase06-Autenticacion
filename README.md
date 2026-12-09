# Trabajo en Clase 06: Autorización y autenticación

BSI-19 Programación Avanzada. El proyecto parte del Trabajo en Clase 05 (parqueo con gráficas en tiempo real) y le agrega:

- Tablas de **usuarios, roles, usuario-roles y permisos** (`PRQ_Usuarios`, `PRQ_Roles`, `PRQ_UsuarioRoles`, `PRQ_RolPermisos`).
- **Sign in / sign up con GitHub** (OAuth 2.0). El usuario nuevo queda con el perfil **ReadOnly**.
- **Invitado = solo lectura:** sin iniciar sesión se puede consultar todo, pero no modificar nada.
- Tres perfiles: **ReadOnly** (por defecto), **Cajero** y **Administrador**.
- **Caja:** pantalla de ingreso, salida y cobro de vehículos. El Cajero tiene acceso completo a la caja y solo lectura en lo demás.

## Perfiles y permisos

Así quedan cargados en `PRQ_RolPermisos` (archivo `Datos/prq_rol_permisos.json`):

| Perfil | Gráficas | Parqueos | Automóviles | Ingresos (caja) | Usuarios |
|---|---|---|---|---|---|
| Invitado (sin sesión) | Lectura | Lectura | Lectura | Lectura | — |
| **ReadOnly** (por defecto) | Lectura | Lectura | Lectura | Lectura | — |
| **Cajero** | Lectura | Lectura | Lectura | **Escritura** | — |
| **Administrador** | Escritura | Escritura | Escritura | Escritura | Escritura |

Los controladores se protegen con un atributo propio, por ejemplo:

```csharp
[Permiso(Recursos.Ingresos, NivelesAcceso.Lectura)]          // ver la caja: cualquiera
public class IngresosController : Controller
{
    [HttpPost]
    [Permiso(Recursos.Ingresos, NivelesAcceso.Escritura)]    // registrar: Cajero o Administrador
    public async Task<IActionResult> Entrada(int idParqueo, int idAutomovil) { ... }
}
```

- Si un **invitado** intenta escribir, se le envía a *Iniciar sesión*.
- Si un usuario autenticado **sin permiso** intenta escribir, ve *Acceso denegado*.
- Los botones de crear, editar y registrar solo se muestran a quien tiene permiso.

---

## 1. Registrar la aplicación en GitHub (proveedor de credenciales)

1. Entra a GitHub → tu foto (arriba a la derecha) → **Settings** → abajo a la izquierda **Developer settings** → **OAuth Apps** → **New OAuth App**.
2. Llena el formulario:
   - **Application name:** `Parqueo TC06`
   - **Homepage URL:** `http://localhost:5200`
   - **Authorization callback URL:** `http://localhost:5200/signin-github`
3. Presiona **Register application**.
4. Copia el **Client ID**. Luego presiona **Generate a new client secret** y copia el secreto: GitHub solo lo muestra una vez.
5. En la terminal de VS Code, guarda las dos claves con *user-secrets*. Así no quedan en `appsettings.json` ni se suben a GitHub:

   ```bash
   cd Parqueo.Mvc
   dotnet user-secrets set "Autenticacion:GitHub:ClientId" "PEGA_AQUI_EL_CLIENT_ID"
   dotnet user-secrets set "Autenticacion:GitHub:ClientSecret" "PEGA_AQUI_EL_SECRET"
   cd ..
   ```

> ⚠️ **Nunca** pegues el Client Secret en `appsettings.json`: ese archivo se sube a GitHub.

En `Parqueo.Mvc/appsettings.json`, `AdministradoresIniciales` contiene `20-jime`. Ese usuario de GitHub recibe el perfil Administrador la primera vez que entra, para que alguien pueda asignar perfiles a los demás. Cámbialo si tu usuario es otro.

## 2. Ejecutar

```bash
# Terminal 1
cd Parqueo.Api
dotnet run

# Terminal 2
cd Parqueo.Mvc
dotnet run
```

Abre http://localhost:5200. También puedes usar F5 → **"API + MVC"**.

La base `Datos/parqueo.db` se crea sola. Si existe una de la tarea anterior sin las tablas de seguridad, se vuelve a crear automáticamente.

## 3. Probar los perfiles

1. **Invitado:** sin iniciar sesión, entra a **Caja**. Se ve la lista, pero aparece "Modo solo lectura" y no hay botones para registrar.
2. **Iniciar sesión → Ingresar o registrarse con GitHub.** Al volver, tu usuario queda creado en `PRQ_Usuarios` con el perfil ReadOnly, más Administrador si está en `AdministradoresIniciales`.
3. Como Administrador, entra a **Usuarios** → *Cambiar perfiles* para asignar Cajero a otra persona. El cambio aplica de inmediato.
4. **Ingreso de prueba** (solo en Development): en la página de iniciar sesión hay tres botones (ReadOnly, Cajero, Administrador) que crean usuarios de prueba. Sirven para ver los tres perfiles sin tener tres cuentas de GitHub. Se desactivan con `"PermitirIngresoDePrueba": false` en `appsettings.Development.json`.

## 4. Base de datos y JSON

`appsettings.json` decide de dónde sale cada consulta. Todo pasa por las clases del proyecto Repositorio:

```json
"FuentesPorOperacion": {
  "Provincias":   "Json",
  "Parqueos":     "BaseDatos",
  "Automoviles":  "Json",
  "Estadisticas": "BaseDatos",
  "Ingresos":     "BaseDatos",
  "Usuarios":     "BaseDatos",
  "Roles":        "Json"
}
```

- `Usuarios`: tablas `PRQ_Usuarios` y `PRQ_UsuarioRoles` (BD) o `prq_usuarios.json` y `prq_usuario_roles.json`.
- `Roles`: tablas `PRQ_Roles` y `PRQ_RolPermisos` (BD) o `prq_roles.json` y `prq_rol_permisos.json`.

La pantalla **Usuarios** muestra arriba qué fuente se está usando.

## 5. Archivos nuevos principales

| Archivo | Qué hace |
|---|---|
| `Parqueo.Repositorio/Modelos/Seguridad.cs` | Modelos PRQ de seguridad y constantes de roles y controladores |
| `Parqueo.Repositorio/Implementaciones/UsuarioRepositorio*.cs` | Repositorio de seguridad: BD, JSON y selector |
| `Parqueo.Repositorio/Servicios/ServicioSeguridad.cs` | Alta de usuarios con perfil por defecto, roles y permisos efectivos |
| `Parqueo.Repositorio/Servicios/ServicioCaja.cs` | Vehículos dentro del parqueo, salida y cálculo del cobro |
| `Parqueo.Mvc/Seguridad/AutenticacionGitHub.cs` | Configuración OAuth con GitHub y registro del usuario al volver |
| `Parqueo.Mvc/Seguridad/Permisos.cs` | Atributo `[Permiso]`, políticas, handler y carga de roles en cada solicitud |
| `Parqueo.Mvc/Controllers/CuentaController.cs` | Iniciar sesión, cerrar sesión, perfil y acceso denegado |
| `Parqueo.Mvc/Controllers/IngresosController.cs` | Caja: entrada, salida y recibo de cobro |
| `Parqueo.Mvc/Controllers/UsuariosController.cs` | Administración de perfiles (solo Administrador) |

## 6. Commits sugeridos

```bash
git init
git add Parqueo.Repositorio Datos
git commit -m "Repositorio: tablas de usuarios, roles y permisos"
git add Parqueo.Mvc/Seguridad Parqueo.Mvc/Program.cs Parqueo.Mvc/Parqueo.Mvc.csproj Parqueo.Mvc/appsettings*.json
git commit -m "MVC: autenticación con GitHub y autorización por permisos"
git add .
git commit -m "MVC: caja de ingresos y cobros, mantenimientos y administración de usuarios"
git branch -M main
git remote add origin https://github.com/20-jime/TrabajoEnClase06-Autenticacion.git
git push -u origin main
```
