# Estrategia de ramas y versiones

## Ramas

- `main` contiene las versiones estables. Solo recibe cambios mediante Pull Requests aprobados y con las verificaciones de CI satisfactorias.
- `develop` es la rama de integración. Recibe cambios de trabajo terminados antes de su preparación para una versión estable.
- `feature/*` contiene nuevas funcionalidades y se crea desde `develop`. Se integra de vuelta en `develop` mediante Pull Request.
- `fix/*` contiene correcciones y se crea desde `develop`. Se integra de vuelta en `develop` mediante Pull Request.

## Flujo de trabajo

1. Crear una rama `feature/*` o `fix/*` desde `develop`.
2. Implementar el cambio, agregar o actualizar pruebas y ejecutar la validación local.
3. Abrir un Pull Request hacia `develop` y esperar que CI termine correctamente.
4. Integrar en `develop` mediante un merge commit para conservar el historial.
5. Cuando la integración esté lista para publicarse, abrir un Pull Request de `develop` hacia `main`, revisar CI y hacer merge.
6. Etiquetar en `main` cada versión estable con una etiqueta anotada y publicar sus notas de versión.

## Convención de commits

Usar Conventional Commits con un tipo que describa el cambio:

- `feat`: nueva funcionalidad.
- `fix`: corrección de un defecto.
- `test`: incorporación o ajuste de pruebas.
- `docs`: documentación.
- `chore`: mantenimiento y tareas de configuración.

Formato recomendado: `tipo(ámbito): descripción breve`, por ejemplo `feat(vehiculos): rechazar placas duplicadas`.

## Versionado semántico

Las versiones siguen `MAJOR.MINOR.PATCH`:

- `MAJOR`: cambios incompatibles con versiones anteriores.
- `MINOR`: funcionalidad nueva compatible.
- `PATCH`: correcciones compatibles.

Cada versión publicada debe tener una etiqueta anotada con prefijo `v`, por ejemplo `v1.1.0`.
