# dotnet_photo_migrate

Aplicación web (ASP.NET Core MVC, .NET 10) para que el personal académico busque las fotos de los
alumnos por cédula, las recorte y las guarde. El nombre de cada archivo JPG es la cédula.

Al guardar:

1. Se actualiza `Alumnos.Foto` con `SP_Update_newFotos` (JPEG de hasta 100 KB).
2. El recorte, en su resolución original, se guarda en la carpeta de procesadas como `cédula.jpg`
   (reemplaza el anterior si existe) y la foto se quita de las pendientes.

Al editar, **Mejorar imagen** permite ajustar luz, contraste, color y nitidez, o usar **Automática**. Se ve
en la vista previa y se aplica al guardar, en el archivo y en la base.

En la pestaña **Procesadas** se ven las fotos ya guardadas y se pueden volver a recortar: al guardar se
reemplazan el archivo, en la misma carpeta, y la foto de la base.

También se puede tomar la foto con una cámara USB: la captura se guarda en pendientes como
`cédula.jpg` y se abre el recorte, que es el paso que actualiza la base. Los navegadores solo
permiten usar la cámara en `localhost` o por **HTTPS**.

Si la cédula no existe o la base falla, la foto sigue pendiente y sin cambios.

## Configuración

| Clave | Uso |
|---|---|
| `Fotos:CarpetaPendientes` | Fotos por procesar (`Z:\NuevasFotos`). Requiere permiso de escritura. |
| `Fotos:CarpetaProcesadas` | Destino de las fotos guardadas (`Z:\`). Requiere permiso de escritura. |
| `Fotos:PorPagina` | Fotos por página en el listado. |
| `ConnectionStrings:DefaultConnection` | SQL Server. Necesita `EXECUTE` sobre el SP y `SELECT` sobre `dbo.Alumnos`. |

`appsettings.json` trae las rutas de Windows activas y las de Linux y macOS comentadas: para cambiar
de sistema, comentar un par y descomentar el otro. Las carpetas se crean al iniciar si no existen y
hay permiso para hacerlo.

Cualquier clave se puede pasar por variable de entorno, por ejemplo `Fotos__CarpetaPendientes`.
Si se instala en IIS o como servicio, usar la ruta de red (`\\servidor\recurso`) en lugar de `Z:`:
las unidades mapeadas solo existen en la sesión del usuario.

## Ejecutar

    dotnet run

Abre http://localhost:5080.

### Base local de prueba

`Db/CrearBaseLocal.sql` crea la base `FotosLocal` con la tabla `Alumnos`, el SP y unas cédulas de prueba:

    sqlcmd -S localhost -E -C -i Db\CrearBaseLocal.sql

Luego, en `appsettings.Development.json` (es el que manda con `dotnet run`):

    "DefaultConnection": "Server=localhost;Database=FotosLocal;Trusted_Connection=True;TrustServerCertificate=True"

Con SQL Server Express, usar `localhost\SQLEXPRESS` (en el JSON, `localhost\\SQLEXPRESS`).

## Ingreso

`Dominio:Habilitado` en `appsettings.json` decide cómo se entra.

**`true`: dominio.** Completar en la sección `Dominio` el nombre DNS del dominio. Puede entrar cualquier
usuario del dominio con su contraseña. Con `Ldaps: false` la aplicación debe correr en Windows; con `Ldaps: true` el equipo debe
confiar en el certificado del controlador y `Servidor` debe coincidir con el nombre del certificado.

**`false`: usuario genérico.** Se entra con `UsuarioGenerico` (`admin` / `admin`), pensado para probar sin
dominio. Con `SoloEsteEquipo: true` no se puede usar desde otras computadoras; antes de ponerlo en
`false`, cambiar la clave.

En la red, publicar siempre con **HTTPS**: protege las contraseñas y es necesario para la cámara.
