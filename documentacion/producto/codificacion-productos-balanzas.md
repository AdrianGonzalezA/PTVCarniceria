# Codificación de productos y balanzas · La Rústica

## Criterio aplicado el 07/12/2026

Por confirmación del usuario, **el código visible del producto coincide con su ScalePlu de cinco dígitos numéricos** en La Rústica. Se unificaron 121 filas (120 activas y una inactiva), manteniendo cada UUID, nombre completo, PLU, categoría, precio, stock y movimiento anterior. No se renumeraron PLU ni se modificaron EAN comerciales.

| Ejemplo | Código anterior, conservado como alternativo | Código visible y PLU |
| --- | --- | --- |
| TAPA DE ASADO | 72.000 | 00123 |
| AGUJA | 71.000 | 10000 |
| Gruyere La Quesera | RD-38644 | 50070 |
| Alma Mora Malbec | RD-16912 | 50071 |
| Naranja ombligo | RD-13032 | 50077 |

El EAN comercial de Alma Mora, 7790240042108, continúa asociado al mismo artículo. Los 172 códigos alternativos anteriores quedaron intactos; se agregaron 38 equivalencias faltantes y ahora hay 210. El código principal numérico se busca directamente por el mismo catálogo de caja. No se crea un EAN de fabricante para granel. Los ceros iniciales forman parte del código: 00123 no es el texto 123 en una búsqueda exacta.

## Qué documenta Kretz y qué representa el simulador

El manual oficial Report NX/LT, página 32, distingue el identificador de registro PLU (entrada de hasta seis dígitos) del campo de código del artículo (cinco caracteres en el modelo descrito). También documenta nombres de 26 caracteres. El formato de barras elegido para este laboratorio es **2-5-5**: prefijo 20, código numérico de cinco posiciones tomado de ScalePlu, cinco posiciones para gramos y control EAN13. Por eso un código interno largo como RD-38644 no se enviaría a ese campo de etiqueta; se usa 50070.

La capacidad de almacenamiento es otra dimensión: el manual anuncia hasta 5000 artículos en LT y 10000 en NX. **No es un límite al valor numérico de cada código**: que un código sea 50070 no significa que se hayan ocupado 50070 posiciones. El catálogo pesable de la demo contiene 66 referencias. No se redujeron sus identificadores a cuatro dígitos por confundir capacidad con numeración.

El documento de funciones, páginas 99–105, también contempla configuraciones ampliadas para búsqueda por código. No se adoptó ese perfil ampliado: se mantiene el 2-5-5 que ya usan el emulador, el lector y la validación de etiquetas del POS. Systel no tiene un perfil físico homologado en este repositorio; esta corrección no afirma compatibilidad con todos sus modelos.

El simulador ya consultaba ScalePlu, no el código RD, de modo que no fue necesario cambiar el protocolo, reiniciarlo ni cambiar el formato del QR. Los nombres completos del POS se conservaron; la eventual carga a una balanza física necesita un nombre de exportación de hasta 26 caracteres y validar su modelo/configuración, precio e impresión. Esta corrección unifica los **códigos**; no implementa transmisión a equipos físicos.

Fuentes consultadas el 07/12/2026:

- [Manual de usuario Report NX/LT, páginas 6, 25 y 32–33](https://www.kretz.com.ar/shop/balanza-report-nx-342/document/43). Se extrajo el texto y se inspeccionó visualmente la página 32.
- [Funciones y configuración Report NX/LT V14, páginas 94–95 y 99–105](https://www.kretz.com.ar/shop/balanza-report-nx-342/document/290).
- [Ficha oficial Report NX](https://www.kretz.com.ar/shop/balanza-report-nx-342).

## Aplicación y comprobación

- [Equivalencias por UUID de producto](../../tools/data/rustica-scale-code-map-20261207.json).
- [Corrección transaccional e idempotente](../../tools/sql/20261207_lab_rustica_unify_scale_codes.sql). Limita base y empresa, comprueba 121 identidades y detecta conflictos antes de cambiar códigos.
- Orden de reconstrucción: 20261207_lab_rustica_polirrubro.sql, 20261207_lab_rustica_expansion_fotos.sql y luego 20261207_lab_rustica_unify_scale_codes.sql. Los dos primeros scripts se ajustaron para reconocer los mismos UUID aunque su código visible ya esté unificado; se probaron nuevamente sin cambiar productos, precios ni stock. Sus manifiestos de procedencia conservan los códigos RD usados al hacer las altas; no representan el código principal posterior a esta corrección.
- Respaldo previo custom verificado mediante pg_restore -l: 627972 bytes, SHA256 8c65afce2e92432d8ad8bd5461c53418ad5859b072b59c57ccc4bca9fc4b457f. Archivo local excluido de Git.
- Dos ejecuciones de la corrección sin duplicar alias. Comparación antes/después: productos idénticos salvo Code/NormalizedCode; sin cambios de precios, inventarios, categorías o movimientos. Todos los alias/EAN previos conservan sus datos.
- 112 pruebas Electron y cuatro pruebas del lector de etiquetas Web aprobadas. Lectura real del catálogo del simulador: 66 pesables; QR vigente de cinco artículos, todos con control EAN válido y PLU existente, iguales al código visible. Sin capturar ni manejar ventanas, y sin crear ventas o borradores de prueba.

## Mantenimiento

Para altas futuras de esta demo, asignar un código principal y PLU iguales de cinco dígitos libres; guardar el EAN comercial verificable como alternativo cuando corresponda. No reutilizar códigos ni PLU de artículos inactivos. Los IDs del comercio/proveedor son procedencia o alias, no sustituyen el código de balanza. La regla se aplica a La Rústica de laboratorio y no restringe universalmente los códigos de otras empresas del POS.
