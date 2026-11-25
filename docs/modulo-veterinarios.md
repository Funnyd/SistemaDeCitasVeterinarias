# Módulo de veterinarios

## Alcance

| Código | Implementación | Ruta |
| --- | --- | --- |
| MV-01 | Listar y consultar veterinarios: nombre, especialidad, estado y cantidad de citas. Búsqueda por nombre o especialidad y detalle con sus citas. | `/Veterinarios`, `/Veterinarios/Detalle/{id}` |
| MV-02 | Registrar veterinarios con nombre, especialidad y estado activo/inactivo. | `/Veterinarios/Crear` |

MV-03 (eliminar) y MV-04 (modificar) quedan para su responsable y se agregan sobre este mismo controlador.

## Cambios

- `VeterinariosController` con las acciones `Index`, `Detalle` y `Crear`.
- `RegistrarVeterinarioViewModel` para el formulario de registro.
- Vistas `Index`, `Detalle` y `Crear` en `Views/Veterinarios`.
- Opción **Veterinarios** en el menú principal.

## Validaciones

- Nombre y especialidad son obligatorios y admiten hasta 20 caracteres, igual que la tabla `VETERINARIOS` del script SQL.
- No se aceptan textos que solo tengan espacios.
- No se permite registrar dos veterinarios con el mismo nombre.
- El formulario usa token antifalsificación y muestra un mensaje si falla el guardado.
- Un veterinario nuevo queda activo por defecto; solo los activos aparecen al agendar citas.

## Pruebas

| Caso | Pasos | Resultado esperado |
| --- | --- | --- |
| MV-02 registro válido | Registrar nombre y especialidad. | Mensaje de éxito y aparece en el listado. |
| MV-02 campos vacíos | Guardar sin nombre o sin especialidad. | Se muestran los errores y no se guarda. |
| MV-02 nombre repetido | Registrar un nombre que ya existe. | Error de nombre repetido. |
| MV-02 texto largo | Escribir más de 20 caracteres. | Error de longitud. |
| MV-01 listado vacío | Abrir Veterinarios sin registros. | Mensaje de que no hay veterinarios. |
| MV-01 búsqueda | Buscar por parte del nombre o especialidad. | Solo aparecen los que coinciden. |
| MV-01 detalle | Abrir Ver detalle de un veterinario. | Datos del veterinario y sus citas. |
| MV-01 inexistente | Abrir `/Veterinarios/Detalle/9999`. | HTTP 404. |
