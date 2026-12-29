# Trading con Filosofía · Replay V3.9 Web

Simulador de backtest manual de MNQ, con gestión simulada de evaluaciones y cuentas LIVE, reproducción de velas, indicadores, sesiones y registro de resultados. La web es estática: no necesita servidor de trading, base de datos remota ni instalación.

## Archivos

- **index.html**: aplicación completa y autónoma. Al abrirla por primera vez, carga una demo histórica de diez sesiones; incluye también botones para descargar la muestra y el indicador. Puede abrirse directamente en el navegador.
- **MNQ_Demo_10_sesiones.csv**: fragmento de datos aportados, 13.800 velas M1, del 30/11/2026 al 11/12/2026 (ambos incluidos), 876.993 bytes. No se han ajustado los precios ni generado velas artificiales.
- **TCFExportarCSV.cs**: código fuente de un indicador de NinjaTrader 8 para exportar las velas históricas cargadas al mismo formato. No envía órdenes.

## Publicar en GitHub Pages

1. Descomprime el ZIP en una carpeta.
2. Crea un repositorio público (o usa tu repositorio de la web). Antes de publicar datos reales, verifica que tu licencia de datos permita su redistribución pública.
3. Sube estos archivos a la raíz del repositorio, no el archivo ZIP.
4. En Settings > Pages, selecciona Deploy from a branch, rama `main`, carpeta `/(root)` y guarda. Cuando GitHub termine, abre la URL indicada en Pages.
5. Si tu web principal ya existe, puedes alojar el simulador en una subcarpeta y enlazar su `index.html` desde tu web.

El HTML no pide ni envía el CSV de cada usuario a ningún servidor: el lector y los cálculos trabajan en el navegador. El guardado de sesiones depende de la disponibilidad de almacenamiento local del navegador; conviene descargar la copia JSON desde el simulador para conservar el trabajo.

## Formato del CSV

```csv
TimeSpain,Open,High,Low,Close,Volume
2026-11-30 00:01:00 +01:00,26824.75,26907.75,26800.75,26831.25,4923
2026-11-30 00:02:00 +01:00,26830.75,26877,26819,26870,3579
2026-11-30 00:03:00 +01:00,26870,26872.5,26821.5,26828.75,2779
```

La fecha incluye la zona horaria (`+01:00` en invierno; `+02:00` en verano). Los decimales usan punto y las filas van ordenadas de más antigua a más reciente. Se recomienda MNQ M1 para reproducir los cálculos del simulador ($2/punto por micro, $0,50/tick); no mezclar NQ ni diferentes vencimientos sin comprobar primero los datos.

## Exportar histórico propio desde NinjaTrader 8

1. Copia `TCFExportarCSV.cs` a la carpeta `Documents\NinjaTrader 8\bin\Custom\Indicators` de tu instalación (puede estar bajo Documentos o OneDrive). Es código fuente, no un paquete ZIP de NinjaScript.
2. Abre el NinjaScript Editor y compila (F5). Si tu instalación tiene errores previos de compilación, tendrás que resolverlos primero. Esta fuente no se ha compilado en NinjaTrader 8 durante la preparación del paquete.
3. Abre un gráfico MNQ de 1 minuto con el número de días históricos que quieras exportar y añade `TCFExportarCSV` desde Indicadores. Configura la carpeta de destino si lo deseas. La carpeta por defecto es `TCF_Exports` dentro del directorio de datos de NinjaTrader.
4. El indicador exporta una vez por carga del histórico, en la transición a datos en tiempo real; omite la última vela por precaución para evitar incluir una vela que aún se esté formando. Revisa la ventana NinjaScript Output para ver el nombre y la ruta del CSV y posibles errores.
5. En la web, pulsa **Importar mi CSV**, selecciona tu archivo y configura las fechas y reglas de tu backtest. Los resultados son exclusivamente simulados; las condiciones reales de cada empresa de fondeo pueden diferir.
