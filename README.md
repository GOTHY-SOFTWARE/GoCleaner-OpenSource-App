<div align="center">

<img src="docs/icono.png" alt="GoCleaner" width="96">

# GoCleaner

**Hacé lugar en tu PC y en tu celular, paso a paso.**

GoCleaner te guía con instrucciones simples, una por una: borra solo lo que siempre se puede borrar, encuentra restos de programas que ya desinstalaste y te muestra lo que más ocupa para que decidas vos.

> **Este software es open source, y será gratis de por vida.**
> Funciona **sin internet**: no tiene servidores, no pide cuenta y no envía ningún dato tuyo.

**[⬇️ Descargar para Windows](https://github.com/GOTHY-SOFTWARE/gocleaner-opensource/releases/latest/download/GoCleaner-Setup.exe)** &nbsp;·&nbsp;
**[⬇️ Descargar para Android](https://github.com/GOTHY-SOFTWARE/gocleaner-opensource/releases/latest/download/GoCleaner.apk)**

Hecho por **Gothy Software**

<img src="docs/windows-paso.png" alt="GoCleaner en Windows" width="820">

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
   *(GoCleaner necesita permiso de administrador para limpiar los temporales de Windows y los restos de programas.)*
5. Tocá **Instalar** y después **Abrir GoCleaner**.

Listo: lo vas a encontrar en el **menú Inicio** y en el **escritorio**.

> ¿No querés instalar nada? En la página de descargas también está **GoCleaner.exe**, la versión portable: se abre con doble clic.

**¿Cómo lo desinstalo?** Configuración › Aplicaciones › GoCleaner › Desinstalar.

### 📱 En Android (8.0 o superior)

1. **Desde el celular**, descargá: [GoCleaner.apk](https://github.com/GOTHY-SOFTWARE/gocleaner-opensource/releases/latest/download/GoCleaner.apk)
2. Abrí el archivo descargado (desde la notificación o desde la app *Archivos* › *Descargas*).
3. Si el celular dice que **no permite instalar apps de origen desconocido**, tocá **Configuración** y activá **«Permitir de esta fuente»**. Volvé atrás y tocá **Instalar**.
4. Si aparece **Google Play Protect**, tocá **«Más detalles» › «Instalar de todas formas»**.
   *(Pasa con cualquier app que no se descarga desde Play Store.)*
5. Abrí **GoCleaner** y tocá **«Dar acceso»**. Activá **«Permitir acceso para administrar todos los archivos»** y volvé a la app.
   *(Lo necesita para ver tus carpetas. Todo se procesa en el celular: nada se sube a internet.)*

<p align="center">
  <img src="docs/android-inicio.png" alt="Inicio en Android" width="220">
  <img src="docs/android-restos.png" alt="Restos de apps desinstaladas" width="220">
  <img src="docs/android-revisar.png" alt="Revisar antes de borrar (modo día)" width="220">
  <img src="docs/android-final.png" alt="Final" width="220">
</p>

---

## 🧭 Cómo se usa

GoCleaner no es un panel lleno de números: es una **visita guiada**. Abrís la app, tocás **Empezar** y vas pasando de un paso al otro con un botón grande.

| Paso | Qué hace | Qué tenés que hacer |
|---|---|---|
| **1. Limpieza automática** | Borra sola lo que **siempre** se puede borrar (temporales, cachés de navegadores, informes de errores…). | Nada. Mirás cuánto se liberó y seguís. |
| **2. Restos de programas** | Encuentra lo que dejaron programas que **ya desinstalaste**: carpetas, claves del registro, accesos directos rotos y programas «fantasma». | Ya viene marcado. Tocás **Borrar** y listo. |
| **3. Basura** | Cachés de apps, instaladores viejos, volcados de errores. | Ya viene marcado. Tocás **Borrar**. |
| **4. Revisar** | Descargas, carpetas temporales de programas, logs, `node_modules`, WhatsApp, Telegram… | Marcás solo lo que ya no necesites. |
| **5. Lo más grande** | Tus archivos más pesados. | Nada viene marcado: elegís vos. |
| **6. Ajustes de Windows** | Vaciar la papelera, apagar la hibernación, achicar actualizaciones viejas. | Un botón por cosa, solo si te sirve. |

- **Borrado masivo:** cada grupo se borra entero con un botón. En Windows también podés hacer **clic derecho › «Borrar todo este grupo»**.
- **Excluir algo:** abrí el grupo (flechita), desmarcá lo que quieras conservar, o hacé **clic derecho** (mantené apretado en Android) **› «Excluir siempre»** para que no vuelva a aparecer. Las exclusiones se ven y se quitan desde **Configuración**.
- **Sin preguntar:** en la pantalla de inicio (y en **Configuración**) podés elegir que los temporales y los restos de programas se borren solos al analizar.
- **Día y noche:** en **Configuración › Apariencia** elegís *Día*, *Noche* o *Como Windows/el celular*.

### ¿Qué borra solo y qué no?

| | Se borra solo (si lo dejás activado) | Te lo muestra para que decidas |
|---|---|---|
| **Windows** | Temporales de Windows y de tu usuario (con más de 24 h), caché de Chrome/Edge/Brave/Opera/Vivaldi/Firefox, caché de sombreadores (DirectX, NVIDIA, AMD), informes de errores, volcados de memoria, descargas viejas de Windows Update. *Opcional:* restos de programas desinstalados y vaciar la papelera. | Restos de programas (si no activaste el modo automático), cachés de apps, descargas, `node_modules` de tus proyectos, logs, ISOs y tus archivos grandes. |
| **Android** | Miniaturas de la galería (se regeneran solas) y archivos `.tmp` viejos. *Opcional:* restos de apps desinstaladas (las carpetas con fotos o videos **nunca** se borran solas). | APKs, papelera de la galería, cachés sueltas, estados de WhatsApp vistos, WhatsApp, Telegram, Descargas y tus archivos grandes. |

Lo que está **en uso** o se creó en las **últimas 24 horas** nunca se toca.

**¿Cómo sabe que un programa ya no está?** Una carpeta solo se marca como «resto» si:
- su nombre no coincide con ningún programa instalado, servicio, tarea de inicio ni programa abierto;
- **no tiene ningún ejecutable** adentro (si lo tiene, podría ser un programa portable);
- **hace meses que no se usa**;
- y no es una carpeta conocida de Windows, de drivers ni de herramientas de programación.

Antes de borrar algo del **registro**, GoCleaner guarda una copia (`.reg`) en `%APPDATA%\Gothy Software\GoCleaner\respaldos-del-registro`. Para restaurarla, hacé doble clic en el archivo.

> **¿Por qué en Android no borra la caché de las otras apps?** Desde Android 11, el sistema no deja que una app borre datos de otras (sin *root*). En el último paso, GoCleaner te lleva directo a Ajustes para hacerlo desde ahí.

## 🔒 Privacidad

- **No usa internet.** No hay servidor, ni cuentas, ni anuncios, ni estadísticas. El único enlace es el botón «Open source», que **te pregunta antes** de abrir esta página en tu navegador.
- **No envía ni recolecta datos.** Solo guarda en tu propio equipo tus preferencias (tema, opciones automáticas y exclusiones).
- **Código abierto.** Cualquiera puede leer exactamente qué hace.

---

## 👩‍💻 Para programadores

### Estructura del repositorio

```
gocleaner-opensource/
├── src/                    # App de Windows (C# 5, .NET Framework 4.8, WPF)
│   ├── Program.cs          #   punto de entrada + modos de diagnóstico (--plan, --dryclean, --flowtest, --shot)
│   ├── MainUI.cs           #   el asistente paso a paso (carga ui/MainWindow.xaml)
│   ├── Scanner.cs          #   recorrido paralelo del disco (FindFirstFileEx) + top de archivos
│   ├── Classifier.cs       #   qué es cada ruta (Sistema, Programa, Borrable…) y en qué grupo va
│   ├── Plan.cs             #   arma los grupos de cada paso (CleanGroup / CleanItem / ActionItem)
│   ├── Leftovers.cs        #   restos de programas desinstalados, accesos rotos, programas fantasma
│   ├── Cleaner.cs          #   limpieza automática de ubicaciones que siempre se pueden borrar
│   ├── Deleter.cs          #   borra (definitivo, a la papelera o registro con copia .reg)
│   ├── Config.cs           #   preferencias y exclusiones (archivo local)
│   └── Native.cs           #   P/Invoke a Win32 (rutas largas \\?\, papelera, etc.)
├── ui/MainWindow.xaml      # Diseño de la ventana (estilo burbuja, tema día/noche)
├── setup/Setup.cs          # Instalador/desinstalador (WPF, embebe GoCleaner.exe)
├── build/                  # Manifiesto, ícono y logo.ps1 (dibujo del logo, compartido con Android)
├── build.ps1               # Compila GoCleaner.exe y GoCleaner-Setup.exe
├── android/                # App de Android (Java 8, sin Gradle ni AndroidX)
│   ├── AndroidManifest.xml
│   ├── res/                #   tema e íconos (adaptativos)
│   ├── src/com/gothysoftware/gocleaner/
│   │   ├── MainActivity.java   # el asistente paso a paso (interfaz hecha por código)
│   │   ├── PlanBuilder.java    # grupos de cada paso y restos de apps desinstaladas
│   │   ├── Scanner.java        # recorrido paralelo (ForkJoin)
│   │   ├── Cleaner.java        # limpieza automática
│   │   ├── Groups.java         # CleanGroup / CleanItem
│   │   ├── Prefs.java          # preferencias y exclusiones
│   │   ├── Model.java          # DirNode, FileEntry, tipos de archivo, formatos
│   │   └── Ui.java             # paleta día/noche, íconos vectoriales, casillas y logo
│   ├── make-icons.ps1      #   genera los íconos a partir de build/logo.ps1
│   └── build-apk.ps1       #   compila y firma GoCleaner.apk
└── docs/                   # Capturas para este README
```

Las dos apps siguen la misma idea:

1. **Cleaner** borra solo lo que está en una lista cerrada de ubicaciones seguras. No sigue enlaces simbólicos ni *junctions* y respeta una antigüedad mínima.
2. **Scanner** recorre todo en paralelo y arma un árbol (`DirNode`) con tamaños acumulados.
3. **Classifier** (Windows) y **PlanBuilder** (Android) deciden en qué grupo va cada cosa. **Si querés agregar una regla nueva, este es el lugar.**
4. **Leftovers** (Windows) busca restos de programas con las reglas de seguridad que se explican más arriba.
5. La interfaz es un asistente: una pantalla, un paso a la vez, con grupos que se borran de una.

### Compilar la versión de Windows

**Solo necesitás Windows 10/11.** No hace falta Visual Studio ni el SDK de .NET: se usa el compilador de C# que ya trae Windows (.NET Framework 4.8). Por eso el código está en **C# 5**: sin `$"..."`, sin `?.` y sin `nameof`.

```powershell
git clone https://github.com/GOTHY-SOFTWARE/gocleaner-opensource.git
cd gocleaner-opensource
powershell -ExecutionPolicy Bypass -File build.ps1 -Test
```

El resultado queda en `dist/`:
- `GoCleaner.exe`: la app (pide permisos de administrador).
- `GoCleaner-Setup.exe`: el instalador.
- `GoCleaner-test.exe` (con `-Test`): la misma app **sin pedir administrador**, ideal para probar.

Modos de prueba:

```powershell
dist\GoCleaner-test.exe --plan C:\ plan.txt                 # qué propondría cada paso (NO borra nada)
dist\GoCleaner-test.exe --dryclean simulacion.txt           # qué borraría la limpieza automática (NO borra nada)
dist\GoCleaner-test.exe --shot C:\ captura.png 2 noche       # captura de un paso (-1 inicio, 98 configuración, 97 aviso de GitHub)
dist\GoCleaner-test.exe --flowtest C:\carpeta-de-prueba log.txt [Software\ClaveDePrueba]
#   recorre el asistente entero como un usuario y SÍ borra, pero solo lo que está en la carpeta (y la clave HKCU) de prueba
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
- **Seguridad ante todo.** La limpieza automática solo puede tocar ubicaciones que *siempre* se pueden borrar. Si tenés dudas, la regla va al paso «Revisar» (sin marcar), no a «Basura». Nunca borres algo que pueda ser de un programa instalado (por ejemplo, `node_modules` dentro de una app o `LocalCache` de las apps de la Tienda).
- **Sin dependencias externas.** Las dos apps se compilan solo con lo que trae Windows y el SDK de Android.
- **Asistente, no dashboard.** Cada pantalla tiene una sola tarea clara y un botón principal.
- **Textos en español** (rioplatense, de «vos»), con letra grande.
- Mantené **C# 5** en Windows y **Java 8** en Android.

### Cómo contribuir

1. Hacé un **fork** del repositorio (botón *Fork*, arriba a la derecha).
2. Creá una rama para tu cambio: `git checkout -b mejora-restos-steam`.
3. Compilá y probá con `GoCleaner-test.exe` y los modos `--plan` / `--flowtest`. En Android, probalo en un celular o emulador.
4. Hacé commit con un mensaje claro y subí la rama a tu fork.
5. Abrí un **Pull Request** contra `main` contando qué cambia, por qué y cómo lo probaste. Si cambia la interfaz, sumá capturas.

¿Encontraste un bug o tenés una idea? Abrí un **[Issue](https://github.com/GOTHY-SOFTWARE/gocleaner-opensource/issues)**.

### Publicar una versión (mantenedores)

1. Subí el número de versión en `src/Program.cs`, `setup/Setup.cs` (`Version` y el texto «versión») y `android/AndroidManifest.xml` (`versionCode` y `versionName`).
2. Compilá: `build.ps1` y `android\build-apk.ps1` (con la clave oficial en `android/signing/`).
3. Creá el Release con los tres archivos (los links de descarga de este README siempre apuntan al último):

```powershell
gh release create v1.x.x dist\GoCleaner-Setup.exe dist\GoCleaner.apk dist\GoCleaner.exe --title "GoCleaner 1.x.x" --notes "Novedades…"
```

## 📄 Licencia

[MIT](LICENSE) © 2026 Gothy Software. Podés usarlo, copiarlo, modificarlo y distribuirlo libremente.
