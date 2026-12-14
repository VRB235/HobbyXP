## HobbyXP

Gamificación de hobbies personales (running, gimnasio, **dieta**, entretenimiento, libros/cursos) con **XP, niveles, medallas y premios**.

**Versión actual: 1.9.1** — release [`v1.9.1`](https://github.com/VRB235/HobbyXP/releases/tag/v1.9.1).

| Cliente | Estado | Notas |
|---------|--------|--------|
| **Web (Blazor)** | Cliente portable objetivo (PC + Android) | `src/HobbyXP.Web` + VPS Docker/Postgres — ver [`docs/DEPLOY-VPS.md`](docs/DEPLOY-VPS.md) |
| **Escritorio WPF** | Legacy / paridad completa | Sigue funcional; se depreca tras paridad web |

- **Núcleo compartido**: `HobbyXP.Core` (Models, Data, Services, Helpers sin UI).
- **Web**: Blazor Server (.NET 8), auth cookie (1 usuario), Postgres en VPS (SQLite en dev local).
- **WPF**: Windows 10/11, MVVM + Hosting, SQLite local, tema RPG + LiveCharts2.

Para detalle profundo (entidades, servicios, migraciones, decisiones de diseño) consulte `docs/ESTADO-PROYECTO.md`.  
El `README.md` se mantiene como **vista ejecutiva y técnica resumida** del estado actual.

---

## Arquitectura técnica (resumen)

- **Proyectos**:
  - `HobbyXP.Core` — dominio, EF Core, servicios (SQLite o Postgres según host).
  - `HobbyXP.Web` — UI Blazor responsive (MVP: dashboard, running, gym, dieta, perfil/XP).
  - `HobbyXP` — UI WPF (paridad completa; presentación: diálogos/archivos).
  - `HobbyXP.Tools.SqliteToPostgres` — import one-shot de datos locales al VPS.
- **Capas WPF** (mientras exista):
  - Views/ViewModels + `AddHobbyXpSqlite()` + `AddHobbyXpServices()` + `AddHobbyXpPresentationServices()`.
  - Navegación lazy (`NavigationService`), mensajería de level-up/perfil.
- **Web**:
  - Layout responsive (sidebar → menú hamburguesa).
  - Cookie auth (`HobbyXp:Auth` / env en Docker).
  - Postgres vía `AddHobbyXpPostgres` + `EnsureCreated` (migraciones SQLite siguen para WPF).

---

## Funcionalidades principales

- **Perfil de jugador**:
  - Nivel, XP total y progreso visual con control `XpProgressBar`.
  - Nombre de aventurero editable.
  - Avatar configurable a partir de imagen local.
- **Gamificación**:
  - Registro de actividades por dominio (running, gym, **dieta**, puzzles, media/series, videojuegos, libros, cursos).
  - **Pools de XP por hobby** + nivel global meta (`HobbyLevelUp`); títulos alegóricos por nivel (`HobbyLevelTitles`).
  - **Saldo canjeable** (`SpendableXp`) independiente del XP de progresión; tienda de premios **por módulo** (Running, Gimnasio, …), inventario, equipar reliquia y costo **base × nivel**.
  - Premios enriquecidos: imagen local, precio estimado, enlace y texto de motivación; banner de módulo muestra el **premio más cercano** por XP faltante.
  - **Medallas por hobby (XP)**: usted las crea en Logros → Editor (hobby + umbral de XP de progresión); la app sugiere nombres (lista + texto editable). Cada medalla es única por hobby/umbral. Se otorgan al alcanzar el XP del módulo; dan saldo y título de honor. Vitrina, hub, overlay y badge se mantienen.
  - **Sin castigos de disciplina** en ningún módulo (Running, Gimnasio, Dieta, entretenimiento ni crecimiento): no se baja nivel ni se revoca XP por incumplir cuotas. El código de cuotas queda inactivo (`TrackedSources` vacío).
  - Running: al elegir el **tipo de sesión** (Regenerativa, Umbral, Tirada larga) se consultan y precargan distancia, tiempo, ritmo estimado y, en umbral, las **series** del último registro coincidente; resumen de series en historial; **carreras oficiales** en grilla con imagen persistente y ventana de detalle/edición.
  - Gimnasio: ejercicios con **grupo muscular** opcional (ComboBox: Sin grupo primero, resto A–Z); catálogo agrupado, filtro al armar el entrenamiento, **buscador por texto** (nombre o músculo) en la barra, ComboBox de ejercicio **no editable** (clic para elegir; con el listado abierto se puede saltar al nombre), **preservar ejercicios al filtrar**, carga de referencia del último entreno (series/reps/peso editables antes de guardar) y asignación a ejercicios legacy.
  - **Dieta**: adherencia por 4 comidas (En plan / Fuera de plan); día bueno ≥ 3/4.
  - Entretenimiento, crecimiento y **carreras oficiales**: **portadas** (libros, cursos, series, media, videojuegos, carreras) con miniatura en altas/detalle (**imagen completa**; Cambiar/Quitar debajo, sin tapar), almacén local y ventanas de detalle. Historial en cards con **imagen a pantalla completa**, pie semitransparente y meta al **hover**.
  - Otorgamiento y deducción de XP mediante `XpService` y registro de transacciones/hitos.
  - Motor de medallas `AchievementEngineService` basado en reglas (`AchievementActionType`).
  - Sistema de recompensas (`Reward`) canjeables por XP (inventario y reliquia equipable); **tienda en grid** con cards, modal de detalle/canje y marcas de XP faltante por módulo.
  - **Sugerencias**: registro local de mejoras y errores (con imágenes, fecha y estado resuelta/pendiente); **badge visual** verde/naranja en la tabla; filtros por texto, tipo, estado y rango de fechas. Detalle modal con texto completo y copia al portapapeles. Clic en miniatura para ampliar. Sin XP.
- **Interfaz**:
  - Sidebar con perfil, navegación lateral y estado de XP/nivel; **colapsable** a un rail (~80 px) con marca vertical, avatar, nivel y navegación por iconos (tooltips).
  - Barra superior: último mensaje de logro + botón **Historial XP** (ventana con cantidad, motivo, tipo, módulo y fecha; filtros por módulo, solo ganancias y búsqueda).
  - Dashboard con gráficos de XP y **hub de logros/premios** (sin bloque de “últimos hitos”).
  - Overlay de celebración al subir de nivel (`LevelUpOverlay`) y al desbloquear medalla (`MedalUnlockOverlay`).
  - Vitrina de medallas por hobby, con secciones colapsables.
  - Tablas de historial (running, gimnasio, **dieta**, media, libros, cursos, logros, **sugerencias**) con **ordenación por columna** (clic en cabecera Asc/Desc; helper `GridViewSortHelper`).
  - Historiales de actividad física con **altura mínima** para ~10 filas visibles y scroll de página si no caben formularios + tablas.
  - Fechas atrasables al registrar (running, gym, dieta, lecturas, etc.).
  - **Calendarios de actividad**: en DatePickers de alta/progreso, días con actividad en **verde** y sin actividad en **gris** (running/gym = entrenamiento; dieta = registro; puzzles/media = obra; series = visionado; videojuegos = avance; libros = lectura; cursos = sesión).
  - En Debug, título de ventana `HobbyXP [DEV]` para distinguir el entorno de desarrollo.
  - Configuración: **Restablecer progreso** (borra historial/XP/niveles; conserva catálogo de ejercicios y personalización del perfil).

Para un listado completo de entidades, servicios y controles reutilizables, ver secciones 5–8 de `docs/ESTADO-PROYECTO.md`.

---

## Flujos del aplicativo (alto nivel)

- **Registrar actividad y ganar XP**:
  1. Navegar a la sección (p. ej. Físico → Running, Entretenimiento, Crecimiento, etc.).
  2. Crear/editar la actividad correspondiente (sesión de running, workout, libro leído, curso completado, etc.).
  3. El servicio de dominio invoca `XpService`, que acredita el **pool del hobby** (barra del módulo) y puede generar `Milestone` y medallas.
  4. Se notifica al usuario mediante barra de mensajes y se actualiza dashboard/XP.
- **Subir de nivel (hobby → global)**:
  1. Al cruzar el umbral geométrico del hobby (`BaseXpPerLevel × (2^(N−1) − 1)`), el hobby sube de nivel.
  2. El global recibe un bonus meta (`BaseXpPerLevel` por cada nivel de hobby ganado). Si el global también sube, `XpService` emite level-up.
  3. `MainViewModel` muestra `LevelUpOverlay` para el nivel **global**; el avance de hobby aparece en la barra de logros.
  4. Al cerrar el overlay, se refresca sidebar y dashboard.
- **Personalizar perfil**:
  1. Cambiar avatar desde el sidebar usando un cuadro de diálogo de archivo.
  2. Editar nombre de aventurero y guardar cambios.
  3. Las modificaciones se persisten en SQLite y se reflejan en la UI tras recarga.

Estos flujos están descritos con mayor detalle y con pasos para pruebas manuales en la sección 12 de `docs/ESTADO-PROYECTO.md`.

---

## Requisitos de entorno

- **Sistema operativo**: Windows 10/11.
- **SDK**: [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (mínimo **8.0.404**; el repo fija la banda 8.0 vía `global.json`).
  - Puede coexistir con SDK 9/10 instalados; `dotnet` en la raíz del repo usará 8.0.x.
  - Verificar: `dotnet --version` desde la raíz (debe mostrar `8.0.x`).

Base de datos SQLite (ambientes separados):

| Entorno | Carpeta de datos |
|---------|------------------|
| **Producción** (exe publicado / Release) | `%LocalAppData%\HobbyXP\` |
| **Desarrollo** (`dotnet run` / Debug) | `%LocalAppData%\HobbyXP-Dev\` |

Override opcional: variable de entorno `HOBBYXP_DATA_DIR` (nombre bajo LocalAppData o ruta absoluta).

`dotnet run` / F5 **no escribe** sobre la BD del ejecutable de producción. Para sembrar Dev con una copia de Prod (sin modificar Prod):

```powershell
Copy-Item "$env:LOCALAPPDATA\HobbyXP\*" "$env:LOCALAPPDATA\HobbyXP-Dev\" -Recurse -Force
```

---

## Mejoras recientes

### Mejoras incluidas en 1.9.1

| Área | Qué cambió |
|------|------------|
| **Disciplina** | Castigos y cuotas desactivados en **todos** los módulos (`WeeklyQuotaRules` / `DailyQuotaRules` sin fuentes). Sin inmunidad de medalla ni panel de pausa en Configuración. |
| **Distribución** | Script `package-installer.ps1`, Inno con versión inyectada, `Unblock-File` en publish portable; guía SmartScreen en `docs/DISTRIBUCION.md`. |
| **Versión** | 1.9.0 → **1.9.1** (csproj, Inno Setup, manifiesto MSIX). |

### Mejoras incluidas en 1.9.0

| Área | Qué cambió |
|------|------------|
| **Medallas** | Catálogo fijo por actividad reemplazado: el usuario crea medallas por hobby + umbral de XP; nombres sugeridos (elegibles/editables); vitrina y motor alineados. Migración `UserCreatedHobbyXpMedals` limpia medallas antiguas (hay que recrearlas en el editor). |
| **Web portable** | Cliente Blazor (`HobbyXP.Web`): login, dashboard, running, gym, dieta, perfil/XP; placeholders de entretenimiento/premios. |
| **Core** | Extracción `HobbyXP.Core` (Models/Data/Services/Helpers) desacoplado de WPF; WPF solo UI + diálogos. |
| **Infra VPS** | `deploy/` Docker Compose (web + Postgres + Caddy HTTPS + backup diario). Guía [`docs/DEPLOY-VPS.md`](docs/DEPLOY-VPS.md). |
| **Migración datos** | Herramienta `SqliteToPostgres` para importar `%LocalAppData%\HobbyXP\hobbyxp.db` al servidor. |
| **Versión** | 1.8.5 → **1.9.0** (csproj, Inno Setup, manifiesto MSIX). |

## Mejoras incluidas en 1.8.5

| Área | Qué cambió |
|------|------------|
| **Interfaz** | Sidebar colapsable (chevron circular): expandido 280 px o rail 80 px con marca vertical «HOBBY XP», avatar, nivel compacto y navegación por iconos (tooltips). |
| **XP** | Botón **Historial XP** en la barra superior: modal con libro mayor (`XpTransactions`) — cantidad, motivo, tipo de acción, módulo y fecha/hora; filtros por módulo, «Solo ganancias» y búsqueda. |
| **Running** | En nueva sesión, el ComboBox de carrera oficial solo lista carreras **pendientes** (excluye completadas). |
| **Running (portadas)** | Historial de carreras con `HistoryCoverCard` (full-bleed + meta al hover); alta y detalle con portada alta y Cambiar/Quitar debajo. |
| **Calendarios** | DatePickers de alta/progreso con resaltado verde/gris por módulo: Running/Gym (entrenamiento), Dieta (registro), Rompecabezas/Media (obra), Series (visionado), Videojuegos (avance), Libros (lectura), Cursos (sesión). |
| **Entretenimiento** | Formularios de alta con columnas flexibles más anchas; XP del ítem en el hover de las cards de historial. |
| **Barras / sliders** | `ItemProgressBar` y `XpProgressBar` con track, sheen y glow; Slider global con track degradado y thumb con brillo. |
| **Versión** | 1.8.4 → **1.8.5** (csproj, Inno Setup, manifiesto MSIX). |

## Mejoras incluidas en 1.8.4

| Área | Qué cambió |
|------|------------|
| **Disciplina** | Sin cuotas ni castigos en rompecabezas, series/películas, videojuegos, libros y cursos. (Completado en 1.9.1 para Running/Gym/Dieta.) |
| **XP** | Rebalance: Gym 10/sesión + 5/ejercicio con PR; Dieta 2/comida + 2 día perfecto; Puzzle 100; Serie 100 repartidos en capítulos; Película 20. Migración `RebalanceActivityXpRules`. |
| **Versión** | 1.8.3 → **1.8.4** (csproj, Inno Setup, manifiesto MSIX). |

## Mejoras incluidas en 1.8.3

| Área | Qué cambió |
|------|------------|
| **Gimnasio** | Hotfix: el ComboBox de ejercicio al armar el entrenamiento vuelve a ser **no editable** (clic para elegir). El buscador de la barra sigue filtrando por nombre/músculo. Se mantiene la precarga editable de la última marca. |
| **Versión** | 1.8.2 → **1.8.3** (csproj, Inno Setup, manifiesto MSIX). |

## Mejoras incluidas en 1.8.2

| Área | Qué cambió |
|------|------------|
| **Running** | Al seleccionar el tipo de sesión se consulta el último registro de ese tipo y se precargan distancia, tiempo, ritmo estimado y series de umbral (editable; no se guarda hasta pulsar Guardar). |
| **Gimnasio** | Buscador por texto y autocompletado en el ComboBox de ejercicios; al elegir uno se precargan series/reps/peso del último registro (editables antes de guardar). |
| **Portadas (en progreso)** | Miniatura de libro/serie/curso/juego sin tapar: Cambiar/Quitar pasan debajo de la imagen. |
| **Versión** | 1.8.1 → **1.8.2** (csproj, Inno Setup, manifiesto MSIX). |

## Mejoras incluidas en 1.8.1

| Área | Qué cambió |
|------|------------|
| **Gimnasio** | Seleccionable de músculos en orden alfabético (es), con **Sin grupo** primero; mismo criterio en filtros y agrupación del catálogo. |
| **Historial (portadas)** | `HistoryCoverCard` más alta, imagen full-bleed, pie en degradado semitransparente; subtítulo/fecha en hover con contraste alto. |
| **Tienda** | Cards de premios con el mismo tratamiento visual (imagen full-bleed, meta al hover). |
| **Versión** | 1.8.0 → **1.8.1** (csproj, Inno Setup, manifiesto MSIX). |

## Mejoras incluidas en 1.8.0

| Área | Qué cambió |
|------|------------|
| **Tienda** | Grid de cards con imagen; modal para editar, canjear o equipar; marcas de «listo para canjear» / XP faltante por módulo. |
| **Sugerencias** | Badge visual de estado (verde resuelta, naranja pendiente). |
| **Disciplina** | Pausa por módulo en Configuración; indicador en dashboard y banner del hobby. |
| **Versión** | 1.7.0 → **1.8.0** (csproj, Inno Setup, manifiesto MSIX). |

## Mejoras incluidas en 1.7.0

| Área | Qué cambió |
|------|------------|
| **Sugerencias** | Ventana de detalle con título, descripción completa, metadatos e imágenes; copia de la descripción al portapapeles. |
| **Disciplina** | Semanal ya cumplida y exceso de páginas del libro cubren la cuota diaria (`DailyQuotaRules` / `WeeklyQuotaService`). |
| **Premios** | Imagen, precio, enlace y motivación; edición completa; almacén local de fotos; premio más cercano por módulo en banner/dashboard. Migración `AddRewardPurchaseDetails`. |
| **Dashboard** | Eliminada la sección de últimos hitos. |
| **Running** | Series por sesión umbral (cantidad, distancia m/km, tiempo) con resumen en historial. Migración `AddRunningSessionSeries`. |
| **Carreras oficiales** | Grilla con imagen persistente y ventana de detalle/edición. Migración `AddOfficialRaceImagePath`. |
| **Portadas** | Imagen en libros, cursos, series, media y videojuegos; miniaturas en filas de progreso; ventanas de detalle. Migración `AddHobbyCoverImagePaths`. |
| **Versión** | 1.6.0 → **1.7.0** (csproj, Inno Setup, manifiesto MSIX). |

---

## Cómo ejecutar en desarrollo

**Web (recomendado para portable):**

```powershell
cd src\HobbyXP.Web
$env:HOBBYXP_DATA_DIR = "$env:LOCALAPPDATA\HobbyXP-Web-Dev"
dotnet run
```

Login por defecto en Development: `admin` / `dev` (`appsettings.Development.json`).

**Escritorio WPF:**

```powershell
cd src\HobbyXP
dotnet run
```

**VPS:** ver [`docs/DEPLOY-VPS.md`](docs/DEPLOY-VPS.md). Empaquetado WPF: `docs/DISTRIBUCION.md`.

---

## Distribución

Para generar un ZIP portable autocontenido:

```powershell
.\scripts\package-portable.ps1
```

Salida: `artifacts\HobbyXP-win-x64-Release.zip`. Release GitHub: [`v1.9.1`](https://github.com/VRB235/HobbyXP/releases/tag/v1.9.1).

Instalador (recomendado si SmartScreen bloquea el `HobbyXP.exe` suelto del publish):

```powershell
.\scripts\package-installer.ps1
```

Salida: `artifacts\installer\HobbyXP-Setup-1.9.1.exe`. Requiere Inno Setup 6. Detalle de MSIX, firma y antivirus: [`docs/DISTRIBUCION.md`](docs/DISTRIBUCION.md).

### Despliegue a producción (obligatorio)

1. Publicar Release (`package-portable.ps1`).
2. Commit en la rama de trabajo (`develop`).
3. Actualizar este README con **todo** lo que esa rama tiene y `main` aún no.
4. Merge a `main` y push de ambas ramas.
5. Tag anotado `vX.Y.Z` y GitHub Release con el ZIP.

---

## Mantenimiento de la documentación

- **`README.md`**: debe permanecer **actualizado** con:
  - Resumen de arquitectura.
  - Lista de funcionalidades disponibles.
  - Flujos funcionales principales para entender el producto.
  - Requisitos y forma de ejecución.
  - **Tabla «Mejoras en develop respecto a main»**: cada mejora de UX, ambientes, tablas o comportamiento visible al usuario que aún no esté en `main`.
- En cada **despliegue a producción**: esa tabla debe cubrir el delta completo de la rama a fusionar, merge a `main`, y el flujo de la sección Distribución.
- **`docs/ESTADO-PROYECTO.md`**: fuente de verdad detallada (modelo de dominio, servicios, migraciones, decisiones de diseño, checklist de pruebas, pendientes).

Al introducir nuevas pantallas, servicios, flujos o cambios de arquitectura **o UX**, actualizar **ambos** archivos:
- Añadir/ajustar el resumen (y la fila en «Mejoras recientes») en este `README.md`.
- Registrar el detalle técnico y de pruebas en `docs/ESTADO-PROYECTO.md`.
