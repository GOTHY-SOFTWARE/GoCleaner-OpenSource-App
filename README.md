<div align="center">

# 🧹 GoCleaner

**Liberá espacio en tu PC y en tu celular, en segundos.**

GoCleaner analiza tus discos, te muestra qué ocupa más lugar (de mayor a menor), te dice qué es del sistema y qué podés borrar, y elimina solo los archivos temporales que siempre se pueden borrar.

> **Este software es open source, y será gratis de por vida.**
> Funciona **sin internet**: no tiene servidores, no pide cuenta y no guarda ni envía ningún dato tuyo.

**[⬇️ Descargar para Windows](https://github.com/GOTHY-SOFTWARE/gocleaner-opensource/releases/latest/download/GoCleaner-Setup.exe)** &nbsp;·&nbsp;
**[⬇️ Descargar para Android](https://github.com/GOTHY-SOFTWARE/gocleaner-opensource/releases/latest/download/GoCleaner.apk)**

Hecho por **Gothy Software**

<img src="docs/windows-inicio.png" alt="GoCleaner en Windows" width="820">

</div>

---

## 📥 Cómo instalarlo (para todos)

No hace falta saber nada de programación ni de GitHub. Solo seguí los pasos.

### 💻 En Windows (10 u 11)

1. **Descargá el instalador:** [GoCleaner-Setup.exe](https://github.com/GOTHY-SOFTWARE/gocleaner-opensource/releases/latest/download/GoCleaner-Setup.exe)
2. **Abrí el archivo descargado** (doble clic; suele estar en la carpeta *Descargas*).
3. Si aparece un cartel azul que dice **«Windows protegió su PC»**:
   hacé clic en **«Más información»** y después en **«Ejecutar de todas formas»**.
   *(Aparece porque el programa es nuevo y no tiene un certificado pago de Microsoft. El código es público: cualquiera puede revisarlo acá.)*
4. Cuando Windows pregunte **«¿Quiere permitir que esta aplicación haga cambios?»**, tocá **Sí**.
   *(GoCleaner necesita permiso de administrador para poder limpiar la carpeta de temporales de Windows.)*
5. Tocá **Instalar** y después **Abrir GoCleaner**.

Listo: lo vas a encontrar en el **menú Inicio** y en el **escritorio**.

<img src="docs/windows-instalador.png" alt="Instalador de GoCleaner" width="420">

**¿Cómo se usa?**
1. Elegí los discos que querés analizar (vienen todos marcados).
2. Tocá **Analizar ahora**.
3. Mirá los resultados en **Inicio**, **Carpetas**, **Archivos pesados** y **Por tipo**. Cada cosa tiene una etiqueta de color que te dice si podés borrarla.
4. Para borrar algo a mano: clic derecho › **Enviar a la papelera**. (Lo del sistema está protegido y no se puede borrar desde GoCleaner.)

**¿Cómo lo desinstalo?** Configuración › Aplicaciones › GoCleaner › Desinstalar.

> ¿No querés instalar nada? En la misma página de descarga está **GoCleaner.exe**, la versión portable: se abre directamente con doble clic.

### 📱 En Android (8.0 o superior)

1. **Desde el celular**, descargá: [GoCleaner.apk](https://github.com/GOTHY-SOFTWARE/gocleaner-opensource/releases/latest/download/GoCleaner.apk)
2. Abrí el archivo descargado (desde la notificación o desde la app *Archivos* › *Descargas*).
3. Si el celular dice que **no permite instalar apps de origen desconocido**, tocá **Configuración** y activá **«Permitir de esta fuente»**. Volvé atrás y tocá **Instalar**.
4. Si aparece **Google Play Protect**, tocá **«Más detalles» › «Instalar de todas formas»**.
   *(Pasa con cualquier app que no se descarga desde Play Store.)*
5. Abrí **GoCleaner** y tocá **«Dar acceso»**. Activá **«Permitir acceso para administrar todos los archivos»** y volvé a la app.
   *(Lo necesita para poder ver tus carpetas. Todo se procesa en el celular: nada se sube a internet.)*
6. Tocá **Analizar ahora**.

<p align="center">
  <img src="docs/android-resultados.png" alt="Resultado del análisis en Android" width="250">
  <img src="docs/android-carpetas.png" alt="Carpetas de mayor a menor" width="250">
  <img src="docs/android-archivos.png" alt="Archivos más pesados" width="250">
</p>

---

## 🧽 ¿Qué borra solo y qué no?

GoCleaner **solo borra automáticamente lo que siempre se puede borrar** sin riesgo. Esta limpieza se puede apagar con el interruptor **«Limpieza automática»**. Todo lo demás te lo muestra y vos decidís.

| | Se borra automáticamente al analizar | Te lo muestra para que decidas |
|---|---|---|
| **Windows** | Temporales de Windows y de cada usuario (con más de 24 h), caché de Chrome/Edge/Brave/Opera/Vivaldi/Firefox, caché de sombreadores (DirectX, NVIDIA, AMD), informes de errores, volcados de memoria, descargas viejas de Windows Update. *Opcional:* vaciar la papelera. | Descargas, instaladores viejos, juegos, programas, cachés de desarrollo (`node_modules`, NuGet, Gradle…), `Windows.old`, archivo de hibernación y todo lo personal. |
| **Android** | Miniaturas de la galería (`.thumbnails`, se regeneran solas) y archivos `.tmp` con más de 24 h. | WhatsApp, Telegram, Descargas, APK, fotos y videos, carpetas de apps. |

Lo que está **en uso** o se creó en las **últimas 24 horas** nunca se toca.

**Las etiquetas de color**

| Etiqueta | Qué significa |
|---|---|
| 🔴 **Sistema / Protegido** | Es de Windows o de Android. No se borra. |
| 🟠 **Programa** | Es un programa o juego instalado. Para liberar espacio, desinstalalo. |
| 🟢 **Temporal** | Temporal que GoCleaner ya limpia solo. |
| 🟩 **Borrable** | Caché, volcado o instalador viejo. Se puede borrar. |
| 🟡 **Revisar** | Descargas, logs, chats… Probablemente haya cosas para borrar. |
| 🔵 **Personal** | Tus fotos, documentos y videos. Vos decidís. |
| 🟣 **Datos de apps** | Configuración de programas. Mejor no tocar. |

> **¿Por qué en Android no borra la caché de las otras apps?** Desde Android 11, el sistema no deja que una app borre datos de otras (sin *root*). GoCleaner te lleva directo a *Ajustes › Almacenamiento* para hacerlo desde ahí.

## 🔒 Privacidad

- **No usa internet.** No hay servidor, ni cuentas, ni anuncios, ni estadísticas. El único link a internet es el botón «GitHub», que abre esta página en tu navegador solo si lo tocás.
- **No guarda datos.** El análisis vive en la memoria mientras la app está abierta y se borra al cerrarla.
- **Código abierto.** Cualquiera puede leer exactamente qué hace.

---

## 👩‍💻 Para programadores

### Estructura del repositorio

```
gocleaner-opensource/
├── src/                    # App de Windows (C# 5, .NET Framework 4.8, WPF)
│   ├── Program.cs          #   punto de entrada + modos de diagnóstico (--report, --dryclean, --shot)
│   ├── MainUI.cs           #   lógica de la ventana (carga ui/MainWindow.xaml)
│   ├── Scanner.cs          #   recorrido paralelo del disco (FindFirstFileEx) + top de archivos
│   ├── Classifier.cs       #   decide Sistema / Programa / Borrable / Personal… por ruta
│   ├── Cleaner.cs          #   lista de ubicaciones que siempre se pueden limpiar + borrado seguro
│   └── Native.cs           #   P/Invoke a Win32 (rutas largas \\?\, papelera, etc.)
├── ui/MainWindow.xaml      # Diseño de la ventana (se embebe en el .exe)
├── setup/Setup.cs          # Instalador/desinstalador (WPF, embebe GoCleaner.exe)
├── build/                  # Manifiesto (admin, DPI) e ícono
├── build.ps1               # Compila GoCleaner.exe y GoCleaner-Setup.exe
├── android/                # App de Android (Java 8, sin Gradle ni AndroidX)
│   ├── AndroidManifest.xml
│   ├── res/                #   tema e íconos
│   ├── src/com/gothysoftware/gocleaner/
│   │   ├── MainActivity.java   # interfaz (hecha por código)
│   │   ├── Scanner.java        # recorrido paralelo (ForkJoin)
│   │   ├── Classifier.java     # reglas de clasificación para Android
│   │   ├── Cleaner.java        # limpieza automática
│   │   ├── Model.java          # DirNode, FileEntry, tipos de archivo, formatos
│   │   └── Ui.java             # paleta, íconos vectoriales y barras
│   └── build-apk.ps1       # Compila y firma GoCleaner.apk
└── docs/                   # Capturas para este README
```

Las dos apps comparten la misma idea:

1. **Cleaner** borra lo que está en una lista cerrada de ubicaciones seguras. No sigue enlaces simbólicos ni *junctions* y respeta una antigüedad mínima.
2. **Scanner** recorre todo en paralelo y arma un árbol (`DirNode`) con tamaños acumulados, archivos ≥ 1 MB y un top de los más pesados.
3. **Classifier** toma una ruta y devuelve una categoría y un consejo. **Si querés agregar una regla nueva, este es el lugar.**
4. La interfaz solo muestra el árbol, ordenado de mayor a menor.

### Compilar la versión de Windows

**Solo necesitás Windows 10/11.** No hace falta Visual Studio ni el SDK de .NET: se usa el compilador de C# que ya trae Windows (.NET Framework 4.8). Por eso el código está en **C# 5**: sin `$"..."`, sin `?.`, sin `nameof`.

```powershell
git clone https://github.com/GOTHY-SOFTWARE/gocleaner-opensource.git
cd gocleaner-opensource
powershell -ExecutionPolicy Bypass -File build.ps1 -Test
```

El resultado queda en `dist/`:
- `GoCleaner.exe`: la app (pide permisos de administrador).
- `GoCleaner-Setup.exe`: el instalador.
- `GoCleaner-test.exe` (con `-Test`): la misma app **sin pedir administrador**, ideal para probar.

Modos de diagnóstico, que **no borran nada**:

```powershell
dist\GoCleaner-test.exe --report C:\ informe.txt      # analiza y escribe un informe
dist\GoCleaner-test.exe --dryclean simulacion.txt     # muestra qué limpiaría
dist\GoCleaner-test.exe --shot C:\ captura.png 1      # captura de la pantalla (0=Inicio, 1=Carpetas, 2=Archivos, 3=Tipos, 4=Limpieza)
```

### Compilar la versión de Android

No usa Gradle: se compila con las herramientas del SDK (`aapt2`, `javac`, `d8`, `apksigner`). Necesitás:

- **JDK 17** (por ejemplo [Temurin](https://adoptium.net/)).
- **Android SDK command-line tools** ([descarga](https://developer.android.com/studio#command-line-tools-only)) con estos paquetes:

```powershell
sdkmanager "platforms;android-34" "build-tools;34.0.0"
```

Después:

```powershell
powershell -ExecutionPolicy Bypass -File android\build-apk.ps1 -Sdk "C:\ruta\al\android-sdk" -Jdk "C:\ruta\al\jdk-17"
```

(Si definiste `ANDROID_HOME` y `JAVA_HOME`, no hace falta pasar `-Sdk` ni `-Jdk`.) El APK queda en `dist/GoCleaner.apk`.

**Probarlo en un emulador** (sin celular):

```powershell
sdkmanager "emulator" "platform-tools" "system-images;android-34;default;x86_64"
avdmanager create avd -n gocleaner -k "system-images;android-34;default;x86_64" -d pixel_6
emulator -avd gocleaner                      # en otra terminal
adb install -r dist\GoCleaner.apk
adb shell appops set --uid com.gothysoftware.gocleaner MANAGE_EXTERNAL_STORAGE allow   # da el permiso sin tocar la pantalla
adb shell am start -n com.gothysoftware.gocleaner/.MainActivity
adb logcat -s AndroidRuntime:E               # muestra errores si la app se cierra
```

**Firma:** la primera vez, el script crea una clave propia en `android/signing/`. Esa carpeta **nunca se sube** al repo. Los APK oficiales de Releases están firmados con la clave de Gothy Software. Un APK que compiles vos va a tener otra firma, y Android no deja instalarlo encima del oficial: desinstalá uno antes de instalar el otro.

### Reglas del proyecto

- **Nada de red.** No agregues telemetría, anuncios, cuentas ni llamadas a servidores. Es una promesa del proyecto.
- **Seguridad ante todo.** La limpieza automática solo puede tocar ubicaciones que *siempre* se pueden borrar. Si tenés dudas, la regla va en `Classifier` como «Revisar», no en `Cleaner`.
- **Sin dependencias externas.** Las dos apps se compilan solo con lo que trae Windows y el SDK de Android.
- **Textos en español** (rioplatense, de «vos»).
- Mantené **C# 5** en Windows y **Java 8** en Android.

### Cómo contribuir

1. Hacé un **fork** del repositorio (botón *Fork*, arriba a la derecha).
2. Creá una rama para tu cambio: `git checkout -b mejora-clasificacion-steam`.
3. Compilá y probá con `GoCleaner-test.exe` y los modos `--report` / `--dryclean`. En Android, probalo en un celular o emulador.
4. Hacé commit con un mensaje claro y subí la rama a tu fork.
5. Abrí un **Pull Request** contra `main` contando qué cambia, por qué y cómo lo probaste. Si cambia la interfaz, sumá capturas.

¿Encontraste un bug o tenés una idea? Abrí un **[Issue](https://github.com/GOTHY-SOFTWARE/gocleaner-opensource/issues)**.

### Publicar una versión (mantenedores)

1. Subí el número de versión en `src/Program.cs`, `setup/Setup.cs` (`Version`) y `android/AndroidManifest.xml` (`versionCode` + `versionName`).
2. Compilá: `build.ps1` y `android\build-apk.ps1` (con la clave oficial en `android/signing/`).
3. Creá el Release con los tres archivos (los links de descarga de este README siempre apuntan al último):

```powershell
gh release create v1.x.x dist\GoCleaner-Setup.exe dist\GoCleaner.apk dist\GoCleaner.exe --title "GoCleaner 1.x.x" --notes "Novedades…"
```

## 📄 Licencia

[MIT](LICENSE) © 2026 Gothy Software. Podés usarlo, copiarlo, modificarlo y distribuirlo libremente.
