# 🦉 Cuaderno de Notas de Iria

Cuaderno docente para Android y Windows con tres evaluaciones, actividades ponderadas, nota final, observaciones y calendario. Disponible en gallego, euskera, catalán y español.

## Descargas

| Plataforma | Versión | Descarga |
| --- | --- | --- |
| Android 8 o posterior | 1.8 | [Iria.apk](https://raw.githubusercontent.com/Lord-Glace/Cuaderno-de-Notas-de-Iria/main/android/Iria.apk) |
| Windows · Estándar | 1.46 | [Estandar.exe](https://raw.githubusercontent.com/Lord-Glace/Cuaderno-de-Notas-de-Iria/main/windows/Estandar.exe) |
| Windows · Protegida | 1.49 | [Protegida.exe](https://raw.githubusercontent.com/Lord-Glace/Cuaderno-de-Notas-de-Iria/main/windows/Protegida.exe) |

## Actualizaciones

Instala primero la versión correspondiente a tu dispositivo y edición. Las versiones anteriores a Android 1.1 y Windows 1.46 necesitan esta primera actualización manual.

- **Android** busca nuevas versiones al abrir la aplicación. También puedes pulsar **Archivo → Iria · Android → Buscar actualizaciones**. Comprueba el paquete, la versión y la firma antes de abrir el instalador del sistema. Android puede solicitar permiso para instalar aplicaciones desde esta fuente.
- **Windows** consulta al iniciar la versión de su edición. Si aceptas, comprueba la firma del manifiesto y el hash del ejecutable. Cierra y vuelve a abrir la aplicación para aplicar la actualización. Utiliza una carpeta con permisos de escritura.

## Recordatorios en Android

En Calendario, toca un día, escribe la anotación y marca **Notificar** para elegir la hora. Al guardar se programa un aviso local. Al tocar la notificación se abre la nota.

## Datos

La consulta de actualizaciones funciona sin iniciar sesión. Este repositorio distribuye el programa. Nunca publiques aquí cuadernos, copias, credenciales ni datos del alumnado.

Android 1.8 y Windows Protegida 1.49 sincronizan el cuaderno completo cifrado en el repositorio privado **Cuaderno-Data** de tu cuenta. Usa **Entrar con GitHub**. La primera vez, crea Cuaderno-Data como privado si aún no existe e [instala la aplicación](https://github.com/apps/cuaderno-de-notas-de-iria/installations/new) solo en ese repositorio. Introduce el código temporal en github.com/login/device y vuelve al cuaderno. Conecta primero el dispositivo con los datos más recientes. Usa la misma cuenta y contraseña de sincronización en ambos. Espera a que aparezca **Sincronizado** antes de cambiar de dispositivo. Si ambos han cambiado, elige qué versión conservar. No se mezclan las notas automáticamente.

[Guía de Android](Guia-Android.txt)

## Código fuente

- [Android](src/android) usa Java 17 para compilar con Android SDK 35. En Windows, configura JAVA_HOME y ANDROID_HOME y ejecuta build.ps1 desde PowerShell 7. El script genera una clave de desarrollo propia en signing. Las compilaciones con esa clave no pueden sustituir a la aplicación oficial.
- [Windows](src/windows) usa .NET Framework y Windows Forms. Ejecuta build.ps1 en PowerShell para compilar las dos ediciones. El repositorio contiene la clave pública de verificación. Si distribuyes una variante, configura tu propio canal y tus propias claves.

No subas los directorios de firma, las credenciales de GitHub ni datos de alumnos. Para comunicar un fallo utiliza ejemplos ficticios.
