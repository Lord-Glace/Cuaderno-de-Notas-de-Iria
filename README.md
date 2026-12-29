# 🦉 Cuaderno de Notas de Iria

Cuaderno docente para Android y Windows con tres evaluaciones, actividades ponderadas, nota final, observaciones y calendario. Disponible en gallego, euskera, catalán y español.

## Descargas

Solo se distribuye la versión cifrada. Los nombres anteriores de los archivos se conservan para las actualizaciones automáticas.

| Plataforma | Versión | Descarga |
| --- | --- | --- |
| Android 8 o posterior | 2.1 | [Cuaderno de notas de Iria.apk](https://raw.githubusercontent.com/Lord-Glace/Cuaderno-de-Notas-de-Iria/main/android/Cuaderno%20de%20notas%20de%20Iria.apk) |
| Windows | 2.5 | [Cuaderno de notas de Iria.exe](https://raw.githubusercontent.com/Lord-Glace/Cuaderno-de-Notas-de-Iria/main/windows/Cuaderno%20de%20notas%20de%20Iria.exe) |

Si guardas el ejecutable directamente en el escritorio de Windows, su nombre cambia con el idioma del cuaderno. Los nombres personalizados se respetan.

## Actualizaciones

Instala primero la versión correspondiente a tu dispositivo. Las versiones anteriores a Android 1.1 y Windows 1.46 necesitan esta primera actualización manual.

- **Android** busca nuevas versiones al abrir la aplicación. También puedes pulsar **Archivo → Iria · Android → Buscar actualizaciones**. Comprueba el paquete, la versión y la firma antes de abrir el instalador del sistema. Android puede solicitar permiso para instalar aplicaciones desde esta fuente.
- **Windows** consulta al iniciar la versión disponible. Para ver tu versión y comprobarlo manualmente, pulsa **↻** (Buscar actualizaciones) junto a GitHub. Si aceptas, comprueba la firma del manifiesto y el hash del ejecutable. Cierra y vuelve a abrir la aplicación para aplicar la actualización. Utiliza una carpeta con permisos de escritura. Desde la versión 2.2 el actualizador marca la copia anterior como oculta. Al abrir el cuaderno actualizado se eliminan los ejecutables anteriores que el actualizador dejó como archivos .old.

## Recuperación en Windows

Desde la versión 1.52, recuperar la contraseña local requiere el DNI registrado y una verificación de la misma cuenta de Windows. Elige Windows Hello o pulsa **Contraseña de Windows** para identificarte en el cuadro de seguridad del sistema. En cuentas Microsoft vinculadas, el programa entrega la respuesta protegida a Windows para su validación. En cuentas locales procesa la contraseña en memoria. No guarda la contraseña de Windows. Sin Hello ni contraseña de Windows válida, la recuperación queda bloqueada. La recuperación no utiliza GitHub ni recupera la contraseña de sincronización. Actualiza todos los equipos. Las versiones anteriores conservan el procedimiento antiguo y el formato de recuperación no ha cambiado.

## Desbloqueo en Android

Al abrir el cuaderno y al volver desde segundo plano, Android solicita identificación. Utiliza la huella u otro método biométrico admitido, o el PIN, patrón o contraseña del dispositivo. Si no tienes bloqueo de pantalla, configúralo primero. Cualquier persona que pueda desbloquear el móvil por estos medios podrá abrir el cuaderno.

## Recordatorios en Android

En Calendario, toca un día, escribe la anotación y marca **Notificar** para elegir la fecha y la hora del aviso. Al guardar se programa un aviso local. Al tocar la notificación se abre la nota.

## Datos

La consulta de actualizaciones funciona sin iniciar sesión. Este repositorio distribuye el programa. Nunca publiques aquí cuadernos, copias, credenciales ni datos del alumnado.

Android 2.1 y Windows 2.5 sincronizan el cuaderno completo cifrado en el repositorio privado **Cuaderno-Data** de tu cuenta. Usa **Entrar con GitHub**. La primera vez, crea Cuaderno-Data como privado si aún no existe e [instala la aplicación](https://github.com/apps/cuaderno-de-notas-de-iria/installations/new) solo en ese repositorio. Introduce el código temporal en github.com/login/device y vuelve al cuaderno. Conecta primero el dispositivo con los datos más recientes. Usa la misma cuenta y contraseña de sincronización en ambos. Espera a que aparezca **Sincronizado** antes de cambiar de dispositivo. Si ambos han cambiado, elige qué versión conservar. No se mezclan las notas automáticamente.

[Guía de Android](Guia-Android.txt)

## Código fuente

- [Android](src/android) usa Java 17 para compilar con Android SDK 35. En Windows, configura JAVA_HOME y ANDROID_HOME y ejecuta build.ps1 desde PowerShell 7. El script genera una clave de desarrollo propia en signing. Las compilaciones con esa clave no pueden sustituir a la aplicación oficial.
- [Windows](src/windows) usa .NET Framework y Windows Forms. Ejecuta build.ps1 en PowerShell para compilar la aplicación cifrada. El repositorio contiene la clave pública de verificación. Si distribuyes una variante, configura tu propio canal y tus propias claves.

No subas los directorios de firma, las credenciales de GitHub ni datos de alumnos. Para comunicar un fallo utiliza ejemplos ficticios.
